using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Where saves go. The default is PlayerPrefs; swap the service for a file/cloud implementation if needed.</summary>
    public interface ISaveStore
    {
        int GetInt(string key, int fallback); void SetInt(string key, int value);
        string GetString(string key, string fallback); void SetString(string key, string value);
        void Delete(string key); void Flush();
    }

    public class PlayerPrefsStore : ISaveStore
    {
        public int GetInt(string k, int d) { return PlayerPrefs.GetInt(k, d); }
        public void SetInt(string k, int v) { PlayerPrefs.SetInt(k, v); }
        public string GetString(string k, string d) { return PlayerPrefs.GetString(k, d); }
        public void SetString(string k, string v) { PlayerPrefs.SetString(k, v); }
        public void Delete(string k) { PlayerPrefs.DeleteKey(k); }
        public void Flush() { PlayerPrefs.Save(); }
    }

    /// <summary>Non-persistent save: used by debug launches and tests.</summary>
    public class MemoryStore : ISaveStore
    {
        readonly Dictionary<string, object> d = new Dictionary<string, object>();
        public int GetInt(string k, int f) { object o; return d.TryGetValue(k, out o) ? (int)o : f; }
        public void SetInt(string k, int v) { d[k] = v; }
        public string GetString(string k, string f) { object o; return d.TryGetValue(k, out o) ? (string)o : f; }
        public void SetString(string k, string v) { d[k] = v; }
        public void Delete(string k) { d.Remove(k); }
        public void Flush() { }
    }

    /// <summary>Persistent progression: unlocked levels, Sky Shards and upgrade levels.</summary>
    public static class Progress
    {
        const string KeyUnlocked = "SkyAges.unlocked", KeyUpgrades = "SkyAges.up2", KeyShards = "SkyAges.shards";
        static readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        static int shards; static bool loaded;

        /// <summary>Forget cached values so the next access re-reads the save store.</summary>
        public static void Reload() { loaded = false; }

        static ISaveStore Store { get { return Services.Get<ISaveStore>(); } }

        static void Load()
        {
            if (loaded) return; loaded = true;
            levels.Clear();
            foreach (var part in Store.GetString(KeyUpgrades, "").Split(','))
            {
                var kv = part.Split(':'); int v;
                if (kv.Length == 2 && int.TryParse(kv[1], out v)) levels[kv[0]] = v;
            }
            shards = Store.GetInt(KeyShards, 0);
        }

        public static int Unlocked { get { Migrate(); return Store.GetInt(KeyUnlocked, 0); } set { if (value > Unlocked) Store.SetInt(KeyUnlocked, value); } }

        const string KeyLayout = "SkyAges.levelsPerEra";
        /// <summary>
        /// Saves count unlocked levels as one running number, so it depends on how many levels each era has. Saves from before
        /// eras were cut from 6 levels to the current count are converted: a cleared boss stays cleared, and normal levels
        /// reached carry over as far as the shorter era allows.
        /// </summary>
        static void Migrate()
        {
            int per = ContentDb.Eras.Count > 0 ? ContentDb.Eras[0].Levels : 0; if (per <= 0) return;
            int was = Store.GetInt(KeyLayout, 6); if (was == per) return;
            int u = Store.GetInt(KeyUnlocked, 0);
            if (u > 0)
            {
                int era = u / was, lvl = u % was;
                int converted = Mathf.Min(era * per + Mathf.Min(lvl, per - 1), ContentDb.TotalLevels);
                Store.SetInt(KeyUnlocked, converted);
            }
            Store.SetInt(KeyLayout, per); Store.Flush();
        }
        public static void UnlockAll() { Migrate(); Store.SetInt(KeyUnlocked, ContentDb.TotalLevels); }

        public static int Shards { get { Load(); return shards; } set { Load(); shards = Mathf.Max(0, value); } }
        public static int Level(UpgradeDef d) { Load(); int v; return levels.TryGetValue(d.Id, out v) ? v : 0; }
        public static bool Maxed(UpgradeDef d) { return Level(d) >= d.Max; }
        public static int Cost(UpgradeDef d) { return Mathf.RoundToInt(d.BaseCost * Mathf.Pow(d.Growth, Level(d)) / 5f) * 5; }

        public static bool TryBuy(UpgradeDef d)
        {
            Load();
            if (Maxed(d) || shards < Cost(d)) return false;
            shards -= Cost(d); levels[d.Id] = Level(d) + 1; Save(); return true;
        }

        public static void MaxEverything() { Load(); foreach (var d in ContentDb.Upgrades.All) levels[d.Id] = d.Max; }

        public static void Save()
        {
            Load();
            var sb = new System.Text.StringBuilder();
            foreach (var kv in levels) { if (sb.Length > 0) sb.Append(','); sb.Append(kv.Key).Append(':').Append(kv.Value); }
            Store.SetString(KeyUpgrades, sb.ToString()); Store.SetInt(KeyShards, shards); Store.Flush();
        }

        public static void ResetAll()
        {
            Store.Delete(KeyUnlocked); Store.Delete(KeyUpgrades); Store.SetInt(KeyLayout, ContentDb.Eras.Count > 0 ? ContentDb.Eras[0].Levels : 6); Store.Delete("SkyAges.up"); Store.Delete(KeyShards);
            loaded = false; Load();
        }
    }
}