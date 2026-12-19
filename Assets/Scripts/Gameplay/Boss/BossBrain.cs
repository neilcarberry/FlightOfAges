using System.Collections;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Drives a boss: flies in, then cycles through its attack patterns (faster as health drops), hovers, and dies
    /// with a big explosion. Patterns are plain <see cref="IBossPattern"/> coroutines that use this class's helpers.
    /// </summary>
    public class BossBrain : EntityComponent
    {
        public BossDef Def;
        public float RestX, TargetY;
        public Health Hp { get; private set; }
        List<IBossPattern> patterns; Transform model; float t; bool dead;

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
            model = Prim.Find(E.Visual, "model");
            RestX = Arena.HalfW - E.Half.x - 1.5f;
            Hp.Damaged += (h, d) => { punch = 0.06f; };
            Hp.Died += (h, d) => StartCoroutine(Die());
            StartCoroutine(Fight());
        }

        float punch;

        /// <summary>Wait that only counts down while the game is running.</summary>
        public IEnumerator Wait(float s)
        {
            while (s > 0) { s -= GameTime.Delta; yield return null; }
        }

        IEnumerator Fight()
        {
            Fx.Say(Def.Name, "WARNING");
            while (E.Pos.x > RestX) { E.Pos.x -= 7f * GameTime.Delta; yield return null; }
            Hp.Targetable = true;
            yield return Wait(1f);
            int i = 0;
            while (!dead)
            {
                var p = patterns[i++ % patterns.Count];
                int ph = Phase;
                yield return StartCoroutine(p.Run(this, ph));
                yield return Wait(Mathf.Lerp(1.6f, 0.7f, ph / 2f));
            }
        }

        public override void Tick(float dt)
        {
            t += dt;
            if (dead || !Hp.Targetable) return;
            // idle hover: drift toward TargetY, which wanders unless a pattern set it
            if (Mathf.Abs(TargetY - E.Pos.y) < 0.3f || t % 5f < dt) TargetY = Random.Range(-Arena.HalfH * 0.4f, Arena.HalfH * 0.4f);
            E.Pos.y = Mathf.MoveTowards(E.Pos.y, TargetY, (2.5f + Phase) * dt);
            punch -= dt;
            if (model != null) model.localScale = Vector3.one * (1f + (punch > 0 ? 0.04f : 0f));
        }

        IEnumerator Die()
        {
            dead = true; Hp.Targetable = false;
            Hostiles.Clear();
            for (int i = 0; i < 18; i++)
            {
                Fx.Burst(E.Pos + new Vector2(Random.Range(-E.Half.x, E.Half.x), Random.Range(-E.Half.y, E.Half.y)), new Color(1f, 0.6f, 0.2f), 10, 9f, 0.6f);
                Fx.Shake(0.4f);
                float w = 0.12f; while (w > 0) { w -= Time.deltaTime; yield return null; }
            }
            Fx.Burst(E.Pos, Color.white, 60, 14f, 0.7f);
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