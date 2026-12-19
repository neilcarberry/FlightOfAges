using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class ProjectileTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static Projectile Shot(Team team, Vector2 pos, Vector2 vel, float damage = 1f) { return Projectile.Spawn(team, pos, vel, Color.white, 0.3f, damage); }

        [Test] public void PlayerShot_HitsEnemyAndIsConsumed()
        {
            var enemy = Sim.Dummy(Team.Enemy, new Vector2(5, 0), 10); var p = Shot(Team.Player, Vector2.zero, new Vector2(20, 0), 2f);
            Sim.Step(0.5f);
            Assert.AreEqual(8f, enemy.Get<Health>().Hp); Assert.IsFalse(p.E.Alive);
        }

        [Test] public void Shot_MissesWhenNotInThePath()
        {
            var enemy = Sim.Dummy(Team.Enemy, new Vector2(5, 3), 10); Shot(Team.Player, Vector2.zero, new Vector2(20, 0));
            Sim.Step(0.5f); Assert.AreEqual(10f, enemy.Get<Health>().Hp);
        }

        [Test] public void Shots_OnlyHitTheOpposingTeam()
        {
            var friend = Sim.Dummy(Team.Player, new Vector2(3, 0), 10); var foe = Sim.Dummy(Team.Enemy, new Vector2(6, 0), 10);
            Shot(Team.Player, Vector2.zero, new Vector2(20, 0)); Sim.Step(0.5f);
            Assert.AreEqual(10f, friend.Get<Health>().Hp); Assert.AreEqual(9f, foe.Get<Health>().Hp);
        }

        [Test] public void EnemyShot_HitsThePlayerNotOtherEnemies()
        {
            var ally = Sim.Dummy(Team.Enemy, new Vector2(2, 0), 10); var player = Sim.Dummy(Team.Player, new Vector2(5, 0), 10);
            Shot(Team.Enemy, Vector2.zero, new Vector2(20, 0)); Sim.Step(0.5f);
            Assert.AreEqual(10f, ally.Get<Health>().Hp); Assert.AreEqual(9f, player.Get<Health>().Hp);
        }

        [Test] public void Pierce_PassesThroughExactlyThatManyEnemies()
        {
            var a = Sim.Dummy(Team.Enemy, new Vector2(4, 0), 10); var b = Sim.Dummy(Team.Enemy, new Vector2(6, 0), 10); var c = Sim.Dummy(Team.Enemy, new Vector2(8, 0), 10);
            var p = Shot(Team.Player, Vector2.zero, new Vector2(20, 0)); p.Pierce = 1; Sim.Step(1f);
            Assert.AreEqual(9f, a.Get<Health>().Hp); Assert.AreEqual(9f, b.Get<Health>().Hp); Assert.AreEqual(10f, c.Get<Health>().Hp, "stopped at the second");
            Assert.IsFalse(p.E.Alive);
        }

        [Test] public void Pierce_NeverHitsTheSameEnemyTwice()
        {
            var a = Sim.Dummy(Team.Enemy, new Vector2(4, 0), 10, 1.5f); var p = Shot(Team.Player, Vector2.zero, new Vector2(8, 0)); p.Pierce = 3; Sim.Step(1f);
            Assert.AreEqual(9f, a.Get<Health>().Hp);
        }

        [Test] public void Gravity_BendsTheShotDownward()
        {
            var p = Shot(Team.Player, Vector2.zero, new Vector2(10, 0)); p.Gravity = 10f; p.Life = 5f; Sim.Step(1f);
            Assert.Less(p.E.Pos.y, -4f);
        }

        [Test] public void Shot_ExpiresAfterItsLifetime() { var p = Shot(Team.Player, Vector2.zero, new Vector2(0.1f, 0)); p.Life = 0.3f; Sim.Step(0.5f); Assert.IsFalse(p.E.Alive); }

        [Test] public void Shot_DespawnsWhenItLeavesTheArena()
        {
            var p = Shot(Team.Player, new Vector2(Arena.HalfW, 0), new Vector2(30, 0)); Sim.Step(0.5f); Assert.IsFalse(p.E.Alive);
        }

        [Test] public void Homing_CurvesTowardAnEnemy()
        {
            Sim.Dummy(Team.Enemy, new Vector2(6, 4), 10); var p = Shot(Team.Player, Vector2.zero, new Vector2(10, 0)); p.Homing = 1f; p.Life = 5;
            Sim.Step(0.2f); Assert.Greater(p.Vel.y, 0.5f); Assert.AreEqual(10f, p.Vel.magnitude, 0.01f, "steering keeps speed");
        }

        [Test] public void Homing_IgnoresEnemyBullets()
        {
            var bullet = Shot(Team.Enemy, new Vector2(6, 4), Vector2.zero); var p = Shot(Team.Player, Vector2.zero, new Vector2(10, 0)); p.Homing = 1f;
            Sim.Step(0.2f); Assert.AreEqual(0f, p.Vel.y, 0.001f); Assert.IsTrue(bullet.E.Alive);
        }

        [Test] public void Burn_SetsTargetAblaze_AndKeepsDamagingIt()
        {
            var enemy = Sim.Dummy(Team.Enemy, new Vector2(4, 0), 100); var p = Shot(Team.Player, Vector2.zero, new Vector2(20, 0)); p.Burn = 2;
            Sim.Step(0.4f); float afterHit = enemy.Get<Health>().Hp;
            Assert.IsNotNull(enemy.Get<Burning>()); Sim.Step(2f);
            Assert.Less(enemy.Get<Health>().Hp, afterHit - 2f);
        }

        [Test] public void Burning_StopsAfterAWhile()
        {
            var enemy = Sim.Dummy(Team.Enemy, Vector2.zero, 1000); Burning.Ignite(enemy, 5f); Sim.Step(3.5f);
            float hp = enemy.Get<Health>().Hp; Sim.Step(1f); Assert.AreEqual(hp, enemy.Get<Health>().Hp, 0.001f);
        }

        [Test] public void Burning_CanKill_AndKillIsCredited()
        {
            var kills = Sim.Events<EntityKilled>(); var enemy = Sim.Dummy(Team.Enemy, Vector2.zero, 3); Burning.Ignite(enemy, 5f); Sim.Step(1f);
            Assert.IsFalse(enemy.Alive); Assert.AreEqual(1, kills.Count);
        }

        [Test] public void Boss_HitboxIsABox_AndUntargetableBossesIgnoreShots()
        {
            var boss = Sim.Dummy(Team.Enemy, new Vector2(8, 0), 100); boss.Half = new Vector2(2, 2); var h = boss.Get<Health>(); h.Targetable = false;
            var p = Shot(Team.Player, new Vector2(0, 1.8f), new Vector2(20, 0)); Sim.Step(0.7f);
            Assert.AreEqual(100f, h.Hp);   // passes straight through
            h.Targetable = true; var q = Shot(Team.Player, new Vector2(0, 1.8f), new Vector2(20, 0)); Sim.Step(0.7f);
            Assert.AreEqual(99f, h.Hp, "tall box is hit off-centre"); Assert.IsFalse(q.E.Alive);
        }

        [Test] public void Shots_DoNotPierceBosses()
        {
            var boss = Sim.Dummy(Team.Enemy, new Vector2(6, 0), 100); boss.Half = new Vector2(1, 1);
            var p = Shot(Team.Player, Vector2.zero, new Vector2(20, 0)); p.Pierce = 5; Sim.Step(0.7f);
            Assert.AreEqual(99f, boss.Get<Health>().Hp); Assert.IsFalse(p.E.Alive);
        }

        [Test] public void ColumnHazard_IsHarmlessUntilItsWarningEnds()
        {
            var player = Sim.Dummy(Team.Player, new Vector2(2, 0), 10); Run.Player = player;
            ColumnHazard.Spawn(2f, Color.cyan, 1.0f, 0.5f, 2f);
            Sim.Step(0.9f); Assert.AreEqual(10f, player.Get<Health>().Hp);
            Sim.Step(0.3f); Assert.Less(player.Get<Health>().Hp, 10f);
        }

        [Test] public void ColumnHazard_MissesAPlayerStandingElsewhere_AndEventuallyVanishes()
        {
            var player = Sim.Dummy(Team.Player, new Vector2(-8, 0), 10); Run.Player = player;
            var c = ColumnHazard.Spawn(5f, Color.cyan, 0.2f, 0.3f, 2f); Sim.Step(1f);
            Assert.AreEqual(10f, player.Get<Health>().Hp); Assert.IsFalse(c.E.Alive);
        }
    }

    public class ContactTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void RammingEnemy_HurtsThePlayer_AndItselfTakesDamage()
        {
            var p = Sim.Player(0); var enemy = Sim.Enemy("straight", p.Pos, 10);
            Sim.Frame();
            Assert.AreEqual(4f, p.Get<Health>().Hp); Assert.AreEqual(8f, enemy.Get<Health>().Hp);
        }

        [Test] public void Contact_HasACooldown_SoItDoesNotHitEveryFrame()
        {
            var p = Sim.Player(0); p.Get<Health>().Invuln = 0; var enemy = Sim.Enemy("straight", p.Pos, 100); Sim.Step(0.5f);
            Assert.AreEqual(98f, enemy.Get<Health>().Hp, "one ram in half a second");
        }

        [Test] public void RammingWhileInvulnerable_StillCostsTheEnemy()
        {
            var p = Sim.Player(0); p.Get<Health>().Invuln = 5f; var enemy = Sim.Enemy("straight", p.Pos, 10);
            Sim.Frame(); Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.Less(enemy.Get<Health>().Hp, 10f);
        }

        [Test] public void FlyingInBoss_CannotRamThePlayer()
        {
            var p = Sim.Player(0); var boss = BossFactory.Spawn(Sim.Era(0)); Sim.Frame(); boss.Pos = p.Pos;       // after OnStart, so it is still in its fly-in
            Sim.Step(0.3f); Assert.AreEqual(5f, p.Get<Health>().Hp, "boss targetable=" + boss.Get<Health>().Targetable + " bossPos=" + boss.Pos + " playerPos=" + p.Pos + " hostiles=" + string.Join(",", Sim.Of(Team.Enemy, "").Select(x => x.Kind)));
        }

        [Test] public void EnemyBullet_HurtsPlayer_AndPlayerInvulnerabilityFollows()
        {
            var p = Sim.Player(0); var ph = p.Get<Health>();
            Projectile.Spawn(Team.Enemy, p.Pos, Vector2.zero, Color.red, 0.5f); Sim.Frame();
            Assert.AreEqual(4f, ph.Hp); Assert.Greater(ph.Invuln, 1f);
            Projectile.Spawn(Team.Enemy, p.Pos, Vector2.zero, Color.red, 0.5f); Sim.Frame();
            Assert.AreEqual(4f, ph.Hp, "i-frames protect from the next hit");
        }

        [Test] public void PlayerDeath_DisablesPlayer_AndAnnouncesIt()
        {
            var died = Sim.Events<PlayerDied>(); var p = Sim.Player(0); Sim.Frame();
            p.Get<Health>().Damage(99);
            Assert.AreEqual(1, died.Count); Assert.IsFalse(Run.PlayerAlive); Assert.IsFalse(p.Enabled);
        }
    }

    public class RewardTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void KillingAnEnemy_PaysScoreAndShards()
        {
            var e = Sim.Enemy("straight", Vector2.zero, 1); int score = Run.Score, shards = Progress.Shards;
            e.Get<Health>().Damage(5);
            Assert.AreEqual(score + 100, Run.Score); Assert.AreEqual(shards + 10, Progress.Shards); Assert.AreEqual(10, Run.LevelShards);
        }

        [Test] public void BiggerEnemies_PayMore()
        {
            var tank = Sim.Enemy("tank", Vector2.zero, 1); int before = Run.Score; tank.Get<Health>().Damage(999);
            Assert.AreEqual(before + 450, Run.Score);
        }

        [Test] public void EnemiesRemovedWithoutBeingKilled_PayNothing()
        {
            var e = Sim.Enemy("straight", Vector2.zero, 5); int s = Run.Score; e.Despawn(); Assert.AreEqual(s, Run.Score);
        }

        [Test] public void SmallestPayout_IsOneShard() { Rewards.AddScore(5); Assert.AreEqual(1, Run.LevelShards); }

        [Test] public void Pickup_HealsPlayerAndPaysFifty()
        {
            var p = Sim.Player(0); var h = p.Get<Health>(); h.Damage(2); h.Invuln = 0;
            Pickup.Spawn(p.Pos); int s = Run.Score; Sim.Frame();
            Assert.AreEqual(4f, h.Hp); Assert.AreEqual(s + 50, Run.Score);
        }

        [Test] public void Pickup_DriftsAwayLeft_AndExpires()
        {
            Sim.Player(0); Pickup.Spawn(new Vector2(0, 5)); Sim.Step(8f);
            Assert.AreEqual(0, Sim.Of(Team.Neutral, "pickup").Count);
        }

        [Test] public void Magnet_PullsPickupsTowardThePlayer()
        {
            Sim.Own("e2_Magnet", 3); var p = Sim.Player(2); p.Pos = Vector2.zero; Pickup.Spawn(new Vector2(6, 0)); Sim.Step(0.3f);
            var pk = Sim.Of(Team.Neutral, "pickup"); Assert.IsTrue(pk.Count == 0 || pk[0].Pos.x < 5f, "pulled in or already collected");
        }
    }
}