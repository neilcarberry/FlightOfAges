using System;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// The library of upgrade effects. A mechanic knows its max level, cost curve and what it does to the player;
    /// era upgrades are themed instances of these (see Content/Eras). New ability = new component + a line here.
    /// </summary>
    public static class Mechanics
    {
        static Mechanic M(string id, int max, int cost, float growth, string effect, Action<UpgradeCtx, int> apply, bool passive = false)
        {
            return new Mechanic { Id = id, Max = max, BaseCost = cost, Growth = growth, Effect = effect, Apply = apply, Passive = passive };
        }

        // ---------------- general stats ----------------
        public static readonly Mechanic Power    = M("power", 10, 60, 1.4f, "+25% damage per level", (c, l) => c.Stats.Damage += 0.25f * l);
        public static readonly Mechanic FireRate = M("firerate", 8, 70, 1.4f, "8% faster shooting per level", (c, l) => c.Stats.FireDelay *= Mathf.Pow(0.92f, l));
        public static readonly Mechanic Hull     = M("hull", 5, 120, 1.6f, "+1 max health per level", (c, l) => c.Stats.MaxHp += l);
        public static readonly Mechanic Agility  = M("agility", 5, 60, 1.4f, "+6% movement speed per level", (c, l) => c.Stats.SpeedMul += 0.06f * l);

        // ---------------- era mechanics ----------------
        public static readonly Mechanic Wings = M("wings", 8, 50, 1.35f, "Slower falling and stronger lift",
            (c, l) => { c.Stats.GravityMul *= Mathf.Pow(0.93f, l); c.Stats.LiftMul += 0.05f * l; c.Stats.FallCap *= Mathf.Pow(0.93f, l); }, passive: true);
        public static readonly Mechanic Multi  = M("multi", 3, 250, 1.8f, "+1 extra projectile per level", (c, l) => c.Stats.ExtraShots += l);
        public static readonly Mechanic Pierce = M("pierce", 2, 300, 2f, "Shots pass through +1 enemy per level", (c, l) => c.Stats.Pierce += l);
        public static readonly Mechanic Burn   = M("burn", 4, 220, 1.7f, "Hits set enemies ablaze: damage over time", (c, l) => c.Stats.Burn += l);
        public static readonly Mechanic Homing = M("homing", 3, 300, 1.8f, "Shots curve toward enemies", (c, l) => c.Stats.Homing += l);
        public static readonly Mechanic Magnet = M("magnet", 3, 150, 1.6f, "Pulls in repair pickups; more of them drop", (c, l) => c.Stats.Magnet += l);
        public static readonly Mechanic Shield = M("shield", 3, 280, 1.8f, "Blocks one hit, then recharges (16s / 14s / 12s)", (c, l) => { var a = c.Player.Add<ShieldAbility>(); a.Level = l; a.Label = c.Def.Name.ToUpper(); });
        public static readonly Mechanic Dash   = M("dash", 3, 260, 1.8f, "[Shift / K] Invulnerable burst that rams enemies (cooldown 4.2s / 3.4s / 2.6s)", (c, l) => { var a = c.Player.Add<DashAbility>(); a.Level = l; a.Label = c.Def.Name.ToUpper(); });
        public static readonly Mechanic Bomb   = M("bomb", 3, 350, 1.8f, "[E / right-click] Clears bullets and blasts the screen. Charges: 1 / 2 / 3", (c, l) => { var a = c.Player.Add<BombAbility>(); a.Level = l; a.Label = c.Def.Name.ToUpper(); });
        public static readonly Mechanic Drone  = M("drone", 2, 320, 2f, "+1 helper that fires beside you", (c, l) => { var a = c.Player.Add<DroneAbility>(); a.Level = l; });
        public static readonly Mechanic Revive = M("revive", 2, 400, 2.2f, "Come back once per charge with half health (charges = level)", (c, l) => { var a = c.Player.Add<ReviveAbility>(); a.Level = l; });

        /// <summary>Helper for content modules: define an upgrade from a mechanic.</summary>
        public static UpgradeDef Add(int eraIndex, Mechanic m, string name, string flavor)
        {
            var def = new UpgradeDef
            {
                Id = (eraIndex < 0 ? "g_" : "e" + eraIndex + "_") + char.ToUpper(m.Id[0]) + m.Id.Substring(1), Name = name, Mech = m, EraIndex = eraIndex,
                BaseCost = Mathf.RoundToInt(m.BaseCost * (eraIndex < 0 ? 1f : 1f + 0.25f * eraIndex)),
                Desc = (string.IsNullOrEmpty(flavor) ? "" : flavor + " ") + m.Effect
            };
            return ContentDb.Upgrades.Add(def);
        }
    }
}