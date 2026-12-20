using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>Data checks that run over ALL content, so a new era/enemy/upgrade that is half-finished fails loudly.</summary>
    public class ContentIntegrityTests
    {
        [OneTimeSetUp] public void Load() { Services.Clear(); Services.Register<ISaveStore>(new MemoryStore()); ContentLoader.LoadAll(); Progress.Reload(); }
        [OneTimeTearDown] public void Done() { Services.Clear(); Progress.Reload(); }

        static IEnumerable<EraDef> Eras() { return ContentDb.Eras; }

        // ------------------------------------------------------------ eras
        [Test] public void SevenErasInOrder()
        {
            Assert.AreEqual(7, ContentDb.Eras.Count);
            for (int i = 0; i < ContentDb.Eras.Count; i++) Assert.AreEqual(i, ContentDb.Eras[i].Index, ContentDb.Eras[i].Id);
        }

        [Test] public void EraIds_AreUniqueAndNamed()
        {
            Assert.AreEqual(ContentDb.Eras.Count, ContentDb.Eras.Select(e => e.Id).Distinct().Count());
            foreach (var e in Eras()) { Assert.IsNotEmpty(e.Name, e.Id); Assert.IsNotEmpty(e.Subtitle, e.Id); Assert.IsNotEmpty(e.Vehicle, e.Id); Assert.IsNotEmpty(e.Weapon, e.Id); }
        }

        [Test] public void EveryEra_HasFourLevels_TheLastBeingTheBoss() { foreach (var e in Eras()) Assert.AreEqual(4, e.Levels, e.Id); Assert.AreEqual(28, ContentDb.TotalLevels); }

        [Test] public void EveryEra_HasModelsScenerySkyAndShot()
        {
            foreach (var e in Eras())
            {
                Assert.IsNotNull(e.PlayerModel, e.Id + " player model"); Assert.IsNotNull(e.EnemyModel, e.Id + " enemy model");
                Assert.IsNotNull(e.Scenery, e.Id + " scenery"); Assert.Greater(e.Scenery.Layers.Count, 0, e.Id + " scenery layers");
                Assert.IsNotNull(e.Shot, e.Id); Assert.Greater(e.Shot.Speed, 0, e.Id); Assert.Greater(e.Shot.Size, 0, e.Id);
                Assert.AreEqual(1f, e.SkyTop.a, e.Id); Assert.AreEqual(1f, e.SkyBottom.a, e.Id);
            }
        }

        [Test] public void EveryEra_HasSensibleTuning()
        {
            foreach (var e in Eras())
            {
                Assert.Greater(e.MoveSpeed, 0, e.Id); Assert.Greater(e.FireInterval, 0.05f, e.Id); Assert.Greater(e.ScrollSpeed, 0, e.Id);
                Assert.GreaterOrEqual(e.BaseShots, 1, e.Id); Assert.Greater(e.PlayerRadius, 0, e.Id);
            }
        }

        [Test] public void FlightModes_HaveTheirRequiredNumbers()
        {
            foreach (var e in Eras())
            {
                if (e.Flight == FlightMode.Flap) { Assert.Greater(e.Gravity, 0, e.Id); Assert.Greater(e.FlapImpulse, 0, e.Id); }
                if (e.Flight == FlightMode.Glide) { Assert.Greater(e.Gravity, 0, e.Id); Assert.Greater(e.LiftAccel, e.Gravity, e.Id + ": must be able to out-lift gravity"); }
            }
        }

        [Test] public void EraProgression_GetsFasterAndHitsHarder()
        {
            for (int i = 1; i < ContentDb.Eras.Count; i++)
            {
                Assert.GreaterOrEqual(ContentDb.Eras[i].MoveSpeed, ContentDb.Eras[i - 1].MoveSpeed, "move speed " + i);
                Assert.GreaterOrEqual(PlayerWeapon.Dps(ContentDb.Eras[i]), PlayerWeapon.Dps(ContentDb.Eras[i - 1]), "dps " + i);
            }
        }

        [Test] public void OnlySpaceErasHaveNoGround()
        {
            for (int i = 0; i < ContentDb.Eras.Count; i++) Assert.AreEqual(i < 5, ContentDb.Eras[i].HasGround, ContentDb.Eras[i].Id);
        }

        [Test] public void GlobalIndex_RoundTrips()
        {
            int g = 0;
            for (int e = 0; e < ContentDb.Eras.Count; e++)
                for (int l = 0; l < ContentDb.Eras[e].Levels; l++, g++)
                {
                    Assert.AreEqual(g, ContentDb.GlobalIndex(e, l)); Assert.AreEqual(e, ContentDb.EraOfGlobal(g));
                }
            Assert.AreEqual(ContentDb.TotalLevels, g);
        }

        [Test] public void Era_Lookup_ClampsOutOfRange() { Assert.AreEqual(0, ContentDb.Era(-5).Index); Assert.AreEqual(6, ContentDb.Era(99).Index); }

        [Test] public void LoadAll_IsRepeatable()
        {
            int eras = ContentDb.Eras.Count, enemies = ContentDb.Enemies.Count, ups = ContentDb.Upgrades.Count, bosses = ContentDb.Bosses.Count;
            ContentLoader.LoadAll();
            Assert.AreEqual(eras, ContentDb.Eras.Count); Assert.AreEqual(enemies, ContentDb.Enemies.Count);
            Assert.AreEqual(ups, ContentDb.Upgrades.Count); Assert.AreEqual(bosses, ContentDb.Bosses.Count);
        }

        // ------------------------------------------------------------ bosses
        [Test] public void EveryEra_HasItsOwnBoss()
        {
            Assert.AreEqual(ContentDb.Eras.Count, ContentDb.Bosses.Count);
            Assert.AreEqual(ContentDb.Eras.Count, ContentDb.Eras.Select(e => e.BossId).Distinct().Count(), "bosses must be unique per era");
            foreach (var e in Eras()) { Assert.DoesNotThrow(() => ContentDb.Bosses.Get(e.BossId), e.Id); Assert.IsNotEmpty(e.BossName, e.Id); }
        }

        [Test] public void EveryBoss_HasModelHitboxAndPatterns()
        {
            foreach (var b in ContentDb.Bosses.All)
            {
                Assert.IsNotNull(b.Model, b.Id); Assert.Greater(b.Half.x, 0, b.Id); Assert.Greater(b.Half.y, 0, b.Id);
                var p = b.Patterns(); Assert.GreaterOrEqual(p.Count, 3, b.Id + " should have a few attacks");
                CollectionAssert.AllItemsAreNotNull(p); Assert.AreEqual(p.Count, p.Select(x => x.GetType()).Distinct().Count(), b.Id + " lists a pattern twice");
            }
        }

        [Test] public void BossPatterns_AreFreshInstancesEachCall()
        {
            var b = ContentDb.Bosses.All[0];
            Assert.AreNotSame(b.Patterns()[0], b.Patterns()[0]);
        }

        // ------------------------------------------------------------ enemies
        [Test] public void EnemyCatalogue_HasTheTenTypes()
        {
            var expected = new[] { "straight", "wave", "swarm", "dive", "bomber", "shooter", "charger", "zigzag", "tank", "splitter" };
            CollectionAssert.AreEquivalent(expected, ContentDb.Enemies.All.Select(e => e.Id).ToArray());
        }

        [Test] public void EveryEnemy_IsFullyDefined()
        {
            foreach (var d in ContentDb.Enemies.All)
            {
                Assert.IsNotNull(d.Compose, d.Id); Assert.IsNotNull(d.Formation, d.Id);
                Assert.Greater(d.Size, 0, d.Id); Assert.Greater(d.HpMul, 0, d.Id); Assert.Greater(d.Score, 0, d.Id); Assert.Greater(d.Weight, 0, d.Id);
            }
        }

        [Test] public void EveryEnemy_FormationsProduceOffscreenSpawnsAtEveryTier()
        {
            foreach (var d in ContentDb.Enemies.All)
                for (int tier = 0; tier <= 40; tier++)
                {
                    var w = new WaveCtx { Tier = tier, X = 15f, Y = 0f, Lo = -4f, Hi = 5.7f };
                    var pos = d.Formation(w).ToList();
                    Assert.GreaterOrEqual(pos.Count, 1, d.Id + " tier " + tier);
                    foreach (var p in pos) Assert.GreaterOrEqual(p.x, w.X, d.Id + " must spawn off the right edge");
                }
        }

        [Test] public void EnemyDifficulty_RampsUpWithTier()
        {
            int Count(string id, int tier) { return ContentDb.Enemies.Get(id).Formation(new WaveCtx { Tier = tier, X = 15, Y = 0, Lo = -4, Hi = 5 }).Count(); }
            Assert.Greater(Count("straight", 12), Count("straight", 0));
            Assert.Greater(Count("swarm", 12), Count("swarm", 0));
            Assert.Greater(Count("tank", 9), Count("tank", 4));
        }

        [Test] public void SomeEnemies_AreAvailableFromTheVeryFirstLevel()
        {
            Assert.IsTrue(ContentDb.Enemies.All.Any(d => d.MinTier == 0), "tier 0 needs at least one enemy type");
            Assert.AreEqual(0, ContentDb.Enemies.Get("straight").MinTier);
        }

        [Test] public void EnemiesReferencedByOthers_Exist()
        {
            Assert.DoesNotThrow(() => ContentDb.Enemies.Get("swarm"), "Splitter spawns swarms");
            Assert.DoesNotThrow(() => ContentDb.Enemies.Get("dive"), "boss minions are divers");
        }

        [Test] public void EnemyHp_GrowsWithEraAndLevel()
        {
            float Hp(int era, int lvl) { Run.BeginLevel(ContentDb.Era(era), lvl); return Difficulty.EnemyHp(); }
            Assert.AreEqual(2f, Hp(0, 0));
            Assert.Greater(Hp(0, 3), Hp(0, 0)); Assert.Greater(Hp(1, 0), Hp(0, 0)); Assert.Greater(Hp(6, 3), Hp(3, 3));
        }

        // ------------------------------------------------------------ upgrades
        [Test] public void FourGeneralUpgrades_AndSixPerEra()
        {
            Assert.AreEqual(4, ContentDb.GeneralUpgrades().Count);
            foreach (var e in Eras()) Assert.AreEqual(6, ContentDb.UpgradesFor(e.Index).Count, e.Id);
        }

        [Test] public void EveryUpgrade_IsWellFormed()
        {
            foreach (var u in ContentDb.Upgrades.All)
            {
                Assert.IsNotEmpty(u.Name, u.Id); Assert.IsNotEmpty(u.Desc, u.Id); Assert.IsNotNull(u.Mech, u.Id); Assert.IsNotNull(u.Mech.Apply, u.Id);
                Assert.Greater(u.Max, 0, u.Id); Assert.Greater(u.BaseCost, 0, u.Id); Assert.Greater(u.Growth, 1f, u.Id);
                Assert.IsTrue(u.EraIndex >= -1 && u.EraIndex < ContentDb.Eras.Count, u.Id);
            }
        }

        [Test] public void EraUpgrades_NeverRepeatAMechanicWithinOneEra()
        {
            foreach (var e in Eras())
            {
                var ms = ContentDb.UpgradesFor(e.Index).Select(u => u.Mech).ToList();
                Assert.AreEqual(ms.Count, ms.Distinct().Count(), e.Id);
            }
        }

        [Test] public void EachEra_OffersAMixOfAbilitiesNotJustStats()
        {
            foreach (var e in Eras()) Assert.GreaterOrEqual(ContentDb.UpgradesFor(e.Index).Count(u => !u.Passive), 4, e.Id);
        }

        [Test] public void GeneralUpgrades_ArePassive_AbilitiesStartLocked()
        {
            foreach (var u in ContentDb.GeneralUpgrades()) Assert.IsTrue(u.Passive, u.Id);
            Assert.IsFalse(ContentDb.Upgrades.Get("e0_Shield").Passive);
            Assert.IsTrue(ContentDb.Upgrades.Get("e0_Wings").Passive);
        }

        [Test] public void LaterEras_CostMore() { Assert.Greater(ContentDb.Upgrades.Get("e6_Burn").BaseCost, ContentDb.Upgrades.Get("e0_Burn").BaseCost); }

        // The save format depends on these ids. Changing one silently wipes that upgrade from existing saves.
        [Test] public void SaveKeys_AreStable()
        {
            var ids = ContentDb.Upgrades.All.Select(u => u.Id).ToArray();
            string[] mustExist = { "g_Power", "g_FireRate", "g_Hull", "g_Agility", "e0_Wings", "e0_Multi", "e0_Pierce", "e0_Burn", "e0_Shield", "e0_Bomb",
                "e1_Dash", "e2_Revive", "e2_Drone", "e2_Magnet", "e4_Homing", "e5_Dash", "e6_Revive" };
            foreach (var id in mustExist) CollectionAssert.Contains(ids, id);
        }

        // ------------------------------------------------------------ module order
        [Test] public void ContentModules_HaveUniqueOrders_AndErasRegisterInTheirOrder()
        {
            var types = System.AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "SkyAges.Content")
                .SelectMany(a => a.GetTypes()).Where(t => typeof(IContentModule).IsAssignableFrom(t) && !t.IsAbstract).ToList();
            Assert.AreEqual(9, types.Count, "enemy catalogue + general upgrades + 7 eras");
            var orders = types.Select(t => ((IContentModule)System.Activator.CreateInstance(t)).Order).ToList();
            Assert.AreEqual(orders.Count, orders.Distinct().Count(), "two content modules share an Order");
        }
    
        // ---------------- boss fight styles
        [Test] public void EveryBoss_HasAUsableLeadTime()
        {
            foreach (var b in ContentDb.Bosses.All) Assert.GreaterOrEqual(b.LeadTime, 5f, b.Id);
        }

        [Test] public void OnlyTheThunderbirdJetAndSpaceBosses_UseCustomFightStyles()
        {
            foreach (var era in ContentDb.Eras)
            {
                var def = ContentDb.Bosses.Get(era.BossId);
                bool special = era.Index == 0 || era.Index == 4 || era.Index == 5;
                Assert.AreEqual(special, def.Stage != null, era.Id);
                if (def.Stage != null) Assert.IsNotNull(def.Stage(), era.Id);
            }
            Assert.IsInstanceOf<ChaseStage>(ContentDb.Bosses.Get("phantom").Stage());
            Assert.IsInstanceOf<OrbitStage>(ContentDb.Bosses.Get("bastion").Stage());
        }

        [Test] public void ChaseBoss_HasBothFleeingAndPursuitAttacks()
        {
            var patterns = ContentDb.Bosses.Get("phantom").Patterns();
            Assert.GreaterOrEqual(patterns.Count(p => p is IPursuitPattern), 1, "something to do while behind you");
            Assert.GreaterOrEqual(patterns.Count(p => !(p is IPursuitPattern)), 2, "something to do while fleeing");
        }

        [Test] public void OrbitBoss_UsesOnlyCentreBasedAttacks()
        {
            foreach (var p in ContentDb.Bosses.Get("bastion").Patterns())
                Assert.IsTrue(p is OrbitSpiralPattern || p is OrbitGapRingPattern || p is OrbitFanPattern, p.GetType().Name + " assumes a side-on arena");
        }

        [Test] public void ArenaRing_LeavesRoomToFlyAndClearsTheStation()
        {
            var half = ContentDb.Bosses.Get("bastion").Half * ModelScale.Boss;
            Assert.Greater(Arena.OrbitMin, half.magnitude + 0.5f, "the ring starts outside the station's corners");
            Assert.LessOrEqual(Arena.OrbitMax, 12.9f - 1.1f - 3f, "and fits the screen");
            Assert.Greater(Arena.OrbitMin, Arena.OrbitPointBlank - 1.5f, "close quarters are inside the point-defence range"); Assert.Less(Arena.OrbitPointBlank, Arena.OrbitPar, "and par damage is safe");
            Assert.GreaterOrEqual(Arena.OrbitMax - Arena.OrbitMin, 4f, "wide enough to choose your distance");
        }
    }
}