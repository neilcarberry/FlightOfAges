using System.Collections;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Game;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>The real game wiring (Bootstrap + GameFlow state machine), started and stopped per test.</summary>
    public class FlowTests
    {
        GameFlow flow;

        [SetUp] public void SetUp()
        {
            Sim.TearDown(); Bootstrap.Shutdown();
            flow = Bootstrap.Start(new DebugArgs { ForceMemorySave = true });
        }
        [TearDown] public void TearDown() { Bootstrap.Shutdown(); }

        [Test] public void Boot_LandsOnTheMenu_WithTheWorldPaused()
        {
            Assert.AreEqual(GameState.Menu, flow.State); Assert.IsTrue(GameTime.Paused); Assert.IsNotNull(World.Instance); Assert.AreEqual(7, ContentDb.Eras.Count);
        }

        [Test] public void Start_IsIdempotent_WhileTheGameIsRunning() { Assert.AreSame(flow, Bootstrap.Start(new DebugArgs { ForceMemorySave = true })); }

        [Test] public void Boot_RegistersTheCoreServices()
        {
            Assert.IsNotNull(Services.Get<ISaveStore>()); Assert.IsNotNull(Services.Get<IInputSource>()); Assert.IsNotNull(Services.Get<GameView>().Cam);
            Assert.IsInstanceOf<MemoryStore>(Services.Get<ISaveStore>(), "debug/test runs must never touch the real save");
        }

        [Test] public void StartLevel_PutsYouInTheGame()
        {
            flow.StartLevel(0, 0);
            Assert.AreEqual(GameState.Playing, flow.State); Assert.IsFalse(GameTime.Paused); Assert.IsTrue(Run.PlayerAlive);
            Assert.AreEqual(0, Run.Era.Index); Assert.AreEqual(0, Run.LevelIndex); Assert.IsTrue(Arena.Intro, "every Dawn of Flight level opens with a leap");
            Assert.IsNotNull(flow.Runner); Assert.AreEqual("Dawn of Flight  1-6", flow.BannerTitle);
        }

        [Test] public void LaterLevels_ScrollFaster() { flow.StartLevel(2, 4); Assert.AreEqual(6f + 4 * 0.25f, Arena.Scroll, 0.001f); Assert.AreEqual(2, Run.Era.Index); }

        [Test] public void BossLevel_IsAnnouncedAsSuch() { flow.StartLevel(1, 5); Assert.IsTrue(Run.IsBossLevel); Assert.AreEqual("Boss level!", flow.BannerSub); }

        [Test] public void Restarting_LeavesNoDebrisBehind()
        {
            flow.StartLevel(0, 0); Sim.Enemy("straight", new Vector2(5, 0)); Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.one, Color.red);
            flow.StartLevel(0, 0);
            Assert.AreEqual(1, World.Instance.EntityCount, "only the new player");
        }

        [Test] public void ShowMenu_ClearsTheBoardAndPauses()
        {
            flow.StartLevel(0, 0); flow.ShowMenu();
            Assert.AreEqual(GameState.Menu, flow.State); Assert.AreEqual(0, World.Instance.EntityCount); Assert.IsNull(Run.Player); Assert.IsTrue(GameTime.Paused);
        }

        [Test] public void FinishingALevel_UnlocksTheNext_AndPaysABonus()
        {
            flow.StartLevel(0, 0); int shards = Progress.Shards; EventBus.Publish(new LevelCleared());
            Assert.AreEqual(GameState.LevelComplete, flow.State); Assert.AreEqual(1, Progress.Unlocked); Assert.AreEqual(shards + 50, Progress.Shards); Assert.AreEqual(50, Run.LevelBonus);
            Assert.IsTrue(GameTime.Paused);
        }

        [Test] public void LaterLevels_PayBiggerBonuses() { flow.StartLevel(0, 3); int s = Progress.Shards; EventBus.Publish(new LevelCleared()); Assert.AreEqual(s + 50 + 75, Progress.Shards); Assert.AreEqual(4, Progress.Unlocked); }

        [Test] public void ReplayingAnOldLevel_NeverRelocksProgress()
        {
            flow.StartLevel(0, 4); EventBus.Publish(new LevelCleared()); flow.StartLevel(0, 0); EventBus.Publish(new LevelCleared());
            Assert.AreEqual(5, Progress.Unlocked);
        }

        [Test] public void BeatingABoss_CompletesTheEra_WithABigBonus()
        {
            flow.StartLevel(0, 5); int s = Progress.Shards; EventBus.Publish(new LevelCleared());
            Assert.AreEqual(GameState.EraComplete, flow.State); Assert.AreEqual(s + 50 + 125 + 500, Progress.Shards); Assert.AreEqual(6, Progress.Unlocked);
        }

        [Test] public void BeatingTheLastBoss_WinsTheGame() { flow.StartLevel(6, 5); EventBus.Publish(new LevelCleared()); Assert.AreEqual(GameState.Victory, flow.State); }

        [Test] public void LevelCleared_IsIgnoredOutsideAPlayingLevel()
        {
            EventBus.Publish(new LevelCleared()); Assert.AreEqual(GameState.Menu, flow.State); Assert.AreEqual(0, Progress.Unlocked);
        }

        [Test] public void Hub_RemembersWhereYouAreHeadedAndContinuesThere()
        {
            flow.EnterHub(2, 3);
            Assert.AreEqual(GameState.Hub, flow.State); Assert.AreEqual(2, flow.HubEra); Assert.AreEqual(3, flow.HubLevel); Assert.AreEqual(2, flow.HubView);
            flow.HubContinue(); Assert.AreEqual(GameState.Playing, flow.State); Assert.AreEqual(2, Run.Era.Index); Assert.AreEqual(3, Run.LevelIndex);
        }

        [Test] public void Hub_FromTheMenu_ReturnsToTheMenu() { flow.EnterHub(-1, 0); Assert.AreEqual(GameState.Hub, flow.State); flow.HubContinue(); Assert.AreEqual(GameState.Menu, flow.State); }

        [Test] public void EnteringTheHub_SavesYourPurchases()
        {
            Progress.Shards = 500; Progress.TryBuy(ContentDb.Upgrades.Get("g_Power")); flow.EnterHub(0, 0); Progress.Reload();
            Assert.AreEqual(1, Progress.Level(ContentDb.Upgrades.Get("g_Power")));
        }

        [Test] public void MenuStartsOnTheLatestUnlockedEra() { Progress.Unlocked = 7; flow.Begin(); Assert.AreEqual(1, flow.MenuEra); Progress.UnlockAll(); flow.Begin(); Assert.AreEqual(6, flow.MenuEra); }

        [Test] public void PurchasedUpgrades_ReachTheNextLevelsPlayer()
        {
            Sim.Own("g_Hull", 2); flow.StartLevel(0, 0); Assert.AreEqual(7f, Run.Player.Get<Health>().Max);
        }

        [UnityTest] public IEnumerator DyingLeadsToTheDeathScreen_AfterABeat()
        {
            Time.timeScale = 5f; flow.StartLevel(0, 0); yield return null; Run.Player.Get<Health>().Invuln = 0; Run.Player.Get<Health>().Damage(99);
            Assert.AreEqual(GameState.Playing, flow.State, "the screen shows the crash for a moment"); float t = 0;
            while (flow.State == GameState.Playing && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.Dead, flow.State); Assert.GreaterOrEqual(t, 1.2f);
        }

        [UnityTest] public IEnumerator PlayingTheLevel_ActuallyRunsTheWorld()
        {
            Time.timeScale = 5f; flow.StartLevel(1, 0); float t = 0; while (t < 3f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(Sim.Of(Team.Enemy, "enemy").Count, 0, "the runner spawned enemies via the real World.Update");
        }

        [UnityTest] public IEnumerator Menu_DoesNotRunTheSimulation()
        {
            Sim.Enemy("straight", new Vector2(5, 0)); float x = Sim.Of(Team.Enemy, "enemy")[0].Pos.x; yield return null; yield return null;
            Assert.AreEqual(x, Sim.Of(Team.Enemy, "enemy")[0].Pos.x, "paused states freeze entities");
        }
    }
}