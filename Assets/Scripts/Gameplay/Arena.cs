using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>The visible play area in gameplay units (updated every frame from the camera by the game layer).</summary>
    public static class Arena
    {
        public const float CamDist = 22f;
        public static float HalfW = 12.9f, HalfH = 7.3f, Scroll = 3f;
        public static bool HasGround = true;

        // ---- boss-fight modes. Boss stages switch these on; Run.BeginLevel switches them off again.
        /// <summary>Top-down boss fight: the player circles a centre point, always facing it.</summary>
        public static bool Orbit;
        /// <summary>0 = normal side view, 1 = fully top-down (ramped by the stage for the transition).</summary>
        public static float OrbitBlend;
        public static readonly Vector2 OrbitCentre = Vector2.zero;
        public const float OrbitMin = 4.0f, OrbitMax = 8.5f;
        /// <summary>Flying close to the station hits harder (and is riskier); far away is safer but weaker. x1 at OrbitPar.</summary>
        public const float OrbitPar = 6.0f, OrbitCloseDamage = 2.0f, OrbitFarDamage = 0.6f, OrbitShipScale = 0.72f, OrbitPointBlank = 5.0f;
        public static float OrbitDamage(float r)
        {
            return r <= OrbitPar ? Mathf.Lerp(OrbitCloseDamage, 1f, Mathf.InverseLerp(OrbitMin, OrbitPar, r))
                                 : Mathf.Lerp(1f, OrbitFarDamage, Mathf.InverseLerp(OrbitPar, OrbitMax, r));
        }
        /// <summary>
        /// Straight-ahead trench run: the camera looks down the trench behind you, you fly in its cross-section
        /// (x = left/right, y = up/down) and everything else is further down the trench (Entity.Depth).
        /// </summary>
        public static bool Forward;
        public static float ForwardBlend;
        /// <summary>Half height and half width of the trench cross-section.</summary>
        public static float TrenchHalf, TrenchHalfW;
        /// <summary>The walls have finished closing in, so touching them hurts.</summary>
        public static bool TrenchLocked;
        /// <summary>A level-opening launch scene is playing: you are not in control yet.</summary>
        public static bool Intro;
        /// <summary>While launching from a height, how far the ground is still below its normal place.</summary>
        public static float GroundDrop;
        public static bool TopDown { get { return Orbit && OrbitBlend > 0.5f; } }
        public static bool ForwardView { get { return Forward && ForwardBlend > 0.5f; } }
        public static void ResetMode() { Orbit = false; OrbitBlend = 0f; Forward = false; ForwardBlend = 0f; TrenchHalf = 0f; TrenchHalfW = 0f; TrenchLocked = false; Intro = false; GroundDrop = 0f; }
        /// <summary>Y of the top of the floor strip.</summary>
        public static float FloorTop { get { return -HalfH + 1.2f; } }
    }

    /// <summary>On-screen size of everything relative to how the models are built. Hitboxes scale with it.</summary>
    public static class ModelScale
    {
        public const float Player = 0.7f, Enemy = 0.7f, Boss = 0.72f;
    }

    /// <summary>State of the run in progress. Plain static data: easy to read from anywhere, reset by the game flow.</summary>
    public static class Run
    {
        public static EraDef Era;
        public static int LevelIndex;
        static Entity player, boss;
        /// <summary>The player and the boss: null when there is none, or once it has despawned.</summary>
        public static Entity Player { get { return player != null && player.Alive ? player : null; } set { player = value; } }
        public static Entity Boss { get { return boss != null && boss.Alive ? boss : null; } set { boss = value; } }
        public static int Score, LevelShards, LevelBonus;
        public static bool IsBossLevel { get { return Era != null && LevelIndex == Era.Levels - 1; } }
        public static bool PlayerAlive { get { var h = Player != null ? Player.Get<Health>() : null; return h != null && h.Alive; } }
        public static PlayerStats Stats { get { return Player != null ? Player.Get<PlayerStats>() : null; } }

        public static void BeginLevel(EraDef era, int level)
        {
            Era = era; LevelIndex = level; LevelShards = 0; LevelBonus = 0; Player = null; Boss = null;
            Arena.ResetMode();
        }
    }
}