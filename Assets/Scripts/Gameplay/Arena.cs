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
        public static Entity Player, Boss;
        public static int Score, LevelShards, LevelBonus;
        public static bool IsBossLevel { get { return Era != null && LevelIndex == Era.Levels - 1; } }
        public static bool PlayerAlive { get { var h = Player != null && Player.Alive ? Player.Get<Health>() : null; return h != null && h.Alive; } }
        public static PlayerStats Stats { get { return Player != null ? Player.Get<PlayerStats>() : null; } }

        public static void BeginLevel(EraDef era, int level)
        {
            Era = era; LevelIndex = level; LevelShards = 0; LevelBonus = 0; Player = null; Boss = null;
        }
    }
}