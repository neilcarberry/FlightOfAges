using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Base for enemy movement. Compose one onto an entity; Init copies the shared spawn data.</summary>
    public abstract class Mover : EntityComponent
    {
        public float Speed = 4f, BaseY, Phase, Amp = 2f;
        protected float T;
        public T Init<T>(EnemyCtx ctx) where T : Mover
        {
            Speed = ctx.Speed; BaseY = E.Pos.y; Phase = Random.value * 6f; Amp = Random.Range(1.5f, 3f);
            return (T)this;
        }
    }

    /// <summary>Drifts left across the screen, optionally weaving up and down (straight, wave, zigzag, swarm...).</summary>
    public class DriftMove : Mover
    {
        public enum Weave { None, Sine, Square }
        public float VxMul = 1f, Freq = 2.2f, AmpMul = 1f, FixedAmp = -1f; public Weave Mode;
        public override void Tick(float dt)
        {
            T += dt;
            E.Pos.x -= Speed * VxMul * dt;
            float amp = FixedAmp >= 0 ? FixedAmp : Amp * AmpMul;
            if (Mode == Weave.Sine) E.Pos.y = BaseY + Mathf.Sin(T * Freq + Phase) * amp;
            else if (Mode == Weave.Square) E.Pos.y += Mathf.Sign(Mathf.Sin(T * Freq + Phase)) * Speed * 0.8f * dt;
        }
    }

    /// <summary>Slides in, then swoops toward the player's height.</summary>
    public class DiveMove : Mover
    {
        bool dived;
        public override void Tick(float dt)
        {
            E.Pos.x -= Speed * dt * (dived ? 1.4f : 0.8f);
            var p = Run.Player;
            if (!dived && E.Pos.x < Arena.HalfW * 0.7f && p != null) dived = true;
            if (dived && p != null) E.Pos.y += Mathf.Clamp(p.Pos.y - E.Pos.y, -1f, 1f) * Speed * 0.9f * dt;
        }
    }

    /// <summary>Flies in to a firing position, hovers (bobbing), then eventually leaves.</summary>
    public class HoldMove : Mover
    {
        public float ApproachMul = 1.4f, LeaveAfter = 9f, LeaveMul = 1f, BobAmp = 1.2f, BobFreq = 1.3f;
        float holdX; bool init;
        public override void Tick(float dt)
        {
            if (!init) { init = true; holdX = Arena.HalfW - Random.Range(2.5f, 7f); }
            T += dt;
            if (E.Pos.x > holdX) E.Pos.x -= Speed * ApproachMul * dt; else if (T > LeaveAfter) E.Pos.x -= Speed * LeaveMul * dt;
            E.Pos.y = BaseY + Mathf.Sin(T * BobFreq + Phase) * BobAmp;
        }
    }

    /// <summary>Approach, flash a warning, then rush at where the player was.</summary>
    public class ChargeMove : Mover
    {
        int state; float stateT; Vector2 dir; float holdX; bool init;
        public override void Tick(float dt)
        {
            if (!init) { init = true; holdX = Arena.HalfW - Random.Range(2.5f, 7f); }
            T += dt; var p = Run.Player;
            var baseScale = E.Visual.localScale.x;
            if (state == 0) { E.Pos.x -= Speed * 1.6f * dt; if (E.Pos.x <= holdX) { state = 1; stateT = 1.1f; pulseBase = baseScale; } }
            else if (state == 1)
            {
                stateT -= dt;
                if (p != null) E.Pos.y = Mathf.MoveTowards(E.Pos.y, p.Pos.y, 4f * dt);
                E.Visual.localScale = Vector3.one * pulseBase * (1f + 0.12f * Mathf.Sin(T * 35f));
                if (stateT <= 0)
                {
                    state = 2; E.Visual.localScale = Vector3.one * pulseBase;
                    dir = p != null ? (p.Pos - E.Pos).normalized : Vector2.left;
                    dir.x = Mathf.Min(dir.x, -0.5f); dir.Normalize();
                }
            }
            else E.Pos += dir * Speed * 3.2f * dt;
        }
        float pulseBase = 1f;
    }

    /// <summary>Fires aimed shots (one or a fan) at the player on a timer, once on screen.</summary>
    public class AimedGun : EntityComponent
    {
        public float MinInterval = 1.4f, MaxInterval = 2.2f, ShotSpeed = 6f; public float[] Spreads = { 0f }; public Color Color = Color.white;
        float t = -1f;
        public override void Tick(float dt)
        {
            if (t < 0) t = Random.Range(0.8f, 1.8f);
            t -= dt;
            var p = Run.Player;
            if (t > 0 || E.Pos.x > Arena.HalfW - 1 || p == null || !Run.PlayerAlive) return;
            t = Random.Range(MinInterval, MaxInterval);
            Vector2 d = (p.Pos - E.Pos).normalized;
            foreach (float s in Spreads)
            {
                float a = Mathf.Atan2(d.y, d.x) + s * Mathf.Deg2Rad;
                Projectile.Spawn(Team.Enemy, E.Pos + d * E.Radius, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ShotSpeed, Color, 0.3f, 1f, true, E);
            }
        }
    }

    /// <summary>Drops bombs while flying across the screen.</summary>
    public class BombDropper : EntityComponent
    {
        public float Interval = 1.1f; public Color Color = Color.white;
        float t = 1f;
        public override void Tick(float dt)
        {
            t -= dt;
            if (t > 0 || E.Pos.x > Arena.HalfW - 1 || E.Pos.x < -Arena.HalfW + 2) return;
            t = Interval;
            var b = Projectile.Spawn(Team.Enemy, E.Pos + new Vector2(0, -E.Radius), new Vector2(-1f, -1f), Color, 0.45f, 1f, false, E);
            b.Gravity = 7f; b.Life = 4f;
        }
    }

    /// <summary>Spawns other enemies when this one dies (the Splitter).</summary>
    public class SplitOnDeath : EntityComponent
    {
        public string EnemyId = "swarm"; public int Count = 2; public float Speed = 4f; public Color Tint = Color.white;
        public override void OnStart()
        {
            E.Get<Health>().Died += (h, d) =>
            {
                for (int i = 0; i < Count; i++)
                    EnemyFactory.Spawn(ContentDb.Enemies.Get(EnemyId), Run.Era, E.Pos + new Vector2(0, (i == 0 ? -1 : 1) * 0.8f), Difficulty.EnemyHp(), Speed);
            };
        }
    }
}