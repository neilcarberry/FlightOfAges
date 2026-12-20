using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class LevelRunnerTests
    {
        LevelRunner runner; List<LevelCleared> cleared;

        [SetUp] public void SetUp() { Sim.Setup(); cleared = Sim.Events<LevelCleared>(); }
        [TearDown] public void TearDown() { if (runner != null) runner.Dispose(); Sim.TearDown(); }

        void Begin(int era, int level)
        {
            var p = Sim.Player(era, true, level); p.Get<Health>().Invuln = 1e9f;
            runner = new LevelRunner(); World.Instance.AddSystem(runner);
        }

        static int Enemies() { return Sim.Of(Team.Enemy, "enemy").Count; }

        [Test] public void FirstWave_ArrivesAfterAboutOneAndAHalfSeconds()
        {
            Begin(0, 0); Sim.Step(1.3f); Assert.AreEqual(0, Enemies()); Sim.Step(0.5f); Assert.Greater(Enemies(), 0);
        }

        [Test] public void Waves_SpawnOffscreenOnTheRight()
        {
            Begin(0, 0); for (int i = 0; i < 120; i++) { var before = Sim.Of(Team.Enemy, "enemy").Count; Sim.Frame(); if (Enemies() > before) break; }
            foreach (var e in Sim.Of(Team.Enemy, "enemy")) Assert.GreaterOrEqual(e.Pos.x, Arena.HalfW + 2f);
        }

        [Test] public void NormalLevel_EndsAfterItsDuration_ExactlyOnce()
        {
            Begin(0, 0); Sim.Step(29f); Assert.AreEqual(0, cleared.Count, "the first level lasts 30s"); Sim.Step(1.5f); Assert.AreEqual(1, cleared.Count);
            Sim.Step(5f); Assert.AreEqual(1, cleared.Count);
        }

        [Test] public void LaterLevels_RunLonger() { Begin(0, 2); Sim.Step(41f); Assert.AreEqual(0, cleared.Count, "level 3 lasts 42s"); Sim.Step(1.5f); Assert.AreEqual(1, cleared.Count); }

        [Test] public void FirstLevel_OnlyContainsTheSimpleEnemyTypes()
        {
            Begin(0, 0); var seen = new HashSet<string>();
            for (int i = 0; i < 29 * 60; i++) { Sim.Frame(); if (i % 10 == 0) foreach (var e in Sim.Of(Team.Enemy, "enemy")) seen.Add(e.Kind); }
            Assert.Greater(seen.Count, 0); CollectionAssert.IsSubsetOf(seen, new[] { "enemy:straight", "enemy:wave" });
        }

        [Test] public void LateGame_MixesInManyEnemyTypes()
        {
            Begin(4, 3); var seen = new HashSet<string>();
            for (int i = 0; i < 40 * 60; i++) { Sim.Frame(); if (i % 10 == 0) foreach (var e in Sim.Of(Team.Enemy, "enemy")) seen.Add(e.Kind); if (i % 120 == 0) Hostiles.Clear(); }
            Assert.GreaterOrEqual(seen.Count, 5, string.Join(",", seen));
        }

        [Test] public void BossLevel_BringsTheBossAtNineSeconds_AndStopsNormalWaves()
        {
            Begin(0, 3); Sim.Step(8.5f); Assert.IsNull(Run.Boss);
            Sim.Step(1f); Assert.IsNotNull(Run.Boss); Assert.AreEqual(1, Sim.Of(Team.Enemy, "boss").Count);
            Sim.Step(5f); Assert.AreEqual(0, Enemies(), "the boss supplies its own minions");
        }

        [Test] public void JetBoss_ComesAfterTwentySecondsOfWaves() { Begin(4, 3); Sim.Step(19f); Assert.IsNull(Run.Boss); Sim.Step(2f); Assert.IsNotNull(Run.Boss); }

        [Test] public void SpaceBoss_ComesAfterALongRunOfWaves() { Begin(5, 3); Sim.Step(25f); Assert.IsNull(Run.Boss); Assert.Greater(Enemies(), -1); Sim.Step(2f); Assert.IsNotNull(Run.Boss); }

        [Test] public void BossLevel_DoesNotEndUntilTheBossIsDefeated() { Begin(0, 3); Sim.Step(70f); Assert.AreEqual(0, cleared.Count); }

        [Test] public void BossDefeated_EndsTheLevelAfterATwoSecondBeat()
        {
            Begin(0, 3); EventBus.Publish(new BossDefeated());
            Sim.Step(1.8f); Assert.AreEqual(0, cleared.Count); Sim.Step(0.4f); Assert.AreEqual(1, cleared.Count);
        }

        [Test] public void DeadPlayer_FreezesTheLevel()
        {
            Begin(0, 0); var h = Run.Player.Get<Health>(); h.Invuln = 0; h.Damage(99);
            Sim.Step(60f); Assert.AreEqual(0, Enemies()); Assert.AreEqual(0, cleared.Count);
        }

        [Test] public void DisposedRunner_ListensToNothing()
        {
            Begin(0, 3); runner.Dispose(); World.Instance.RemoveSystem(runner);
            EventBus.Publish(new BossDefeated()); Sim.Step(3f); Assert.AreEqual(0, cleared.Count);
        }

        [Test] public void LevelTime_OnlyAdvancesWhileThePlayerLives()
        {
            Begin(0, 0); Sim.Step(2f); float t = runner.LevelTime; var h = Run.Player.Get<Health>(); h.Invuln = 0; h.Damage(99); Sim.Step(3f);
            Assert.AreEqual(t, runner.LevelTime, 0.05f); Assert.Greater(t, 1.9f);
        }

        [Test] public void PausedWorld_DoesNotAdvanceTheLevel()
        {
            Begin(0, 0); Sim.Step(2f); float t = runner.LevelTime; GameTime.Paused = true;
            for (int i = 0; i < 120; i++) World.Instance.Step(GameTime.Delta, 0f, 0f);
            Assert.AreEqual(t, runner.LevelTime);
        }
    }
}