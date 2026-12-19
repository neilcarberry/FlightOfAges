using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Turns kills into score, Sky Shards and the occasional repair pickup.</summary>
    public static class Rewards
    {
        static bool wired;

        public static void Init()
        {
            if (wired) return; wired = true;
            EventBus.Subscribe<EntityKilled>(OnKilled);
        }

        public static void AddScore(int n)
        {
            int shards = Mathf.Max(1, n / 10);
            Run.Score += n; Run.LevelShards += shards; Progress.Shards += shards;
            EventBus.Publish(new ScoreEarned { Score = n, Shards = shards });
        }

        static void OnKilled(EntityKilled k)
        {
            var b = k.Victim.Get<Bounty>();
            if (b == null || k.Victim.Team != Team.Enemy) return;
            AddScore(b.Score);
            var stats = Run.Stats; int magnet = stats != null ? stats.Magnet : 0;
            if (Random.value < 0.07f + 0.04f * magnet) Pickup.Spawn(k.Victim.Pos);
        }

        /// <summary>The event bus is static; call when a new game session starts so old subscribers don't pile up.</summary>
        public static void Reset() { wired = false; }
    }
}