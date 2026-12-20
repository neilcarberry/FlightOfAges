using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>A bullet. Works for either team: it hits whatever is on the opposing side.</summary>
    public class Projectile : EntityComponent
    {
        public Entity Owner;
        public Vector2 Vel;
        public float Damage = 1f, Life = 5f, Gravity;
        public int Pierce, Burn;           // extra enemies to pass through / burn level
        public float Homing;               // steering strength
        public float DepthVel;             // speed along the view axis (straight-ahead trench view only)
        List<Entity> alreadyHit;           // only made for piercing shots

        /// <param name="visual">A model to fly instead of the plain coloured pellet (a stone, a burning feather...).</param>
        public static Projectile Spawn(Team team, Vector2 pos, Vector2 vel, Color c, float size = 0.35f, float damage = 1f, bool oval = true, Entity owner = null, Transform visual = null)
        {
            var e = Entity.Create("shot", team, pos);
            e.Radius = size * 0.8f;
            var v = visual != null ? visual : PelletModel(c, size, oval); e.SetVisual(v);
            if (vel.sqrMagnitude > 0.01f) v.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            var p = e.Add<Projectile>(); p.Vel = vel; p.Damage = damage; p.Owner = owner;
            return p;
        }

        /// <summary>The plain coloured pellet, reused from <see cref="ModelPool"/> (custom shot models are built fresh).</summary>
        static Transform PelletModel(Color c, float size, bool oval)
        {
            Color32 k = c;
            return ModelPool.Get("shot|" + k.r + "," + k.g + "," + k.b + "|" + Mathf.RoundToInt(size * 1000f) + (oval ? "o" : "r"), () => Prim.Shot(c, size, oval));
        }

        /// <summary>A shot in the straight-ahead trench view: it flies along the view axis as well as across.</summary>
        public static Projectile Spawn3(Team team, Vector2 pos, float depth, Vector2 vel, float depthVel, Color c, float size = 0.35f, float damage = 1f, bool oval = true, Entity owner = null, Transform visual = null)
        {
            var p = Spawn(team, pos, vel, c, size, damage, oval, owner, visual);
            p.E.Depth = depth; p.E.DepthReach = 0.5f; p.DepthVel = depthVel; p.Orient();
            return p;
        }

        void Orient()
        {
            var d = new Vector3(Vel.x, Vel.y, DepthVel);
            if (d.sqrMagnitude > 0.01f) E.Visual.rotation = Quaternion.FromToRotation(Vector3.right, d);
        }

        public override void Tick(float dt)
        {
            if (Homing > 0) { if (DepthVel != 0f) SteerForward(dt); else Steer(dt); }
            Vel.y -= Gravity * dt;
            E.Pos += Vel * dt;
            float prevDepth = E.Depth; E.Depth += DepthVel * dt;
            Life -= dt;
            if (Life <= 0 || Mathf.Abs(E.Pos.x) > Arena.HalfW + 3 || Mathf.Abs(E.Pos.y) > Arena.HalfH + 3 || E.Depth > 140f || E.Depth < -30f) { E.Despawn(); return; }

            var list = Targets.Of(Overlap.Opposing(E.Team));
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                if (!t.Alive || !t.Enabled || !Overlap.TestXY(E, t) || !Overlap.DepthHit(E, prevDepth, t)) continue;   // cheap maths first
                if (alreadyHit != null && alreadyHit.Contains(t)) continue;
                var h = t.Get<Health>();
                if (h == null || !h.Alive || !h.Targetable) continue;
                if (Burn > 0) Burning.Ignite(t, (0.5f + 0.5f * Burn) * Damage);
                h.Damage(Damage, Owner);
                bool isBox = t.Half.x > 0;
                if (Pierce > 0 && !isBox) { Pierce--; (alreadyHit ?? (alreadyHit = new List<Entity>())).Add(t); continue; }
                if (isBox) Fx.Burst(E.Pos, Color.white, 3, 4f, 0.15f, E.Depth);
                E.Despawn(); return;
            }
        }

        /// <summary>Straight-ahead view: steer the sideways velocity so the shot arrives on the nearest target ahead.</summary>
        void SteerForward(float dt)
        {
            Entity best = null; float bestAhead = float.MaxValue; float dir = Mathf.Sign(DepthVel);
            var list = Targets.Of(Overlap.Opposing(E.Team));
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i]; if (!t.Alive) continue;
                var h = t.Get<Health>(); if (h == null || !h.Targetable) continue;
                float ahead = (t.Depth - E.Depth) * dir; if (ahead < 0.5f || ahead >= bestAhead) continue;
                best = t; bestAhead = ahead;
            }
            if (best == null) return;
            float time = Mathf.Max(0.05f, bestAhead / Mathf.Abs(DepthVel));
            Vel = Vector2.MoveTowards(Vel, (best.Pos - E.Pos) / time, 40f * Homing * dt);
            Orient();
        }

        /// <summary>Turn toward the nearest enemy in front of the shot.</summary>
        void Steer(float dt)
        {
            Vector2 fwd = Vel.normalized, target = Vector2.zero; float best = 14f * 14f; bool found = false;
            var list = Targets.Of(Overlap.Opposing(E.Team));
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i]; if (!t.Alive) continue;
                var h = t.Get<Health>(); if (h == null || !h.Targetable) continue;
                Vector2 d = t.Pos - E.Pos; float m = d.sqrMagnitude;
                if (m < best && Vector2.Dot(d.normalized, fwd) > 0.2f) { best = m; target = t.Pos; found = true; }
            }
            if (!found) return;
            float cur = Mathf.Atan2(Vel.y, Vel.x) * Mathf.Rad2Deg;
            float want = Mathf.Atan2(target.y - E.Pos.y, target.x - E.Pos.x) * Mathf.Rad2Deg;
            float a = Mathf.MoveTowardsAngle(cur, want, 110f * Homing * dt) * Mathf.Deg2Rad;
            Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Vel.magnitude;
            E.Visual.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
        }
    }

    /// <summary>Vertical danger column (lightning / laser): harmless warning line for `Delay`, then deadly for `Life`.</summary>
    public class ColumnHazard : EntityComponent
    {
        public float Delay, Life, Width = 2f; Transform bar;
        public static ColumnHazard Spawn(float x, Color c, float delay, float duration, float width)
        {
            var e = Entity.Create("column", Team.Enemy, new Vector2(x, 0));
            var root = new GameObject("ColumnVisual").transform;
            var bar = Prim.Part(root, Prim.Cube, Vector3.zero, new Vector3(0.12f, 40f, 0.3f), c, default(Vector3), true);
            e.SetVisual(root);
            var h = e.Add<ColumnHazard>(); h.Delay = delay; h.Life = duration; h.Width = width; h.bar = bar;
            return h;
        }
        public override void Tick(float dt)
        {
            if (Delay > 0) { Delay -= dt; if (Delay <= 0) bar.localScale = new Vector3(Width, 40f, 0.6f); return; }
            Life -= dt; if (Life <= 0) { E.Despawn(); return; }
            var p = Run.Player;
            if (p != null && p.Alive && Mathf.Abs(p.Pos.x - E.Pos.x) < Width * 0.5f + p.Radius) { var h = p.Get<Health>(); if (h != null) h.Damage(1, E); }
        }
    }

    /// <summary>Repair pickup: heals the player, drifts left, gets pulled in by the Magnet upgrade.</summary>
    public class Pickup : EntityComponent
    {
        float t;
        public static void Spawn(Vector2 pos)
        {
            var e = Entity.Create("pickup", Team.Neutral, pos);
            e.SetVisual(ModelPool.Get("pickup", Prim.PickupModel));
            e.Add<Pickup>();
        }
        public override void Tick(float dt)
        {
            t += dt;
            var p = Run.Player; var stats = Run.Stats;
            int mag = stats != null ? stats.Magnet : 0;
            bool alive = Run.PlayerAlive;
            if (alive && mag > 0 && (p.Pos - E.Pos).magnitude < 4f + 3f * mag) E.Pos = Vector2.MoveTowards(E.Pos, p.Pos, (9f + 3f * mag) * dt);
            else { E.Pos += new Vector2(-3.5f * dt, Mathf.Sin(t * 3f) * 0.02f); }
            E.Visual.Rotate(0, 120 * dt, 0);
            if (E.Pos.x < -Arena.HalfW - 2) { E.Despawn(); return; }
            if (alive && (p.Pos - E.Pos).magnitude < 1.5f) { p.Get<Health>().Heal(1); Rewards.AddScore(50); E.Despawn(); }
        }
    }
}