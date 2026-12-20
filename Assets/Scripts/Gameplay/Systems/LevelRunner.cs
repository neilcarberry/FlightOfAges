using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Runs one level: spawns enemy waves from the era's enemy table, brings in the boss on boss levels and announces
    /// the end of the level. All enemy variety comes from <see cref="EnemyDef"/>s - nothing here knows specific enemies.
    /// </summary>
    public class LevelRunner : ISystem, System.IDisposable
    {
        public bool RunsWhilePaused { get { return false; } }
        /// <summary>How long a normal (non-boss) level lasts: 30s for the first, 6s more for each after.</summary>
        public static float Length(int levelIndex) { return 30f + levelIndex * 6f; }
        public float LevelTime { get; private set; }
        float spawnT = 1.5f, finishDelay = -1f; bool bossSpawned, bossDown, done;

        public LevelRunner() { EventBus.Subscribe<BossDefeated>(OnBossDefeated); }
        public void Dispose() { EventBus.Unsubscribe<BossDefeated>(OnBossDefeated); }
        void OnBossDefeated(BossDefeated b) { bossDown = true; finishDelay = 2f; }

        public void Tick(float dt)
        {
            if (done) return;
            if (Arena.Intro) return;                              // the opening leap is not part of the level clock
            if (finishDelay > 0) { finishDelay -= dt; if (finishDelay <= 0) Finish(); return; }
            if (!Run.PlayerAlive || bossDown) return;
            LevelTime += dt;
            bool boss = Run.IsBossLevel;
            if (boss)
            {
                if (!bossSpawned && LevelTime > ContentDb.Bosses.Get(Run.Era.BossId).LeadTime) { bossSpawned = true; Hostiles.Clear(); BossFactory.Spawn(Run.Era); }
            }
            else if (LevelTime >= Length(Run.LevelIndex)) { Finish(); return; }

            if (boss && bossSpawned) return;                       // the boss supplies its own minions
            spawnT -= dt;
            if (spawnT <= 0)
            {
                float diff = ContentDb.GlobalIndex(Run.Era.Index, Run.LevelIndex) / (float)ContentDb.TotalLevels;
                spawnT = Mathf.Lerp(2.8f, 1.2f, diff) * Random.Range(0.8f, 1.2f);
                SpawnWave();
            }
        }

        void Finish() { done = true; EventBus.Publish(new LevelCleared()); }

        void SpawnWave()
        {
            var era = Run.Era; int tier = Run.LevelIndex + era.Index * 2;       // later eras start with a wider mix
            var pool = new List<EnemyDef>(); int total = 0;
            foreach (var d in ContentDb.Enemies.All) if (d.Formation != null && tier >= d.MinTier) { pool.Add(d); total += d.Weight; }
            if (pool.Count == 0) return;
            int roll = Random.Range(0, total); EnemyDef pick = pool[0];
            foreach (var d in pool) { roll -= d.Weight; if (roll < 0) { pick = d; break; } }

            float lo = -Arena.HalfH + (era.HasGround ? 3.2f : 1.8f), hi = Arena.HalfH - 1.6f;
            var ctx = new WaveCtx { Tier = tier, X = Arena.HalfW + 2.5f, Y = Random.Range(lo, hi), Lo = lo, Hi = hi };
            float speed = 4f + era.Index * 0.8f + Run.LevelIndex * 0.3f, hp = Difficulty.EnemyHp();
            foreach (var pos in pick.Formation(ctx)) EnemyFactory.Spawn(pick, era, pos, hp, speed);
        }
    }
}