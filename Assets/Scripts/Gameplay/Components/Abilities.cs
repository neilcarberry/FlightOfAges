using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    // Each ability is its own component, added to the player when the matching upgrade has been bought.
    // To add a new one: write the component, add a Mechanic in Mechanics.cs, use it from an era module.

    /// <summary>Blocks one hit, then recharges.</summary>
    public class ShieldAbility : EntityComponent, IDamageFilter, IHudItem
    {
        public int Level = 1; public string Label = "SHIELD";
        float cd; Transform ring; Health health;
        float Recharge { get { return 18f - 2f * Level; } }
        bool Ready { get { return cd <= 0; } }

        public override void OnStart()
        {
            health = E.Get<Health>(); health.Filters.Add(this);
            ring = new GameObject("Shield").transform; ring.SetParent(E.View.Root, false);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Prim.Part(ring, Prim.Sph, new Vector3(Mathf.Cos(a) * 1.1f, Mathf.Sin(a) * 1.1f, 0), Vector3.one * 0.22f, new Color(0.4f, 0.9f, 1f), default(Vector3), true);
            }
        }
        public bool Filter(ref DamageInfo d)
        {
            if (!Ready) return true;
            cd = Recharge; health.Invuln = 0.6f;
            Fx.Burst(E.Pos, new Color(0.4f, 0.9f, 1f), 14, 7f, 0.25f); Fx.Shake(0.25f);
            return false;
        }
        public override void Tick(float dt) { if (cd > 0) cd -= dt; ring.gameObject.SetActive(Ready); ring.Rotate(0, 0, 90 * dt); }
        public string HudLabel { get { return Label; } }
        public float HudFill { get { return 1 - Mathf.Clamp01(cd / Recharge); } }
        public bool HudReady { get { return Ready; } }
        public Color HudColor { get { return new Color(0.4f, 0.9f, 1f); } }
    }

    /// <summary>Short invulnerable burst that rams enemies.</summary>
    public class DashAbility : EntityComponent, IHudItem
    {
        public int Level = 1; public string Label = "DASH";
        float cd, timeLeft; Vector2 dir = Vector2.right; Health health; FlightMotor motor;
        float Cooldown { get { return 5f - 0.8f * Level; } }
        public bool Active { get { return timeLeft > 0; } }

        public override void OnStart() { health = E.Get<Health>(); motor = E.Get<FlightMotor>(); }
        public override void Tick(float dt)
        {
            var input = Services.Get<IInputSource>();
            if (cd > 0) cd -= dt;
            if (cd <= 0 && input.DashPressed)
            {
                cd = Cooldown; timeLeft = 0.22f; health.Invuln = Mathf.Max(health.Invuln, 0.35f);
                var m = input.Move; dir = m.sqrMagnitude > 0.1f ? m.normalized : Vector2.right; motor.Vy = 0;
                Fx.Burst(E.Pos, new Color(0.8f, 0.95f, 1f), 8, 5f, 0.2f);
            }
            if (timeLeft > 0)
            {
                timeLeft -= dt; E.Pos += dir * 30f * dt; motor.Constrain();
                if (Random.value < 0.7f) Fx.Burst(E.Pos, new Color(0.8f, 0.95f, 1f), 1, 1f, 0.25f);
            }
        }
        public string HudLabel { get { return Label; } }
        public float HudFill { get { return 1 - Mathf.Clamp01(cd / Cooldown); } }
        public bool HudReady { get { return cd <= 0; } }
        public Color HudColor { get { return new Color(0.9f, 0.95f, 1f); } }
    }

    /// <summary>Clears enemy bullets and blasts everything on screen. Limited charges per level.</summary>
    public class BombAbility : EntityComponent, IHudItem
    {
        public int Level = 1; public string Label = "BOMB"; public int Charges;
        bool init;
        public override void Tick(float dt)
        {
            if (!init) { init = true; Charges = Level; }
            if (Charges > 0 && Services.Get<IInputSource>().BombPressed) { Charges--; Detonate(); }
        }

        void Detonate()
        {
            var stats = E.Get<PlayerStats>(); float dmg = stats.Damage;
            var enemies = World.Instance.TeamList(Team.Enemy);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i]; if (!e.Alive) continue;
                if (e.Kind == "shot" || e.Kind == "column") { Fx.Burst(e.Pos, Run.Era.Accent, 2, 3f, 0.2f); e.Despawn(); continue; }
                var h = e.Get<Health>(); if (h == null) continue;
                if (e.Half.x > 0) { if (h.Targetable) h.Damage(h.Max * 0.05f + 8f * dmg, E, true); }
                else h.Damage(8f * dmg, E, true);
            }
            Fx.Burst(E.Pos, new Color(1f, 0.95f, 0.5f), 60, 22f, 0.6f);
            Fx.Shake(1.2f); Fx.Say(Label + "!");
        }
        public string HudLabel { get { return Label + " [E]  x" + Charges; } }
        public float HudFill { get { return -1; } }
        public bool HudReady { get { return Charges > 0; } }
        public Color HudColor { get { return new Color(1f, 0.9f, 0.4f); } }
    }

    /// <summary>Come back to life with half health.</summary>
    public class ReviveAbility : EntityComponent, IHudItem
    {
        public int Level = 1; public int Charges; bool init;
        public override void OnStart()
        {
            Charges = Level; init = true;
            var h = E.Get<Health>();
            h.DeathInterceptors.Add(hp =>
            {
                if (Charges <= 0) return false;
                Charges--; hp.Hp = Mathf.CeilToInt(hp.Max * 0.5f); hp.Invuln = 2.5f;
                var shots = World.Instance.TeamList(Team.Enemy);
                for (int i = 0; i < shots.Count; i++) if (shots[i].Alive && (shots[i].Kind == "shot" || shots[i].Kind == "column")) shots[i].Despawn();
                Fx.Burst(E.Pos, new Color(0.5f, 1f, 0.6f), 30, 12f, 0.35f); Fx.Say("SECOND CHANCE!");
                return true;
            });
        }
        public string HudLabel { get { return "SECOND CHANCE  x" + Charges; } }
        public float HudFill { get { return -1; } }
        public bool HudReady { get { return Charges > 0; } }
        public Color HudColor { get { return new Color(0.6f, 1f, 0.7f); } }
    }

    /// <summary>Helpers that hover beside the player and fire alongside.</summary>
    public class DroneAbility : EntityComponent
    {
        public int Level = 1;
        readonly List<Transform> drones = new List<Transform>(); float t, fireT; PlayerStats stats; EraDef era;
        public override void OnStart()
        {
            stats = E.Get<PlayerStats>(); era = Run.Era;
            for (int i = 0; i < Level; i++)
            {
                var d = new GameObject("Drone").transform;
                Prim.Part(d, Prim.Sph, Vector3.zero, new Vector3(0.7f, 0.4f, 0.4f), era.Accent, default(Vector3), true);
                Prim.Part(d, Prim.Cube, new Vector3(-0.1f, 0, 0), new Vector3(0.3f, 0.05f, 0.9f), Color.white);
                d.position = E.Pos; drones.Add(d);
            }
            E.Get<Health>().Died += (h, dd) => { foreach (var d in drones) if (d != null) d.gameObject.SetActive(false); };
        }
        public override void Tick(float dt)
        {
            t += dt; fireT -= dt;
            var input = Services.Get<IInputSource>();
            bool shoot = fireT <= 0 && (input.FireHeld || (era.Flight == FlightMode.Thrust && input.JumpHeld));
            if (shoot) fireT = Mathf.Max(0.35f, era.FireInterval * 2.2f * stats.FireDelay);
            for (int i = 0; i < drones.Count; i++)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * (1 + i / 2);
                Vector2 target = E.Pos + new Vector2(-0.3f, side * 1.7f + Mathf.Sin(t * 2f + i) * 0.25f);
                Vector2 cur = Vector2.Lerp(drones[i].position, target, 1f - Mathf.Exp(-8f * dt));
                drones[i].position = new Vector3(cur.x, cur.y, 0);
                if (shoot)
                {
                    var s = era.Shot;
                    Projectile p;
                    if (Arena.ForwardView) p = Projectile.Spawn3(Team.Player, cur, 0.5f, Vector2.zero, 26f, s.Color, 0.3f, 0.6f * stats.Damage, s.Oval, E, s.MakeVisual(0.3f));
                    else p = Projectile.Spawn(Team.Player, cur + new Vector2(0.6f, 0), new Vector2(18f, 0), s.Color, 0.25f, 0.6f * stats.Damage, s.Oval, E, s.MakeVisual(0.25f));
                    p.Life = 2f; p.Burn = stats.Burn; p.Homing = stats.Homing; p.Gravity = s.Gravity;
                }
            }
        }
        public override void OnDespawn() { foreach (var d in drones) if (d != null) Object.Destroy(d.gameObject); }
    }
}