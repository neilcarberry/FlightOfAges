using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>A self-contained chunk of game content (an era, a set of enemies...). Drop a class in, it registers itself.</summary>
    public interface IContentModule
    {
        /// <summary>Modules register in ascending order; era order is the order eras register in.</summary>
        int Order { get; }
        void Register();
    }

    /// <summary>All definitions in the game. Filled at startup by <see cref="ContentLoader"/>.</summary>
    public static class ContentDb
    {
        public static readonly Registry<EraDef> EraIds = new Registry<EraDef>();
        public static readonly Registry<EnemyDef> Enemies = new Registry<EnemyDef>();
        public static readonly Registry<BossDef> Bosses = new Registry<BossDef>();
        public static readonly Registry<UpgradeDef> Upgrades = new Registry<UpgradeDef>();

        public static IReadOnlyList<EraDef> Eras { get { return EraIds.All; } }

        public static EraDef AddEra(EraDef e) { e.Index = EraIds.Count; return EraIds.Add(e); }
        public static EraDef Era(int index) { return EraIds.All[Mathf.Clamp(index, 0, EraIds.Count - 1)]; }

        public static int TotalLevels { get { int n = 0; foreach (var e in Eras) n += e.Levels; return n; } }
        public static int GlobalIndex(int era, int level) { int n = 0; for (int i = 0; i < era; i++) n += Eras[i].Levels; return n + level; }
        public static int EraOfGlobal(int global) { int n = 0; for (int i = 0; i < Eras.Count; i++) { n += Eras[i].Levels; if (global < n) return i; } return Eras.Count - 1; }

        public static List<UpgradeDef> UpgradesFor(int eraIndex) { return Upgrades.All.Where(u => u.EraIndex == eraIndex).ToList(); }
        public static List<UpgradeDef> GeneralUpgrades() { return Upgrades.All.Where(u => u.General).ToList(); }
        public static UpgradeDef FindUpgrade(Mechanic m, int eraIndex)
        {
            return Upgrades.All.FirstOrDefault(u => u.Mech == m && (u.General || u.EraIndex == eraIndex));
        }

        public static void Reset() { EraIds.Clear(); Enemies.Clear(); Bosses.Clear(); Upgrades.Clear(); }
    }

    /// <summary>Finds every IContentModule in every SkyAges assembly and registers it.</summary>
    public static class ContentLoader
    {
        public static void LoadAll()
        {
            ContentDb.Reset();
            var modules = new List<IContentModule>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string n = asm.GetName().Name;
                if (!n.StartsWith("SkyAges") && n != "Assembly-CSharp") continue;
                Type[] types; try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                    if (typeof(IContentModule).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface && t.GetConstructor(Type.EmptyTypes) != null)
                        modules.Add((IContentModule)Activator.CreateInstance(t));
            }
            foreach (var m in modules.OrderBy(m => m.Order)) m.Register();
            Debug.Log("[Content] " + modules.Count + " modules, " + ContentDb.Eras.Count + " eras, " + ContentDb.Enemies.Count + " enemy types, "
                      + ContentDb.Bosses.Count + " bosses, " + ContentDb.Upgrades.Count + " upgrades");
        }
    }
}