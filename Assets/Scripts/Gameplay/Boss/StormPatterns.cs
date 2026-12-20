using System.Collections;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    // The Thunderbird's storm attacks. Every one is telegraphed (a warning line, a wing-beat, a screech) so it can be read
    // and dodged; later phases add more of each.

    static class Storm
    {
        public static readonly Color Bolt = new Color(0.62f, 0.85f, 1f);
        public static void Surge(BossBrain b) { var c = b.E.Visual.GetComponentInChildren<Crackle>(); if (c != null) c.Surge(); Flare(b, 0.9f); }
        public static void Flare(BossBrain b, float s) { var t = b.E.Visual.GetComponentInChildren<TailSway>(); if (t != null) t.Flare(s); }
        public static Transform Model(BossBrain b) { return Prim.Find(b.E.Visual, "model"); }
    }

    /// <summary>Thunder Strike: warning lines flicker at chosen columns (the player's own, every other one), then bolts crash down.</summary>
    public class ThunderStrikePattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            Storm.Surge(b);
            int n = 3 + ph * 2;
            for (int i = 0; i < n; i++)
            {
                float x = b.Player != null && i % 2 == 0 ? b.Player.Pos.x : Random.Range(-Arena.HalfW + 2f, Arena.HalfW - 6f);
                LightningStrike.Spawn(x, Storm.Bolt, 0.95f, 0.35f, 1.6f);
                if (ph == 2) LightningStrike.Spawn(Mathf.Clamp(x + Random.Range(4f, 7f) * (Random.value < 0.5f ? -1 : 1), -Arena.HalfW + 1f, Arena.HalfW - 1f), Storm.Bolt, 1.1f, 0.35f, 1.4f);
                yield return b.Wait(0.5f - ph * 0.06f);
            }
            yield return b.Wait(1.0f);
        }
    }

    /// <summary>Gale: it rears up and beats its wings, a wind blows the player back towards the left, feathers fly with it.</summary>
    public class GalePattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            var rig = b.E.Get<ModelRig>(); float rate = rig != null ? rig.FlapRate : 0f, amp = rig != null ? rig.FlapAmp : 0f, glide = rig != null ? rig.Glide : 0f;
            if (rig != null) { rig.FlapRate = 9f; rig.FlapAmp = 48f; rig.Glide = 0f; }
            var model = Storm.Model(b);
            // wind-up: rear back
            for (float t = 0; t < 0.5f; t += GameTime.Delta) { if (model != null) model.localRotation = Quaternion.Euler(-15f, 0, -18f * t / 0.5f); yield return null; }
            float T = 2.2f + ph * 0.4f, push = 5.5f + ph * 1.5f, feather = 0f;
            WindStreaks.Blow(T); Fx.Shake(0.15f); Storm.Flare(b, T);
            for (float t = 0; t < T; t += GameTime.Delta)
            {
                var p = b.Player; if (p != null) p.Pos = new Vector2(p.Pos.x - push * GameTime.Delta * Mathf.Clamp01(t * 3f), p.Pos.y);
                feather -= GameTime.Delta;
                if (feather <= 0f)
                {
                    feather = 0.32f - ph * 0.05f;
                    var c = Random.value < 0.5f ? new Color(1f, 0.8f, 0.25f) : new Color(0.4f, 0.9f, 0.95f);
                    bool fire = c.b < 0.5f;
                    Projectile.Spawn(Team.Enemy, b.Muzzle + new Vector2(0, Random.Range(-1.5f, 1.5f)), new Vector2(-10f - ph, Random.Range(-1.6f, 1.6f)), c, 0.5f, 1f, true, b.E,
                                     fire ? Missiles.FireFeather(c, 0.5f) : Missiles.FireFeather(c, 0.5f, Storm.Bolt));
                }
                yield return null;
            }
            if (rig != null) { rig.FlapRate = rate; rig.FlapAmp = amp; rig.Glide = glide; }
            for (float t = 0; t < 0.4f; t += GameTime.Delta) { if (model != null) model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(-15f, 0, 0), t / 0.4f); yield return null; }
        }
    }

    /// <summary>Storm Feathers: fans of blade-like feathers aimed at the player.</summary>
    public class StormFeathersPattern : IBossPattern
    {
        public IEnumerator Run(BossBrain b, int ph)
        {
            for (int w = 0; w < 2 + ph; w++)
            {
                Vector2 aim = b.Player != null ? (b.Player.Pos - b.Muzzle).normalized : Vector2.left;
                float baseA = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg; int n = 5 + ph * 2; float arc = 50f;
                for (int i = 0; i < n; i++)
                {
                    float a = (baseA + Mathf.Lerp(-arc / 2, arc / 2, i / (float)(n - 1))) * Mathf.Deg2Rad;
                    var c = i % 2 == 0 ? new Color(1f, 0.78f, 0.22f) : new Color(0.95f, 0.35f, 0.25f);
                    Projectile.Spawn(Team.Enemy, b.Muzzle, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (8.5f + ph), c, 0.5f, 1f, true, b.E, Missiles.FireFeather(c, 0.5f));
                }
                yield return b.Wait(0.75f);
            }
        }
    }

    /// <summary>
    /// Ball Lightning: it rises (or dives) to the top or bottom lane and fires three orbs dead level along it. They stop
    /// far left, mid-screen and just ahead of it, burst, and raise a storm wall that seals off that half of the screen
    /// for 3-5 seconds while the fight goes on. A faint flickering curtain warns which half is closing while they fly.
    /// </summary>
    public class BallLightningPattern : IBossPattern
    {
        /// <summary>+1 top, -1 bottom; 0 = mostly the half the player is in (to move them on), sometimes the other.</summary>
        public int ForceSide;

        public IEnumerator Run(BossBrain b, int ph)
        {
            int side = ForceSide != 0 ? ForceSide : (b.Player != null ? (b.Player.Pos.y > 0 ? 1 : -1) : 1) * (Random.value < 0.25f ? -1 : 1);
            float fence = side * Arena.HalfH * 0.08f, lane = side * Arena.HalfH * 0.5f;
            var wall = StormWall.Spawn(side, fence, Storm.Bolt);
            Storm.Surge(b); b.Steering = true;
            for (float t = 0; t < 1.2f && Mathf.Abs(b.Pos.y - lane) > 0.05f; t += GameTime.Delta) { b.Pos = new Vector2(b.Pos.x, Mathf.MoveTowards(b.Pos.y, lane, 9f * GameTime.Delta)); yield return null; }

            float[] stops = { -Arena.HalfW * 0.62f, 0f, b.Muzzle.x - 3.2f };
            var orbs = new List<Projectile>(); var points = new List<Vector2>();
            for (int i = 0; i < stops.Length; i++)
            {
                var orb = Projectile.Spawn(Team.Enemy, new Vector2(b.Muzzle.x, lane), new Vector2(-11f - ph * 1.5f, 0), Storm.Bolt, 0.85f, 1f, false, b.E, Missiles.LightningBall(Storm.Bolt, 0.85f));
                orb.Life = 8f;
                var s = orb.E.Add<SplitShot>(); s.StopX = stops[i]; s.Color = Storm.Bolt; s.RingRadius = 2.2f;
                orbs.Add(orb); points.Add(new Vector2(stops[i], lane));
                yield return b.Wait(0.3f);
            }
            b.Steering = false; b.TargetY = b.Pos.y;
            for (float t = 0; t < 4f && orbs.Exists(o => o != null && o.E != null && o.E.Alive); t += GameTime.Delta) yield return null;
            if (wall != null && wall.E != null && wall.E.Alive) wall.Arm(points, 3f + ph);
            yield return b.Wait(0.8f);
        }
    }
    /// <summary>Talon Swoop: the eyes flare and it screeches, then dives in an arc through the player's height and climbs back.</summary>
    public class SwoopPattern : IBossPattern, IConditionalPattern
    {
        /// <summary>Never while a storm wall is up: half the screen sealed plus a dive through the other half can't be dodged.</summary>
        public bool CanRun(BossBrain b) { return !StormWall.AnyActive(); }

        public IEnumerator Run(BossBrain b, int ph)
        {
            while (StormWall.AnyActive()) yield return null;       // if it is ever started anyway, it waits for the wall
            var model = Storm.Model(b); var eyes = b.E.Visual.GetComponentsInChildren<Transform>();
            // the tell: eyes blaze, a crackle of power, a shudder
            Storm.Surge(b); Fx.Shake(0.15f);
            for (float t = 0; t < 0.7f; t += GameTime.Delta)
            {
                float k = 1f + 0.7f * Mathf.Sin(t / 0.7f * Mathf.PI);
                foreach (var e in eyes) if (e.name == "eye") e.localScale = Vector3.one * k;
                yield return null;
            }
            foreach (var e in eyes) if (e.name == "eye") e.localScale = Vector3.one;

            b.Steering = true;
            Vector2 s = b.Pos, end = new Vector2(-Arena.HalfW + b.Half.x * 0.5f, Mathf.Clamp(s.y + 1f, -1f, Arena.HalfH - b.Half.y));
            float py = b.Player != null ? b.Player.Pos.y : 0f, lowest = -Arena.HalfH + b.Half.y * 0.6f;
            var c = new Vector2((s.x + end.x) * 0.5f, Mathf.Max(lowest, 2f * py - 0.5f * (s.y + end.y)));     // the curve passes the player's height halfway
            float T = 1.35f - ph * 0.15f; Vector2 prev = s;
            for (float t = 0; t < T; t += GameTime.Delta)
            {
                float u = t / T; var p = (1 - u) * (1 - u) * s + 2 * (1 - u) * u * c + u * u * end; b.Pos = p;
                var v = p - prev; prev = p;
                if (model != null && v.sqrMagnitude > 1e-6f) model.localRotation = Quaternion.Euler(-15f, 0, Mathf.Clamp(Mathf.Atan2(-v.y, -v.x) * Mathf.Rad2Deg, -40f, 40f));
                yield return null;
            }
            // climb high and glide back round to its perch
            float top = Arena.HalfH - b.Half.y;
            while (b.Pos.y < top - 0.05f || b.Pos.x < b.RestX - 0.05f)
            {
                b.Pos = new Vector2(Mathf.MoveTowards(b.Pos.x, b.RestX, 9f * GameTime.Delta), Mathf.MoveTowards(b.Pos.y, top, 6f * GameTime.Delta));
                if (model != null) model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(-15f, 0, 0), 4f * GameTime.Delta);
                yield return null;
            }
            if (model != null) model.localRotation = Quaternion.Euler(-15f, 0, 0);
            b.Pos = new Vector2(b.RestX, b.Pos.y); b.TargetY = b.Pos.y; b.Steering = false;
        }
    }

    /// <summary>
    /// The storm duel: like the side-on duel, but the boss arrives behind a lightning strike and lets out a thundering
    /// roar (arcs of power, a jolt, a pair of bolts) each time it drops to a new phase.
    /// </summary>
    public class StormStage : IBossStage
    {
        int lastPhase;

        public IEnumerator Fight(BossBrain b)
        {
            Fx.Say(b.Def.Name, "WARNING");
            LightningStrike.Spawn(Arena.HalfW - 3f, Storm.Bolt, 0.25f, 0.3f, 1f).Harmless = true;     // just the entrance
            while (b.E.Pos.x > b.RestX) { b.E.Pos.x -= 7f * GameTime.Delta; yield return null; }
            b.Hp.Targetable = true;
            yield return b.Wait(0.8f);
            int i = 0; IBossPattern deferred = null;
            while (!b.Dead)
            {
                if (b.Phase != lastPhase) { lastPhase = b.Phase; yield return Roar(b); }
                var p = Next(b, ref i, ref deferred);
                int ph = b.Phase;
                yield return b.Attack(p, ph);
                yield return b.Wait(Mathf.Lerp(1.3f, 0.6f, ph / 2f));
            }
        }

        /// <summary>The next attack in turn. One that can't run yet is put off (the one after goes instead) and comes back first chance.</summary>
        public static IBossPattern Next(BossBrain b, ref int i, ref IBossPattern deferred)
        {
            if (deferred != null && Runnable(b, deferred)) { var d = deferred; deferred = null; return d; }
            for (int tries = 0; tries < b.Patterns.Count; tries++)
            {
                var p = b.Patterns[i++ % b.Patterns.Count];
                if (Runnable(b, p)) return p;
                if (deferred == null) deferred = p;
            }
            return b.Patterns[i++ % b.Patterns.Count];                 // nothing can run: just carry on in order
        }
        static bool Runnable(BossBrain b, IBossPattern p) { var c = p as IConditionalPattern; return c == null || c.CanRun(b); }

        IEnumerator Roar(BossBrain b)
        {
            Storm.Surge(b); Fx.Shake(0.5f);
            LightningStrike.Spawn(-Arena.HalfW + 1.2f, Storm.Bolt, 0.6f, 0.3f, 1.2f);
            LightningStrike.Spawn(Arena.HalfW - 1.2f, Storm.Bolt, 0.6f, 0.3f, 1.2f);
            yield return b.Wait(0.9f);
        }

        public void Tick(BossBrain b, float dt)
        {
            if (!b.Hp.Targetable || b.Steering) return;
            if (Mathf.Abs(b.TargetY - b.E.Pos.y) < 0.3f || b.Age % 5f < dt) b.TargetY = Random.Range(-Arena.HalfH * 0.4f, Arena.HalfH * 0.4f);
            b.E.Pos.y = Mathf.MoveTowards(b.E.Pos.y, b.TargetY, (2.5f + b.Phase) * dt);
        }

        public void Exit(BossBrain b) { }
    }
}
