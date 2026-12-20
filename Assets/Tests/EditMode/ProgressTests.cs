using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;

namespace SkyAges.Tests
{
    public class ProgressTests
    {
        MemoryStore store;
        UpgradeDef power, wings0;

        [SetUp] public void SetUp()
        {
            Services.Clear(); store = new MemoryStore(); Services.Register<ISaveStore>(store);
            ContentLoader.LoadAll(); Progress.Reload();
            power = ContentDb.Upgrades.Get("g_Power"); wings0 = ContentDb.Upgrades.Get("e0_Wings");
        }
        [TearDown] public void TearDown() { Services.Clear(); Progress.Reload(); }

        [Test] public void NewSave_IsEmpty()
        {
            Assert.AreEqual(0, Progress.Shards); Assert.AreEqual(0, Progress.Unlocked); Assert.AreEqual(0, Progress.Level(power));
        }

        [Test] public void Cost_StartsAtBaseCost_AndGrowsWithLevel()
        {
            Assert.AreEqual(power.BaseCost, Progress.Cost(power));
            Progress.Shards = 100000; Progress.TryBuy(power);
            Assert.Greater(Progress.Cost(power), power.BaseCost);
        }

        [Test] public void Cost_IsRoundedToFive() { Progress.Shards = 100000; for (int i = 0; i < 5; i++) { Assert.AreEqual(0, Progress.Cost(power) % 5); Progress.TryBuy(power); } }

        [Test] public void TryBuy_SpendsShardsAndRaisesLevel()
        {
            Progress.Shards = 1000; int cost = Progress.Cost(power);
            Assert.IsTrue(Progress.TryBuy(power));
            Assert.AreEqual(1, Progress.Level(power)); Assert.AreEqual(1000 - cost, Progress.Shards);
        }

        [Test] public void TryBuy_FailsWhenTooPoor_AndChangesNothing()
        {
            Progress.Shards = Progress.Cost(power) - 1;
            Assert.IsFalse(Progress.TryBuy(power));
            Assert.AreEqual(0, Progress.Level(power)); Assert.AreEqual(Progress.Cost(power) - 1, Progress.Shards);
        }

        [Test] public void TryBuy_StopsAtMaxLevel()
        {
            Progress.Shards = 10000000;
            for (int i = 0; i < power.Max + 3; i++) Progress.TryBuy(power);
            Assert.AreEqual(power.Max, Progress.Level(power)); Assert.IsTrue(Progress.Maxed(power));
            int before = Progress.Shards; Assert.IsFalse(Progress.TryBuy(power)); Assert.AreEqual(before, Progress.Shards);
        }

        [Test] public void Shards_NeverGoNegative() { Progress.Shards = -50; Assert.AreEqual(0, Progress.Shards); }

        [Test] public void Save_ThenReload_RestoresEverything()
        {
            Progress.Shards = 500; Progress.TryBuy(power); Progress.TryBuy(wings0); int left = Progress.Shards; Progress.Save();
            Progress.Reload();
            Assert.AreEqual(1, Progress.Level(power)); Assert.AreEqual(1, Progress.Level(wings0)); Assert.AreEqual(left, Progress.Shards);
        }

        [Test] public void Unlocked_OnlyEverIncreases()
        {
            Progress.Unlocked = 5; Progress.Unlocked = 3;
            Assert.AreEqual(5, Progress.Unlocked);
        }

        [Test] public void UnlockAll_OpensEveryLevel() { Progress.UnlockAll(); Assert.AreEqual(ContentDb.TotalLevels, Progress.Unlocked); }

        [Test] public void MaxEverything_MaxesEveryUpgrade()
        {
            Progress.MaxEverything();
            foreach (var d in ContentDb.Upgrades.All) Assert.IsTrue(Progress.Maxed(d), d.Id);
        }

        [Test] public void ResetAll_WipesProgress()
        {
            Progress.Shards = 900; Progress.TryBuy(power); Progress.Unlocked = 9; Progress.Save();
            Progress.ResetAll();
            Assert.AreEqual(0, Progress.Level(power)); Assert.AreEqual(0, Progress.Shards); Assert.AreEqual(0, Progress.Unlocked);
        }

        // Saves from earlier versions of the game must keep working: these are the on-disk keys.
        [Test] public void LegacySave_IsReadCorrectly()
        {
            store.SetString("SkyAges.up2", "g_Power:3,g_FireRate:2,e0_Wings:4,e4_Homing:1"); store.SetInt("SkyAges.shards", 42);
            Progress.Reload();
            Assert.AreEqual(3, Progress.Level(ContentDb.Upgrades.Get("g_Power")));
            Assert.AreEqual(2, Progress.Level(ContentDb.Upgrades.Get("g_FireRate")));
            Assert.AreEqual(4, Progress.Level(ContentDb.Upgrades.Get("e0_Wings")));
            Assert.AreEqual(1, Progress.Level(ContentDb.Upgrades.Get("e4_Homing")));
            Assert.AreEqual(42, Progress.Shards);
        }

        // Saves from when eras had 6 levels count unlocked levels in sixes: they are converted once to the 4-level layout.
        [Test] public void SixLevelSave_IsConvertedToFourLevelEras()
        {
            store.SetInt("SkyAges.unlocked", 6 * 2 + 3);                         // era 3, level 4 reached
            Assert.AreEqual(4 * 2 + 3, Progress.Unlocked, "same era, as far in as the shorter era allows");
            Assert.AreEqual(4 * 2 + 3, Progress.Unlocked, "converted only once");
        }

        [Test] public void SixLevelSave_WithTheBossBeaten_OpensTheNextEra()
        {
            store.SetInt("SkyAges.unlocked", 6 * 3);                             // era 4 opened by beating era 3's boss
            Assert.AreEqual(4 * 3, Progress.Unlocked); Assert.AreEqual(3, ContentDb.EraOfGlobal(Progress.Unlocked));
        }

        [Test] public void NewSave_IsNotConverted()
        {
            Assert.AreEqual(0, Progress.Unlocked); Progress.Unlocked = 5; Assert.AreEqual(5, Progress.Unlocked);
        }

        [Test] public void CorruptSaveString_DoesNotThrow()
        {
            store.SetString("SkyAges.up2", "garbage,g_Power:x,:,,g_Hull:2"); Progress.Reload();
            Assert.DoesNotThrow(() => Progress.Level(power)); Assert.AreEqual(2, Progress.Level(ContentDb.Upgrades.Get("g_Hull")));
        }
    }
}