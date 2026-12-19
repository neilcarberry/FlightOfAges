using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class HealthTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        class BlockAll : IDamageFilter { public bool Filter(ref DamageInfo d) { return false; } }
        class Halve : IDamageFilter { public bool Filter(ref DamageInfo d) { d.Amount *= 0.5f; return true; } }

        [Test] public void Damage_ReducesHp()
        {
            var e = Sim.Dummy(Team.Enemy, Vector2.zero, 10); var h = e.Get<Health>();
            Assert.IsTrue(h.Damage(3)); Assert.AreEqual(7f, h.Hp); Assert.AreEqual(0.7f, h.Fraction, 1e-4f);
        }

        [Test] public void Death_DespawnsAndAnnouncesTheKiller()
        {
            var kills = Sim.Events<EntityKilled>();
            var victim = Sim.Dummy(Team.Enemy, Vector2.zero, 2); var killer = Sim.Dummy(Team.Player, Vector2.one);
            victim.Get<Health>().Damage(5, killer);
            Assert.IsFalse(victim.Alive); Assert.AreEqual(1, kills.Count); Assert.AreSame(victim, kills[0].Victim); Assert.AreSame(killer, kills[0].Killer);
        }

        [Test] public void Events_DamagedAndDied_Fire()
        {
            var e = Sim.Dummy(Team.Enemy, Vector2.zero, 2); var h = e.Get<Health>(); int hurt = 0, died = 0;
            h.Damaged += (x, d) => hurt++; h.Died += (x, d) => died++;
            h.Damage(1); Assert.AreEqual(1, hurt); Assert.AreEqual(0, died);
            h.Damage(1); Assert.AreEqual(2, hurt); Assert.AreEqual(1, died);
        }

        [Test] public void DeadEntity_CannotBeKilledTwice()
        {
            var kills = Sim.Events<EntityKilled>(); var e = Sim.Dummy(Team.Enemy, Vector2.zero, 1); var h = e.Get<Health>();
            h.Damage(1); Assert.IsFalse(h.Damage(1)); Assert.AreEqual(1, kills.Count);
        }

        [Test] public void Invulnerability_BlocksNormalHits_ButNotDirectDamage()
        {
            var h = Sim.Dummy(Team.Enemy, Vector2.zero, 10).Get<Health>(); h.Invuln = 1f;
            Assert.IsFalse(h.Damage(1)); Assert.AreEqual(10f, h.Hp);
            Assert.IsTrue(h.Damage(1, null, true)); Assert.AreEqual(9f, h.Hp);
        }

        [Test] public void Invulnerability_TicksDown() { var e = Sim.Dummy(Team.Enemy, Vector2.zero); var h = e.Get<Health>(); h.Invuln = 0.5f; Sim.Step(0.6f); Assert.LessOrEqual(h.Invuln, 0f); Assert.IsTrue(h.Damage(1)); }

        [Test] public void Untargetable_IgnoresEverything_EvenDirectDamage()
        {
            var h = Sim.Dummy(Team.Enemy, Vector2.zero).Get<Health>(); h.Targetable = false;
            Assert.IsFalse(h.Damage(1, null, true)); Assert.AreEqual(10f, h.Hp);
        }

        [Test] public void Filter_CanCancelTheHit_ButDirectDamageSkipsFilters()
        {
            var h = Sim.Dummy(Team.Enemy, Vector2.zero).Get<Health>(); h.Filters.Add(new BlockAll());
            Assert.IsFalse(h.Damage(4)); Assert.AreEqual(10f, h.Hp);
            Assert.IsTrue(h.Damage(4, null, true)); Assert.AreEqual(6f, h.Hp);
        }

        [Test] public void Filter_CanReduceTheDamage() { var h = Sim.Dummy(Team.Enemy, Vector2.zero).Get<Health>(); h.Filters.Add(new Halve()); h.Damage(4); Assert.AreEqual(8f, h.Hp); }

        [Test] public void DeathInterceptor_CanCancelDeath_AndNoKillIsAnnounced()
        {
            var kills = Sim.Events<EntityKilled>();
            var e = Sim.Dummy(Team.Enemy, Vector2.zero, 3); var h = e.Get<Health>();
            h.DeathInterceptors.Add(x => { x.Hp = 2; return true; });
            h.Damage(10);
            Assert.IsTrue(e.Alive); Assert.AreEqual(2f, h.Hp); Assert.AreEqual(0, kills.Count);
        }

        [Test] public void DespawnOnDeathFalse_KeepsTheEntityButMarksItDead()
        {
            var e = Sim.Dummy(Team.Enemy, Vector2.zero, 1); var h = e.Get<Health>(); h.DespawnOnDeath = false;
            h.Damage(1); Assert.IsTrue(e.Alive); Assert.IsFalse(h.Alive);
        }

        [Test] public void Heal_ClampsToMax() { var h = Sim.Dummy(Team.Enemy, Vector2.zero, 10).Get<Health>(); h.Damage(3); h.Heal(100); Assert.AreEqual(10f, h.Hp); }
    }
}