using SkyAges.Core;
using SkyAges.Gameplay;
using SkyAges.UI;
using UnityEngine;

namespace SkyAges.Game
{
    /// <summary>
    /// The composition root: runs once when the scene loads and wires everything together
    /// (services, content, world, camera, flow, UI). No scene setup needed.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (GameFlow.I != null) return;
            var args = DebugArgs.Parse();

            Services.Clear(); EventBus.Reset(); Rewards.Reset(); GameTime.Paused = true; GameTime.Frozen = false;
            // debug launches use a throwaway save so testing never touches the player's real progress
            Services.Register<ISaveStore>(args.TemporarySave ? (ISaveStore)new MemoryStore() : new PlayerPrefsStore());
            Services.Register<IInputSource>(args.Smoke ? (IInputSource)new BotInput() : new KeyboardInput());

            ContentLoader.LoadAll();
            Services.Register(CreateView());
            World.Create(); Rewards.Init();
            Application.targetFrameRate = 120;

            var flow = new GameObject("GameFlow").AddComponent<GameFlow>();
            new GameObject("UI").AddComponent<UiRoot>();
            flow.Begin();
            args.Apply(flow);
        }

        static GameView CreateView()
        {
            var cam = Camera.main;
            if (cam == null) { var c = new GameObject("Main Camera"); c.tag = "MainCamera"; cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); }
            cam.orthographic = false; cam.fieldOfView = 40; cam.nearClipPlane = 0.3f; cam.farClipPlane = 400;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -Arena.CamDist); cam.transform.rotation = Quaternion.identity;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Object.Destroy(l.gameObject);
            var sun = new GameObject("Sun"); sun.transform.rotation = Quaternion.Euler(40, -30, 0);
            var light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.1f; light.shadows = LightShadows.None;
            return new GameView { Cam = cam, Sun = light };
        }
    }

    /// <summary>In-memory save used by debug launches.</summary>
    public class MemoryStore : ISaveStore
    {
        readonly System.Collections.Generic.Dictionary<string, object> d = new System.Collections.Generic.Dictionary<string, object>();
        public int GetInt(string k, int f) { object o; return d.TryGetValue(k, out o) ? (int)o : f; }
        public void SetInt(string k, int v) { d[k] = v; }
        public string GetString(string k, string f) { object o; return d.TryGetValue(k, out o) ? (string)o : f; }
        public void SetString(string k, string v) { d[k] = v; }
        public void Delete(string k) { d.Remove(k); }
        public void Flush() { }
    }
}