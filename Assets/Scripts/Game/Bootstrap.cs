using SkyAges.Core;
using SkyAges.Gameplay;
using SkyAges.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyAges.Game
{
    /// <summary>
    /// The composition root: wires everything together (services, content, world, camera, flow, UI).
    /// Runs automatically when the scene loads; tests call Start/Shutdown themselves.
    /// </summary>
    public static class Bootstrap
    {
        static GameObject flowGo, uiGo, sunGo, camGo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (IsTestRun()) return;
            Start(DebugArgs.Parse());
        }

        static bool IsTestRun()
        {
            if (SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return true;
            return System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noboot") >= 0;
        }

        public static GameFlow Start(DebugArgs args)
        {
            if (GameFlow.I != null) return GameFlow.I;

            Services.Clear(); EventBus.Reset(); Rewards.Reset(); GameTime.Paused = true; GameTime.Frozen = false;
            // debug launches use a throwaway save so testing never touches the player's real progress
            Services.Register<ISaveStore>(args.TemporarySave ? (ISaveStore)new MemoryStore() : new PlayerPrefsStore());
            Progress.Reload();
            Services.Register<IInputSource>(args.Smoke ? (IInputSource)new BotInput() : new KeyboardInput());

            ContentLoader.LoadAll();
            Services.Register(CreateView());
            World.Create(); Rewards.Init();
            Application.targetFrameRate = 120;

            flowGo = new GameObject("GameFlow"); var flow = flowGo.AddComponent<GameFlow>();
            uiGo = new GameObject("UI"); uiGo.AddComponent<UiRoot>();
            flow.Begin();
            args.Apply(flow);
            return flow;
        }

        /// <summary>Tear everything down again (used by tests to get a fresh game).</summary>
        public static void Shutdown()
        {
            if (World.Instance != null) { World.Instance.Clear(); Object.DestroyImmediate(World.Instance.gameObject); }
            foreach (var go in new[] { flowGo, uiGo, sunGo, camGo }) if (go != null) Object.DestroyImmediate(go);
            flowGo = uiGo = sunGo = camGo = null;
            Time.timeScale = 1f; GameTime.Paused = true; GameTime.Frozen = false;
            Services.Clear(); EventBus.Reset(); Rewards.Reset();
        }

        static GameView CreateView()
        {
            var cam = Camera.main;
            if (cam == null) { camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; cam = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>(); }
            cam.orthographic = false; cam.fieldOfView = 40; cam.nearClipPlane = 0.3f; cam.farClipPlane = 400;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -Arena.CamDist); cam.transform.rotation = Quaternion.identity;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.Destroy(l.gameObject);
            sunGo = new GameObject("Sun"); sunGo.transform.rotation = Quaternion.Euler(40, -30, 0);
            var light = sunGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.1f; light.shadows = LightShadows.None;
            return new GameView { Cam = cam, Sun = light };
        }
    }
}