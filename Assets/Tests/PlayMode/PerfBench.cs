using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace SkyAges.Tests
{
    /// <summary>Benchmark, not a check: a busy fight, measured. Prints one PERF line to the log (.\RunTests.ps1 -Mode PlayMode -Filter PerfBench).</summary>
    public class PerfBench
    {
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [UnityTest] public IEnumerator Bench_BusyFight()
        {
            Sim.Setup();
            var p = Sim.Player(0); p.Get<Health>().Invuln = 99999f; Sim.Input.Fire = true;
            for (int i = 0; i < 30; i++) yield return null;          // warm up
            int gc0 = System.GC.CollectionCount(0);
            var sim = new Stopwatch(); Stopwatch tEnemy = new Stopwatch(), tShot = new Stopwatch(), tFx = new Stopwatch(), tStep = new Stopwatch(); var wall = Stopwatch.StartNew(); int peakGo = 0, peakEnt = 0;
            for (int f = 0; f < 600; f++)
            {
                sim.Start();
                tEnemy.Start(); if (f % 6 == 0) Sim.Enemy("straight", new Vector2(Random.Range(0f, 10f), Random.Range(-6f, 6f)), 2f); tEnemy.Stop();
                tShot.Start(); for (int s = 0; s < 3; s++) Projectile.Spawn(Team.Enemy, new Vector2(12f, Random.Range(-7f, 7f)), new Vector2(-14f, 0), Color.red); tShot.Stop();
                tFx.Start(); Fx.Burst(new Vector2(Random.Range(-10f, 10f), Random.Range(-6f, 6f)), Color.yellow, 6); tFx.Stop();
                tStep.Start(); Sim.Frame(); tStep.Stop();
                sim.Stop();
                peakEnt = Mathf.Max(peakEnt, World.Instance.EntityCount);
                if (f % 60 == 0) peakGo = Mathf.Max(peakGo, Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length);
                yield return null;
            }
            wall.Stop();
            Debug.Log(string.Format("PERF sim={0:F1}ms ({1:F3}ms/frame) wall={2:F1}ms gc0={3} peakTransforms={4} peakEntities={5} models built={6} reused={7}",
                sim.Elapsed.TotalMilliseconds, sim.Elapsed.TotalMilliseconds / 600, wall.Elapsed.TotalMilliseconds, System.GC.CollectionCount(0) - gc0, peakGo, peakEnt,
                ModelPool.Built, ModelPool.Reused));
            Debug.Log(string.Format("PERF split enemies={0:F1}ms shots={1:F1}ms bursts={2:F1}ms step={3:F1}ms",
                tEnemy.Elapsed.TotalMilliseconds, tShot.Elapsed.TotalMilliseconds, tFx.Elapsed.TotalMilliseconds, tStep.Elapsed.TotalMilliseconds));
        }
    }
}
