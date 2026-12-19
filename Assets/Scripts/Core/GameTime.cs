using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// One place that knows whether the simulation is running.
    ///   Paused : gameplay is not simulating (menus, hub, level-complete, pause...).
    ///   Frozen : a hard pause (Esc) - even cosmetic effects and scenery stop.
    /// Components never check game state themselves; they just receive dt from the World.
    /// </summary>
    public static class GameTime
    {
        public static bool Paused, Frozen;
        public static float Elapsed;
        /// <summary>Simulation delta: zero whenever gameplay is not running.</summary>
        public static float Delta { get { return Paused ? 0f : Time.deltaTime; } }
        /// <summary>Delta for cosmetic things (debris, scenery) that keep going except during a hard pause.</summary>
        public static float CosmeticDelta { get { return Frozen ? 0f : Time.deltaTime; } }
    }
}