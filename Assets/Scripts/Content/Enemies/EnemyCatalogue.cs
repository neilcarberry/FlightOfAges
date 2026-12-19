using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Content
{
    /// <summary>
    /// Every enemy type, defined once and shared by all eras (each era supplies the model and tint).
    /// An enemy = size/health/score + a Compose recipe of components + how it shows up in waves.
    /// To add one: add a Def(...) here. To make a brand-new behaviour: write an EntityComponent and use it in a recipe.
    /// </summary>
    public class EnemyCatalogue : IContentModule
    {
        public int Order { get { return 0; } }

        static IEnumerable<Vector2> Line(WaveCtx w, int n, float dx, float y) { for (int i = 0; i < n; i++) yield return new Vector2(w.X + i * dx, y); }

        public void Register()
        {
            var reg = ContentDb.Enemies;

            reg.Add(new EnemyDef { Id = "straight", Name = "Straight", MinTier = 0, Weight = 4,
                Compose = (e, c) => e.Add<DriftMove>().Init<DriftMove>(c),
                Formation = w => Line(w, 3 + w.Tier / 3, 2.6f, w.Y) });

            reg.Add(new EnemyDef { Id = "wave", Name = "Wave", MinTier = 0, Weight = 3,
                Compose = (e, c) => { var m = e.Add<DriftMove>().Init<DriftMove>(c); m.Mode = DriftMove.Weave.Sine; m.Freq = 2.2f; },
                Formation = w => Line(w, 3 + Random.Range(0, 3), 2.2f, Mathf.Clamp(w.Y, w.Lo + 3, w.Hi - 3)) });

            reg.Add(new EnemyDef { Id = "swarm", Name = "Swarm", Size = 0.55f, HpMul = 0.4f, Score = 40, MinTier = 1, Weight = 2,
                TintFn = t => t * 1.15f,
                Compose = (e, c) => { var m = e.Add<DriftMove>().Init<DriftMove>(c); m.VxMul = 1.3f; m.Mode = DriftMove.Weave.Sine; m.Freq = 5f; m.FixedAmp = 1.1f; },
                Formation = w => SwarmFormation(w) });

            reg.Add(new EnemyDef { Id = "dive", Name = "Diver", Score = 120, MinTier = 1, Weight = 2,
                Compose = (e, c) => e.Add<DiveMove>().Init<DiveMove>(c),
                Formation = w => { var l = new List<Vector2>(); for (int i = 0; i < 2; i++) l.Add(new Vector2(w.X + i * 3f, Random.Range(w.Lo, w.Hi))); return l; } });

            reg.Add(new EnemyDef { Id = "bomber", Name = "Bomber", Size = 1.25f, HpMul = 2f, Score = 200, MinTier = 2, Weight = 2,
                TintFn = t => Color.Lerp(t, Color.white, 0.3f),
                Compose = (e, c) =>
                {
                    e.Add<DriftMove>().Init<DriftMove>(c).VxMul = 0.9f;
                    var b = e.Add<BombDropper>(); b.Color = c.Tint + new Color(0.5f, 0.3f, 0.1f);
                },
                Formation = w => { var l = new List<Vector2>(); int n = 1 + w.Tier / 5; for (int i = 0; i < n; i++) l.Add(new Vector2(w.X + i * 5f, Random.Range(w.Hi - 3f, w.Hi))); return l; } });

            reg.Add(new EnemyDef { Id = "shooter", Name = "Shooter", Size = 1.1f, HpMul = 1.5f, Score = 250, MinTier = 2, Weight = 2,
                TintFn = t => Color.Lerp(t, Color.white, 0.15f),
                Compose = (e, c) =>
                {
                    e.Add<HoldMove>().Init<HoldMove>(c);
                    var g = e.Add<AimedGun>(); g.ShotSpeed = 6f + c.Era.Index; g.Color = c.Tint + new Color(0.4f, 0.4f, 0.4f);
                },
                Formation = w => { var l = new List<Vector2>(); int n = 1 + w.Tier / 4; for (int i = 0; i < n; i++) l.Add(new Vector2(w.X + i * 2f, Random.Range(w.Lo + 1, w.Hi))); return l; } });

            reg.Add(new EnemyDef { Id = "charger", Name = "Charger", Size = 1.1f, HpMul = 2f, Score = 220, MinTier = 3, Weight = 2,
                TintFn = t => Color.Lerp(t, new Color(0.9f, 0.15f, 0.1f), 0.45f),
                Compose = (e, c) => e.Add<ChargeMove>().Init<ChargeMove>(c),
                Formation = w => { var l = new List<Vector2>(); for (int i = 0; i < 2; i++) l.Add(new Vector2(w.X + i * 4f, Random.Range(w.Lo, w.Hi))); return l; } });

            reg.Add(new EnemyDef { Id = "zigzag", Name = "Zigzag", Size = 0.9f, Score = 120, MinTier = 3, Weight = 2,
                Compose = (e, c) => { var m = e.Add<DriftMove>().Init<DriftMove>(c); m.Mode = DriftMove.Weave.Square; m.Freq = 1.6f; },
                Formation = w => Line(w, 3, 2.5f, Mathf.Clamp(w.Y, w.Lo + 3, w.Hi - 3)) });

            reg.Add(new EnemyDef { Id = "tank", Name = "Tank", Size = 1.9f, HpMul = 5f, Score = 450, MinTier = 4, Weight = 2,
                TintFn = t => t * 0.7f,
                Compose = (e, c) =>
                {
                    var m = e.Add<HoldMove>().Init<HoldMove>(c); m.ApproachMul = 0.6f; m.LeaveAfter = 16f; m.LeaveMul = 0.5f; m.BobAmp = 0.8f; m.BobFreq = 0.8f;
                    var g = e.Add<AimedGun>(); g.MinInterval = g.MaxInterval = 2.4f; g.ShotSpeed = 5.5f + c.Era.Index * 0.5f; g.Spreads = new[] { -14f, 0f, 14f };
                    g.Color = c.Tint + new Color(0.4f, 0.4f, 0.4f);
                },
                Formation = w => { var l = new List<Vector2>(); int n = w.Tier >= 7 ? 2 : 1; for (int i = 0; i < n; i++) l.Add(new Vector2(w.X + i * 4f, Mathf.Clamp(Random.Range(w.Lo, w.Hi), w.Lo + 1.5f, w.Hi - 1.5f))); return l; } });

            reg.Add(new EnemyDef { Id = "splitter", Name = "Splitter", Size = 1.35f, HpMul = 2.5f, Score = 220, MinTier = 4, Weight = 2,
                TintFn = t => Color.Lerp(t, new Color(0.4f, 0.9f, 0.3f), 0.45f),
                Compose = (e, c) =>
                {
                    var m = e.Add<DriftMove>().Init<DriftMove>(c); m.VxMul = 0.7f; m.Mode = DriftMove.Weave.Sine; m.Freq = 1.4f; m.AmpMul = 0.6f;
                    var s = e.Add<SplitOnDeath>(); s.EnemyId = "swarm"; s.Count = 2; s.Speed = c.Speed;
                },
                Formation = w => { var l = new List<Vector2>(); int n = 1 + w.Tier / 6; for (int i = 0; i < n; i++) l.Add(new Vector2(w.X + i * 3.5f, Mathf.Clamp(w.Y, w.Lo + 2, w.Hi - 2))); return l; } });
        }

        static IEnumerable<Vector2> SwarmFormation(WaveCtx w)
        {
            int n = 5 + w.Tier / 2;
            for (int i = 0; i < n; i++) yield return new Vector2(w.X + Random.Range(0f, 5f), Mathf.Clamp(w.Y + Random.Range(-1.8f, 1.8f), w.Lo, w.Hi));
        }
    }
}