using SkyAges.Gameplay;
using UnityEngine;
using S = SkyAges.Gameplay.Sculpt;

namespace SkyAges.Content
{
    /// <summary>
    /// The caveman's ammunition: thrown stones. Six rock shapes (lumpy pebbles, chipped flints, flat skimmers...) in six
    /// kinds of stone, each throw picks one at random, sizes and turns it, and sends it tumbling with a puff of dust behind.
    /// </summary>
    public static class Stones
    {
        public const int Shapes = 6;
        static readonly Color[] Kinds =
        {
            new Color(0.85f, 0.84f, 0.8f),   // granite
            new Color(0.78f, 0.62f, 0.48f),  // sandstone
            new Color(0.95f, 0.86f, 0.66f),  // limestone
            new Color(0.5f, 0.5f, 0.56f),    // flint
            new Color(0.8f, 0.52f, 0.44f),   // red ironstone
            new Color(0.68f, 0.74f, 0.6f),   // mossy
        };
        // per shape: proportions, how many chipped faces, how lumpy
        static readonly Vector3[] Proportions = { new Vector3(1f, 0.85f, 0.9f), new Vector3(1.25f, 0.7f, 0.8f), new Vector3(0.95f, 0.95f, 0.9f), new Vector3(1.2f, 0.55f, 0.95f), new Vector3(1.05f, 0.8f, 0.7f), new Vector3(0.9f, 1f, 0.85f) };
        static readonly int[] Chips = { 2, 5, 0, 3, 6, 1 };

        public static Transform Build(float size)
        {
            Prim.Era = 0;
            int shape = Random.Range(0, Shapes);
            var root = new GameObject("Stone").transform;
            var spin = Prim.Pivot(root, "spin", Vector3.zero);
            var tint = Kinds[Random.Range(0, Kinds.Length)] * Random.Range(0.88f, 1.08f); tint.a = 1f;
            S.Part(spin, "rock", S.Cached("stone" + shape, () => Rock(shape)), Vector3.zero, Prim.HasTex("stone") ? "stone" : null, tint, 0.08f);
            spin.localScale = Vector3.one * size * Random.Range(0.85f, 1.25f);
            spin.localRotation = Random.rotation;
            var s = root.gameObject.AddComponent<Spin>(); s.Target = spin; s.Axis = (Vector3.forward + Random.insideUnitSphere * 0.6f).normalized; s.Rate = -Random.Range(300f, 800f);
            Missiles.Trail(root, new Color(0.85f, 0.8f, 0.7f, 0.28f), 1f, size * 0.55f, 0.12f);
            return root;
        }

        /// <summary>One rock: a blob pushed out by a few lumps, then sliced by flat planes where flakes were knocked off.</summary>
        public static Mesh Rock(int shape)
        {
            var rng = new System.Random(shape * 977 + 13);
            System.Func<Vector3> dir = () => new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1).normalized;
            var lumps = new Vector3[4]; var amps = new float[4];
            for (int i = 0; i < 4; i++) { lumps[i] = dir(); amps[i] = (float)rng.NextDouble() * 0.5f - 0.2f; }
            int nc = Chips[shape]; var cuts = new Vector3[nc]; var depth = new float[nc];
            for (int i = 0; i < nc; i++) { cuts[i] = dir(); depth[i] = 0.72f + (float)rng.NextDouble() * 0.18f; }
            return S.Blob(Proportions[shape] * 0.5f, 1f, d =>
            {
                float r = 1f;
                for (int i = 0; i < 4; i++) r += amps[i] * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, lumps[i])), 3f);
                for (int i = 0; i < nc; i++) { float k = Vector3.Dot(d, cuts[i]); if (k > 0.05f) r = Mathf.Min(r, depth[i] / k); }
                return r;
            }, 18, 12);
        }
    }
}
