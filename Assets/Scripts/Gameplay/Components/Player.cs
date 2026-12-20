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
        PlayerStats stats; Health health; ModelRig rig; float flapT, t, lastDt = 0.016f; Vector3 baseScale; float baseRadius;

        public override void OnStart() { stats = E.Get<PlayerStats>(); health = E.Get<Health>(); rig = E.Get<ModelRig>(); baseScale = E.Visual.localScale; baseRadius = E.Radius; }

        public override void Tick(float dt)
        {
            var input = Services.Get<IInputSource>(); input.Update(dt); t += dt; lastDt = dt;
            if (Arena.Intro) return;                                                   // the launch scene is moving the player
            var bank = E.Get<BankAbility>();
            var mv = input.Move; float h = mv.x, v = mv.y;
            float speedX = Era.MoveSpeed * stats.SpeedMul;
            var dash = E.Get<DashAbility>();

            if ((dash == null || !dash.Active) && (bank == null || !bank.Active))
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
            if (Arena.Forward && Arena.ForwardBlend < 1f) E.Pos.x = Mathf.MoveTowards(E.Pos.x, 0f, 6f * dt);        // drift to the middle of the trench
            Constrain();

            // wing animation
            float a = flapT > 0 ? Mathf.Sin((0.35f - flapT) / 0.35f * Mathf.PI) * 55f - 15f : -10f + Mathf.Sin(t * 3f) * 5f;
            rig.Flap = a; if (flapT > 0) flapT -= dt;
            rig.Level = dash != null && dash.Active;
            PoseForView();
        }

        /// <summary>Boss fights that change the view pose the model themselves: top-down (flat, nose to the centre) or from behind.</summary>
        void PoseForView()
        {
            // a smaller ship in the orbit fight: more room to weave, and a smaller target
            float s = Arena.Orbit ? Mathf.Lerp(1f, Arena.OrbitShipScale, Arena.OrbitBlend) : 1f;
            E.Visual.localScale = baseScale * s; E.Radius = baseRadius * s;
            bool top = Arena.Orbit && Arena.OrbitBlend > 0f, fwd = Arena.Forward && Arena.ForwardBlend > 0f;
            rig.Locked = top || fwd;
            if (!rig.Locked) return;
            Quaternion target; float blend;
            if (fwd)
            {
                // seen from behind: nose into the screen, rolling into sideways turns and pitching with climbs
                float roll = Mathf.Clamp(E.Vel.x * 2.2f, -35f, 35f), pitch = Mathf.Clamp(-E.Vel.y * 1.5f, -25f, 25f);
                target = Quaternion.Euler(pitch, 0, roll) * Quaternion.Euler(0, -90f, 0); blend = Arena.ForwardBlend;
            }
            else
            {
                Vector2 to = Arena.OrbitCentre - E.Pos;
                target = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg) * Quaternion.Euler(-90f, 0, 0); blend = Arena.OrbitBlend;
            }
            E.Visual.rotation = Quaternion.Slerp(Quaternion.identity, target, blend);
        }

        /// <summary>Keep the player on screen; the floor hurts (and bounces) in eras that have ground.</summary>
        public void Constrain()
        {
            if (Arena.Forward) { ConstrainTunnel(); return; }
            float floor = Era.HasGround ? Arena.FloorTop + E.Radius : -Arena.HalfH + 0.8f;
            if (E.Pos.y < floor)
            {
                E.Pos.y = floor;
                if (Era.HasGround) { Vy = Era.Flight != FlightMode.Thrust ? 8f : 6f; health.Damage(1); }
                else Vy = Mathf.Max(Vy, 0);
            }
            if (E.Pos.y > Arena.HalfH - 0.8f) { E.Pos.y = Arena.HalfH - 0.8f; Vy = Mathf.Min(Vy, 0); }
            E.Pos.x = Mathf.Clamp(E.Pos.x, -Arena.HalfW + 1.1f, Arena.HalfW - 1.1f);
            if (Arena.Orbit)
            {
                // stay in the ring around the centre: the walls of the fight are circular, not the screen edge
                Vector2 d = E.Pos - Arena.OrbitCentre; float r = d.magnitude;
                if (r < 0.01f) { d = Vector2.left; r = 0.01f; }
                float want = Mathf.Clamp(r, Arena.OrbitMin, Arena.OrbitMax);
                // the walls are solid once the fight has started; while it is starting you are drawn in smoothly,
                // and the inner edge (the station itself) is never soft
                bool drawingIn = Arena.OrbitBlend < 1f && r > Arena.OrbitMax;
                float newR = drawingIn ? Mathf.MoveTowards(r, want, 8f * lastDt + 0.001f) : want;
                if (!Mathf.Approximately(r, newR)) E.Pos = Arena.OrbitCentre + d / r * newR;
            }
        }

        /// <summary>Trench run: four walls. They only hurt once they have finished closing in.</summary>
        void ConstrainTunnel()
        {
            float hw = Arena.TrenchHalfW - E.Radius - 0.1f, hh = Arena.TrenchHalf - E.Radius - 0.1f; bool hit = false;
            if (E.Pos.x < -hw) { E.Pos.x = -hw; hit = true; if (Arena.TrenchLocked) E.Pos.x += 0.4f; }
            else if (E.Pos.x > hw) { E.Pos.x = hw; hit = true; if (Arena.TrenchLocked) E.Pos.x -= 0.4f; }
            if (E.Pos.y < -hh) { E.Pos.y = -hh; hit = true; Vy = Arena.TrenchLocked ? 6f : Mathf.Max(Vy, 0); }
            else if (E.Pos.y > hh) { E.Pos.y = hh; hit = true; Vy = Arena.TrenchLocked ? -6f : Mathf.Min(Vy, 0); }
            if (hit && Arena.TrenchLocked) health.Damage(1);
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
            fireT -= dt; if (Arena.Intro) return;
            bool fire = input.FireHeld || (Era.Flight == FlightMode.Thrust && input.JumpHeld);
            if (fire && fireT <= 0) { fireT = Era.FireInterval * stats.FireDelay; Shoot(); }
        }

        /// <summary>Straight ahead normally; in top-down fights always toward the centre.</summary>
        Vector2 Forward()
        {
            if (Arena.ForwardView) return Vector2.zero;
            if (!Arena.TopDown) return Vector2.right;
            Vector2 to = Arena.OrbitCentre - E.Pos;
            return to.sqrMagnitude < 0.01f ? Vector2.right : to.normalized;
        }

        /// <summary>Trench run: shots fly straight down the trench, side by side, drifting slightly apart.</summary>
        void ShootDownTrench(int n, ShotStyle s)
        {
            for (int i = 0; i < n; i++)
            {
                float k = i - (n - 1) * 0.5f;
                var p = Projectile.Spawn3(Team.Player, E.Pos + new Vector2(k * 0.4f, 0), 0.5f, new Vector2(k * 0.8f, 0), s.Speed * 1.3f, s.Color, s.Size * 1.3f, stats.Damage, s.Oval, E, s.MakeVisual(s.Size * 1.3f));
                p.Life = 2.5f; p.Pierce = stats.Pierce; p.Burn = stats.Burn; p.Homing = stats.Homing;
            }
        }
        void Shoot()
        {
            int n = Era.BaseShots + stats.ExtraShots; var s = Era.Shot;
            float close = Arena.TopDown ? Arena.OrbitDamage((E.Pos - Arena.OrbitCentre).magnitude) : 1f;      // close to the station hits harder
            if (close != 1f) { s = new ShotStyle { Color = Color.Lerp(s.Color, Color.white, Mathf.Clamp01(close - 1f) * 0.6f), Size = s.Size * Mathf.Sqrt(close), Speed = s.Speed, Gravity = s.Gravity, Oval = s.Oval, Model = s.Model }; }
            if (Arena.ForwardView) { ShootDownTrench(n, s); return; }
            Vector2 fwd = Forward(), side = new Vector2(-fwd.y, fwd.x); float baseAng = Mathf.Atan2(fwd.y, fwd.x);
            for (int i = 0; i < n; i++)
            {
                float k = i - (n - 1) * 0.5f, ang = k * 5f, yoff = k * 0.25f;
                float a = baseAng + ang * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var p = Projectile.Spawn(Team.Player, E.Pos + fwd * (1.2f * ModelScale.Player + 0.2f) + side * yoff, dir * s.Speed, s.Color, s.Size, stats.Damage * close, s.Oval, E, s.MakeVisual(s.Size));
                p.Life = 2f; p.Pierce = stats.Pierce; p.Burn = stats.Burn; p.Homing = stats.Homing; p.Gravity = s.Gravity;
            }
        }
    }

    /// <summary>Reacts to the player being hit or killed: invulnerability frames, blinking, screen shake, death.</summary>
    public class PlayerView : EntityComponent
    {
        Health health; float t; Renderer[] rends; int shown = -1;
        public override void OnStart()
        {
            health = E.Get<Health>();
            rends = E.Visual.GetComponentsInChildren<Renderer>();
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
            bool show = Arena.Intro || health.Invuln <= 0 || (dash != null && dash.Active) || Mathf.FloorToInt(t * 20f) % 2 == 0;
            if (shown == (show ? 1 : 0)) return;                                // only touch the renderers when the blink flips
            shown = show ? 1 : 0;
            foreach (var r in rends) if (r != null) r.enabled = show;
        }
    }
}