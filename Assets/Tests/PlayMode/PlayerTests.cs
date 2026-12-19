using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class PlayerFlightTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void Flap_KicksTheCavemanUp()
        {
            var p = Sim.Player(0, still: false); var m = p.Get<FlightMotor>();
            Sim.Input.Flap = true; Sim.Frame();
            Assert.Greater(m.Vy, 5f); Assert.Greater(p.Pos.y, 0f);
        }

        [Test] public void Flap_IsOneImpulsePerPress_GravityBringsYouBack()
        {
            var p = Sim.Player(0, still: false); Sim.Input.Flap = true; Sim.Frame(); float y1 = p.Pos.y; Sim.Step(0.4f); float peakish = p.Pos.y;
            Assert.Greater(peakish, y1 + 1f, "the flap carried you up"); Sim.Step(1.2f);
            Assert.Less(p.Pos.y, y1, "without more presses gravity wins");
        }

        [Test] public void Flapper_FallsWithoutInput() { var p = Sim.Player(0, still: false); Sim.Step(0.5f); Assert.Less(p.Pos.y, -1f); }

        [Test] public void HittingTheGround_HurtsAndBouncesInGroundedEras()
        {
            var p = Sim.Player(0, still: false); Sim.Step(1.3f);
            Assert.Less(p.Get<Health>().Hp, 5f); Assert.Greater(p.Pos.y, Arena.FloorTop, "never sinks into the floor");
        }

        [Test] public void NoGroundInSpace_FloorOnlyStopsYou()
        {
            var p = Sim.Player(5, still: false); Arena.HasGround = false; p.Pos = new Vector2(0, -Arena.HalfH + 0.9f); Sim.Input.MoveV = new Vector2(0, -1); Sim.Step(1f);
            Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.GreaterOrEqual(p.Pos.y, -Arena.HalfH + 0.79f);
        }

        [Test] public void CeilingAndWalls_KeepThePlayerOnScreen()
        {
            var p = Sim.Player(2, still: false); p.Pos = new Vector2(100, 50); Sim.Frame();
            Assert.LessOrEqual(p.Pos.y, Arena.HalfH - 0.79f); Assert.LessOrEqual(p.Pos.x, Arena.HalfW - 1.09f);
            p.Pos = new Vector2(-100, 0); Sim.Frame(); Assert.GreaterOrEqual(p.Pos.x, -Arena.HalfW + 1.09f);
        }

        [Test] public void Thrust_FliesWhereYouPoint()
        {
            var p = Sim.Player(2, still: false); p.Pos = Vector2.zero; Sim.Input.MoveV = new Vector2(1, 1); Sim.Step(0.5f);
            Assert.Greater(p.Pos.x, 2f); Assert.Greater(p.Pos.y, 1f);
        }

        [Test] public void Thrust_HoversWithoutInput() { var p = Sim.Player(2, still: false); p.Pos = Vector2.zero; Sim.Step(1f); Assert.AreEqual(0f, p.Pos.y, 0.05f); }

        [Test] public void Glide_HoldingUpLifts_ReleasingSinks()
        {
            var p = Sim.Player(1, still: false); p.Pos = Vector2.zero; Sim.Input.Up = true; Sim.Step(1f); float high = p.Pos.y;
            Sim.Input.Up = false; Sim.Step(3f);
            Assert.Greater(high, 0.5f); Assert.Less(p.Pos.y, high);
        }

        [Test] public void Glide_FallsSlowerThanFlap()
        {
            var g = Sim.Player(1, still: false); g.Pos = Vector2.zero; Sim.Step(0.6f); float glide = g.Pos.y; g.Despawn();
            var f = Sim.Player(0, still: false); f.Pos = Vector2.zero; Sim.Step(0.6f);
            Assert.Greater(glide, f.Pos.y);
        }

        [Test] public void Agility_MakesYouFaster()
        {
            var a = Sim.Player(2, still: false); a.Pos = Vector2.zero; Sim.Input.MoveV = new Vector2(1, 0); Sim.Step(0.5f); float baseDx = a.Pos.x; a.Despawn();
            Sim.Own("g_Agility", 5); var b = Sim.Player(2, still: false); b.Pos = Vector2.zero; Sim.Step(0.5f);
            Assert.AreEqual(baseDx * 1.3f, b.Pos.x, 0.15f);
        }

        [Test] public void Wings_SlowTheFall()
        {
            var a = Sim.Player(0, still: false); a.Pos = Vector2.zero; Sim.Step(0.4f); float plain = a.Pos.y; a.Despawn();
            Sim.Own("e0_Wings", 8); var b = Sim.Player(0, still: false); b.Pos = Vector2.zero; Sim.Step(0.4f);
            Assert.Greater(b.Pos.y, plain);
        }

        [Test] public void DashingSuspendsNormalFlight_NoGravityDuringTheBurst()
        {
            Sim.Own("e2_Dash", 1); var p = Sim.Player(2, still: false); p.Pos = Vector2.zero; Sim.Input.Dash = true; Sim.Input.MoveV = new Vector2(1, 0); Sim.Step(0.2f);
            Assert.AreEqual(0f, p.Pos.y, 0.01f);
        }
    }

    public class PlayerWeaponTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static Projectile[] Mine() { return Sim.Of(Team.Player, "shot").Select(e => e.Get<Projectile>()).ToArray(); }

        [Test] public void NoFire_NoShots() { Sim.Player(0); Sim.Step(1f); Assert.AreEqual(0, Sim.Shots(Team.Player)); }
        [Test] public void FirstShotIsImmediate() { Sim.Player(0); Sim.Input.Fire = true; Sim.Frame(); Assert.AreEqual(1, Sim.Shots(Team.Player)); }
        [Test] public void FireRate_FollowsTheEraInterval() { Sim.Player(0); Sim.Input.Fire = true; Sim.Step(1f); Assert.AreEqual(3, Sim.Shots(Team.Player)); }
        [Test] public void FireRateUpgrade_ShootsMore() { Sim.Own("g_FireRate", 8); Sim.Player(0); Sim.Input.Fire = true; Sim.Step(1f); Assert.GreaterOrEqual(Sim.Shots(Team.Player), 5); }

        [Test] public void LaterEras_FireMoreBarrels()
        {
            Sim.Player(0); Sim.Input.Fire = true; Sim.Frame(); int a = Sim.Shots(Team.Player); Sim.Setup(); Sim.Player(3); Sim.Input.Fire = true; Sim.Frame(); int b = Sim.Shots(Team.Player);
            Sim.Setup(); Sim.Player(5); Sim.Input.Fire = true; Sim.Frame(); int c = Sim.Shots(Team.Player);
            Assert.AreEqual(1, a); Assert.AreEqual(2, b); Assert.AreEqual(3, c);
        }

        [Test] public void MultiUpgrade_AddsExtraProjectilesInAFan()
        {
            Sim.Own("e0_Multi", 2); Sim.Player(0); Sim.Input.Fire = true; Sim.Frame();
            var s = Mine(); Assert.AreEqual(3, s.Length);
            Assert.AreEqual(3, s.Select(x => Mathf.Round(x.E.Pos.y * 100)).Distinct().Count(), "spread vertically");
        }

        [Test] public void ThrustEras_FireWhileHoldingJump_FlapEras_DoNot()
        {
            Sim.Player(2); Sim.Input.Jump = true; Sim.Frame(); Assert.AreEqual(1, Sim.Shots(Team.Player));
            Sim.Setup(); Sim.Player(0); Sim.Input.Jump = true; Sim.Frame(); Assert.AreEqual(0, Sim.Shots(Team.Player));
        }

        [Test] public void Shots_InheritTheEraAndUpgrades()
        {
            Sim.Own("e0_Pierce", 2); Sim.Own("e0_Burn", 3); Sim.Own("g_Power", 4); Sim.Player(0); Sim.Input.Fire = true; Sim.Frame();
            var s = Mine()[0]; Assert.AreEqual(2, s.Pierce); Assert.AreEqual(3, s.Burn); Assert.AreEqual(2f, s.Damage, 1e-4f); Assert.AreEqual(4f, s.Gravity, "thrown stones arc");
        }

        [Test] public void HomingUpgrade_AppliesToShots() { Sim.Own("e4_Homing", 3); Sim.Player(4); Sim.Input.Fire = true; Sim.Frame(); Assert.AreEqual(3f, Mine()[0].Homing); }

        [Test] public void ShotsLeaveTowardTheRight()
        {
            Sim.Player(0); Sim.Input.Fire = true; Sim.Frame(); Assert.Greater(Mine()[0].Vel.x, 15f);
        }
    }

    public class PlayerSetupTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void NewPlayer_StartsWithFiveHealth_NoAbilities_AndBriefInvulnerability()
        {
            Run.BeginLevel(Sim.Era(0), 0); var p = PlayerFactory.Create(Sim.Era(0)); var h = p.Get<Health>();
            Assert.AreEqual(5f, h.Max); Assert.AreEqual(5f, h.Hp); Assert.AreEqual(1.5f, h.Invuln, 0.01f);
            Assert.AreEqual(Team.Player, p.Team); Assert.AreEqual(-Arena.HalfW * 0.6f, p.Pos.x, 0.001f);
        }

        [Test] public void Hull_RaisesMaxHealth() { Sim.Own("g_Hull", 3); var h = Sim.Player(0).Get<Health>(); Assert.AreEqual(8f, h.Max); Assert.AreEqual(8f, h.Hp); }

        [Test] public void GeneralUpgrades_ApplyInEveryEra()
        {
            Sim.Own("g_Power", 4);
            for (int era = 0; era < ContentDb.Eras.Count; era++) { Assert.AreEqual(2f, Sim.Player(era).Get<PlayerStats>().Damage, 1e-4f, "era " + era); Sim.TearDown(); Sim.Setup(); Sim.Own("g_Power", 4); }
        }

        [Test] public void EraUpgrades_OnlyApplyInTheirOwnEra()
        {
            Sim.Own("e1_Wings", 8); Assert.AreEqual(1f, Sim.Player(0).Get<PlayerStats>().GravityMul, "era 0 unaffected");
            Sim.TearDown(); Sim.Setup(); Sim.Own("e1_Wings", 8); Assert.Less(Sim.Player(1).Get<PlayerStats>().GravityMul, 0.6f);
        }

        [Test] public void EraZeroCaveman_HasALargerHitCircle() { Assert.Greater(Sim.Player(0).Radius, Sim.Player(2).Radius); }

        [Test] public void EveryEra_CanSpawnAPlayer()
        {
            for (int era = 0; era < ContentDb.Eras.Count; era++)
            {
                Assert.DoesNotThrow(() => { Sim.Player(era, false); Sim.Step(0.3f); }, "era " + era);
                Run.Player.Despawn(); Sim.Frame();
            }
        }

        [Test] public void MaxedOutPlayer_HasEveryAbilityAndStillRuns()
        {
            Progress.MaxEverything(); var p = Sim.Player(2, false); Sim.Input.Fire = true; Sim.Input.Bomb = true; Sim.Input.Dash = true;
            Assert.DoesNotThrow(() => Sim.Step(3f));
            Assert.IsNotNull(p.Get<DashAbility>()); Assert.IsNotNull(p.Get<ReviveAbility>()); Assert.IsNotNull(p.Get<DroneAbility>());
        }
    }
}