using System;
using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using S = SkyAges.Gameplay.Sculpt;

namespace SkyAges.Content
{
    /// <summary>
    /// The Stone Age hero, sculpted: a stocky, muscled caveman with a heavy brow, wild hair and beard streaming in the wind,
    /// a leopard pelt over one shoulder, rawhide wraps, a tooth necklace and feathers lashed along both arms.
    ///
    /// Built upright (y = head, +x = the way he faces) and then laid prone for flight. The animation rigs find him by his
    /// pivots: "pose" (the whole body: the launch intro stands it up), "head" (counter-rotated so he looks ahead),
    /// "wingL"/"wingR" (shoulders: flapping turns them about the body's long axis) and "legL"/"legR" (hips).
    /// </summary>
    public static class Caveman
    {
        static readonly Color SkinPlain = new Color(0.8f, 0.55f, 0.37f), HairPlain = new Color(0.2f, 0.12f, 0.07f),
                              PeltPlain = new Color(0.85f, 0.62f, 0.3f), LeatherPlain = new Color(0.42f, 0.28f, 0.17f);

        static Color Tint(string slot, Color plain, Color withTexture) { return HasTex(slot) ? withTexture : plain; }
        static Mesh M(string key, Func<Mesh> make) { return S.Cached("cave_" + key, make); }
        static List<Vector3> L(params Vector3[] p) { return new List<Vector3>(p); }
        static List<float> F(params float[] f) { return new List<float>(f); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public static Transform Build(Color accent)
        {
            Era = 0;
            var root = new GameObject("Player").transform;
            var pose = Pivot(root, "pose", Zero); pose.localEulerAngles = V(0, 0, -84f);

            Color skin = Tint("skin", SkinPlain, new Color(0.86f, 0.75f, 0.69f)), hair = Tint("hair", HairPlain, new Color(0.85f, 0.75f, 0.7f));
            Color pelt = Tint("pelt", PeltPlain, Color.white), leather = Tint("leather", LeatherPlain, new Color(0.9f, 0.82f, 0.75f));
            Color bone = new Color(0.94f, 0.9f, 0.8f);

            Torso(pose, skin, pelt, leather, bone);
            var head = Pivot(pose, "head", V(0.05f, 0.86f, 0)); head.localEulerAngles = V(0, 0, 84f);
            Head(head, skin, hair);
            for (int s = -1; s <= 1; s += 2) Leg(Pivot(pose, s < 0 ? "legL" : "legR", V(-0.04f, -0.5f, -s * 0.17f)), s, skin, leather);
            for (int s = -1; s <= 1; s += 2) Arm(Pivot(pose, s < 0 ? "wingL" : "wingR", V(0, 0.38f, s * 0.3f)), s, skin, leather, accent);
            return root;
        }

        // ------------------------------------------------------------------ body

        static readonly Vector3 TorsoR = V(0.31f, 0.5f, 0.37f), TorsoC = V(0, 0.12f, 0);
        static float TorsoShape(Vector3 d)
        {
            return 1f + 0.16f * d.y                                       // broad chest and shoulders, a narrower waist
                 + 0.1f * Mathf.Max(0f, d.x) * (1f - Mathf.Abs(d.y))       // barrel chest
                 - 0.06f * Mathf.Max(0f, -d.x);                            // flatter back
        }

        static void Torso(Transform pose, Color skin, Color pelt, Color leather, Color bone)
        {
            S.Part(pose, "torso", M("torso", () => S.Blob(TorsoR, 1.6f, TorsoShape)), TorsoC, "skin", skin, 0.12f);
            for (int s = -1; s <= 1; s += 2)
                S.Part(pose, "pec", M("pec", () => S.Blob(V(0.07f, 0.1f, 0.13f), 1.6f)), V(0.2f, 0.36f, s * 0.14f), "skin", skin, 0.12f);
            S.Part(pose, "traps", M("traps", () => S.Blob(V(0.17f, 0.14f, 0.27f), 1.6f)), V(-0.02f, 0.58f, 0), "skin", skin, 0.12f);
            S.Part(pose, "neck", M("neck", () => S.Tube(L(V(0, 0.55f, 0), V(0.03f, 0.8f, 0)), F(0.14f, 0.12f), 1.6f)), Zero, "skin", skin, 0.12f);

            // the pelt: a wrap round the hips with a ragged hem, a hanging flap, and a band over the left shoulder
            S.Part(pose, "loincloth", M("loin", () => S.Blob(V(0.34f, 0.21f, 0.38f), 0.9f, d =>
                1f + (d.y < -0.1f ? 0.14f * Mathf.Sin(Mathf.Atan2(d.z, d.x) * 7f) * Mathf.Clamp01(-d.y * 2f) : 0f))), V(0, -0.4f, 0), "pelt", pelt, 0.05f);
            S.Part(pose, "flap", M("flap", () => S.Blob(V(0.08f, 0.24f, 0.2f), 0.9f, d => 1f + 0.12f * Mathf.Sin(d.z * 9f) * Mathf.Max(0f, -d.y))), V(0.2f, -0.62f, 0.04f), "pelt", pelt, 0.05f);
            S.Part(pose, "sash", M("sash", () =>
            {
                var a = V(0, 1f, 0.8f).normalized; var b = V(1, 0, 0); var pts = new List<Vector3>(); var rad = new List<float>();
                for (int i = 0; i <= 28; i++)
                {
                    float t = 2f * Mathf.PI * i / 28f; var dir = a * Mathf.Cos(t) + b * Mathf.Sin(t);
                    pts.Add(TorsoC + S.Surface(TorsoR, TorsoShape, dir) * 1.02f); rad.Add(0.075f);
                }
                pts[28] = pts[0] + (pts[1] - pts[0]) * 0.001f;
                return S.Tube(pts, rad, 0.9f, 10, V(1f, 0.45f, 0), V(1, 0, 0), false);
            }), Zero, "pelt", pelt, 0.05f);
            S.Part(pose, "belt", M("belt", () => S.Ring(V(0, -0.25f, 0), Vector3.up, 0.31f, 0.035f, 0.8f, 28, new Vector2(2f, 0.6f))), Zero, "leather", leather, 0.2f);
            S.Part(pose, "pouch", M("pouch", () => S.Blob(V(0.1f, 0.13f, 0.08f), 0.8f, d => 1f + 0.15f * Mathf.Max(0f, -d.y))), V(0.04f, -0.4f, 0.38f), "leather", leather, 0.2f);

            // a cord of teeth round the neck
            S.Part(pose, "cord", M("cord", () => S.Ring(V(0.03f, 0.6f, 0), V(-0.35f, 1f, 0), 0.21f, 0.014f, 0.8f, 24)), Zero, "leather", leather, 0.2f);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(-0.85f, 0.85f, i / 4f); var p = V(0.03f + 0.2f * Mathf.Cos(a), 0.6f - 0.05f * Mathf.Cos(a), 0.2f * Mathf.Sin(a));
                float len = i == 2 ? 0.14f : 0.09f;
                S.Part(pose, "tooth", M("tooth" + i, () => S.Tube(L(p, p + V(0.03f, -len, 0)), F(0.026f, 0.004f), 0.5f, 8)), Zero, "bone", bone, 0.5f);
            }
        }

        static void Leg(Transform leg, int s, Color skin, Color leather)
        {
            S.Part(leg, "thigh", M("thigh", () => S.Tube(L(V(0, 0.02f, 0), V(0.04f, -0.2f, 0), V(0.05f, -0.42f, 0)), F(0.17f, 0.16f, 0.115f), 1.6f)), Zero, "skin", skin, 0.12f);
            S.Part(leg, "calf", M("calf", () => S.Tube(L(V(0.05f, -0.42f, 0), V(-0.015f, -0.56f, 0), V(-0.02f, -0.78f, 0)), F(0.11f, 0.12f, 0.075f), 1.6f)), Zero, "skin", skin, 0.12f);
            S.Part(leg, "foot", M("foot", () => S.Blob(V(0.16f, 0.07f, 0.095f), 1.6f, d => d.y < 0 ? 0.85f + 0.15f * (1f + d.y) : 1f)), V(0.07f, -0.83f, 0), "skin", skin, 0.12f);
            for (int i = 0; i < 2; i++)
                S.Part(leg, "wrap", M("legwrap" + i, () => S.Ring(V(-0.018f, -0.7f + i * 0.06f, 0), Vector3.up, 0.08f + i * 0.008f, 0.02f, 0.8f, 18, new Vector2(1.8f, 0.6f))), Zero, "leather", leather, 0.2f);
        }

        static void Arm(Transform arm, int s, Color skin, Color leather, Color accent)
        {
            string k = s < 0 ? "L" : "R";
            S.Part(arm, "deltoid", M("delt", () => S.Blob(V(0.16f, 0.15f, 0.16f), 1.6f)), V(0, 0, s * 0.1f), "skin", skin, 0.12f);
            S.Part(arm, "upperarm", M("upper" + k, () => S.Tube(L(V(0, 0, s * 0.05f), V(0.02f, -0.01f, s * 0.4f), V(0, -0.02f, s * 0.75f)), F(0.14f, 0.135f, 0.1f), 1.6f)), Zero, "skin", skin, 0.12f);
            S.Part(arm, "bicep", M("bicep", () => S.Blob(V(0.08f, 0.08f, 0.17f), 1.6f)), V(0.07f, -0.01f, s * 0.42f), "skin", skin, 0.12f);
            S.Part(arm, "forearm", M("fore" + k, () => S.Tube(L(V(0, -0.02f, s * 0.75f), V(0.01f, -0.01f, s * 1.0f), V(0.02f, 0, s * 1.4f)), F(0.1f, 0.125f, 0.082f), 1.6f)), Zero, "skin", skin, 0.12f);
            S.Part(arm, "hand", M("hand", () => S.Blob(V(0.07f, 0.05f, 0.1f), 1.6f)), V(0.03f, 0, s * 1.5f), "skin", skin, 0.12f);
            S.Part(arm, "thumb", M("thumb" + k, () => S.Tube(L(V(0.05f, 0, s * 1.45f), V(0.09f, 0.0f, s * 1.52f)), F(0.028f, 0.022f), 1.6f, 8)), Zero, "skin", skin, 0.12f);
            foreach (var z in new[] { 0.5f, 1.07f, 1.3f, 1.37f })
            {
                float rr = z > 1.2f ? 0.09f : z > 1f ? 0.118f : 0.133f, th = z > 1.2f ? 0.02f : 0.012f;
                S.Part(arm, "wrap", M("armwrap" + k + z, () => S.Ring(V(0.01f, -0.01f, s * z), Vector3.forward, rr, th, 0.8f, 18, new Vector2(1.8f, 0.6f))), Zero, "leather", leather, 0.2f);
            }
            Feathers(arm, s, accent);
        }

        /// <summary>
        /// Flight feathers lashed under the arm, trailing back (the body's -y), longest at the hand, overlapping like shingles;
        /// a row of short brown coverts over their roots; and a fan of long primaries spreading from the hand.
        /// </summary>
        static void Feathers(Transform arm, int s, Color accent)
        {
            string k = s < 0 ? "L" : "R"; bool tex = HasTex("quill");
            Color cream = tex ? new Color(1f, 0.97f, 0.92f) : new Color(0.96f, 0.92f, 0.84f);
            Color rust = tex ? Color.Lerp(accent, new Color(0.85f, 0.42f, 0.2f), 0.6f) : new Color(0.78f, 0.42f, 0.22f);
            Color brown = tex ? new Color(0.55f, 0.38f, 0.26f) : new Color(0.45f, 0.3f, 0.2f);
            const int N = 10;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1), z = Mathf.Lerp(0.22f, 1.45f, t), len = Mathf.Lerp(0.72f, 1.3f, t), sweep = Mathf.Lerp(0.02f, 0.3f, t);
                int idx = i;
                S.Part(arm, "feather", M("prim" + k + idx, () => S.Vane(FeatherSpine(V(idx * 0.012f, -0.07f, s * z), V(0, -1, 0), len, s * sweep, 0.07f), Mathf.Lerp(0.2f, 0.25f, t), V(0, 0, s), 0.2f)),
                       Zero, "quill", i % 3 == 1 ? rust : cream, 0.3f);
            }
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, z = Mathf.Lerp(0.2f, 1.35f, t), len = Mathf.Lerp(0.32f, 0.45f, t); int idx = i;
                S.Part(arm, "covert", M("cov" + k + idx, () => S.Vane(FeatherSpine(V(-0.06f - idx * 0.006f, -0.05f, s * z), V(0, -1, 0), len, s * 0.05f, 0.04f), 0.19f, V(0, 0, s), 0.25f)),
                       Zero, "quill", brown, 0.25f);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Lerp(-55f, -12f, i / 3f) * Mathf.Deg2Rad; var dir = V(0, Mathf.Sin(a), s * Mathf.Cos(a)); int idx = i;
                S.Part(arm, "primary", M("tip" + k + idx, () => S.Vane(FeatherSpine(V(0.02f + idx * 0.012f, -0.02f, s * 1.5f), dir, 1.05f - idx * 0.08f, 0f, 0.06f), 0.22f, V(0, 1, 0), 0.2f)),
                       Zero, "quill", i % 2 == 0 ? cream : rust, 0.3f);
            }
        }

        /// <summary>A gently bowed feather shaft from `root` along `dir`, drifting `sweep` outwards (z) towards its tip.</summary>
        static List<Vector3> FeatherSpine(Vector3 root, Vector3 dir, float len, float sweep, float bow)
        {
            var pts = new List<Vector3>(); dir.Normalize();
            for (int j = 0; j <= 8; j++)
            {
                float u = j / 8f;
                pts.Add(root + dir * len * u + V(-bow * Mathf.Sin(u * Mathf.PI), 0, sweep * u * u));
            }
            return pts;
        }

        // ------------------------------------------------------------------ head (faces +x)

        static readonly Vector3 HairR = V(0.29f, 0.3f, 0.27f), HairC = V(-0.05f, 0.08f, 0);
        static float HairShape(Vector3 d)
        {
            float face = S.Step(0.05f, 0.55f, d.x) * S.Step(0.75f, 0.2f, d.y);                 // pulled in off the face
            return (1f - 0.3f * face) * (1f + 0.05f * Mathf.Sin(d.z * 14f) * Mathf.Sin(d.x * 9f + 1f));
        }

        static void Head(Transform head, Color skin, Color hair)
        {
            S.Part(head, "cranium", M("cran", () => S.Blob(V(0.26f, 0.28f, 0.24f), 1.6f)), V(-0.02f, 0.05f, 0), "skin", skin, 0.12f);
            S.Part(head, "jaw", M("jaw", () => S.Blob(V(0.2f, 0.15f, 0.2f), 1.6f, d => 1f + 0.12f * Mathf.Max(0f, d.x))), V(0.08f, -0.13f, 0), "skin", skin, 0.12f);
            S.Part(head, "brow", M("brow", () => S.Tube(L(V(0.17f, 0.12f, -0.16f), V(0.235f, 0.135f, 0), V(0.17f, 0.12f, 0.16f)), F(0.05f, 0.065f, 0.05f), 1.6f)), Zero, "skin", skin, 0.12f);
            S.Part(head, "nose", M("nose", () => S.Blob(V(0.075f, 0.08f, 0.08f), 1.6f, d => 1f + 0.15f * Mathf.Max(0f, -d.y))), V(0.27f, -0.01f, 0), "skin", skin, 0.12f);
            for (int s = -1; s <= 1; s += 2)
            {
                S.Part(head, "ear", M("ear", () => S.Blob(V(0.045f, 0.08f, 0.035f), 1.6f)), V(-0.03f, 0.0f, s * 0.24f), "skin", skin, 0.12f);
                S.Part(head, "eye", M("eye", () => S.Blob(Vector3.one * 0.042f, 1f, null, 14, 10)), V(0.212f, 0.05f, s * 0.09f), null, new Color(0.95f, 0.93f, 0.88f), 0.6f);
                S.Part(head, "iris", M("iris", () => S.Blob(Vector3.one * 0.027f, 1f, null, 12, 8)), V(0.243f, 0.05f, s * 0.09f), null, new Color(0.22f, 0.13f, 0.07f), 0.85f);
                string k = s < 0 ? "L" : "R";
                S.Part(head, "eyebrow", M("ebrow" + k, () => S.Tube(L(V(0.22f, 0.165f, s * 0.15f), V(0.26f, 0.18f, s * 0.09f), V(0.27f, 0.17f, s * 0.035f)), F(0.025f, 0.035f, 0.022f), 0.7f, 8)), Zero, "hair", hair, 0.1f);
            }

            // hair: a shaggy cap plus locks streaming back in the wind
            S.Part(head, "hair", M("haircap", () => S.Blob(HairR, 0.7f, HairShape)), HairC, "hair", hair, 0.1f);
            var rnd = new System.Random(3);
            for (int i = 0; i < 13; i++)
            {
                float e = Mathf.Lerp(-0.25f, 1.25f, (float)rnd.NextDouble()), b = Mathf.Lerp(-1.1f, 1.1f, (i + 0.5f) / 13f);
                var dir = V(-Mathf.Cos(e) * Mathf.Cos(b) * 0.9f + 0.15f, Mathf.Sin(e), Mathf.Sin(b) * 0.9f);
                var p0 = HairC + S.Surface(HairR, HairShape, dir) * 0.9f; float len = 0.32f + (float)rnd.NextDouble() * 0.3f, ph = (float)rnd.NextDouble() * 6f, w = 0.07f + (float)rnd.NextDouble() * 0.03f;
                int idx = i;
                S.Part(head, "lock", M("lock" + idx, () =>
                {
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int j = 0; j <= 6; j++)
                    {
                        float u = j / 6f;
                        pts.Add(p0 + V(-len * u, -0.12f * u * u + 0.035f * Mathf.Sin(u * 6f + ph), dir.z * 0.18f * u)); rad.Add(Mathf.Lerp(w, 0.012f, u));
                    }
                    return S.Tube(pts, rad, 0.7f, 10, new Vector2(1f, 0.6f));
                }), Zero, "hair", hair, 0.1f);
            }

            // a big beard covering the jaw, a moustache, and a few locks blown back
            S.Part(head, "beard", M("beard", () => S.Blob(V(0.2f, 0.19f, 0.215f), 0.7f, d =>
                (1f - 0.35f * S.Step(0.15f, 0.8f, d.y)) * (1f + 0.07f * Mathf.Sin(d.z * 11f) * Mathf.Sin(d.y * 7f)))), V(0.12f, -0.2f, 0), "hair", hair, 0.1f);
            S.Part(head, "moustache", M("tache", () => S.Tube(L(V(0.22f, -0.09f, -0.12f), V(0.29f, -0.06f, 0), V(0.22f, -0.09f, 0.12f)), F(0.03f, 0.045f, 0.03f), 0.7f, 10)), Zero, "hair", hair, 0.1f);
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-0.13f, 0.13f, i / 4f); int idx = i;
                S.Part(head, "beardlock", M("blk" + idx, () =>
                {
                    var p0 = V(0.17f, -0.3f, z); var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int j = 0; j <= 5; j++) { float u = j / 5f; pts.Add(p0 + V(-0.28f * u, -0.12f * u - 0.03f * Mathf.Sin(u * 5f + idx), z * 0.3f * u)); rad.Add(Mathf.Lerp(0.06f, 0.012f, u)); }
                    return S.Tube(pts, rad, 0.7f, 10, new Vector2(1f, 0.6f));
                }), Zero, "hair", hair, 0.1f);
            }
        }
    }
}
