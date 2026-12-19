using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyAges
{
    public enum GameState { Menu, Playing, Paused, LevelComplete, EraComplete, Dead, Victory }

    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public GameState State = GameState.Menu;
        public bool Running { get { return State == GameState.Playing; } }

        public Camera Cam; public Light Sun;
        public Player Player; public Boss Boss;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public float HalfW, HalfH, Scroll = 3f;
        public int EraIndex, LevelIndex, Score;
        public EraDef Era { get { return Eras.All[EraIndex]; } }
        public bool IsBossLevel { get { return LevelIndex == Era.levels - 1; } }

        Scenery scenery; float levelTime, spawnT, shake, bannerT; bool bossSpawned, bossDown;
        string bannerTitle = "", bannerSub = ""; int menuEra; const string Key = "SkyAges.unlocked";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I == null) new GameObject("GameManager").AddComponent<GameManager>(); }

        int Unlocked { get { return PlayerPrefs.GetInt(Key, 0); } set { if (value > Unlocked) PlayerPrefs.SetInt(Key, value); } }

        void Awake()
        {
            I = this;
            Cam = Camera.main;
            if (Cam == null) { var c = new GameObject("Main Camera"); c.tag = "MainCamera"; Cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); }
            Cam.orthographic = false; Cam.fieldOfView = 40; Cam.nearClipPlane = 0.3f; Cam.farClipPlane = 400;
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Color.black;
            Cam.transform.position = new Vector3(0, 0, -22f); Cam.transform.rotation = Quaternion.identity;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            var sun = new GameObject("Sun"); sun.transform.rotation = Quaternion.Euler(40, -30, 0);
            Sun = sun.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.intensity = 1.1f; Sun.shadows = LightShadows.None;
            Application.targetFrameRate = 120;
            menuEra = Mathf.Min(Unlocked > 0 ? EraOf(Unlocked) : 0, Eras.All.Length - 1);
            ShowMenu();
            ParseDebugArgs();
        }

        // Debug launch flags: -era N -level M [-shot file.png -shotdelay S]
        void ParseDebugArgs()
        {
            var a = System.Environment.GetCommandLineArgs(); int era = -1, lvl = 0; string shot = null; float delay = 6f;
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-era") int.TryParse(a[i + 1], out era);
                if (a[i] == "-level") int.TryParse(a[i + 1], out lvl);
                if (a[i] == "-shot") shot = a[i + 1];
                if (a[i] == "-shotdelay") float.TryParse(a[i + 1], out delay);
            }
            if (era >= 0) { StartLevel(Mathf.Clamp(era, 0, Eras.All.Length - 1), lvl); if (shot != null) StartCoroutine(Shot(shot, delay)); }
            else if (shot != null) StartCoroutine(Shot(shot, delay));
        }
        IEnumerator Shot(string file, float delay)
        {
            yield return new WaitForSeconds(delay);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static int EraOf(int global) { int n = 0; for (int i = 0; i < Eras.All.Length; i++) { n += Eras.All[i].levels; if (global < n) return i; } return Eras.All.Length - 1; }

        void RefreshView()
        {
            HalfH = Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 22f;
            HalfW = HalfH * Cam.aspect;
        }

        // ------------------------------------------------------------ flow
        void ClearAll()
        {
            foreach (var o in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) Destroy(o.gameObject);
            foreach (var o in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) Destroy(o.gameObject);
            foreach (var o in FindObjectsByType<Debris>(FindObjectsSortMode.None)) Destroy(o.gameObject);
            foreach (var o in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Destroy(o.gameObject);
            foreach (var o in FindObjectsByType<Boss>(FindObjectsSortMode.None)) Destroy(o.gameObject);
            if (Player != null) Destroy(Player.gameObject);
            Enemies.Clear(); Player = null; Boss = null;
        }

        public void ClearHostiles()
        {
            foreach (var o in FindObjectsByType<Projectile>(FindObjectsSortMode.None)) if (!o.friendly) Destroy(o.gameObject);
            foreach (var e in Enemies.ToArray()) { Debris.Burst(e.pos, Color.white, 6, 5f); Enemies.Remove(e); Destroy(e.gameObject); }
        }

        void BuildScenery(int era)
        {
            if (scenery != null) Destroy(scenery.gameObject);
            RefreshView();
            scenery = Scenery.Build(era);
        }

        void ShowMenu()
        {
            ClearAll(); State = GameState.Menu; Scroll = 3f; BuildScenery(menuEra);
        }

        public void StartLevel(int era, int level)
        {
            ClearAll();
            EraIndex = era; LevelIndex = level; levelTime = 0; spawnT = 1.5f; bossSpawned = false; bossDown = false;
            BuildScenery(era);
            Scroll = Era.scrollSpeed + level * 0.25f;
            Player = Player.Create(era);
            State = GameState.Playing;
            Announce(Era.name + "  " + (level + 1) + "-" + Era.levels, IsBossLevel ? "Boss level!" : Era.subtitle);
        }

        public void Announce(string title, string sub) { bannerTitle = title; bannerSub = sub; bannerT = 3f; }
        public void AddScore(int n) { Score += n; }
        public void Shake(float s) { shake = Mathf.Max(shake, s); }
        public void PlayerDied() { StartCoroutine(DeathRoutine()); }

        IEnumerator DeathRoutine()
        {
            float w = 1.3f; while (w > 0) { w -= Time.deltaTime; yield return null; }
            if (State == GameState.Playing) State = GameState.Dead;
        }

        public void BossDefeated() { StartCoroutine(BossDefeatedRoutine()); }
        IEnumerator BossDefeatedRoutine()
        {
            bossDown = true;
            float w = 2f; while (w > 0) { w -= Time.deltaTime; yield return null; }
            FinishLevel();
        }

        void FinishLevel()
        {
            int g = Eras.GlobalIndex(EraIndex, LevelIndex);
            Unlocked = g + 1;
            bool last = EraIndex == Eras.All.Length - 1 && IsBossLevel;
            State = last ? GameState.Victory : IsBossLevel ? GameState.EraComplete : GameState.LevelComplete;
        }

        void NextLevel()
        {
            if (LevelIndex + 1 < Era.levels) StartLevel(EraIndex, LevelIndex + 1);
            else StartLevel(Mathf.Min(EraIndex + 1, Eras.All.Length - 1), 0);
        }

        // ------------------------------------------------------------ update
        void Update()
        {
            RefreshView();
            if (bannerT > 0) bannerT -= Time.deltaTime;
            // camera shake
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.5f);
            Cam.transform.position = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 0.4f + new Vector3(0, 0, -22f);

            switch (State)
            {
                case GameState.Playing:
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) State = GameState.Paused;
                    UpdateLevel();
                    break;
                case GameState.Paused:
                    if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) State = GameState.Playing;
                    if (Input.GetKeyDown(KeyCode.Q)) ShowMenu();
                    break;
                case GameState.LevelComplete:
                case GameState.EraComplete:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) NextLevel();
                    if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
                case GameState.Dead:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R)) StartLevel(EraIndex, LevelIndex);
                    if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
                case GameState.Victory:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
                    break;
            }
        }

        void UpdateLevel()
        {
            if (Player == null || !Player.Alive || bossDown) return;
            levelTime += Time.deltaTime;
            bool boss = IsBossLevel;
            float duration = 40f + LevelIndex * 6f;
            if (boss)
            {
                if (!bossSpawned && levelTime > 9f) { bossSpawned = true; ClearHostiles(); Boss = Boss.Spawn(EraIndex); }
            }
            else if (levelTime >= duration) { Unlocked = Eras.GlobalIndex(EraIndex, LevelIndex) + 1; FinishLevel(); return; }

            if (boss && bossSpawned) return;                       // boss supplies its own minions
            spawnT -= Time.deltaTime;
            if (spawnT <= 0)
            {
                float diff = Eras.GlobalIndex(EraIndex, LevelIndex) / (float)Eras.TotalLevels;
                spawnT = Mathf.Lerp(2.6f, 1.0f, diff) * Random.Range(0.8f, 1.2f);
                SpawnWave();
            }
        }

        void SpawnWave()
        {
            int e = EraIndex, lvl = LevelIndex;
            float lo = -HalfH + (Era.hasGround ? 3.2f : 1.8f), hi = HalfH - 1.6f;
            float x = HalfW + 2.5f, y = Random.Range(lo, hi);
            float speed = 4f + e * 0.8f + lvl * 0.3f;
            int hp = 1 + (lvl >= 3 ? 1 : 0) + e / 3;
            Color tint = Era.enemyColor;
            int maxKind = Mathf.Min(4, 1 + lvl / 1);               // new behaviours unlock as levels progress
            int kind = Random.Range(0, maxKind + 1);
            switch (kind)
            {
                case 0: { int n = 3 + lvl / 2; for (int i = 0; i < n; i++) Enemy.Spawn(e, Move.Straight, new Vector2(x + i * 2.6f, y), hp, speed, tint); break; }
                case 1: { int n = 3 + Random.Range(0, 3); for (int i = 0; i < n; i++) Enemy.Spawn(e, Move.Wave, new Vector2(x + i * 2.2f, Mathf.Clamp(y, lo + 3, hi - 3)), hp, speed, tint); break; }
                case 2: { for (int i = 0; i < 2; i++) Enemy.Spawn(e, Move.Dive, new Vector2(x + i * 3f, Random.Range(lo, hi)), hp, speed, tint); break; }
                case 3: { int n = 1 + lvl / 2; for (int i = 0; i < n; i++) Enemy.Spawn(e, Move.Shooter, new Vector2(x + i * 2f, Random.Range(lo + 1, hi)), hp + 1, speed, tint).score = 250; break; }
                default: { for (int i = 0; i < 3; i++) Enemy.Spawn(e, Move.Zigzag, new Vector2(x + i * 2.5f, Mathf.Clamp(y, lo + 3, hi - 3)), hp, speed, tint); break; }
            }
        }

        // ------------------------------------------------------------ GUI (IMGUI keeps the project asset-free)
        GUIStyle big, mid, small, btn; Texture2D white;

        void Styles()
        {
            if (big != null) return;
            white = Texture2D.whiteTexture;
            big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        }

        void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = c; GUI.Label(r, s, st); st.normal.textColor = old;
        }

        void Bar(Rect r, float f, Color c)
        {
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, white);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(f), r.height - 4), white);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            Styles();
            float s = Screen.height / 720f; float W = Screen.width / s, H = 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            var cx = new Rect(0, 0, W, H);

            if (State == GameState.Menu) { MenuGUI(W, H); return; }

            // HUD
            Shadowed(new Rect(20, 10, 600, 30), Era.name + "  -  Level " + (LevelIndex + 1) + "/" + Era.levels, small, Color.white);
            Shadowed(new Rect(W - 320, 10, 300, 30), "SCORE " + Score, new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, Color.white);
            if (Player != null)
                for (int i = 0; i < Player.maxHp; i++)
                {
                    GUI.color = i < Player.hp ? new Color(0.95f, 0.3f, 0.3f) : new Color(0, 0, 0, 0.5f);
                    GUI.DrawTexture(new Rect(20 + i * 34, 44, 28, 20), white);
                }
            GUI.color = Color.white;
            if (Boss != null && Boss.Targetable)
            {
                Shadowed(new Rect(W / 2 - 300, H - 70, 600, 26), Era.bossName, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, Color.white);
                Bar(new Rect(W / 2 - 300, H - 42, 600, 20), Boss.hp / Boss.maxHp, new Color(0.9f, 0.2f, 0.2f));
            }
            if (bannerT > 0 && State == GameState.Playing)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(bannerT));
                Shadowed(new Rect(0, 150, W, 70), bannerTitle, big, Color.white);
                Shadowed(new Rect(0, 220, W, 40), bannerSub, mid, new Color(1, 0.9f, 0.6f));
                GUI.color = Color.white;
            }
            if (levelTime < 8f && LevelIndex == 0 && State == GameState.Playing)
                Shadowed(new Rect(0, H - 60, W, 30), Hint(), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, Color.white);

            switch (State)
            {
                case GameState.Paused: Panel(W, H, "PAUSED", "Esc - resume     Q - quit to menu"); break;
                case GameState.LevelComplete: Panel(W, H, "LEVEL COMPLETE", "Score " + Score + "\n\nEnter - next level     Esc - menu"); break;
                case GameState.EraComplete:
                    var nx = Eras.All[Mathf.Min(EraIndex + 1, Eras.All.Length - 1)];
                    Panel(W, H, Era.bossName + " DEFEATED!", "The " + Era.subtitle + " is behind you.\nNext: " + nx.name + " - " + nx.vehicle + "\n\nEnter - continue"); break;
                case GameState.Dead: Panel(W, H, "SHOT DOWN", "R / Enter - retry     Esc - menu"); break;
                case GameState.Victory: Panel(W, H, "YOU CONQUERED THE SKY", "From feathers to starships.\nFinal score " + Score + "\n\nEnter - menu"); break;
            }
        }

        string Hint()
        {
            switch (Era.flight)
            {
                case FlightMode.Flap: return "Tap SPACE / W to flap   -   A / D move   -   J / Ctrl / click to throw";
                case FlightMode.Glide: return "Hold SPACE / W to lift, S to dive   -   A / D move   -   J / Ctrl / click to shoot";
                default: return "WASD / arrows to fly   -   SPACE / J / Ctrl / click to shoot";
            }
        }

        void Panel(float W, float H, string title, string body)
        {
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
            Shadowed(new Rect(0, 200, W, 80), title, big, Color.white);
            Shadowed(new Rect(0, 290, W, 200), body, mid, new Color(1, 0.92f, 0.7f));
        }

        void MenuGUI(float W, float H)
        {
            GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
            Shadowed(new Rect(0, 20, W, 80), "SKY AGES", big, Color.white);
            Shadowed(new Rect(0, 90, W, 30), "A history of flight, from feathers to starships", mid, new Color(1, 0.9f, 0.6f));
            int unlocked = Unlocked;
            for (int i = 0; i < Eras.All.Length; i++)
            {
                bool open = Eras.GlobalIndex(i, 0) <= unlocked;
                GUI.enabled = open;
                string label = (i + 1) + ". " + Eras.All[i].name;
                if (GUI.Toggle(new Rect(60, 150 + i * 56, 360, 48), menuEra == i, label, btn) && menuEra != i) { menuEra = i; BuildScenery(i); }
                GUI.enabled = true;
            }
            var e = Eras.All[menuEra];
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(450, 150, W - 510, 390), white); GUI.color = Color.white;
            Shadowed(new Rect(470, 160, W - 550, 40), e.name + " - " + e.subtitle, new GUIStyle(mid) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold }, Color.white);
            Shadowed(new Rect(470, 205, W - 550, 120), "Craft:  " + e.vehicle + "\nWeapon:  " + e.weapon + "\nFinal boss:  " + e.bossName, small, Color.white);
            for (int l = 0; l < e.levels; l++)
            {
                int g = Eras.GlobalIndex(menuEra, l);
                GUI.enabled = g <= unlocked;
                bool boss = l == e.levels - 1;
                if (GUI.Button(new Rect(470 + (l % 3) * 150, 340 + (l / 3) * 90, 140, 80), boss ? "BOSS" : "Level " + (l + 1), btn)) StartLevel(menuEra, l);
                GUI.enabled = true;
            }
            if (GUI.Button(new Rect(60, H - 60, 200, 40), "Unlock all (testing)")) { PlayerPrefs.SetInt(Key, Eras.TotalLevels); }
            if (GUI.Button(new Rect(270, H - 60, 160, 40), "Reset progress")) { PlayerPrefs.DeleteKey(Key); menuEra = 0; BuildScenery(0); }
        }
    }
}
