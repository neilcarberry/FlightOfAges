using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class AbilityTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void NoUpgrades_NoAbilities()
        {
            var p = Sim.Player(2);
            Assert.IsNull(p.Get<ShieldAbility>()); Assert.IsNull(p.Get<DashAbility>()); Assert.IsNull(p.Get<BombAbility>());
            Assert.IsNull(p.Get<ReviveAbility>()); Assert.IsNull(p.Get<DroneAbility>()); Assert.AreEqual(0, p.GetAll<IHudItem>().Count);
        }

        // ---------------- shield
        [Test] public void Shield_AbsorbsOneHit_ThenRecharges()
        {
            Sim.Own("e0_Shield", 1); var p = Sim.Player(0); var h = p.Get<Health>(); var sh = p.Get<ShieldAbility>();
            Sim.Frame(); Assert.IsTrue(sh.HudReady);
            Assert.IsFalse(h.Damage(1)); Assert.AreEqual(5f, h.Hp); Assert.IsFalse(sh.HudReady);
            h.Invuln = 0; Assert.IsTrue(h.Damage(1), "second hit goes through"); Assert.AreEqual(4f, h.Hp);
            Sim.Step(16.2f); Assert.IsTrue(sh.HudReady, "16 second recharge at level 1");
        }

        [Test] public void Shield_RechargesFasterAtHigherLevels()
        {
            Sim.Own("e0_Shield", 3); var p = Sim.Player(0); var h = p.Get<Health>(); Sim.Frame(); Assert.IsFalse(h.Damage(1)); h.Invuln = 0;
            Sim.Step(12.2f); Assert.IsTrue(p.Get<ShieldAbility>().HudReady);
        }

        [Test] public void Shield_UsesTheEraUpgradeName() { Sim.Own("e1_Shield", 1); Assert.AreEqual("WOODEN BUCKLER", Sim.Player(1).Get<ShieldAbility>().HudLabel); }

        // ---------------- dash
        [Test] public void Dash_BurstsForwardAndIsInvulnerable()
        {
            Sim.Own("e2_Dash", 1); var p = Sim.Player(2); var d = p.Get<DashAbility>(); float x = p.Pos.x;
            Sim.Input.Dash = true; Sim.Frame();
            Assert.IsTrue(d.Active); Assert.Greater(p.Get<Health>().Invuln, 0.2f); Assert.IsFalse(d.HudReady);
            Sim.Step(0.4f); Assert.IsFalse(d.Active); Assert.Greater(p.Pos.x, x + 3f);
        }

        [Test] public void Dash_GoesWhereYouSteer()
        {
            Sim.Own("e2_Dash", 1); var p = Sim.Player(2); p.Pos = Vector2.zero; Sim.Input.MoveV = new Vector2(0, 1); Sim.Input.Dash = true; Sim.Step(0.3f);
            Assert.Greater(p.Pos.y, 3f); Assert.Less(Mathf.Abs(p.Pos.x), 0.5f);
        }

        [Test] public void Dash_HasACooldown()
        {
            Sim.Own("e2_Dash", 1); var p = Sim.Player(2); var d = p.Get<DashAbility>();
            Sim.Input.Dash = true; Sim.Step(0.4f); Sim.Input.Dash = true; Sim.Frame(); Assert.IsFalse(d.Active, "still cooling down");
            Sim.Step(5f); Sim.Input.Dash = true; Sim.Frame(); Assert.IsTrue(d.Active);
        }

        [Test] public void Dash_RamsEnemiesForBigDamage()
        {
            Sim.Own("e2_Dash", 1); var p = Sim.Player(2); p.Pos = new Vector2(-4, 0); var enemy = Sim.Enemy("straight", new Vector2(-1, 0), 50, 0.01f, 2);
            Sim.Input.Dash = true; Sim.Step(0.4f);
            Assert.LessOrEqual(enemy.Get<Health>().Hp, 50f - 5f);
        }

        [Test] public void Dash_CannotBeUsedWithoutTheUpgrade() { var p = Sim.Player(2); Sim.Input.Dash = true; Sim.Frame(); Assert.IsNull(p.Get<DashAbility>()); }

        // ---------------- bomb
        [Test] public void Bomb_ClearsEnemyBulletsAndHurtsEverything()
        {
            Sim.Own("e0_Bomb", 1); Sim.Player(0);
            var enemy = Sim.Enemy("tank", new Vector2(5, 2), 20, 0.01f);  // 100 hp
            Projectile.Spawn(Team.Enemy, new Vector2(3, 0), Vector2.zero, Color.red, 0.3f); Projectile.Spawn(Team.Enemy, new Vector2(4, 1), Vector2.zero, Color.red, 0.3f);
            ColumnHazard.Spawn(2, Color.cyan, 5f, 1f, 2f);
            float hp = enemy.Get<Health>().Hp;
            Sim.Input.Bomb = true; Sim.Frame();
            Assert.AreEqual(0, Sim.Of(Team.Enemy, "shot").Count, "bullets cleared"); Assert.AreEqual(0, Sim.Of(Team.Enemy, "column").Count);
            Assert.AreEqual(hp - 8f, enemy.Get<Health>().Hp, 0.01f);
        }

        [Test] public void Bomb_HasLimitedCharges_EqualToItsLevel()
        {
            Sim.Own("e0_Bomb", 2); var p = Sim.Player(0); var b = p.Get<BombAbility>(); var boss = Sim.Dummy(Team.Enemy, new Vector2(9, 0), 1000);
            Sim.Frame(); Assert.AreEqual(2, b.Charges);
            for (int i = 0; i < 4; i++) { Sim.Input.Bomb = true; Sim.Frame(); }
            Assert.AreEqual(0, b.Charges); Assert.IsFalse(b.HudReady);
            Assert.AreEqual(1000f - 16f, boss.Get<Health>().Hp, 0.01f, "exactly two blasts");
        }

        [Test] public void Bomb_Damage_ScalesWithAttackPower()
        {
            Sim.Own("e0_Bomb", 1); Sim.Own("g_Power", 4); Sim.Player(0); var e = Sim.Dummy(Team.Enemy, new Vector2(5, 0), 100);
            Sim.Input.Bomb = true; Sim.Frame(); Assert.AreEqual(100f - 16f, e.Get<Health>().Hp, 0.01f);
        }

        [Test] public void Bomb_HurtsABossByAFractionOfItsHealth()
        {
            Sim.Own("e0_Bomb", 1); Sim.Player(0); var boss = Sim.Dummy(Team.Enemy, new Vector2(8, 0), 100); boss.Half = new Vector2(2, 2);
            Sim.Input.Bomb = true; Sim.Frame(); Assert.AreEqual(100f - (100f * 0.05f + 8f), boss.Get<Health>().Hp, 0.01f);
        }

        [Test] public void Bomb_SkipsAnUntargetableBoss()
        {
            Sim.Own("e0_Bomb", 1); Sim.Player(0); var boss = Sim.Dummy(Team.Enemy, new Vector2(8, 0), 100); boss.Half = new Vector2(2, 2); boss.Get<Health>().Targetable = false;
            Sim.Input.Bomb = true; Sim.Frame(); Assert.AreEqual(100f, boss.Get<Health>().Hp);
        }

        // ---------------- revive
        [Test] public void Revive_BringsYouBackWithHalfHealth_OncePerCharge()
        {
            Sim.Own("e2_Revive", 1); var died = Sim.Events<PlayerDied>(); var p = Sim.Player(2); var h = p.Get<Health>();
            Sim.Frame(); h.Damage(99);
            Assert.IsTrue(Run.PlayerAlive); Assert.AreEqual(3f, h.Hp, "half of 5, rounded up"); Assert.Greater(h.Invuln, 2f); Assert.AreEqual(0, died.Count);
            h.Invuln = 0; h.Damage(99);
            Assert.IsFalse(Run.PlayerAlive); Assert.AreEqual(1, died.Count);
        }

        [Test] public void Revive_WipesEnemyBullets()
        {
            Sim.Own("e2_Revive", 1); var p = Sim.Player(2); Sim.Frame();
            Projectile.Spawn(Team.Enemy, new Vector2(8, 3), Vector2.zero, Color.red, 0.3f); p.Get<Health>().Damage(99);
            Assert.AreEqual(0, Sim.Of(Team.Enemy, "shot").Count);
        }

        [Test] public void Revive_TwoCharges_SurviveTwoDeaths()
        {
            Sim.Own("e2_Revive", 2); var p = Sim.Player(2); var h = p.Get<Health>(); Sim.Frame();
            for (int i = 0; i < 2; i++) { h.Invuln = 0; h.Damage(99); Assert.IsTrue(Run.PlayerAlive, "revive " + i); }
            h.Invuln = 0; h.Damage(99); Assert.IsFalse(Run.PlayerAlive);
        }

        // ---------------- drone
        [Test] public void Drones_FlyAlongside_AndFireWithYou()
        {
            Sim.Own("e2_Drone", 2); var p = Sim.Player(2); Sim.Input.Fire = true; Sim.Step(1f);
            Assert.AreEqual(2, GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Drone"));
            var weak = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Where(s => s.E.Team == Team.Player && Mathf.Approximately(s.Damage, 0.6f));
            Assert.Greater(weak.Count(), 0, "drone shots do 60% damage");
        }

        [Test] public void Drones_VanishWhenYouDie()
        {
            System.Func<int> live = () => GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Drone" && t.gameObject.activeInHierarchy);
            int stale = live();       // earlier tests' drones can still be awaiting end-of-frame destruction
            Sim.Own("e2_Drone", 1); var p = Sim.Player(2); Sim.Frame();
            Assert.AreEqual(stale + 1, live(), "one drone at level 1"); p.Get<Health>().Damage(99);
            Assert.AreEqual(stale, live(), "drones vanish with the pilot");
        }

        // ---------------- HUD contract
        [Test] public void OwnedAbilities_AppearOnTheHud()
        {
            Sim.Own("e0_Shield", 1); Sim.Own("e0_Bomb", 1); var p = Sim.Player(0);
            var items = p.GetAll<IHudItem>(); Assert.AreEqual(2, items.Count);
            foreach (var i in items) { Assert.IsNotEmpty(i.HudLabel); Assert.GreaterOrEqual(i.HudFill, -1f); Assert.LessOrEqual(i.HudFill, 1f); }
        }
    }
}