using NUnit.Framework;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>The stat-changing mechanics (abilities that need a player entity are covered in PlayMode).</summary>
    public class MechanicsTests
    {
        GameObject go; PlayerStats stats; UpgradeCtx ctx;

        [SetUp] public void SetUp() { go = new GameObject("stats"); stats = go.AddComponent<PlayerStats>(); ctx = new UpgradeCtx { Stats = stats }; }
        [TearDown] public void TearDown() { Object.DestroyImmediate(go); }

        [Test] public void Power_AddsQuarterDamagePerLevel() { Mechanics.Power.Apply(ctx, 4); Assert.AreEqual(2f, stats.Damage, 1e-4f); }
        [Test] public void FireRate_ShortensDelayByEightPercentPerLevel() { Mechanics.FireRate.Apply(ctx, 2); Assert.AreEqual(0.92f * 0.92f, stats.FireDelay, 1e-4f); }
        [Test] public void Hull_AddsHealth() { Mechanics.Hull.Apply(ctx, 3); Assert.AreEqual(8, stats.MaxHp); }
        [Test] public void Agility_AddsSixPercentSpeedPerLevel() { Mechanics.Agility.Apply(ctx, 5); Assert.AreEqual(1.3f, stats.SpeedMul, 1e-4f); }

        [Test] public void Wings_ReduceFallAndAddLift()
        {
            Mechanics.Wings.Apply(ctx, 8);
            Assert.Less(stats.GravityMul, 0.6f); Assert.Less(stats.FallCap, 0.6f); Assert.AreEqual(1.4f, stats.LiftMul, 1e-4f);
        }

        [Test] public void OffenceMechanics_SetTheirCounters()
        {
            Mechanics.Multi.Apply(ctx, 2); Mechanics.Pierce.Apply(ctx, 1); Mechanics.Burn.Apply(ctx, 3); Mechanics.Homing.Apply(ctx, 2); Mechanics.Magnet.Apply(ctx, 3);
            Assert.AreEqual(2, stats.ExtraShots); Assert.AreEqual(1, stats.Pierce); Assert.AreEqual(3, stats.Burn); Assert.AreEqual(2, stats.Homing); Assert.AreEqual(3, stats.Magnet);
        }

        [Test] public void Applying_IsAdditiveAcrossMechanics()
        {
            Mechanics.Power.Apply(ctx, 2); Mechanics.Power.Apply(ctx, 2);
            Assert.AreEqual(2f, stats.Damage, 1e-4f);
        }

        [Test] public void PowerFactor_GrowsWithDamageRateAndShots()
        {
            float basePf = stats.PowerFactor;
            Mechanics.Power.Apply(ctx, 4); Assert.Greater(stats.PowerFactor, basePf);
            float afterPower = stats.PowerFactor; Mechanics.Multi.Apply(ctx, 2); Assert.Greater(stats.PowerFactor, afterPower);
            float afterMulti = stats.PowerFactor; Mechanics.FireRate.Apply(ctx, 3); Assert.Greater(stats.PowerFactor, afterMulti);
        }

        [Test] public void Add_BuildsEraUpgradeWithEraScaledCost()
        {
            Core_Reset();
            var a = Mechanics.Add(0, Mechanics.Burn, "A", "flavour"); var b = Mechanics.Add(4, Mechanics.Burn, "B", "");
            Assert.AreEqual("e0_Burn", a.Id); Assert.AreEqual("e4_Burn", b.Id);
            Assert.Greater(b.BaseCost, a.BaseCost);
            StringAssert.StartsWith("flavour", a.Desc); StringAssert.Contains(Mechanics.Burn.Effect, a.Desc);
            Core_Reset();
        }

        static void Core_Reset() { ContentDb.Reset(); }
    }
}