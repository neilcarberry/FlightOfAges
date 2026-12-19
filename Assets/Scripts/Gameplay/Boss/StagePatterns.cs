using System.Collections;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    // Attacks written for the orbit and chase fights (see Stages.cs).

    /// <summary>Marks an attack the boss uses while it is BEHIND the player in a chase.</summary>
    public interface IPursuitPattern : IBossPattern { }

    static class Aim
    {
        public static Vector2 Dir(float degrees) { float r = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(r), Mathf.Sin(r)); }
        public static float Angle(Vector2 v) { return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; }
    }

    // ------------------------------------------------------------------ orbit fight (boss in the centre)

    /// <summary>Spinning arms of bullets spiral out from the station.</summary>
    public class OrbitSpiralPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            int arms = 2 + ph, steps = 22 + ph * 6; float a = Random.value * 360f, dir = Random.value < 0.5f ? 1f : -1f;
            for (int i = 0; i < steps; i++)
            {
                for (int k = 0; k < arms; k++)
                {
                    var d = Aim.Dir(a + k * 360f / arms);
                    Projectile.Spawn(Team.Enemy, b.Pos + d * 2.4f, d * 5.5f, b.ShotColor, 0.4f, 1f, false, b.E).Life = 4f;
                }
                a += 11f * dir; yield return b.Wait(0.12f);
            }
        }
    }

    /// <summary>Expanding rings of bullets with one gap, aimed roughly at where you are. Fly through the gap.</summary>
    public class OrbitGapRingPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int w = 0; w < 3 + ph; w++)
            {
                float at = b.Player != null ? Aim.Angle(b.Player.Pos - b.Pos) : Random.value * 360f;
                float gap = at + Random.Range(-70f, 70f), half = 30f - ph * 4f;
                for (int m = -1; m <= 1; m += 2)                                      // warn: sparks mark the edges of the gap
                    Fx.Burst(b.Pos + Aim.Dir(gap + m * half) * 5.3f, b.WarnColor, 6, 3f, 0.25f);
                yield return b.Wait(0.55f);
                const int n = 36;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    if (Mathf.Abs(Mathf.DeltaAngle(a, gap)) < half) continue;
                    var d = Aim.Dir(a);
                    Projectile.Spawn(Team.Enemy, b.Pos + d * 2.4f, d * 4.5f, b.ShotColor, 0.45f, 1f, false, b.E).Life = 4f;
                }
                yield return b.Wait(0.95f);
            }
        }
    }

    /// <summary>Quick fans of shots straight at you.</summary>
    public class OrbitFanPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int burst = 0; burst < 3 + ph; burst++)
            {
                if (b.Player != null)
                {
                    float at = Aim.Angle(b.Player.Pos - b.Pos); int n = 3 + ph;
                    for (int i = 0; i < n; i++)
                    {
                        var d = Aim.Dir(at + (i - (n - 1) * 0.5f) * 10f);
                        Projectile.Spawn(Team.Enemy, b.Pos + d * 2.4f, d * (8f + ph), b.ShotColor, 0.4f, 1f, false, b.E).Life = 3f;
                    }
                }
                yield return b.Wait(0.75f);
            }
        }
    }

    // ------------------------------------------------------------------ chase fight (down the trench, seen from behind)
    // Everything here lives in the trench's own coordinates: x/y across it, Depth along it (the boss is far ahead,
    // you are at depth 0). Shots from the boss fly TOWARD the camera, so they grow as they come at you.

    static class Trench
    {
        public static float HalfW { get { return Arena.TrenchHalfW > 0 ? Arena.TrenchHalfW : ChaseStage.TrenchW; } }
        public static float HalfH { get { return Arena.TrenchHalf > 0 ? Arena.TrenchHalf : ChaseStage.TrenchH; } }

        /// <summary>A shot from `from` (at depth `fromDepth`) that arrives at `to` on the player's plane after `seconds`.</summary>
        public static Projectile Fire(BossBrain b, Vector2 from, float fromDepth, Vector2 to, float seconds, float size = 0.55f)
        {
            var p = Projectile.Spawn3(Team.Enemy, from, fromDepth, (to - from) / seconds, -fromDepth / seconds, b.ShotColor, size, 1f, false, b.E);
            p.Life = seconds + 1.5f; return p;
        }
    }

    /// <summary>Aimed bursts from the fleeing boss, flying down the trench at where you are.</summary>
    public class TrenchGunsPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int burst = 0; burst < 3 + ph; burst++)
            {
                if (b.Player != null)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 aim = b.Player.Pos + new Vector2((i - 1) * 1.6f, 0);
                        Trench.Fire(b, b.Pos, b.E.Depth, aim, 1.9f - ph * 0.2f);
                    }
                yield return b.Wait(0.8f);
            }
        }
    }

    /// <summary>The fleeing boss scatters mines that drift down the trench toward you.</summary>
    public class MinePattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            float w = Trench.HalfW - 1f, h = Trench.HalfH - 1f;
            for (int i = 0; i < 7 + ph * 2; i++)
            {
                Vector2 at = new Vector2(Random.Range(-w, w), Random.Range(-h, h));
                if (i % 3 == 0 && b.Player != null) at = b.Player.Pos;                       // some are laid right on your line
                var p = Projectile.Spawn3(Team.Enemy, at, b.E.Depth, Vector2.zero, -(15f + ph * 2f), b.ShotColor, 0.9f, 1f, false, b.E);
                p.Life = 4f;
                yield return b.Wait(0.4f);
            }
        }
    }

    /// <summary>A wall of shots fills the trench with a single hole in it: line up and fly through.</summary>
    public class GatePattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int g = 0; g < 2 + ph; g++)
            {
                const int cols = 5, rows = 3; float w = Trench.HalfW, h = Trench.HalfH;
                int gapC = Random.Range(0, cols), gapR = Random.Range(0, rows);
                float speed = 12f + ph * 2f;
                for (int c = 0; c < cols; c++)
                    for (int r = 0; r < rows; r++)
                    {
                        if (c == gapC && r == gapR) continue;
                        Vector2 at = new Vector2(Mathf.Lerp(-w, w, (c + 0.5f) / cols), Mathf.Lerp(-h, h, (r + 0.5f) / rows));
                        Projectile.Spawn3(Team.Enemy, at, b.E.Depth, Vector2.zero, -speed, b.ShotColor, 1.5f, 1f, false, b.E).Life = b.E.Depth / speed + 1f;
                    }
                yield return b.Wait(b.E.Depth / speed * 0.55f + 0.5f);
            }
        }
    }

    /// <summary>With the boss on your tail: rings close in where each shot will land, then the shots arrive from behind you.</summary>
    public class PursuitPattern : IPursuitPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int i = 0; i < 4 + ph * 2; i++)
            {
                if (b.Player != null)
                {
                    Vector2 lead = b.Player.Pos + b.Player.Vel * 0.4f;                         // where you are going, so you must keep changing course
                    lead = new Vector2(Mathf.Clamp(lead.x, -Trench.HalfW + 1f, Trench.HalfW - 1f), Mathf.Clamp(lead.y, -Trench.HalfH + 1f, Trench.HalfH - 1f));
                    float flight = 0.75f - ph * 0.08f;
                    WarnRing.Spawn(lead, 0f, flight, b.WarnColor);
                    Trench.Fire(b, b.Pos, b.E.Depth, lead, flight, 0.7f);
                }
                yield return b.Wait(0.55f);
            }
        }
    }
}