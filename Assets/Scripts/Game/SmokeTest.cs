using System.Collections;
using System.Text;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Game
{
    /// <summary>
    /// Self-test: a bot plays a normal level and the boss level of every era with every upgrade bought, fast-forwarded.
    /// Fails (non-zero report) on any error/exception logged by the game. Result goes to smoke.txt beside the exe.
    /// </summary>
    public static class SmokeTest
    {
        static int errors; static readonly StringBuilder log = new StringBuilder();

        static void OnLog(string msg, string stack, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { errors++; log.AppendLine("ERROR: " + msg + "\n" + stack); }
        }

        public static IEnumerator Play(GameFlow flow)
        {
            Application.logMessageReceived += OnLog;
            Progress.MaxEverything(); Progress.Shards = 99999;
            Time.timeScale = 4f;
            int era = 0;
            for (era = 0; era < ContentDb.Eras.Count; era++)
            {
                var def = ContentDb.Era(era);
                foreach (int level in new[] { 2, def.Levels - 1 })
                {
                    flow.StartLevel(era, level);
                    GodMode();
                    float t = 0, limit = level == def.Levels - 1 ? 40f : 14f; float peak = 0; bool boss = false;
                    while (t < limit)
                    {
                        t += Time.unscaledDeltaTime * 4f;           // game seconds
                        peak = Mathf.Max(peak, World.Instance.EntityCount);
                        if (Run.Boss != null) boss = true;
                        if (flow.State != GameState.Playing) { flow.StartLevel(era, level); GodMode(); }
                        yield return null;
                    }
                    log.AppendLine(string.Format("era {0} ({1}) level {2}: ok  peak entities {3}  boss seen {4}  score {5}", era, def.Name, level + 1, peak, boss, Run.Score));
                }
            }
            Application.logMessageReceived -= OnLog;
            log.Insert(0, errors == 0 ? "SMOKE PASS\n" : "SMOKE FAIL: " + errors + " errors\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "..", "smoke.txt"), log.ToString());
            Application.Quit(errors == 0 ? 0 : 1);
        }

        static void GodMode() { var h = Run.Player != null ? Run.Player.Get<Health>() : null; if (h != null) h.Invuln = 9999f; }
    }
}