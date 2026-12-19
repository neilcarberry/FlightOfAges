using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class EnemyTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static Vector2 Start { get { return new Vector2(Arena.HalfW + 2.5f, 1f); } }

        [Test] public void Factory_BuildsAFullyEquippedEnemy()
        {
            var e = Sim.Enemy("straight", Start, 4);
            Assert.AreEqual(Team.Enemy, e.Team); Assert.IsNotNull(e.Get<Health>()); Assert.IsNotNull(e.Get<Bounty>()); Assert.IsNotNull(e.Get<ContactDamage>());
            Assert.IsNotNull(e.Get<ModelRig>()); Assert.IsNotNull(e.Get<OffscreenDespawn>()); Assert.IsNotNull(e.Visual); Assert.AreEqual("enemy:straight", e.Kind);
        }

        [Test] public void Health_IsBaseTimesTypeMultiplier()
        {
            Assert.AreEqual(4f, Sim.Enemy("straight", Start, 4).Get<Health>().Max);
            Assert.AreEqual(20f, Sim.Enemy("tank", Start, 4).Get<Health>().Max);
            Assert.AreEqual(2f, Sim.Enemy("swarm", Start, 4).Get<Health>().Max, "0.4x rounds to 2 (min 1)");
            Assert.AreEqual(1f, Sim.Enemy("swarm", Start, 1).Get<Health>().Max, "never below one hit");
        }

        [Test] public void Tank_IsBiggerThanASwarmling()
        {
            Assert.Greater(Sim.Enemy("tank", Start, 4).Radius, Sim.Enemy("swarm", Start, 4).Radius * 2f);
        }

        [Test] public void Straight_FliesLeftAtItsSpeed()
        {
            var e = Sim.Enemy("straight", Start, 4, 5f); float x = e.Pos.x; Sim.Step(1f);
            Assert.AreEqual(x - 5f, e.Pos.x, 0.1f); Assert.AreEqual(Start.y, e.Pos.y, 0.001f);
        }

        [Test] public void Wave_BobsAroundItsStartHeight()
        {
            var e = Sim.Enemy("wave", Start, 4); float lo = 99, hi = -99;
            for (int i = 0; i < 120; i++) { Sim.Frame(); lo = Mathf.Min(lo, e.Pos.y); hi = Mathf.Max(hi, e.Pos.y); }
            Assert.Greater(hi - lo, 1f); Assert.Less(hi - lo, 7f);
        }

        [Test] public void Zigzag_ChangesVerticalDirection()
        {
            var e = Sim.Enemy("zigzag", Start, 4); int flips = 0; float last = 0;
            for (int i = 0; i < 600; i++) { float y = e.Pos.y; Sim.Frame(); float d = e.Pos.y - y; if (d != 0 && last != 0 && Mathf.Sign(d) != Mathf.Sign(last)) flips++; if (d != 0) last = d; }
            Assert.GreaterOrEqual(flips, 1);
        }

        [Test] public void Diver_SteersTowardThePlayersHeight()
        {
            var p = Sim.Player(0); p.Pos = new Vector2(-6, -3);
            var e = Sim.Enemy("dive", new Vector2(Arena.HalfW * 0.6f, 4f), 4, 5f); Sim.Step(2f);
            Assert.Less(e.Pos.y, 3f, "dropped toward the player");
        }

        [Test] public void Shooter_StopsToHover_AndFiresAtThePlayer()
        {
            Sim.Player(0); var e = Sim.Enemy("shooter", Start, 4);
            Assert.Greater(Sim.PeakShots(Team.Enemy, 6f), 0, "it should have fired"); Assert.Less(e.Pos.x, Arena.HalfW - 1f);
        }

        [Test] public void Shooter_DoesNotFireWhenThereIsNoPlayer()
        {
            Run.Player = null; Sim.Enemy("shooter", Start, 4); Sim.Step(6f); Assert.AreEqual(0, Sim.Shots(Team.Enemy));
        }

        [Test] public void Shooter_DoesNotFireWhileStillOffscreen()
        {
            Sim.Player(0); Sim.Enemy("shooter", new Vector2(100, 0), 4); Sim.Step(1.5f); Assert.AreEqual(0, Sim.Shots(Team.Enemy));
        }

        [Test] public void Tank_FiresAThreeShotFan()
        {
            Sim.Player(0); Sim.Enemy("tank", Start, 4);
            Assert.GreaterOrEqual(Sim.PeakShots(Team.Enemy, 6f), 3);
        }

        [Test] public void Bomber_DropsBombsThatFall()
        {
            Sim.Player(0); Sim.Enemy("bomber", new Vector2(Arena.HalfW - 3, 5.5f), 4);
            bool fell = false, any = false;
            for (int i = 0; i < 150; i++) { Sim.Frame(); foreach (var b in Sim.Of(Team.Enemy, "shot")) { any = true; if (b.Pos.y < 5.5f - 0.3f) fell = true; } }
            Assert.IsTrue(any, "dropped something"); Assert.IsTrue(fell, "bombs fall");
        }

        [Test] public void Charger_WindsUp_ThenRushesThePlayer()
        {
            var p = Sim.Player(0); p.Pos = new Vector2(-6, 0);
            var e = Sim.Enemy("charger", new Vector2(Arena.HalfW - 4f, 0), 4, 4f);
            Sim.Step(1.6f); float x1 = e.Pos.x; Sim.Step(1.0f);
            Assert.Less(e.Pos.x, x1 - 5f, "charging is much faster than cruising");
        }

        [Test] public void Splitter_BreaksIntoSwarmlingsWhenKilled()
        {
            var e = Sim.Enemy("splitter", new Vector2(5, 1), 4); Sim.Frame(); e.Get<Health>().Damage(999);
            Sim.Frame(); Assert.AreEqual(2, Sim.Of(Team.Enemy, "enemy:swarm").Count);
        }

        [Test] public void Enemies_DespawnAfterLeavingTheLeftEdge()
        {
            var e = Sim.Enemy("straight", new Vector2(-Arena.HalfW - 3.8f, 0), 4, 5f); Sim.Step(0.5f);
            Assert.IsFalse(e.Alive);
        }

        [Test] public void Enemies_AwardNothingForLeavingTheScreen()
        {
            Sim.Enemy("straight", new Vector2(-Arena.HalfW - 3.8f, 0), 4, 5f); Sim.Step(0.5f); Assert.AreEqual(0, Run.Score);
        }

        [Test] public void EveryEnemyTypeInEveryEra_SpawnsMovesAndDiesCleanly()
        {
            Sim.Player(0);
            for (int era = 0; era < ContentDb.Eras.Count; era++)
                foreach (var def in ContentDb.Enemies.All)
                {
                    Run.Era = ContentDb.Era(era);
                    var e = Sim.Enemy(def.Id, new Vector2(Arena.HalfW - 4f, 1f), 3, 5f, era);
                    Assert.DoesNotThrow(() => Sim.Step(1.5f), def.Id + " in era " + era);
                    if (e.Alive) e.Get<Health>().Damage(999);
                    Assert.DoesNotThrow(() => Sim.Step(0.2f), def.Id + " death in era " + era);
                    Hostiles.Clear();
                }
        }
    }
}