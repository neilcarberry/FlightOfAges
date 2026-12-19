using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    public enum GameState { Menu, Playing, Paused, LevelComplete, EraComplete, Dead, Victory, Hub }

    /// <summary>
    /// The game's state machine: menu, playing, hub and the screens in between. It sets up levels and moves between
    /// states in response to input and gameplay events. It never draws anything - the UI assembly reads its state.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow I { get; private set; }
        public GameState State { get; private set; }
        public int MenuEra, HubEra = -1, HubLevel, HubView;
        public string BannerTitle = "", BannerSub = ""; public float BannerT;
        public LevelRunner Runner { get; private set; }
        public LaunchIntro Intro { get; private set; }
        public float LevelTime { get { return Runner != null ? Runner.LevelTime : 0f; } }

        GameView view; SceneryRenderer scenery; float shake, deadT = -1f;

        void OnDestroy()
        {
            if (I == this) I = null;
            if (scenery != null) Destroy(scenery.gameObject);
        }

        void Awake()
        {
            I = this; view = Services.Get<GameView>();
            EventBus.Subscribe<Announce>(a => { BannerTitle = a.Title; BannerSub = a.Sub; BannerT = 3f; });
            EventBus.Subscribe<ShakeRequest>(s => shake = Mathf.Max(shake, s.Amount));
            EventBus.Subscribe<PlayerDied>(p => { Progress.Save(); deadT = 1.3f; });
            EventBus.Subscribe<LevelCleared>(l => { if (State == GameState.Playing) FinishLevel(); });
        }

        /// <summary>Called once by the bootstrap after content is loaded.</summary>
        public void Begin()
        {
            int unlocked = Progress.Unlocked;
            MenuEra = Mathf.Min(unlocked > 0 ? ContentDb.EraOfGlobal(unlocked) : 0, ContentDb.Eras.Count - 1);
            ShowMenu();
        }

        void SetState(GameState s)
        {
            State = s; GameTime.Paused = s != GameState.Playing; GameTime.Frozen = s == GameState.Paused;
        }

        static void RefreshView(Camera cam)
        {
            Arena.HalfH = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Arena.CamDist;
            Arena.HalfW = Arena.HalfH * cam.aspect;
        }

        // ------------------------------------------------------------ transitions
        void ClearAll()
        {
            Run.Player = null; Run.Boss = null; deadT = -1f;
            if (Runner != null) { World.Instance.RemoveSystem(Runner); Runner.Dispose(); Runner = null; }
            if (Intro != null) { World.Instance.RemoveSystem(Intro); Intro.Dispose(); Intro = null; }
            Arena.Intro = false; Arena.GroundDrop = 0f;
            World.Instance.Clear();
        }

        void BuildScenery(int era)
        {
            if (scenery != null) Destroy(scenery.gameObject);
            RefreshView(view.Cam);
            var def = ContentDb.Era(era); Arena.HasGround = def.HasGround;
            scenery = SceneryRenderer.Build(def);
        }

        public void SetMenuEra(int i) { MenuEra = i; BuildScenery(i); }

        public void ShowMenu() { ClearAll(); SetState(GameState.Menu); Arena.Scroll = 3f; BuildScenery(MenuEra); }

        public void EnterHub(int nextEra, int nextLevel)
        {
            ClearAll(); Progress.Save();
            HubEra = nextEra; HubLevel = nextLevel; HubView = nextEra >= 0 ? nextEra : MenuEra;
            SetState(GameState.Hub); Arena.Scroll = 3f; BuildScenery(HubView);
        }

        public void HubContinue() { if (HubEra < 0) ShowMenu(); else StartLevel(HubEra, HubLevel); }

        public void StartLevel(int eraIndex, int level)
        {
            ClearAll();
            var era = ContentDb.Era(eraIndex);
            Run.BeginLevel(era, level);
            BuildScenery(eraIndex);
            Arena.Scroll = era.ScrollSpeed + level * 0.25f;
            Run.Player = PlayerFactory.Create(era);
            string sub = Run.IsBossLevel ? "Boss level!" : era.Subtitle;
            if (era.Launch != null) { Intro = new LaunchIntro(era, level, Run.Player); World.Instance.AddSystem(Intro); if (!Run.IsBossLevel) sub = "Leap from " + Intro.Def.Name; }
            Runner = new LevelRunner(); World.Instance.AddSystem(Runner);
            SetState(GameState.Playing);
            Fx.Say(era.Name + "  " + (level + 1) + "-" + era.Levels, sub);
        }

        void FinishLevel()
        {
            var era = Run.Era;
            Progress.Unlocked = ContentDb.GlobalIndex(era.Index, Run.LevelIndex) + 1;
            Run.LevelBonus = 50 + 25 * Run.LevelIndex + (Run.IsBossLevel ? 500 : 0);
            Progress.Shards += Run.LevelBonus; Progress.Save();
            bool last = era.Index == ContentDb.Eras.Count - 1 && Run.IsBossLevel;
            SetState(last ? GameState.Victory : Run.IsBossLevel ? GameState.EraComplete : GameState.LevelComplete);
        }

        void OpenHubAfterLevel()
        {
            if (Run.LevelIndex + 1 < Run.Era.Levels) EnterHub(Run.Era.Index, Run.LevelIndex + 1);
            else EnterHub(Mathf.Min(Run.Era.Index + 1, ContentDb.Eras.Count - 1), 0);
        }

        // ------------------------------------------------------------ per-frame
        void Update()
        {
            RefreshView(view.Cam);
            if (BannerT > 0) BannerT -= Time.deltaTime;
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.5f);
            view.Cam.transform.position = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 0.4f + new Vector3(0, 0, -Arena.CamDist);

            bool pause = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            switch (State)
            {
                case GameState.Playing:
                    if (pause) SetState(GameState.Paused);
                    if (deadT > 0) { deadT -= Time.deltaTime; if (deadT <= 0) SetState(GameState.Dead); }
                    break;
                case GameState.Paused:
                    if (pause) SetState(GameState.Playing);
                    if (Input.GetKeyDown(KeyCode.Q)) ShowMenu();
                    break;
                case GameState.LevelComplete:
                case GameState.EraComplete:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) OpenHubAfterLevel();
                    if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
                case GameState.Dead:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R)) StartLevel(Run.Era.Index, Run.LevelIndex);
                    if (Input.GetKeyDown(KeyCode.U)) EnterHub(Run.Era.Index, Run.LevelIndex);
                    if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
                case GameState.Hub:
                    if (Input.GetKeyDown(KeyCode.Return)) HubContinue();
                    break;
                case GameState.Victory:
                    if (Input.GetKeyDown(KeyCode.Return)) EnterHub(-1, 0);
                    if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
            }
        }
    }
}