using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>All numbers upgrades can change. Starts at defaults; each purchased upgrade nudges them (see Mechanics).</summary>
    public class PlayerStats : EntityComponent
    {
        public float Damage = 1f, FireDelay = 1f, SpeedMul = 1f, GravityMul = 1f, LiftMul = 1f, FallCap = 1f;
        public int MaxHp = 5, ExtraShots, Pierce, Burn, Homing, Magnet;
        /// <summary>Rough overall offence multiplier, used to keep boss health meaningful as you grow.</summary>
        public float PowerFactor { get { return Damage / FireDelay * (1f + 0.4f * ExtraShots); } }
    }

    /// <summary>Something the HUD can list (an ability with a cooldown bar or a charge count).</summary>
    public interface IHudItem
    {
        string HudLabel { get; }
        float HudFill { get; }          // 0..1 for a bar, or -1 for none
        bool HudReady { get; }
        Color HudColor { get; }
    }

    /// <summary>Movement: flap / glide / thrust per era, plus floor, ceiling and screen-edge handling.</summary>
    public class FlightMotor : EntityComponent
    {
        public EraDef Era; public float Vy;
        PlayerStats stats; Health health; ModelRig rig; float flapT, t;

        public override void OnStart() { stats = E.Get<PlayerStats>(); health = E.Get<Health>(); rig = E.Get<ModelRig>(); }

        public override void Tick(float dt)
        {
            var input = Services.Get<IInputSource>(); input.Update(dt); t += dt;
            var mv = input.Move; float h = mv.x, v = mv.y;
            float speedX = Era.MoveSpeed * stats.SpeedMul;
            var dash = E.Get<DashAbility>();

            if (dash == null || !dash.Active)
            {
                E.Pos.x += h * speedX * dt;
                switch (Era.Flight)
                {
                    case FlightMode.Flap:
                        Vy -= Era.Gravity * stats.GravityMul * dt;
                        if (input.FlapPressed) { Vy = Era.FlapImpulse; flapT = 0.35f; }
                        Vy = Mathf.Clamp(Vy, -14f * stats.FallCap, Era.FlapImpulse);
                        break;
                    case FlightMode.Glide:
                        Vy -= Era.Gravity * stats.GravityMul * dt;
                        if (input.UpHeld || input.JumpHeld) { Vy += Era.LiftAccel * stats.LiftMul * dt; flapT = 0.1f; }
                        if (v < -0.3f) Vy -= 8f * dt;
                        Vy = Mathf.Clamp(Vy, -9f * stats.FallCap, 7f);
                        break;
                    default:
                        Vy = Mathf.MoveTowards(Vy, v * speedX, 45f * dt);
                        break;
                }
                E.Pos.y += Vy * dt;
            }
            Constrain();

            // wing animation
            float a = flapT > 0 ? Mathf.Sin((0.35f - flapT) / 0.35f * Mathf.PI) * 55f - 15f : -10f + Mathf.Sin(t * 3f) * 5f;
            rig.Flap = a; if (flapT > 0) flapT -= dt;
            rig.Level = dash != null && dash.Active;
        }

        /// <summary>Keep the player on screen; the floor hurts (and bounces) in eras that have ground.</summary>
        public void Constrain()
        {
            float floor = Era.HasGround ? Arena.FloorTop + E.Radius : -Arena.HalfH + 0.8f;
            if (E.Pos.y < floor)
            {
                E.Pos.y = floor;
                if (Era.HasGround) { Vy = Era.Flight != FlightMode.Thrust ? 8f : 6f; health.Damage(1); }
                else Vy = Mathf.Max(Vy, 0);
            }
            if (E.Pos.y > Arena.HalfH - 0.8f) { E.Pos.y = Arena.HalfH - 0.8f; Vy = Mathf.Min(Vy, 0); }
            E.Pos.x = Mathf.Clamp(E.Pos.x, -Arena.HalfW + 1.1f, Arena.HalfW - 1.1f);
        }
    }

    /// <summary>Fires the era's basic shot, shaped by upgrades (damage, rate, extra shots, pierce, burn, homing).</summary>
    public class PlayerWeapon : EntityComponent
    {
        public EraDef Era; PlayerStats stats; float fireT;
        public override void OnStart() { stats = E.Get<PlayerStats>(); }

        public static float Dps(EraDef era) { return era.BaseShots / era.FireInterval; }

        public override void Tick(float dt)
        {
            var input = Services.Get<IInputSource>();
            fireT -= dt;
            bool fire = input.FireHeld || (Era.Flight == FlightMode.Thrust && input.JumpHeld);
            if (fire && fireT <= 0) { fireT = Era.FireInterval * stats.FireDelay; Shoot(); }
        }

        void Shoot()
        {
            int n = Era.BaseShots + stats.ExtraShots; var s = Era.Shot;
            for (int i = 0; i < n; i++)
            {
                float k = i - (n - 1) * 0.5f, ang = k * 5f, yoff = k * 0.25f;
                var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var p = Projectile.Spawn(Team.Player, E.Pos + new Vector2(1.2f * ModelScale.Player + 0.2f, yoff), dir * s.Speed, s.Color, s.Size, stats.Damage, s.Oval, E);
                p.Life = 2f; p.Pierce = stats.Pierce; p.Burn = stats.Burn; p.Homing = stats.Homing; p.Gravity = s.Gravity;
            }
        }
    }

    /// <summary>Reacts to the player being hit or killed: invulnerability frames, blinking, screen shake, death.</summary>
    public class PlayerView : EntityComponent
    {
        Health health; float t;
        public override void OnStart()
        {
            health = E.Get<Health>();
            health.Damaged += (h, d) =>
            {
                health.Invuln = 1.6f;
                Fx.Burst(E.Pos, new Color(1f, 0.3f, 0.2f), 10, 6f); Fx.Shake(0.5f);
            };
            health.Died += (h, d) =>
            {
                Fx.Burst(E.Pos, new Color(1f, 0.6f, 0.2f), 30, 10f, 0.5f);
                E.Enabled = false;
                EventBus.Publish(new PlayerDied());
            };
        }
        public override void Tick(float dt)
        {
            t += dt;
            var dash = E.Get<DashAbility>();
            bool show = health.Invuln <= 0 || (dash != null && dash.Active) || Mathf.FloorToInt(t * 20f) % 2 == 0;
            foreach (var r in E.Visual.GetComponentsInChildren<Renderer>()) r.enabled = show;
        }
    }
}