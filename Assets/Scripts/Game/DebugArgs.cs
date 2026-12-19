using System.Collections;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Game
{
    /// <summary>
    /// Command-line launch flags for testing and screenshots:
    ///   -era N -level M   start a level            -hub          open the upgrade hub
    ///   -shot file.png [-shotdelay S]              take a screenshot after S seconds, then quit
    ///   -shards N  -maxups                          set shards / max every upgrade
    ///   -smoke                                      let a bot play every era and report to smoke.txt, then quit
    ///   -bot                                        a bot flies for you (also useful for recording fights)
    ///   -god                                        you cannot be hurt           -timescale N   run the game N times faster
    ///   -resetsave                                  wipe the REAL save (everything else uses a throwaway save)
    /// </summary>
    public class DebugArgs
    {
        public int Era = -1, Level; public string Shot; public float ShotDelay = 6f;
        public bool Hub, Smoke, ResetSave, MaxUps, ForceMemorySave, Bot, God; public int Shards = -1; public float TimeScale = 1f;
        public bool TemporarySave { get { return ForceMemorySave || !ResetSave && (Era >= 0 || Hub || Shot != null || Smoke || MaxUps || Shards >= 0 || Bot || God); } }

        public static DebugArgs Parse()
        {
            var d = new DebugArgs(); var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++)
            {
                string n = i + 1 < a.Length ? a[i + 1] : "";
                switch (a[i])
                {
                    case "-era": int.TryParse(n, out d.Era); break;
                    case "-level": int.TryParse(n, out d.Level); break;
                    case "-shot": d.Shot = n; break;
                    case "-shotdelay": float.TryParse(n, out d.ShotDelay); break;
                    case "-hub": d.Hub = true; break;
                    case "-smoke": d.Smoke = true; break;
                    case "-resetsave": d.ResetSave = true; break;
                    case "-maxups": d.MaxUps = true; break;
                    case "-shards": int.TryParse(n, out d.Shards); break;
                    case "-bot": d.Bot = true; break;
                    case "-god": d.God = true; break;
                    case "-timescale": float.TryParse(n, out d.TimeScale); break;
                }
            }
            return d;
        }

        public void Apply(GameFlow flow)
        {
            if (ResetSave) { Progress.ResetAll(); flow.Begin(); if (Era < 0 && !Hub && Shot == null && !Smoke) { Application.Quit(); return; } }
            if (MaxUps) { Progress.MaxEverything(); Progress.Shards = 99999; }
            if (Shards >= 0) Progress.Shards = Shards;
            if (Era >= 0 || Hub || Shot != null || Smoke || Bot || God) Application.runInBackground = true;   // test launches are often unfocused
            if (Smoke) { flow.StartCoroutine(SmokeTest.Play(flow)); return; }
            if (Hub) flow.EnterHub(Mathf.Max(Era, 0), Level);
            else if (Era >= 0) flow.StartLevel(Mathf.Clamp(Era, 0, ContentDb.Eras.Count - 1), Level);
            if (Bot) Services.Register<IInputSource>(new BotInput());
            if (God) flow.StartCoroutine(GodMode());
            if (TimeScale > 0f && !Mathf.Approximately(TimeScale, 1f)) Time.timeScale = TimeScale;
            if (Shot != null) flow.StartCoroutine(TakeShot(Shot, ShotDelay));
        }

        static IEnumerator GodMode()
        {
            while (true)
            {
                if (Run.PlayerAlive) Run.Player.Get<Health>().Invuln = 1e9f;
                yield return null;
            }
        }

        static IEnumerator TakeShot(string file, float delay)
        {
            yield return new WaitForSeconds(delay);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}