using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// The trench-run turn-around. While a boss is behind you the bar charges; once full, pressing Bank barrel-rolls you
    /// off to one side (invulnerable) so the boss overshoots and you end up on its tail again.
    /// It is added to the player by the chase stage and removed when the fight ends.
    /// </summary>
    public class BankAbility : EntityComponent, IHudItem
    {
        public const float Duration = 1.0f;
        public float Charge;                     // 0..1
        public bool Armed;                       // only charges while a boss is on your tail
        public int Banks;                        // completed turn-arounds (the stage watches this)
        public int Lane = 1;                     // +1 = went right (up in a side view), -1 = went left (down)
        float t, chargeTime = 6f, laneTarget; FlightMotor motor; Health health;

        public bool Active { get { return t > 0; } }
        public bool Ready { get { return Armed && Charge >= 1f && !Active; } }

        public void Arm(float seconds) { Armed = true; chargeTime = Mathf.Max(0.1f, seconds); Charge = 0f; }
        public void Disarm() { Armed = false; Charge = 0f; }

        public override void OnStart() { motor = E.Get<FlightMotor>(); health = E.Get<Health>(); }

        public override void Tick(float dt)
        {
            if (Armed && !Active) Charge = Mathf.Min(1f, Charge + dt / chargeTime);
            var input = Services.Get<IInputSource>();
            if (Ready && input.BankPressed) Begin(Arena.Forward ? input.Move.x : input.Move.y);
            if (!Active) return;

            t -= dt;
            float progress = 1f - Mathf.Clamp01(t / Duration);
            health.Invuln = Mathf.Max(health.Invuln, 0.2f);
            if (motor != null) motor.Vy = 0f;
            if (Arena.Forward)
            {
                E.Pos.x = Mathf.MoveTowards(E.Pos.x, laneTarget, 16f * dt);
                E.Visual.rotation = Quaternion.Euler(0, 0, progress * 360f * Lane) * Quaternion.Euler(0, -90f, 0);     // a full barrel roll toward the lane
            }
            else
            {
                E.Pos.y = Mathf.MoveTowards(E.Pos.y, laneTarget, 16f * dt);
                E.Visual.rotation = Quaternion.Euler(progress * 360f * -Lane, 0, 0);
            }
            if (Random.value < 0.6f) Fx.Burst(E.Pos, new Color(1f, 0.8f, 0.4f), 1, 1f, 0.25f);
            if (t <= 0) { E.Visual.rotation = Quaternion.identity; Banks++; Disarm(); }
        }

        void Begin(float stick)
        {
            float here = Arena.Forward ? E.Pos.x : E.Pos.y;
            Lane = stick > 0.3f ? 1 : stick < -0.3f ? -1 : (here > 0 ? -1 : 1);          // neutral: away from the nearer wall
            float reach = Arena.Forward ? Arena.TrenchHalfW - 1.5f : Arena.HalfH * 0.6f;
            laneTarget = Lane * reach; t = Duration;
            health.Invuln = Mathf.Max(health.Invuln, Duration + 0.2f);
            Fx.Shake(0.3f);
        }

        // ---- HUD
        public string HudLabel { get { return "BANK  [C]"; } }
        public float HudFill { get { return Armed ? Charge : 0f; } }
        public bool HudReady { get { return Ready; } }
        public Color HudColor { get { return new Color(1f, 0.75f, 0.3f); } }
    }
}