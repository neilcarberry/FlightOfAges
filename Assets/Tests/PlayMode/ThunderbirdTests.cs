using System.Collections;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>The Thunderbird: its look and its storm attacks, run over real (time-accelerated) frames.</summary>
    public class ThunderbirdTests
    {
        Entity player, boss; BossBrain brain;

        [SetUp] public void SetUp()
        {
            Sim.Setup(manual: false); Time.timeScale = 6f;
            player = Sim.Player(0); player.Get<FlightMotor>().Enabled = false;
            boss = BossFactory.Spawn(Sim.Era(0)); brain = boss.Get<BossBrain>();
        }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static IEnumerator Until(System.Func<bool> cond, float seconds, string what)
        {
            float t = 0; while (!cond()) { t += Time.deltaTime; if (t > seconds) Assert.Fail("timed out waiting for " + what); yield return null; }
        }
        IEnumerator Arrive() { yield return Until(() => brain.Hp.Targetable, 12f, "arrival"); brain.StopAllCoroutines(); }
        IEnumerator Run(IBossPattern p, int phase) { yield return brain.StartCoroutine(p.Run(brain, phase)); }

        [Test] public void LooksThePart_StormCoreGlowingEyesCrackleAndWings()
        {
            var m = ContentDb.Bosses.Get("thunderbird").Model();
            foreach (var n in new[] { "model", "wingL", "wingR", "core", "eye", "marking", "plume" }) Assert.IsNotNull(Prim.Find(m, n), n);
            Assert.IsNotNull(m.GetComponent<Crackle>()); Assert.Greater(m.GetComponent<Crackle>().Anchors.Count, 3);
            Assert.Greater(Prim.Find(m, "eye").GetComponent<Renderer>().sharedMaterial.color.maxColorComponent, 1.5f, "eyes bright enough to bloom");
            Assert.IsInstanceOf<StormStage>(ContentDb.Bosses.Get("thunderbird").Stage());
            Object.Destroy(m.gameObject);
        }

        [Test] public void Feathers_UseTheThunderbirdTextures()
        {
            var m = ContentDb.Bosses.Get("thunderbird").Model();
            Assert.AreEqual("e0_tbbody", Prim.Find(m, "body").GetComponent<Renderer>().sharedMaterial.mainTexture.name);
            Assert.AreEqual("e0_tbfeather", Prim.Find(m, "primary").GetComponent<Renderer>().sharedMaterial.mainTexture.name);
            Object.Destroy(m.gameObject);
        }

        [UnityTest] public IEnumerator Tail_FansRipplesAndWhips_AndFlaresOnASurge()
        {
            var sway = boss.Visual.GetComponent<TailSway>();
            Assert.IsNotNull(sway); Assert.AreEqual(7, sway.Fan.Count); Assert.AreEqual(2, sway.Chains.Count);
            Assert.IsNotNull(Prim.Find(boss.Visual, "racket")); Assert.IsNotNull(Prim.Find(boss.Visual, "eyespot"));
            yield return null;
            var fan0 = sway.Fan[0].localRotation; var tip0 = sway.Chains[0][sway.Chains[0].Count - 1].position;
            float t = 0; while (t < 0.5f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(Quaternion.Angle(fan0, sway.Fan[0].localRotation), 0.5f, "the fan moves");
            Assert.Greater(Vector3.Distance(tip0, sway.Chains[0][sway.Chains[0].Count - 1].position), 0.01f, "the streamer whips");
            sway.Flare(1f); t = 0; while (t < 0.4f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(sway.FlareAmount, 0.5f, "a surge throws the tail wide");
        }

        [UnityTest] public IEnumerator ThunderStrike_WarnsFirst_ThenHurtsWhoeverStandsInIt()
        {
            yield return Arrive();
            var h = player.Get<Health>(); h.Invuln = 0; float hp = h.Hp; player.Pos = new Vector2(-3f, 0);
            var strike = LightningStrike.Spawn(-3f, Color.white, 0.8f, 0.4f, 1.6f);
            yield return null; Assert.AreEqual(hp, h.Hp, "the warning is harmless"); Assert.IsFalse(strike.Struck);
            yield return Until(() => strike.Struck, 3f, "the bolt"); yield return null; yield return null;
            Assert.Less(h.Hp, hp, "the bolt hurts");
        }

        [UnityTest] public IEnumerator ThunderStrike_MissesThoseWhoMoveAway()
        {
            yield return Arrive();
            var h = player.Get<Health>(); h.Invuln = 0; float hp = h.Hp; player.Pos = new Vector2(4f, 0);
            var strike = LightningStrike.Spawn(-3f, Color.white, 0.3f, 0.4f, 1.6f);
            yield return Until(() => !strike.E.Alive, 3f, "the bolt to pass"); Assert.AreEqual(hp, h.Hp);
        }

        [UnityTest] public IEnumerator TheEntranceBolt_IsOnlyForShow()
        {
            var h = player.Get<Health>(); h.Invuln = 0; float hp = h.Hp; player.Pos = new Vector2(Arena.HalfW - 3f, 0);
            yield return Until(() => brain.Hp.Targetable, 12f, "arrival"); Assert.AreEqual(hp, h.Hp);
        }

        [UnityTest] public IEnumerator Gale_BlowsThePlayerBack_AndSendsFeathers()
        {
            yield return Arrive();
            player.Pos = new Vector2(2f, 0); bool feathers = false; var gale = brain.StartCoroutine(new GalePattern().Run(brain, 0));
            float t = 0; while (t < 2f) { t += Time.deltaTime; feathers |= Sim.Of(Team.Enemy, "shot").Count > 0; yield return null; }
            Assert.Less(player.Pos.x, -2f, "pushed well back"); Assert.IsTrue(feathers); Assert.IsNotNull(Object.FindAnyObjectByType<WindStreaks>());
        }

        [UnityTest] public IEnumerator BallLightning_FiresThreeLevelOrbs_ThatBurstAcrossTheScreen()
        {
            yield return Arrive();
            player.Pos = new Vector2(-4f, -4f); player.Get<Health>().Invuln = 1e9f;
            var done = new bool[1]; brain.StartCoroutine(WrapP(new BallLightningPattern { ForceSide = 1 }, 0, done));
            yield return Until(() => Sim.Of(Team.Enemy, "shot").Count > 0, 3f, "an orb");
            var orb = Sim.Of(Team.Enemy, "shot")[0];
            Assert.IsNotNull(orb.Visual.GetComponent<Crackle>(), "it crackles"); Assert.AreEqual(0f, orb.Get<Projectile>().Vel.y, 1e-4f, "flies dead level");
            var bursts = new System.Collections.Generic.List<float>(); var seen = new System.Collections.Generic.HashSet<Entity>();
            float t = 0;
            while (!done[0]) { t += Time.deltaTime; if (t > 15f) Assert.Fail("never finished"); foreach (var r in Sim.Of(Team.Enemy, "ring")) if (seen.Add(r)) bursts.Add(r.Pos.x); yield return null; }
            Assert.AreEqual(3, bursts.Count, "three bursts"); Assert.Less(bursts.Min(), -6f, "one far left"); Assert.That(bursts.Any(x => Mathf.Abs(x) < 1f), "one mid-screen");
            Assert.Greater(bursts.Max(), 2f, "one close to the boss");
        }

        [UnityTest] public IEnumerator BallLightning_WallsOffAHalfOfTheScreen_ForAFewSeconds()
        {
            yield return Arrive();
            var h = player.Get<Health>(); player.Pos = new Vector2(-4f, -4f); h.Invuln = 1e9f;
            var done = new bool[1]; brain.StartCoroutine(WrapP(new BallLightningPattern { ForceSide = 1 }, 0, done));
            yield return Until(() => done[0], 15f, "the pattern");
            var wall = Sim.Of(Team.Enemy, "stormwall")[0].Get<StormWall>();
            Assert.IsTrue(wall.Armed); Assert.IsTrue(wall.Blocks(new Vector2(0, 4f))); Assert.IsFalse(wall.Blocks(new Vector2(0, -4f)));
            Assert.AreEqual(3, wall.E.Visual.GetComponentsInChildren<Transform>().Count(x => x.name == "sphere"), "a sphere where each orb burst");
            h.Invuln = 0; float hp = h.Hp; float wait = 0; while (wait < 0.5f) { wait += Time.deltaTime; yield return null; }
            Assert.AreEqual(hp, h.Hp, "the open half is safe");
            player.Pos = new Vector2(-4f, 4f);
            yield return Until(() => h.Hp < hp, 2f, "the sealed half to hurt"); h.Invuln = 1e9f;
            yield return Until(() => !wall.E.Alive, 6f, "the wall to fade");
        }

        [UnityTest] public IEnumerator Swoop_NeverOverlapsAStormWall_ItIsPutOffUntilTheWallFades()
        {
            yield return Arrive();
            var wall = StormWall.Spawn(1, 0.5f, Color.white);
            var swoop = new SwoopPattern(); Assert.IsFalse(swoop.CanRun(brain), "no swoop while the wall is up");
            var order = new System.Collections.Generic.List<IBossPattern> { swoop, new StormFeathersPattern() };
            brain.Patterns.Clear(); foreach (var p in order) brain.Patterns.Add(p);
            int i = 0; IBossPattern deferred = null;
            Assert.IsInstanceOf<StormFeathersPattern>(StormStage.Next(brain, ref i, ref deferred), "the next attack goes instead");
            Assert.AreSame(swoop, deferred);
            wall.E.Despawn(); yield return null;
            Assert.AreSame(swoop, StormStage.Next(brain, ref i, ref deferred), "the swoop comes back once the wall is gone");
            Assert.IsNull(deferred);
        }

        [UnityTest] public IEnumerator Swoop_StartedDuringAWall_WaitsForItBeforeDiving()
        {
            yield return Arrive();
            var wall = StormWall.Spawn(1, 0.5f, Color.white); float x = boss.Pos.x;
            brain.StartCoroutine(new SwoopPattern().Run(brain, 0));
            float t = 0; while (t < 1.5f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(x, boss.Pos.x, 0.01f, "held back while the wall is up");
            wall.E.Despawn();
            yield return Until(() => boss.Pos.x < x - 3f, 5f, "the dive once it has gone");
        }

        IEnumerator WrapP(IBossPattern p, int phase, bool[] done) { yield return brain.StartCoroutine(p.Run(brain, phase)); done[0] = true; }
        [UnityTest] public IEnumerator ElectricRing_HurtsAsItsEdgeSweepsPast_ButNotFarOutside()
        {
            yield return Arrive();
            var h = player.Get<Health>(); h.Invuln = 0; float hp = h.Hp;
            player.Pos = new Vector2(-6f, 0); ElectricRing.Spawn(new Vector2(0, 0), 3f, Color.white);
            float t = 0; while (t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(hp, h.Hp, "well outside the ring is safe");
            player.Pos = new Vector2(-2f, 0); ElectricRing.Spawn(new Vector2(0, 0), 3f, Color.white);
            yield return Until(() => h.Hp < hp, 2f, "the ring's edge to hurt");
        }

        [UnityTest] public IEnumerator StormFeathers_AreBurningFeathers()
        {
            yield return Arrive();
            brain.StartCoroutine(new StormFeathersPattern().Run(brain, 0));
            yield return Until(() => Sim.Of(Team.Enemy, "shot").Count > 0, 3f, "feathers");
            var f = Sim.Of(Team.Enemy, "shot")[0].Visual;
            Assert.AreEqual("FireFeather", f.name); Assert.IsNotNull(Prim.Find(f, "flame")); Assert.IsNotNull(f.GetComponentInChildren<TrailRenderer>());
        }

        [UnityTest] public IEnumerator Swoop_DivesThroughThePlayersHeight_ThenReturnsToItsPerch()
        {
            yield return Arrive();
            player.Pos = new Vector2(-4f, -3f); float lowest = boss.Pos.y, leftmost = boss.Pos.x;
            var done = new bool[1]; brain.StartCoroutine(Wrap(new SwoopPattern(), done));
            float t = 0; while (!done[0]) { t += Time.deltaTime; if (t > 15f) Assert.Fail("swoop never finished"); lowest = Mathf.Min(lowest, boss.Pos.y); leftmost = Mathf.Min(leftmost, boss.Pos.x); yield return null; }
            Assert.Less(lowest, -1.5f, "dived down towards the player"); Assert.Less(leftmost, 0f, "across the screen");
            Assert.AreEqual(brain.RestX, boss.Pos.x, 0.01f); Assert.IsFalse(brain.Steering, "hands control back to the hover");
        }
        IEnumerator Wrap(IBossPattern p, bool[] done) { yield return brain.StartCoroutine(p.Run(brain, 0)); done[0] = true; }

        [UnityTest] public IEnumerator DroppingAPhase_SetsOffAThunderRoar()
        {
            yield return Until(() => brain.Hp.Targetable, 12f, "arrival");
            brain.Hp.Damage(brain.Hp.Max * 0.4f, null, true);
            yield return Until(() => World.Instance.TeamList(Team.Enemy).Count(e => e.Alive && e.Kind == "lightning") >= 2, 15f, "the roar's twin bolts");
        }
    }
}