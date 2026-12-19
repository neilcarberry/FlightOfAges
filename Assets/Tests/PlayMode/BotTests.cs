using System.Collections;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Game;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>
    /// End-to-end: the real game, a bot at the controls, every upgrade owned, time-accelerated.
    /// Any logged error or exception fails the test (Unity does that automatically).
    /// </summary>
    public class BotPlaythroughTests
    {
        GameFlow flow;

        [SetUp] public void SetUp()
        {
            Sim.TearDown(); Bootstrap.Shutdown(); Random.InitState(99);
            flow = Bootstrap.Start(new DebugArgs { ForceMemorySave = true });
            Services.Register<IInputSource>(new BotInput()); Progress.MaxEverything(); Progress.Shards = 99999; Time.timeScale = 8f;
        }
        [TearDown] public void TearDown() { Bootstrap.Shutdown(); }

        IEnumerator Play(int era, int level, float gameSeconds, bool untilBossDown)
        {
            flow.StartLevel(era, level); float t = 0, peak = 0; bool boss = false; bool cleared = false; int restarts = 0;
            EventBus.Subscribe<LevelCleared>(c => cleared = true);
            while (t < gameSeconds && !(untilBossDown && cleared))
            {
                t += Time.deltaTime; peak = Mathf.Max(peak, World.Instance.EntityCount);
                var h = Run.Player != null && Run.Player.Alive ? Run.Player.Get<Health>() : null; if (h != null) h.Invuln = 1e9f;
                if (Run.Boss != null) boss = true;
                if (flow.State == GameState.Dead) { restarts++; flow.StartLevel(era, level); }
                yield return null;
            }
            Assert.Less(peak, 1500f, "entity count exploded: something is leaking (era " + era + " level " + (level + 1) + ")");
            if (untilBossDown) { Assert.IsTrue(boss, "boss never appeared in era " + era); Assert.IsTrue(cleared, "bot never beat the era " + era + " boss. " + (Run.Boss != null ? "boss hp " + Run.Boss.Get<Health>().Hp + "/" + Run.Boss.Get<Health>().Max + " targetable " + Run.Boss.Get<Health>().Targetable + " pos " + Run.Boss.Pos : "no boss") + " playerAlive " + Run.PlayerAlive + " state " + flow.State + " restarts " + restarts); }
        }

        [UnityTest] public IEnumerator Era0_Dawn() { yield return Play(0, 2, 15f, false); yield return Play(0, 5, 150f, true); }
        [UnityTest] public IEnumerator Era1_Wings() { yield return Play(1, 2, 15f, false); yield return Play(1, 5, 150f, true); }
        [UnityTest] public IEnumerator Era2_Pioneers() { yield return Play(2, 2, 15f, false); yield return Play(2, 5, 150f, true); }
        [UnityTest] public IEnumerator Era3_Warbirds() { yield return Play(3, 2, 15f, false); yield return Play(3, 5, 150f, true); }
        [UnityTest] public IEnumerator Era4_Jets() { yield return Play(4, 2, 15f, false); yield return Play(4, 5, 150f, true); }
        [UnityTest] public IEnumerator Era5_Space() { yield return Play(5, 2, 15f, false); yield return Play(5, 5, 150f, true); }
        [UnityTest] public IEnumerator Era6_Stars() { yield return Play(6, 2, 15f, false); yield return Play(6, 5, 180f, true); }

        [UnityTest] public IEnumerator RepeatedRestarts_DoNotLeak()
        {
            for (int i = 0; i < 12; i++) { flow.StartLevel(i % 7, 0); yield return null; }
            flow.ShowMenu(); yield return null;
            Assert.AreEqual(0, World.Instance.EntityCount);
        }

        [UnityTest] public IEnumerator BotWithoutUpgrades_StillRunsEveryEraBriefly()
        {
            Progress.ResetAll();
            for (int era = 0; era < 7; era++) { flow.StartLevel(era, 0); float t = 0; while (t < 3f) { t += Time.deltaTime; yield return null; } }
            Assert.Pass();
        }
    }
}