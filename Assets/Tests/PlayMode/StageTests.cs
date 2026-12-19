using System.Collections;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>The top-down orbit rules: ring movement, aiming at the centre, the flattened model.</summary>
    public class OrbitMotionTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static void TopDown() { Arena.Orbit = true; Arena.OrbitBlend = 1f; }
        static void InRing(float r, string what) { Assert.GreaterOrEqual(r, Arena.OrbitMin - 0.05f, what); Assert.LessOrEqual(r, Arena.OrbitMax + 0.05f, what); }

        [Test] public void FarAwayPlayer_IsPulledIntoTheRing()
        {
            var p = Sim.Player(5, false); p.Pos = new Vector2(-11.5f, 0f); TopDown(); Assert.Greater(p.Pos.magnitude, Arena.OrbitMax); Sim.Step(2f); InRing(p.Pos.magnitude, "pulled in");
        }

        [Test] public void DamageGrowsAsYouFlyCloser_AndFadesAsYouFlyAway()
        {
            Assert.AreEqual(Arena.OrbitCloseDamage, Arena.OrbitDamage(Arena.OrbitMin), 0.001f); Assert.AreEqual(1f, Arena.OrbitDamage(Arena.OrbitPar), 0.001f);
            Assert.AreEqual(Arena.OrbitFarDamage, Arena.OrbitDamage(Arena.OrbitMax), 0.001f);
            float last = 99f; for (float r = Arena.OrbitMin; r <= Arena.OrbitMax; r += 0.25f) { float d = Arena.OrbitDamage(r); Assert.LessOrEqual(d, last + 0.0001f, "r=" + r); last = d; }
        }

        [Test] public void ShotsFromCloseUpHitHarder_AndAreBiggerAndBrighter()
        {
            var p = Sim.Player(5); TopDown(); Sim.Input.Fire = true;
            p.Pos = new Vector2(Arena.OrbitMin, 0); Sim.Frame(); var near = Sim.Of(Team.Player, "shot")[0].Get<Projectile>(); float nd = near.Damage, ns = near.E.Radius;
            Sim.Setup(); p = Sim.Player(5); TopDown(); Sim.Input.Fire = true;
            p.Pos = new Vector2(Arena.OrbitMax, 0); Sim.Frame(); var far = Sim.Of(Team.Player, "shot")[0].Get<Projectile>();
            Assert.AreEqual(Arena.OrbitCloseDamage * Run.Stats.Damage, nd, 0.01f); Assert.AreEqual(Arena.OrbitFarDamage * Run.Stats.Damage, far.Damage, 0.01f); Assert.Greater(nd, far.Damage * 3f - 0.01f);
            Assert.Greater(ns, far.E.Radius, "bigger when stronger");
        }

        [Test] public void YouCanFlyBothCloserAndFurther_WithinTheWholeRange()
        {
            var p = Sim.Player(5, false); TopDown(); p.Pos = new Vector2(6f, 0f); Sim.Input.MoveV = new Vector2(-1, 0); Sim.Step(2f);
            Assert.AreEqual(Arena.OrbitMin, p.Pos.magnitude, 0.1f, "all the way in");
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Step(3f); Assert.Greater(p.Pos.magnitude, 7.5f, "and back out"); InRing(p.Pos.magnitude, "still in the ring");
        }

        [Test] public void YourShipIsSmallerInTheOrbitFight_AndNormalAgain()
        {
            var p = Sim.Player(5, false); Sim.Frame(); float s0 = p.Visual.localScale.x, r0 = p.Radius;
            Arena.Orbit = true; Arena.OrbitBlend = 1f; Sim.Frame();
            Assert.AreEqual(s0 * Arena.OrbitShipScale, p.Visual.localScale.x, 0.001f); Assert.AreEqual(r0 * Arena.OrbitShipScale, p.Radius, 0.001f, "and a smaller target");
            Arena.Orbit = false; Arena.OrbitBlend = 0f; Sim.Frame(); Assert.AreEqual(s0, p.Visual.localScale.x, 0.001f); Assert.AreEqual(r0, p.Radius, 0.001f);
        }

        [Test] public void PlayerAtTheCentre_IsPushedOutOfTheStation()
        {
            var p = Sim.Player(5, false); TopDown(); p.Pos = new Vector2(1f, 0.5f); Sim.Step(1.5f); InRing(p.Pos.magnitude, "pushed out");
        }

        [Test] public void WhateverYouHold_YouStayInTheRing()
        {
            var p = Sim.Player(5, false); TopDown();
            foreach (var dir in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 1), new Vector2(-1, -1) })
            { Sim.Input.MoveV = dir; Sim.Step(1.5f); InRing(p.Pos.magnitude, "holding " + dir); }
        }

        [Test] public void YouCanFlyAllTheWayRoundTheStation()
        {
            var p = Sim.Player(5, false); TopDown(); p.Pos = new Vector2(5.4f, 0); float swept = 0, last = 0;
            for (int i = 0; i < 360; i++)
            {
                var to = p.Pos; var tangent = new Vector2(-to.y, to.x).normalized; Sim.Input.MoveV = tangent;         // fly counter-clockwise
                Sim.Frame(); float a = Mathf.Atan2(p.Pos.y, p.Pos.x) * Mathf.Rad2Deg; swept += Mathf.Abs(Mathf.DeltaAngle(last, a)); last = a;
            }
            Assert.Greater(swept, 300f, "about a full lap in 6 seconds"); InRing(p.Pos.magnitude, "still in the ring");
        }

        [Test] public void GunsAlwaysPointAtTheCentre()
        {
            foreach (var at in new[] { new Vector2(0, -5.5f), new Vector2(-5.5f, 0), new Vector2(5, 3), new Vector2(0, 5.5f), new Vector2(-3, -4.5f) })
            {
                Sim.Setup(); var p = Sim.Player(5); TopDown(); p.Pos = at; Sim.Input.Fire = true; Sim.Frame();
                var shots = Sim.Of(Team.Player, "shot"); Assert.Greater(shots.Count, 0);
                Vector2 want = (Arena.OrbitCentre - at).normalized;
                foreach (var s in shots) Assert.Greater(Vector2.Dot(s.Get<Projectile>().Vel.normalized, want), 0.98f, "from " + at);
            }
        }

        [Test] public void BeforeTheTransitionHalfwayPoint_ShotsStillGoRight()
        {
            var p = Sim.Player(5); Arena.Orbit = true; Arena.OrbitBlend = 0.3f; p.Pos = new Vector2(0, 5f); Sim.Input.Fire = true; Sim.Frame();
            foreach (var s in Sim.Of(Team.Player, "shot")) Assert.Greater(s.Get<Projectile>().Vel.normalized.x, 0.95f);
        }

        [Test] public void ExtraShots_FanAroundTheCentreDirection()
        {
            var p = Sim.Player(5); TopDown(); p.Pos = new Vector2(0, -5.5f); Sim.Input.Fire = true; Sim.Frame();
            var angles = Sim.Of(Team.Player, "shot").Select(s => Mathf.Atan2(s.Get<Projectile>().Vel.y, s.Get<Projectile>().Vel.x) * Mathf.Rad2Deg).OrderBy(a => a).ToArray();
            Assert.AreEqual(3, angles.Length); Assert.AreEqual(90f, angles[1], 0.5f); Assert.Less(angles[0], 89f); Assert.Greater(angles[2], 91f);
        }

        [Test] public void TheShip_LiesFlat_NoseTowardTheCentre()
        {
            var p = Sim.Player(5, false); TopDown(); Sim.Step(0.5f);
            Vector3 up = p.Visual.rotation * Vector3.up, nose = p.Visual.rotation * Vector3.right;
            Assert.Less(up.z, -0.9f, "seen from above: the top of the ship faces the camera");
            Vector2 to = (Arena.OrbitCentre - p.Pos).normalized; Assert.Greater(Vector2.Dot(new Vector2(nose.x, nose.y), to), 0.95f);
        }

        [Test] public void TheTransition_BlendsThePose()
        {
            var p = Sim.Player(5, false); Arena.Orbit = true; Arena.OrbitBlend = 0.5f; Sim.Step(0.3f);
            float z = (p.Visual.rotation * Vector3.up).z; Assert.Less(z, -0.2f); Assert.Greater(z, -0.9f, "half way between upright and flat");
        }

        [Test] public void LeavingTheFight_StandsTheShipBackUp()
        {
            var p = Sim.Player(5, false); TopDown(); Sim.Step(0.3f); Arena.ResetMode(); Sim.Step(0.3f);
            Assert.Greater((p.Visual.rotation * Vector3.up).y, 0.9f); Assert.IsFalse(p.Get<ModelRig>().Locked);
        }

        [Test] public void BeginningALevel_ClearsAnyLeftoverFightMode()
        {
            Arena.Orbit = true; Arena.OrbitBlend = 1f; Arena.TrenchHalf = 4.6f; Arena.TrenchLocked = true;
            Run.BeginLevel(Sim.Era(0), 0);
            Assert.IsFalse(Arena.Orbit); Assert.AreEqual(0f, Arena.OrbitBlend); Assert.AreEqual(0f, Arena.TrenchHalf); Assert.IsFalse(Arena.TrenchLocked);
        }
    }

    /// <summary>The straight-ahead trench: four walls, flying from behind, shots down the trench, and the bank ability.</summary>
    public class TrenchMotionTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static void Trench(bool locked, float blend = 1f)
        {
            Arena.Forward = true; Arena.ForwardBlend = blend; Arena.TrenchHalf = 4.6f; Arena.TrenchHalfW = 8.2f; Arena.TrenchLocked = locked;
        }

        [Test] public void Walls_KeepYouInsideTheTrench_OnAllFourSides()
        {
            var p = Sim.Player(4, false); Trench(true); float r = p.Radius;
            Sim.Input.MoveV = new Vector2(0, 1); Sim.Step(1.5f); Assert.LessOrEqual(p.Pos.y, 4.6f - r - 0.09f, "ceiling");
            Sim.Input.MoveV = new Vector2(0, -1); Sim.Step(3f); Assert.GreaterOrEqual(p.Pos.y, -4.6f + r + 0.09f, "floor");
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Step(2f); Assert.LessOrEqual(p.Pos.x, 8.2f - r - 0.09f, "right wall");
            Sim.Input.MoveV = new Vector2(-1, 0); Sim.Step(3f); Assert.GreaterOrEqual(p.Pos.x, -8.2f + r + 0.09f, "left wall");
        }

        [Test] public void ClosedWalls_Hurt_EverySide()
        {
            foreach (var dir in new[] { new Vector2(0, 1), new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0) })
            {
                Sim.Setup(); var p = Sim.Player(4, false); Trench(true); Sim.Input.MoveV = dir; Sim.Step(1.2f);
                Assert.Less(p.Get<Health>().Hp, 5f, "hitting the wall in direction " + dir);
            }
        }

        [Test] public void WallsStillClosingIn_PushYouButDoNotHurt()
        {
            var p = Sim.Player(4, false); Trench(false); Sim.Input.MoveV = new Vector2(1, 1); Sim.Step(1.5f);
            Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.LessOrEqual(p.Pos.y, 4.6f); Assert.LessOrEqual(p.Pos.x, 8.2f);
        }

        [Test] public void TheTrenchReplacesTheGround_NoFloorStripDamage()
        {
            var p = Sim.Player(4, false); Trench(true); p.Pos = new Vector2(0, -3.5f); Sim.Input.MoveV = Vector2.zero; Sim.Step(1f);
            Assert.AreEqual(5f, p.Get<Health>().Hp, "the old ground strip is not there in a trench");
        }

        [Test] public void YouDriftToTheMiddle_WhileTheViewSwings()
        {
            var p = Sim.Player(4, false); Trench(false, 0.4f); Assert.Less(p.Pos.x, -5f); Sim.Step(2f);
            Assert.Greater(p.Pos.x, -1f, "recentred");
        }

        [Test] public void FromBehind_TheShipPointsDownTheTrench()
        {
            var p = Sim.Player(4, false); Trench(true); Sim.Step(0.4f);
            Vector3 nose = p.Visual.rotation * Vector3.right, up = p.Visual.rotation * Vector3.up;
            Assert.Greater(nose.z, 0.95f, "nose into the screen"); Assert.Greater(up.y, 0.9f, "wings level");
        }

        [Test] public void TheShip_RollsIntoSidewaysTurns()
        {
            var p = Sim.Player(4, false); Trench(true); Sim.Input.MoveV = new Vector2(1, 0); Sim.Step(0.4f);
            Assert.Greater((p.Visual.rotation * Vector3.right).z, 0.8f); Assert.Less((p.Visual.rotation * Vector3.up).x, -0.1f, "banked toward the right");
        }

        [Test] public void Shots_FlyDownTheTrench_SideBySide()
        {
            var p = Sim.Player(4); Trench(true); Sim.Input.Fire = true; Sim.Frame();
            var shots = Sim.Of(Team.Player, "shot"); Assert.AreEqual(2, shots.Count, "the jet has a twin gun");
            foreach (var s in shots) { var pr = s.Get<Projectile>(); Assert.Greater(pr.DepthVel, 20f); Assert.Less(Mathf.Abs(pr.Vel.y), 0.01f); Assert.Greater(s.Depth, 0f); }
            Assert.AreNotEqual(shots[0].Pos.x, shots[1].Pos.x, "two lines of fire");
        }

        [Test] public void BeforeTheViewSwings_ShotsStillGoRight()
        {
            var p = Sim.Player(4); Trench(true, 0.3f); Sim.Input.Fire = true; Sim.Frame();
            foreach (var s in Sim.Of(Team.Player, "shot")) { Assert.Greater(s.Get<Projectile>().Vel.x, 10f); Assert.AreEqual(0f, s.Get<Projectile>().DepthVel); }
        }

        // ---------------- bank
        BankAbility MakeBank(int era = 4) { var p = Sim.Player(era); var b = p.Add<BankAbility>(); Sim.Frame(); return b; }

        [Test] public void Bank_DoesNothingUntilArmedAndFull()
        {
            var b = MakeBank(); Trench(true); Sim.Input.Bank = true; Sim.Frame(); Assert.IsFalse(b.Active, "not armed");
            b.Arm(2f); Sim.Input.Bank = true; Sim.Frame(); Assert.IsFalse(b.Active, "not charged yet");
        }

        [Test] public void Bank_ChargesOnlyWhileArmed()
        {
            var b = MakeBank(); Sim.Step(3f); Assert.AreEqual(0f, b.Charge);
            b.Arm(2f); Sim.Step(1f); Assert.AreEqual(0.5f, b.Charge, 0.05f); Assert.IsFalse(b.Ready);
            Sim.Step(1.1f); Assert.IsTrue(b.Ready); Assert.AreEqual(1f, b.HudFill);
        }

        [Test] public void Bank_RollsYouOffToTheChosenSide_InvulnerableAndDone()
        {
            var b = MakeBank(); Trench(true); var p = Run.Player; b.Arm(1f); Sim.Step(1.1f);
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Input.Bank = true; Sim.Frame();
            Assert.IsTrue(b.Active); Assert.Greater(p.Get<Health>().Invuln, 1f);
            Sim.Step(1.2f);
            Assert.IsFalse(b.Active); Assert.AreEqual(1, b.Banks); Assert.AreEqual(1, b.Lane); Assert.AreEqual(8.2f - 1.5f, p.Pos.x, 0.05f);
            Assert.IsFalse(b.Armed); Assert.AreEqual(0f, b.Charge, "it has to charge again");
        }

        [Test] public void Bank_LeftWorksToo()
        {
            var b = MakeBank(); Trench(true); b.Arm(0.5f); Sim.Step(0.6f); Sim.Input.MoveV = new Vector2(-1, 0); Sim.Input.Bank = true; Sim.Frame(); Sim.Step(1.2f);
            Assert.AreEqual(-1, b.Lane); Assert.AreEqual(-(8.2f - 1.5f), Run.Player.Pos.x, 0.05f);
        }

        [Test] public void Bank_WithNoStick_GoesAwayFromTheNearerWall()
        {
            var b = MakeBank(); Trench(true); Run.Player.Pos = new Vector2(-3f, 0f); b.Arm(0.5f); Sim.Step(0.6f); Sim.Input.Bank = true; Sim.Frame();
            Assert.AreEqual(1, b.Lane);
            Sim.Step(1.2f); b.Arm(0.5f); Run.Player.Pos = new Vector2(3f, 0f); Sim.Step(0.6f); Sim.Input.Bank = true; Sim.Frame(); Assert.AreEqual(-1, b.Lane);
        }

        [Test] public void Bank_CannotBeRepeatedUntilRearmed()
        {
            var b = MakeBank(); Trench(true); b.Arm(0.5f); Sim.Step(0.6f); Sim.Input.Bank = true; Sim.Frame(); Sim.Step(1.2f);
            Sim.Input.Bank = true; Sim.Frame(); Assert.IsFalse(b.Active); Assert.AreEqual(1, b.Banks);
        }

        [Test] public void Bank_ShowsOnTheHud()
        {
            var b = MakeBank(); b.Arm(4f); Sim.Step(2f);
            var items = Run.Player.GetAll<IHudItem>(); CollectionAssert.Contains(items, b);
            Assert.AreEqual(0.5f, b.HudFill, 0.05f); Assert.IsFalse(b.HudReady); StringAssert.Contains("BANK", b.HudLabel);
        }

        [Test] public void Bank_CanBeTakenOffAgain()
        {
            var b = MakeBank(); Run.Player.Remove(b); Sim.Frame(); Sim.Frame();
            Assert.IsNull(Run.Player.Get<BankAbility>()); Assert.AreEqual(0, Run.Player.GetAll<IHudItem>().Count(i => i is BankAbility));
        }

        [Test] public void Bank_SuspendsNormalFlightWhileRolling()
        {
            var p = Sim.Player(4, false); var b = p.Add<BankAbility>(); Sim.Frame(); Trench(true); p.Pos = Vector2.zero; b.Arm(0.3f); Sim.Step(0.4f);
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Input.Bank = true; Sim.Frame(); Sim.Input.MoveV = new Vector2(-1, 0); Sim.Step(0.4f);
            Assert.Greater(p.Pos.x, 1f, "carried to its lane, the opposite stick does not fight it"); Assert.AreEqual(5f, p.Get<Health>().Hp);
        }
    }

    /// <summary>Things at different depths down the trench: collisions, fast shots, homing, warning rings.</summary>
    public class DepthTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void ThingsAtDifferentDepths_DoNotCollide()
        {
            var far = Sim.Dummy(Team.Enemy, Vector2.zero, 10f, 1f); far.Depth = 20f;
            Projectile.Spawn(Team.Player, Vector2.zero, Vector2.zero, Color.white, 0.4f); Sim.Frame();
            Assert.AreEqual(10f, far.Get<Health>().Hp);
        }

        [Test] public void AShotDownTheTrench_HitsWhenItArrives()
        {
            var far = Sim.Dummy(Team.Enemy, Vector2.zero, 10f, 1f); far.Depth = 20f;
            Projectile.Spawn3(Team.Player, Vector2.zero, 0.5f, Vector2.zero, 30f, Color.white, 0.4f, 1f, true); Sim.Step(0.4f);
            Assert.AreEqual(10f, far.Get<Health>().Hp, "still on its way"); Sim.Step(0.6f);
            Assert.Less(far.Get<Health>().Hp, 10f);
        }

        [Test] public void AShotOffToTheSide_Misses()
        {
            var far = Sim.Dummy(Team.Enemy, Vector2.zero, 10f, 1f); far.Depth = 20f;
            Projectile.Spawn3(Team.Player, new Vector2(4f, 0), 0.5f, Vector2.zero, 30f, Color.white, 0.4f, 1f, true); Sim.Step(1.5f);
            Assert.AreEqual(10f, far.Get<Health>().Hp);
        }

        [Test] public void VeryFastShots_NeverTunnelThroughATarget()
        {
            var far = Sim.Dummy(Team.Enemy, Vector2.zero, 10f, 1f); far.Depth = 20f;
            Projectile.Spawn3(Team.Player, Vector2.zero, 0.5f, Vector2.zero, 900f, Color.white, 0.4f, 1f, true); Sim.Step(0.2f);
            Assert.Less(far.Get<Health>().Hp, 10f, "15 units a frame, and it still hit");
        }

        [Test] public void ShotsComingDownTheTrench_HitThePlayerWhenTheyArrive()
        {
            var p = Sim.Player(4);
            Projectile.Spawn3(Team.Enemy, p.Pos, 12f, Vector2.zero, -20f, Color.red, 0.5f, 1f, false); Sim.Step(0.4f);
            Assert.AreEqual(5f, p.Get<Health>().Hp, "not there yet"); Sim.Step(0.4f);
            Assert.AreEqual(4f, p.Get<Health>().Hp);
        }

        [Test] public void ShotsThatMissThePlayer_FlyOnAndDisappear()
        {
            var p = Sim.Player(4);
            var s = Projectile.Spawn3(Team.Enemy, p.Pos + new Vector2(5, 0), 12f, Vector2.zero, -20f, Color.red, 0.5f, 1f, false).E; Sim.Step(3f);
            Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.IsFalse(s.Alive);
        }

        [Test] public void HomingShots_SteerOntoATargetDownTheTrench()
        {
            var far = Sim.Dummy(Team.Enemy, new Vector2(3f, 1f), 10f, 0.8f); far.Depth = 20f;
            var p = Projectile.Spawn3(Team.Player, Vector2.zero, 0.5f, Vector2.zero, 20f, Color.white, 0.4f, 1f, true); p.Homing = 3f; p.Life = 3f; Sim.Step(2f);
            Assert.Less(far.Get<Health>().Hp, 10f);
        }

        [Test] public void DepthMovesTheEntityAlongTheViewAxis()
        {
            var e = Sim.Dummy(Team.Enemy, new Vector2(2, 1)); e.Depth = 15f; Sim.Frame();
            Assert.AreEqual(15f, e.transform.position.z); Assert.AreEqual(2f, e.transform.position.x);
        }

        [Test] public void ShotsPointAlongTheirFlight()
        {
            var p = Projectile.Spawn3(Team.Enemy, Vector2.zero, 10f, Vector2.zero, -20f, Color.red, 0.5f, 1f, true);
            Assert.AreEqual(-1f, (p.E.Visual.rotation * Vector3.right).z, 0.01f);
        }

        [Test] public void WarningRings_AreHarmless_AndGoAway()
        {
            var p = Sim.Player(4); WarnRing.Spawn(p.Pos, 0f, 0.5f, Color.red); Sim.Step(0.3f);
            Assert.AreEqual(1, Sim.Of(Team.Neutral, "warning").Count); Assert.AreEqual(5f, p.Get<Health>().Hp);
            Sim.Step(0.4f); Assert.AreEqual(0, Sim.Of(Team.Neutral, "warning").Count);
        }
    }
    /// <summary>The two new fights played out over real frames.</summary>
    public class StageFightTests
    {
        [SetUp] public void SetUp() { Sim.Setup(manual: false); Time.timeScale = 8f; }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static IEnumerator Until(System.Func<bool> cond, float gameSeconds, string what)
        {
            float t = 0; while (!cond()) { t += Time.deltaTime; if (t > gameSeconds) Assert.Fail("timed out waiting for " + what); yield return null; }
        }

        static IEnumerator Seconds(float s) { float t = 0; while (t < s) { t += Time.deltaTime; yield return null; } }

        static Entity God(int era, bool still) { var p = Sim.Player(era, still); p.Get<Health>().Invuln = 1e9f; return p; }

        // ---------------- orbit (Space Race)
        [UnityTest] public IEnumerator Orbit_TheGameGoesTopDown_AndTheBossBecomesAStationAtTheCentre()
        {
            var player = God(5, false); var boss = BossFactory.Spawn(Sim.Era(5)); var h = boss.Get<Health>();
            yield return null; Assert.IsTrue(Arena.Orbit, "the transition has begun"); Assert.IsFalse(h.Targetable);
            yield return Until(() => h.Targetable, 12f, "the station to come online");
            Assert.AreEqual(1f, Arena.OrbitBlend); Assert.IsTrue(Arena.TopDown); Assert.AreEqual(0f, boss.Pos.magnitude, 0.01f);
            Assert.GreaterOrEqual(player.Pos.magnitude, Arena.OrbitMin - 0.05f); Assert.LessOrEqual(player.Pos.magnitude, Arena.OrbitMax + 0.05f);
            Assert.IsNotNull(GameObject.Find("OrbitRing"));
        }

        [UnityTest] public IEnumerator Orbit_FlyingCloseDrawsPointDefenceFire_FlyingFarDoesNot()
        {
            var player = God(5, false); var boss = BossFactory.Spawn(Sim.Era(5)); var h = boss.Get<Health>();
            yield return Until(() => h.Targetable, 12f, "arrival"); var brain = boss.Get<BossBrain>(); brain.StopAttack(); brain.StopAllCoroutines(); Hostiles.Clear();
            player.Pos = new Vector2(0f, Arena.OrbitMax - 0.5f); yield return Seconds(2.5f);
            Assert.AreEqual(0, Sim.Of(Team.Enemy, "shot").Count, "nothing fires at you from a distance");
            player.Pos = new Vector2(0f, Arena.OrbitMin + 0.2f); yield return Until(() => Sim.Of(Team.Enemy, "shot").Count > 0, 3f, "the point-defence guns");
            var s = Sim.Of(Team.Enemy, "shot")[0]; Assert.Greater(Vector2.Dot(s.Get<Projectile>().Vel.normalized, (player.Pos - Arena.OrbitCentre).normalized), 0.9f, "aimed at you");
        }

        [UnityTest] public IEnumerator Orbit_YouHitTheStationFromAnywhereOnTheRing()
        {
            God(5, false); var boss = BossFactory.Spawn(Sim.Era(5)); var h = boss.Get<Health>();
            yield return Until(() => h.Targetable, 12f, "arrival"); Sim.Input.Fire = true;
            yield return Until(() => h.Hp < h.Max, 6f, "damage to the station");
        }

        [UnityTest] public IEnumerator Orbit_Defeat_ReturnsTheGameToTheSideView()
        {
            var player = God(5, false); var boss = BossFactory.Spawn(Sim.Era(5)); var h = boss.Get<Health>(); var done = Sim.Events<BossDefeated>();
            yield return Until(() => h.Targetable, 12f, "arrival"); h.Damage(h.Max, null, true);
            yield return Until(() => done.Count > 0, 15f, "the station to fall"); yield return null;
            Assert.IsFalse(Arena.Orbit); Assert.IsNull(GameObject.Find("OrbitRing"));
        }

        [UnityTest] public IEnumerator Orbit_GapRing_HasAGapToFlyThrough()
        {
            God(5, true); var boss = BossFactory.Spawn(Sim.Era(5)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); brain.StartCoroutine(new OrbitGapRingPattern().Run(brain, 0));
            yield return Seconds(0.75f);
            var ring = Sim.Of(Team.Enemy, "shot"); Assert.Greater(ring.Count, 15); Assert.Less(ring.Count, 36);
            var angles = ring.Select(s => Mathf.Atan2(s.Pos.y, s.Pos.x) * Mathf.Rad2Deg).OrderBy(a => a).ToList();
            float widest = 360f - (angles.Last() - angles.First());
            for (int i = 1; i < angles.Count; i++) widest = Mathf.Max(widest, angles[i] - angles[i - 1]);
            Assert.GreaterOrEqual(widest, 55f, "one wide opening");
        }

        [UnityTest] public IEnumerator Orbit_Fan_AimsAtThePlayer()
        {
            var player = God(5, true); player.Pos = new Vector2(0, -5.5f); var boss = BossFactory.Spawn(Sim.Era(5)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); brain.StartCoroutine(new OrbitFanPattern().Run(brain, 0));
            yield return null; yield return null;
            var shots = Sim.Of(Team.Enemy, "shot"); Assert.Greater(shots.Count, 2);
            foreach (var s in shots) Assert.Less(s.Get<Projectile>().Vel.normalized.y, -0.9f, "heading for the player at the bottom of the ring");
        }

        // ---------------- chase (Jet Age)
        [UnityTest] public IEnumerator Chase_TheViewSwingsDownTheTrench_AndYouGetABankAbility()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>();
            yield return Until(() => h.Targetable, 12f, "the boss to settle down the trench");
            Assert.IsTrue(Arena.Forward); Assert.IsTrue(Arena.TrenchLocked); Assert.AreEqual(4.6f, Arena.TrenchHalf, 0.001f); Assert.AreEqual(8.2f, Arena.TrenchHalfW, 0.001f);
            Assert.AreEqual(ChaseStage.AheadZ, boss.Depth, 0.6f, "far ahead of you"); Assert.Less(Mathf.Abs(boss.Pos.x), 8.2f); Assert.Less(Mathf.Abs(boss.Pos.y), 4.6f);
            Assert.IsNotNull(player.Get<BankAbility>()); Assert.IsNotNull(GameObject.Find("TrenchTunnel"));
            Assert.Less(Arena.Scroll, 2f, "the side-scroll stops: the tunnel is the motion");
        }

        [UnityTest] public IEnumerator Chase_TheBossIsSolidAhead_SeeThroughBehind_AndSolidAgain()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>();
            System.Func<float> alpha = () => boss.Visual.GetComponentsInChildren<Renderer>().Min(r => r.sharedMaterial.color.a);
            yield return Until(() => h.Targetable, 12f, "arrival"); Assert.AreEqual(1f, alpha(), 0.001f, "solid while you chase it");
            yield return Until(() => !h.Targetable && boss.Depth < -1f, 40f, "it to get behind you"); Assert.Less(alpha(), 0.6f, "see-through behind you");
            var bank = player.Get<BankAbility>(); yield return Until(() => bank.Ready, 12f, "the bank bar");
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Input.Bank = true; yield return null; yield return null; yield return null; Sim.Input.Bank = false;
            yield return Until(() => h.Targetable, 12f, "the boss to be ahead again"); Assert.AreEqual(1f, alpha(), 0.001f, "solid again");
        }

        [UnityTest] public IEnumerator Station_StaysSolid()
        {
            God(5, true); var station = BossFactory.Spawn(Sim.Era(5)); yield return null; yield return null;
            foreach (var r in station.Visual.GetComponentsInChildren<Renderer>()) Assert.AreEqual(1f, r.sharedMaterial.color.a, 0.001f);
        }
        [UnityTest] public IEnumerator Chase_YourShotsReachTheBossDownTheTrench()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var brain = (BossBrain)null;
            yield return Until(() => h.Targetable, 12f, "arrival"); brain = boss.Get<BossBrain>(); brain.StopAllCoroutines();
            player.Pos = boss.Pos; Sim.Input.Fire = true;
            yield return Until(() => h.Hp < h.Max, 4f, "a hit on a boss that is 20+ units away");
        }

        [UnityTest] public IEnumerator Chase_ItSwingsBehindYou_AndABankPutsYouBackOnItsTail()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var bank = (BankAbility)null;
            yield return Until(() => h.Targetable, 12f, "arrival"); bank = player.Get<BankAbility>();
            yield return Until(() => !h.Targetable, 40f, "the hard bank");
            yield return Until(() => bank.Armed, 6f, "the bank bar to start charging");
            Assert.Less(boss.Depth, -1f, "it is behind you now, between you and the camera"); Assert.IsFalse(h.Targetable, "and you cannot hit it");
            Assert.IsFalse(bank.Ready, "not charged yet");
            yield return Until(() => bank.Ready, 8f, "the bank bar to fill");
            Sim.Input.MoveV = new Vector2(1, 0); Sim.Input.Bank = true; yield return null; yield return null; yield return null; Sim.Input.Bank = false;
            yield return Until(() => h.Targetable, 10f, "the boss to be down the trench again");
            Assert.AreEqual(1, bank.Banks); Assert.Greater(boss.Depth, 15f); Assert.IsFalse(bank.Armed);
        }

        [UnityTest] public IEnumerator Chase_NoBank_TheBossEventuallyGivesUpAndFliesOn()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var bank = (BankAbility)null;
            yield return Until(() => h.Targetable, 12f, "arrival"); bank = player.Get<BankAbility>();
            yield return Until(() => bank.Armed, 40f, "behind you");
            yield return Until(() => h.Targetable, 40f, "the boss to give up");
            Assert.AreEqual(0, bank.Banks);
        }

        [UnityTest] public IEnumerator Chase_BehindYou_RingsWarnWhereShotsWillLand()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var bank = (BankAbility)null;
            yield return Until(() => h.Targetable, 12f, "arrival"); bank = player.Get<BankAbility>();
            yield return Until(() => bank.Armed, 40f, "behind you");
            yield return Until(() => Sim.Of(Team.Neutral, "warning").Count > 0 && Sim.Of(Team.Enemy, "shot").Count > 0, 6f, "a warning ring and its shot");
            foreach (var s in Sim.Of(Team.Enemy, "shot")) Assert.Greater(s.Get<Projectile>().DepthVel, 0f, "coming at you from behind");
        }

        [UnityTest] public IEnumerator Chase_Defeat_OpensTheTrenchAndTakesBackTheBank()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var done = Sim.Events<BossDefeated>();
            yield return Until(() => h.Targetable, 12f, "arrival"); h.Damage(h.Max, null, true);
            yield return Until(() => done.Count > 0, 15f, "the boss to fall"); yield return null; yield return null;
            Assert.IsFalse(Arena.Forward); Assert.AreEqual(0f, Arena.TrenchHalf); Assert.IsFalse(Arena.TrenchLocked);
            Assert.IsNull(player.Get<BankAbility>()); Assert.IsNull(GameObject.Find("TrenchTunnel"));
        }

        [UnityTest] public IEnumerator Chase_Defeat_TheBossCrashesIntoTheTrenchFloorBeforeTheViewReturns()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); var h = boss.Get<Health>(); var done = Sim.Events<BossDefeated>();
            yield return Until(() => h.Targetable, 12f, "arrival"); float y0 = boss.Pos.y; h.Damage(h.Max, null, true);
            yield return Seconds(0.8f);
            Assert.IsTrue(Arena.Forward, "still looking down the trench while it falls"); Assert.IsTrue(boss.Alive); Assert.IsFalse(h.Targetable);
            Assert.AreEqual(0, done.Count, "not defeated until it has hit the floor");
            yield return Seconds(1.6f);
            Assert.Less(boss.Pos.y, -2.5f, "down on the floor of the trench"); Assert.Greater(boss.Depth, 10f, "well clear of you");
            Assert.IsTrue(Arena.Forward);
            yield return Until(() => done.Count > 0, 10f, "the final explosion"); yield return null; yield return null;
            Assert.IsFalse(Arena.Forward, "only now does the view open out");
        }

        [UnityTest] public IEnumerator Chase_Pursuit_ShotsLandOnTheRingsThatAnnounceThem()
        {
            var player = God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); Arena.TrenchHalf = 4.6f; Arena.TrenchHalfW = 8.2f;
            boss.Pos = new Vector2(2f, 1f); boss.Depth = ChaseStage.BehindZ;
            brain.StartCoroutine(new PursuitPattern().Run(brain, 0)); yield return null; yield return null;
            var shot = Sim.Of(Team.Enemy, "shot")[0]; var ring = Sim.Of(Team.Neutral, "warning")[0]; var pr = shot.Get<Projectile>();
            Vector2 landing = shot.Pos + pr.Vel * ((0f - shot.Depth) / pr.DepthVel);
            Assert.Less((landing - ring.Pos).magnitude, 0.25f, "the ring is where it lands"); Assert.AreEqual(0f, ring.Depth);
        }

        [UnityTest] public IEnumerator Chase_Guns_AimDownTheTrenchAtYou()
        {
            var player = God(4, true); player.Pos = new Vector2(3f, 1f); var boss = BossFactory.Spawn(Sim.Era(4)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); boss.Depth = ChaseStage.AheadZ; boss.Pos = new Vector2(-2f, 0f);
            brain.StartCoroutine(new TrenchGunsPattern().Run(brain, 0)); yield return null; yield return null;
            var shots = Sim.Of(Team.Enemy, "shot"); Assert.AreEqual(3, shots.Count);
            foreach (var s in shots)
            {
                var pr = s.Get<Projectile>(); Assert.Less(pr.DepthVel, 0f, "toward the camera");
                Vector2 landing = s.Pos + pr.Vel * ((0f - s.Depth) / pr.DepthVel);
                Assert.AreEqual(1f, landing.y, 0.1f); Assert.AreEqual(3f, landing.x, 1.7f);
            }
        }

        [UnityTest] public IEnumerator Chase_Mines_DriftDownTheTrench()
        {
            God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); Arena.TrenchHalf = 4.6f; Arena.TrenchHalfW = 8.2f; boss.Depth = ChaseStage.AheadZ;
            brain.StartCoroutine(new MinePattern().Run(brain, 0)); yield return Seconds(1.6f);
            var mines = Sim.Of(Team.Enemy, "shot"); Assert.Greater(mines.Count, 1);
            foreach (var m in mines) { Assert.Less(m.Get<Projectile>().DepthVel, -10f); Assert.LessOrEqual(Mathf.Abs(m.Pos.x), 8.2f); Assert.LessOrEqual(Mathf.Abs(m.Pos.y), 4.6f); }
        }

        [UnityTest] public IEnumerator Chase_Gate_HasExactlyOneHole()
        {
            God(4, true); var boss = BossFactory.Spawn(Sim.Era(4)); yield return null;
            var brain = boss.Get<BossBrain>(); brain.StopAllCoroutines(); Arena.TrenchHalf = 4.6f; Arena.TrenchHalfW = 8.2f; boss.Depth = ChaseStage.AheadZ;
            brain.StartCoroutine(new GatePattern().Run(brain, 0)); yield return null; yield return null;
            var wall = Sim.Of(Team.Enemy, "shot"); Assert.AreEqual(14, wall.Count, "5 x 3 cells with one left open");
            foreach (var s in wall) { Assert.AreEqual(ChaseStage.AheadZ, s.Depth, 4f); Assert.Less(s.Get<Projectile>().DepthVel, 0f); }
            Assert.AreEqual(14, wall.Select(s => Mathf.Round(s.Pos.x * 10) + "," + Mathf.Round(s.Pos.y * 10)).Distinct().Count(), "no two on the same spot");
        }
        // ---------------- both new fights through the whole level
        [UnityTest] public IEnumerator Restarting_AfterABossFight_LeavesNoModeBehind()
        {
            God(4, true); BossFactory.Spawn(Sim.Era(4)); yield return Seconds(3f);
            Assert.IsTrue(Arena.Forward);
            World.Instance.Clear(); yield return null;
            Assert.IsFalse(Arena.Forward, "clearing the world also closes the stage"); Assert.AreEqual(0f, Arena.TrenchHalf); Assert.IsNull(GameObject.Find("TrenchTunnel"));
            God(5, true); BossFactory.Spawn(Sim.Era(5)); yield return Seconds(1f);
            Assert.IsTrue(Arena.Orbit); World.Instance.Clear(); yield return null;
            Assert.IsFalse(Arena.Orbit); Assert.IsNull(GameObject.Find("OrbitRing"));
        }
    }
}