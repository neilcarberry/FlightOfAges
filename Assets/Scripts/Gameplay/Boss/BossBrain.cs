using System.Collections;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Drives a boss. The boss's <see cref="IBossStage"/> decides what the fight looks like (side duel, top-down orbit,
    /// trench chase...); this class holds what every fight shares: health phases, the attack helpers, the hit flash and
    /// the big explosion on death. Attacks are plain <see cref="IBossPattern"/> coroutines.
    /// </summary>
    public class BossBrain : EntityComponent
    {
        public BossDef Def;
        public float RestX, TargetY;
        /// <summary>An attack is flying the boss itself (a swoop): the stage's idle hover keeps its hands off.</summary>
        public bool Steering;
        public Health Hp { get; private set; }
        public IBossStage Stage { get; private set; }
        public IList<IBossPattern> Patterns { get { return patterns; } }
        public bool Dead { get { return dead; } }
        public float Age { get; private set; }
        List<IBossPattern> patterns; Transform model; bool dead, exited; Coroutine fight, attack;

        public int Phase { get { float r = Hp.Fraction; return r > 0.66f ? 0 : r > 0.33f ? 1 : 2; } }
        public Color ShotColor { get { return Def.ShotColor; } }
        public Color WarnColor { get { return Def.WarnColor; } }
        public Vector2 Pos { get { return E.Pos; } set { E.Pos = value; } }
        public Vector2 Half { get { return E.Half; } }
        public Vector2 Muzzle { get { return E.Pos + new Vector2(-E.Half.x, 0); } }
        public Entity Player { get { return Run.PlayerAlive ? Run.Player : null; } }

        public override void OnStart()
        {
            Hp = E.Get<Health>(); patterns = Def.Patterns();
            Stage = Def.Stage != null ? Def.Stage() : new SideStage();
            model = Prim.Find(E.Visual, "model");
            RestX = Arena.HalfW - E.Half.x - 1.5f;
            Hp.Damaged += (h, d) => { punch = 0.06f; };
            Hp.Died += (h, d) => StartCoroutine(Die());
            fight = StartCoroutine(Stage.Fight(this));
        }

        float punch;

        /// <summary>Wait that only counts down while the game is running.</summary>
        public IEnumerator Wait(float s)
        {
            while (s > 0) { s -= GameTime.Delta; yield return null; }
        }

        /// <summary>Start an attack. Yield the result to wait for it; <see cref="StopAttack"/> cuts it short.</summary>
        public Coroutine Attack(IBossPattern p, int phase)
        {
            StopAttack();
            attack = StartCoroutine(p.Run(this, phase));
            return attack;
        }
        public void StopAttack() { if (attack != null) StopCoroutine(attack); attack = null; }

        public override void Tick(float dt)
        {
            Age += dt;
            if (dead) return;
            Stage.Tick(this, dt);
            punch -= dt;
            if (model != null) model.localScale = Vector3.one * (1f + (punch > 0 ? 0.04f : 0f));
        }

        void ExitStage() { if (!exited && Stage != null) { exited = true; Stage.Exit(this); } }
        public override void OnDespawn() { ExitStage(); }

        IEnumerator Die()
        {
            dead = true; Hp.Targetable = false;
            if (fight != null) StopCoroutine(fight);        // a dying boss stops attacking
            StopAttack();
            Hostiles.Clear();
            var dying = Stage as IDyingStage;
            if (dying != null) for (var it = dying.Dying(this); it.MoveNext();) yield return it.Current;     // its own death scene first
            ExitStage();                                    // then the trench opens / the ring fades
            for (int i = 0; i < (dying != null ? 0 : 18); i++)
            {
                Fx.Burst(E.Pos + new Vector2(Random.Range(-E.Half.x, E.Half.x), Random.Range(-E.Half.y, E.Half.y)), new Color(1f, 0.6f, 0.2f), 10, 9f, 0.6f, E.Depth);
                Fx.Shake(0.4f);
                float w = 0.12f; while (w > 0) { w -= Time.deltaTime; yield return null; }
            }
            Fx.Burst(E.Pos, Color.white, 60, 14f, 0.7f, E.Depth);
            Rewards.AddScore(5000);
            Run.Boss = null;
            E.Despawn();
            EventBus.Publish(new BossDefeated());
        }
    }

    /// <summary>Clears enemy ships and bullets (boss spawn / boss death).</summary>
    public static class Hostiles
    {
        public static void Clear()
        {
            var list = World.Instance.TeamList(Team.Enemy);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i]; if (!e.Alive || e.Kind == "boss") continue;
                if (e.Kind.StartsWith("enemy")) Fx.Burst(e.Pos, Color.white, 6, 5f);
                e.Despawn();
            }
        }
    }
}