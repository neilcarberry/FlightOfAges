using System.Collections;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    // Boss attack patterns. Each is a coroutine; BossBrain cycles through the list a boss was given.
    // To invent a new attack: implement IBossPattern, then put it in a BossDef's Patterns list.

    public class AimedPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int i = 0; i < 4 + ph * 2; i++)
            {
                if (b.Player != null)
                {
                    Vector2 d = (b.Player.Pos - b.Muzzle).normalized;
                    Projectile.Spawn(Team.Enemy, b.Muzzle, d * (9f + ph * 1.5f), b.ShotColor, 0.45f, 1f, false, b.E);
                }
                yield return b.Wait(0.3f);
            }
        }
    }

    public class SpreadPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int w = 0; w < 2 + ph; w++)
            {
                int n = 5 + ph * 2; float arc = 70f;
                for (int i = 0; i < n; i++)
                {
                    float a = 180f + Mathf.Lerp(-arc / 2, arc / 2, i / (float)(n - 1));
                    Projectile.Spawn(Team.Enemy, b.Muzzle, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 7.5f, b.ShotColor, 0.4f, 1f, false, b.E);
                }
                yield return b.Wait(0.8f);
            }
        }
    }

    public class LightningPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int i = 0; i < 3 + ph * 2; i++)
            {
                float x = b.Player != null && i % 2 == 0 ? b.Player.Pos.x : Random.Range(-Arena.HalfW + 2, Arena.HalfW - 2);
                ColumnHazard.Spawn(x, b.WarnColor, 1.0f, 0.35f, 2.2f);
                yield return b.Wait(0.55f);
            }
            yield return b.Wait(0.8f);
        }
    }

    public class BombsPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int i = 0; i < 5 + ph * 2; i++)
            {
                var p = Projectile.Spawn(Team.Enemy, b.Pos + new Vector2(Random.Range(-b.Half.x, b.Half.x), -b.Half.y * 0.5f), new Vector2(-2f, 0), b.ShotColor, 0.5f, 1f, false, b.E);
                p.Gravity = 9f; p.Life = 4f;
                yield return b.Wait(0.4f);
            }
        }
    }

    public class ChargePattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            float ty = b.Player != null ? b.Player.Pos.y : 0;
            b.TargetY = Mathf.Clamp(ty, -Arena.HalfH + b.Half.y + 1.5f, Arena.HalfH - b.Half.y);
            yield return b.Wait(0.9f);
            float dashTo = -Arena.HalfW + b.Half.x + 1f;
            while (b.E.Pos.x > dashTo) { b.E.Pos.x -= (16f + ph * 3f) * GameTime.Delta; yield return null; }
            yield return b.Wait(0.3f);
            while (b.E.Pos.x < b.RestX) { b.E.Pos.x += 8f * GameTime.Delta; yield return null; }
            b.E.Pos.x = b.RestX;
        }
    }

    /// <summary>Calls in dive-bombing escorts of the boss's own era.</summary>
    public class MinionsPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int i = 0; i < 2 + ph; i++)
            {
                EnemyFactory.Spawn(ContentDb.Enemies.Get("dive"), Gameplay.Run.Era, b.Pos + new Vector2(-b.Half.x, Random.Range(-2f, 2f)), Difficulty.EnemyHp(), 6f);
                yield return b.Wait(0.5f);
            }
        }
    }

    public class RingPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int w = 0; w < 2 + ph; w++)
            {
                int n = 10 + ph * 3; float off = Random.value * 360f;
                for (int i = 0; i < n; i++)
                {
                    float a = off + i * 360f / n;
                    Projectile.Spawn(Team.Enemy, b.Pos, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 6.5f, b.ShotColor, 0.4f, 1f, false, b.E).Life = 6f;
                }
                yield return b.Wait(0.9f);
            }
        }
    }
}