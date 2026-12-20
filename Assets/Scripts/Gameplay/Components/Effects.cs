using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Static helpers for spawning cosmetic effects.</summary>
    public static class Fx
    {
        public static void Burst(Vector2 pos, Color c, int count, float power = 6f, float size = 0.3f, float depth = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                var e = Entity.Create("debris", Team.Neutral, pos); e.Depth = depth;
                var v = Prim.Part(null, Prim.Cube, Vector3.zero, Vector3.one * size * Random.Range(0.5f, 1.4f), c, Random.insideUnitSphere * 360f, true);
                e.SetVisual(v);
                var d = e.Add<Debris>(); d.Vel = Random.insideUnitSphere * power; d.Life = Random.Range(0.4f, 0.9f);
            }
        }
        public static void Shake(float amount) { EventBus.Publish(new ShakeRequest { Amount = amount }); }
        public static void Say(string title, string sub = "") { EventBus.Publish(new Announce { Title = title, Sub = sub }); }
    }

    /// <summary>A cube that flies apart. Keeps animating while gameplay is paused.</summary>
    public class Debris : EntityComponent
    {
        public Vector3 Vel; public float Life;
        public override bool RunsWhilePaused { get { return true; } }
        public override void Tick(float dt)
        {
            Life -= dt;
            if (Life <= 0) { E.Despawn(); return; }
            E.Pos += new Vector2(Vel.x, Vel.y) * dt;
            E.Visual.Rotate(300 * dt, 200 * dt, 0);
            E.Visual.localScale *= 1f - 1.5f * dt;
        }
    }

    /// <summary>Burst of cubes when the entity dies.</summary>
    public class DeathBurst : EntityComponent
    {
        public Color Color = Color.white; public float Size = 0.3f;
        public override void OnStart() { E.Get<Health>().Died += (h, d) => { Fx.Burst(E.Pos, Color, 12, 7f, Size, E.Depth); Fx.Burst(E.Pos, new Color(1f, 0.7f, 0.2f), 6, 5f, 0.4f, E.Depth); }; }
    }

    /// <summary>White sparks whenever the entity is hit.</summary>
    public class DamageSparks : EntityComponent
    {
        public override void OnStart() { E.Get<Health>().Damaged += (h, d) => Fx.Burst(E.Pos, Color.white, 3, 4f, 0.15f, E.Depth); }
    }

    /// <summary>
    /// A closing ring that marks where a shot will land (used when something fires at you from behind the camera).
    /// Harmless: it is a neutral entity with no collision.
    /// </summary>
    public class WarnRing : EntityComponent
    {
        public float Life = 0.7f; float t;
        public static void Spawn(Vector2 at, float depth, float seconds, Color c)
        {
            var e = Entity.Create("warning", Team.Neutral, at); e.Depth = depth;
            var root = new GameObject("WarnRing").transform;
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f, r = a * Mathf.Deg2Rad;
                Prim.Part(root, Prim.Cube, new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0) * 1.1f, new Vector3(0.12f, 0.4f, 0.12f), c, new Vector3(0, 0, a), true);
            }
            e.SetVisual(root); e.Add<WarnRing>().Life = seconds;
        }
        public override void Tick(float dt)
        {
            t += dt; float k = t / Life;
            if (k >= 1f) { E.Despawn(); return; }
            E.Visual.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.9f, k);           // it closes in on the impact point
        }
    }

    /// <summary>World-space health bar that appears once a tough enemy has taken damage.</summary>
    public class HpBar : EntityComponent
    {
        Transform bg, fg; Health health;
        public override void OnStart() { health = E.Get<Health>(); health.Damaged += (h, d) => Show(); }
        public void Show()
        {
            if (bg != null || health.Max <= 2) return;
            bg = Prim.Part(null, Prim.Cube, E.Pos, Vector3.one, Color.black, default(Vector3), true);
            fg = Prim.Part(null, Prim.Cube, E.Pos, Vector3.one, new Color(0.9f, 0.25f, 0.2f), default(Vector3), true);
        }
        public override void Tick(float dt)
        {
            if (bg == null) return;
            float w = Mathf.Max(1.2f, E.Radius * 2f), f = health.Fraction;
            Vector3 p = new Vector3(E.Pos.x, E.Pos.y + E.Radius + 0.5f, 0);
            bg.position = p; bg.localScale = new Vector3(w, 0.16f, 0.05f);
            fg.position = p + new Vector3(-(w * (1 - f)) * 0.5f, 0, -0.05f); fg.localScale = new Vector3(w * f, 0.12f, 0.05f);
        }
        public override void OnDespawn() { if (bg != null) { Object.Destroy(bg.gameObject); Object.Destroy(fg.gameObject); } }
    }

    /// <summary>Damage over time. Added on demand by shots with the Burn upgrade.</summary>
    public class Burning : EntityComponent
    {
        float dps, timeLeft, fx; Health health;
        public static void Ignite(Entity target, float dps)
        {
            var b = target.Get<Burning>() ?? target.Add<Burning>();
            b.dps = Mathf.Max(b.dps, dps); b.timeLeft = 3f;
        }
        public override void OnStart() { health = E.Get<Health>(); }
        public override void Tick(float dt)
        {
            if (health == null || timeLeft <= 0) return;
            timeLeft -= dt;
            fx -= dt;
            if (fx <= 0)
            {
                fx = 0.12f;
                Vector2 spread = E.Half.x > 0 ? new Vector2(Random.Range(-E.Half.x, E.Half.x), Random.Range(-E.Half.y, E.Half.y)) : Random.insideUnitCircle * E.Radius * 0.7f;
                Fx.Burst(E.Pos + spread, new Color(1f, 0.55f, 0.1f), 1, 1.5f, 0.2f);
            }
            health.Damage(dps * health.BurnMul * dt, null, true);
        }
    }

    /// <summary>Score and shards awarded when this entity is killed.</summary>
    public class Bounty : EntityComponent { public int Score = 100; }

    /// <summary>Despawns when it drifts off the left edge or far above/below the screen.</summary>
    public class OffscreenDespawn : EntityComponent
    {
        public override void Tick(float dt)
        {
            if (E.Pos.x < -Arena.HalfW - 4 || E.Pos.y < -Arena.HalfH - 4 || E.Pos.y > Arena.HalfH + 4) E.Despawn();
        }
    }

    /// <summary>Hurts the opposing team on touch. Ramming enemies hurt themselves too.</summary>
    public class ContactDamage : EntityComponent
    {
        public float Amount = 1f, Cooldown = 0.6f, SelfDamage = 2f, DashSelfDamage = 5f;
        float cd;
        public override void Tick(float dt)
        {
            cd -= dt;
            if (cd > 0) return;
            var own = E.Get<Health>();
            if (own != null && !own.Targetable) return;      // e.g. a boss that is still flying in
            var list = World.Instance.TeamList(Overlap.Opposing(E.Team));
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i]; if (!t.Alive || !t.Enabled) continue;
                var h = t.Get<Health>(); if (h == null || !h.Alive || !Overlap.Test(E, t)) continue;
                cd = Cooldown;
                var dash = t.Get<DashAbility>();
                bool dashing = dash != null && dash.Active;
                h.Damage(Amount, E);
                var self = E.Get<Health>();
                if (self != null && SelfDamage > 0)
                {
                    var stats = t.Get<PlayerStats>();
                    self.Damage(dashing ? DashSelfDamage * (stats != null ? stats.Damage : 1f) : SelfDamage, t);
                }
                return;
            }
        }
    }
}