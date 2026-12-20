using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>Boss logic that does not need frames to pass.</summary>
    public class BossSetupTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void BossHealth_ScalesFromTheEraBaseDamageOutput()
        {
            Sim.Player(0); Assert.AreEqual(45f, BossFactory.Spawn(Sim.Era(0)).Get<Health>().Max, "2.5 dps x 18s");
            Sim.TearDown(); Sim.Setup(); Sim.Player(6); Assert.AreEqual(750f, BossFactory.Spawn(Sim.Era(6)).Get<Health>().Max, "25 dps x 30s");
        }

        [Test] public void BossHealth_GrowsWithYourUpgrades_ButSlowerThanYourPower()
        {
            Sim.Player(0); float plain = BossFactory.Spawn(Sim.Era(0)).Get<Health>().Max; Sim.TearDown(); Sim.Setup();
            Sim.Own("g_Power", 10); Sim.Own("e0_Multi", 3); var p = Sim.Player(0); float power = p.Get<PlayerStats>().PowerFactor;
            float upgraded = BossFactory.Spawn(Sim.Era(0)).Get<Health>().Max;
            Assert.Greater(upgraded, plain * 1.5f); Assert.Less(upgraded, plain * power, "still easier for a stronger player");
        }

        [Test] public void NewBoss_IsOffscreenUntargetableAndRegistered()
        {
            Sim.Player(0); var b = BossFactory.Spawn(Sim.Era(0)); var h = b.Get<Health>();
            Assert.Greater(b.Pos.x, Arena.HalfW); Assert.IsFalse(h.Targetable); Assert.AreSame(b, Run.Boss); Assert.AreEqual("boss", b.Kind);
            Assert.IsFalse(h.Damage(999, null, true)); Assert.AreEqual(h.Max, h.Hp);
        }

        [Test] public void BossHitbox_UsesTheDefinitionScaledByModelScale()
        {
            Sim.Player(0); var b = BossFactory.Spawn(Sim.Era(0)); Assert.AreEqual(3.4f * ModelScale.Boss, b.Half.x, 1e-4f);
        }

        [Test] public void Phase_FollowsRemainingHealth()
        {
            Sim.Player(0); var b = BossFactory.Spawn(Sim.Era(0)); Sim.Frame(); var brain = b.Get<BossBrain>(); var h = b.Get<Health>();
            h.Hp = h.Max * 0.9f; Assert.AreEqual(0, brain.Phase); h.Hp = h.Max * 0.5f; Assert.AreEqual(1, brain.Phase); h.Hp = h.Max * 0.2f; Assert.AreEqual(2, brain.Phase);
        }

        [Test] public void Burning_HurtsBossesHarder() { Sim.Player(0); var b = BossFactory.Spawn(Sim.Era(0)); Assert.AreEqual(2.5f, b.Get<Health>().BurnMul); }

        [Test] public void EveryEraCanSpawnItsBoss()
        {
            for (int i = 0; i < 7; i++) { Sim.Setup(); Sim.Player(i); var era = Sim.Era(i); Assert.DoesNotThrow(() => BossFactory.Spawn(era), era.Id); Sim.Frame(); }
        }
    }

    /// <summary>Boss behaviour over real frames (coroutines), time-accelerated.</summary>
    public class BossFightTests
    {
        [SetUp] public void SetUp() { Sim.Setup(manual: false); Time.timeScale = 8f; }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static IEnumerator Until(System.Func<bool> cond, float gameSeconds, string what)
        {
            float t = 0; while (!cond()) { t += Time.deltaTime; if (t > gameSeconds) Assert.Fail("timed out waiting for " + what); yield return null; }
        }

        static IEnumerator Wrap(BossBrain brain, IBossPattern p, int phase, bool[] done) { yield return brain.StartCoroutine(p.Run(brain, phase)); done[0] = true; }

        Entity Spawn(int era, out BossBrain brain)
        {
            var player = Sim.Player(era); player.Get<Health>().Invuln = 1e9f;
            var b = BossFactory.Spawn(Sim.Era(era)); brain = b.Get<BossBrain>(); return b;
        }

        [UnityTest] public IEnumerator Boss_FliesInThenBecomesTargetable()
        {
            for (int era = 0; era < ContentDb.Eras.Count; era++)
            {
                Sim.TearDown(); Sim.Setup(false); Time.timeScale = 8f;
                BossBrain brain; var b = Spawn(era, out brain); var h = b.Get<Health>();
                yield return null; Assert.IsFalse(h.Targetable, "era " + era);
                yield return Until(() => h.Targetable, 12f, "boss " + era + " to arrive");
                Assert.LessOrEqual(b.Pos.x, Arena.HalfW, "era " + era); Assert.AreEqual(h.Max, h.Hp);
            }
        }

        [UnityTest] public IEnumerator EveryBossPattern_RunsToCompletion_AndAttacks()
        {
            for (int era = 0; era < ContentDb.Eras.Count; era++)
            {
                Sim.TearDown(); Sim.Setup(false); Time.timeScale = 8f;
                BossBrain brain; var boss = Spawn(era, out brain); var h = boss.Get<Health>();
                yield return Until(() => h.Targetable, 12f, "arrival");
                brain.StopAllCoroutines(); h.Hp = h.Max;
                foreach (var pattern in ContentDb.Bosses.Get(Sim.Era(era).BossId).Patterns())
                    foreach (int phase in new[] { 0, 2 })
                    {
                        string label = "era " + era + " " + pattern.GetType().Name + " phase " + phase;
                        var done = new bool[1]; float startX = boss.Pos.x; float minX = startX; int peak = 0;
                        brain.StartCoroutine(Wrap(brain, pattern, phase, done));
                        float t = 0;
                        while (!done[0])
                        {
                            t += Time.deltaTime; if (t > 40f) Assert.Fail(label + " never finished");
                            minX = Mathf.Min(minX, boss.Pos.x); peak = Mathf.Max(peak, World.Instance.TeamList(Team.Enemy).Count(e => e.Alive && e != boss));
                            yield return null;
                        }
                        if (pattern is ChargePattern || pattern is SwoopPattern) { Assert.Less(minX, startX - 6f, label + " should lunge across the screen"); Assert.AreEqual(brain.RestX, boss.Pos.x, 0.01f, label + " returns to rest"); }
                        else Assert.Greater(peak, 0, label + " should put hostiles on screen");
                        Hostiles.Clear(); yield return null;
                    }
            }
        }

        [UnityTest] public IEnumerator Boss_AttacksOnItsOwn_OnceItHasArrived()
        {
            BossBrain brain; var boss = Spawn(0, out brain); var h = boss.Get<Health>();
            yield return Until(() => h.Targetable, 12f, "arrival");
            yield return Until(() => Sim.Of(Team.Enemy, "shot").Count + Sim.Of(Team.Enemy, "column").Count > 0, 20f, "first attack");
        }

        [UnityTest] public IEnumerator Boss_DiesInStyle_ClearsTheScreen_PaysOut_AndFinishesTheFight()
        {
            var defeated = Sim.Events<BossDefeated>(); BossBrain brain; var boss = Spawn(0, out brain); var h = boss.Get<Health>();
            yield return Until(() => h.Targetable, 12f, "arrival");
            Projectile.Spawn(Team.Enemy, new Vector2(0, 3), Vector2.zero, Color.red, 0.3f); Sim.Enemy("straight", new Vector2(6, -2), 50);
            int score = Run.Score;
            h.Damage(h.Max, null, true);
            yield return Until(() => defeated.Count > 0, 15f, "BossDefeated");
            Assert.IsNull(Run.Boss); Assert.IsFalse(boss.Alive); Assert.GreaterOrEqual(Run.Score, score + 5000);
            Assert.AreEqual(0, Sim.Of(Team.Enemy, "shot").Count + Sim.Of(Team.Enemy, "enemy").Count, "screen cleared");
            Assert.AreEqual(1, defeated.Count);
        }

        [UnityTest] public IEnumerator Boss_TakesShotsFromThePlayer()
        {
            BossBrain brain; var boss = Spawn(0, out brain); var h = boss.Get<Health>(); brain.StopAllCoroutines();
            yield return null;
            h.Targetable = true; boss.Pos = new Vector2(8, 0); Run.Player.Pos = new Vector2(0, 0);
            Run.Player.Get<FlightMotor>().Enabled = false; Sim.Input.Fire = true;
            yield return Until(() => h.Hp < h.Max, 10f, "damage");
        }

        [UnityTest] public IEnumerator FullLevel_BossArrives_ThenIsKilledByAMaxedBot()
        {
            Sim.Setup(false); Time.timeScale = 8f; Progress.MaxEverything();
            var p = Sim.Player(0, false, 5); p.Get<Health>().Invuln = 1e9f; Services.Register<IInputSource>(new BotInput());
            var runner = new LevelRunner(); World.Instance.AddSystem(runner); var cleared = Sim.Events<LevelCleared>();
            yield return Until(() => cleared.Count > 0, 120f, "the boss level to finish");
            Assert.IsNull(Run.Boss); runner.Dispose();
        }
    }
}