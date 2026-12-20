using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using S = SkyAges.Gameplay.Sculpt;

namespace SkyAges.Content
{
    /// <summary>
    /// The Stone Age boss: a colossal storm eagle. Storm-indigo plumage, a crest of gold and red plumes, a golden hooked
    /// beak, eyes that burn electric blue, glowing lightning markings down its wings, a crackling storm core in its chest
    /// and arcs of electricity that flicker over it.
    ///
    /// Faces -x like every enemy. Pivots: "model" (body), "wingL"/"wingR" (flapped), "core" (the glowing chest), "eye"s
    /// (the swoop's tell scales them). Built in eagle proportions times K, inside the boss's 3.4 x 2.4 half-size.
    /// </summary>
    public static class Thunderbird
    {
        const float K = 4.4f;
        static Vector3 P(float x, float y, float z) { return new Vector3(x, y, z) * K; }
        static Mesh M(string key, System.Func<Mesh> make) { return S.Cached("tb_" + key, make); }
        static List<Vector3> L(params Vector3[] p) { return new List<Vector3>(p); }
        static List<float> F(params float[] f) { var l = new List<float>(); foreach (var x in f) l.Add(x * K); return l; }

        static readonly Color Indigo = new Color(0.5f, 0.56f, 0.92f), Deep = new Color(0.22f, 0.25f, 0.5f), Gold = new Color(1f, 0.78f, 0.22f),
                              Red = new Color(0.92f, 0.3f, 0.22f), Spark = new Color(0.55f, 0.85f, 1f);

        static void Glow(Transform t, Color c, float intensity) { t.GetComponent<Renderer>().sharedMaterial = Bolt.Mat(c, intensity); }

        public static Transform Build()
        {
            Era = 0;
            var root = new GameObject("Boss").transform;
            var fs = root.gameObject.AddComponent<FlapStyle>(); fs.Rate = 3.6f; fs.Amp = 26f; fs.Glide = 1.0f;
            var m = Pivot(root, "model", Zero); m.localEulerAngles = new Vector3(-15f, 0, 0);
            var crackle = root.gameObject.AddComponent<Crackle>(); crackle.Color = Spark; crackle.Rate = 6f; crackle.Reach = 1.4f; crackle.Width = 0.05f;
            bodySlot = HasTex("tbbody") ? "tbbody" : "plumage"; fth = HasTex("tbfeather") ? "tbfeather" : "quill";
            bool tex = HasTex(bodySlot);
            Color body = tex ? new Color(0.9f, 0.92f, 1f) : Indigo, head = tex ? new Color(0.97f, 0.97f, 1f) : Indigo;
            var sway = root.gameObject.AddComponent<TailSway>();

            // body, breast and the storm core glowing through it
            S.Part(m, "body", M("body", () => S.Blob(P(0.42f, 0.25f, 0.23f), 2.2f, d => 1f + 0.16f * Mathf.Max(0f, -d.x) * Mathf.Max(0f, 0.3f - d.y) - 0.12f * Mathf.Max(0f, d.x))), Zero, bodySlot, body, 0.3f);
            var core = S.Part(m, "core", M("core", () => S.Blob(P(0.1f, 0.1f, 0.12f), 1f, d => 1f + 0.08f * Mathf.Sin(d.x * 9f) * Mathf.Sin(d.z * 9f))), P(-0.3f, -0.05f, 0), null, Spark);
            Glow(core, Spark, 3.5f); crackle.Anchors.Add(core);
            S.Part(m, "neck", M("neck", () => S.Blob(P(0.2f, 0.18f, 0.17f), 2.2f)), P(-0.34f, 0.08f, 0), bodySlot, body, 0.3f);
            var h = S.Part(m, "head", M("head", () => S.Blob(P(0.19f, 0.16f, 0.15f), 2.2f, d => 1f + 0.12f * Mathf.Max(0f, d.x) * Mathf.Max(0f, d.y))), P(-0.5f, 0.16f, 0), bodySlot, head, 0.3f);
            crackle.Anchors.Add(h);
            S.Part(m, "beak", M("beak", () => S.Tube(L(P(-0.63f, 0.18f, 0), P(-0.74f, 0.17f, 0), P(-0.81f, 0.11f, 0), P(-0.8f, 0.04f, 0)), F(0.07f, 0.055f, 0.032f, 0.006f), 1.5f, 14, new Vector2(0.75f, 1f), Vector3.up)), Zero, null, Gold, 0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = S.Part(m, "eye", M("eye", () => S.Blob(Vector3.one * 0.036f * K, 1f, null, 14, 10)), P(-0.59f, 0.215f, s * 0.11f), null, Spark);
                Glow(eye, Spark, 6f);
                string k = s < 0 ? "L" : "R";
                S.Part(m, "brow", M("brow" + k, () => S.Tube(L(P(-0.66f, 0.25f, s * 0.08f), P(-0.53f, 0.275f, s * 0.125f)), F(0.026f, 0.02f), 1.5f, 8)), Zero, bodySlot, Deep, 0.3f);
                // crest: long plumes swept back off the crown
                for (int i = 0; i < 3; i++)
                {
                    int idx = i; float z = s * (0.03f + i * 0.04f), lift = 0.5f - i * 0.12f;
                    S.Part(m, "plume", M("plume" + k + idx, () => S.Vane(Spine(P(-0.45f, 0.29f, z), new Vector3(1f, lift, s * 0.12f), (0.6f - idx * 0.08f) * K, 0.04f * K), 0.085f * K, new Vector3(0, 0, 1), 0.2f, 0.1f)),
                           Zero, fth, i % 2 == 0 ? Gold : Red, 0.35f);
                }
                // legs and great talons tucked under the tail
                S.Part(m, "leg", M("leg" + k, () => S.Tube(L(P(0.12f, -0.18f, s * 0.08f), P(0.3f, -0.22f, s * 0.08f)), F(0.05f, 0.04f), 1.5f, 10)), Zero, null, Gold, 0.5f);
                for (int c = 0; c < 3; c++)
                {
                    int ci = c; float cz = s * (0.045f + c * 0.028f);
                    S.Part(m, "talon", M("tal" + k + ci, () => S.Tube(L(P(0.3f, -0.22f, cz), P(0.38f, -0.26f, cz), P(0.39f, -0.32f, cz)), F(0.02f, 0.013f, 0.003f), 1f, 8)), Zero, null, new Color(0.12f, 0.1f, 0.1f), 0.7f);
                }
                Wing(Pivot(m, s < 0 ? "wingL" : "wingR", P(-0.06f, 0.12f, s * 0.15f)), s, crackle);
            }
            Tail(Pivot(m, "tail", P(0.3f, 0.02f, 0)), sway, crackle);
            return root;
        }

        static string bodySlot = "plumage", fth = "quill";

        /// <summary>
        /// The tail: a fan of seven long feathers (each on its own pivot, with a contrasting tip) that spreads, folds and
        /// ripples, and two long streamer plumes that whip behind, each ending in a racket with a glowing storm eye.
        /// </summary>
        static void Tail(Transform tail, TailSway sway, Crackle crackle)
        {
            sway.Root = tail;
            Color[] vane = { Deep * 1.3f, Red, Gold }, tip = { Gold, Deep, Red };
            for (int i = 0; i < 7; i++)
            {
                var f = Pivot(tail, "tailfeather", Zero); f.localEulerAngles = new Vector3(0, -(i - 3) * 11f, 0);
                float len = 0.55f - Mathf.Abs(i - 3) * 0.03f; int k = i % 3;
                S.Part(f, "vane", M("tailvane" + len, () => S.Vane(Spine(Zero, new Vector3(1f, 0.03f, 0), len * K, 0.03f * K), 0.15f * K, Vector3.forward, 0.2f, 0.1f)), Zero, fth, vane[k], 0.35f);
                S.Part(f, "tip", M("tailtip" + len, () => S.Vane(Spine(P(len - 0.16f, 0.026f, 0), new Vector3(1f, 0.02f, 0), 0.165f * K, 0.006f * K), 0.12f * K, Vector3.forward, 0.2f, 0.1f)), Zero, fth, tip[k], 0.35f);
                sway.Fan.Add(f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var chain = new List<Transform>(); Transform parent = tail; const int N = 6; const float seg = 0.115f;
                for (int j = 0; j < N; j++)
                {
                    var p = Pivot(parent, "streamer", j == 0 ? P(0.02f, 0, s * 0.03f) : P(seg, 0, 0));
                    p.localEulerAngles = j == 0 ? new Vector3(0, s * 6f, s < 0 ? -16f : -26f) : new Vector3(0, 0, 4f);
                    float r0 = Mathf.Lerp(0.02f, 0.011f, j / (float)N), r1 = Mathf.Lerp(0.02f, 0.011f, (j + 1f) / N);
                    S.Part(p, "shaft", M("str" + j, () => S.Tube(L(Zero, P(seg + 0.01f, 0, 0)), F(r0, r1), 1f, 8)), Zero, null, j % 2 == 0 ? Gold : Red, 0.5f);
                    // soft barbs along the shaft so it reads as a plume, not a wire
                    S.Part(p, "barbs", M("strb" + j, () => S.Vane(Spine(Zero, Vector3.right, (seg + 0.03f) * K, 0f), 0.085f * K, Vector3.up, 0.1f, 0f)), Zero, fth, new Color(0.34f, 0.4f, 0.85f), 0.35f);
                    chain.Add(p); parent = p;
                }
                var racket = Pivot(parent, "racket", P(seg, 0, 0)); racket.localEulerAngles = new Vector3(0, 0, 10f); chain.Add(racket);
                S.Part(racket, "vane", M("racket", () => S.Vane(Spine(Zero, Vector3.right, 0.27f * K, 0f), 0.17f * K, Vector3.up, 0.12f, 0f)), Zero, fth, Indigo, 0.35f);
                for (int z = -1; z <= 1; z += 2)
                {
                    int side = z;
                    S.Part(racket, "eyering", M("ering" + side, () => S.Ring(P(0.15f, 0, side * 0.012f), Vector3.forward, 0.05f * K, 0.014f * K, 1f, 20)), Zero, null, Gold, 0.6f);
                    var eye = S.Part(racket, "eyespot", M("espot" + side, () => S.Blob(new Vector3(0.036f, 0.036f, 0.01f) * K, 1f, null, 16, 10)), P(0.15f, 0, side * 0.014f), null, Spark);
                    Glow(eye, Spark, 4.5f); if (side < 0) crackle.Anchors.Add(eye);
                }
                sway.Chains.Add(chain);
            }
        }

        /// <summary>A huge storm wing: dark flight feathers, red and gold splayed primaries, and a glowing lightning zigzag down its length.</summary>
        static void Wing(Transform w, int s, Crackle crackle)
        {
            string k = s < 0 ? "L" : "R";
            S.Part(w, "arm", M("arm" + k, () => S.Tube(L(P(0, 0, s * 0.02f), P(-0.06f, 0.02f, s * 0.5f), P(-0.02f, 0.01f, s * 0.95f)), F(0.08f, 0.06f, 0.032f), 2.2f, 12)), Zero, bodySlot, new Color(0.9f, 0.92f, 1f), 0.3f);
            const int N = 10;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1), z = Mathf.Lerp(0.06f, 0.92f, t);
                var dir = new Vector3(1f, -0.02f, s * Mathf.Lerp(0.05f, 0.55f, t * t)); float len = Mathf.Lerp(0.5f, 0.64f, t); int idx = i;
                S.Part(w, "feather", M("fl" + k + idx, () => S.Vane(Spine(P(-0.02f + idx * 0.004f, -0.01f - idx * 0.003f, s * z), dir, len * K, 0.04f * K), 0.2f * K, new Vector3(0, 0, s), 0.2f, 0.25f)),
                       Zero, fth, new Color(0.34f, 0.4f, 0.85f), 0.35f);
            }
            Transform tip = null;
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(35f, 80f, i / 4f) * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(a), 0f, s * Mathf.Sin(a)); int idx = i;
                tip = S.Part(w, "primary", M("pr" + k + idx, () => S.Vane(Spine(P(-0.02f + idx * 0.01f, -0.005f, s * 0.93f), dir, (0.66f - idx * 0.03f) * K, 0.05f * K), 0.13f * K, Vector3.Cross(Vector3.up, dir) * -s, 0.25f, 0.4f)),
                       Zero, fth, i % 2 == 0 ? Gold : Red, 0.35f);
                float plen = (0.66f - idx * 0.03f);
                S.Part(w, "primarytip", M("prt" + k + idx, () => S.Vane(Spine(P(-0.02f + idx * 0.01f, 0.004f, s * 0.93f) + dir * (plen - 0.17f) * K, dir, 0.175f * K, 0.006f * K), 0.1f * K, Vector3.Cross(Vector3.up, dir) * -s, 0.25f, 0.4f)),
                       Zero, fth, Deep, 0.35f);
            }
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f, z = Mathf.Lerp(0.08f, 0.85f, t); int idx = i;
                S.Part(w, "covert", M("cv" + k + idx, () => S.Vane(Spine(P(-0.08f, 0.03f, s * z), new Vector3(1f, 0f, s * 0.1f), 0.3f * K, 0.03f * K), 0.18f * K, new Vector3(0, 0, s), 0.25f, 0.2f)),
                       Zero, bodySlot, new Color(0.85f, 0.9f, 1f), 0.3f);
            }
            // the lightning marking: a glowing zigzag running out along the wing, just above the feathers
            var zig = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 8f; zig.Add(P(0.06f + (i % 2 == 0 ? 0f : 0.14f) + t * 0.12f, 0.05f, s * Mathf.Lerp(0.12f, 0.88f, t))); }
            var bolt = S.Part(w, "marking", M("zig" + k, () => S.Tube(zig, F(0.02f, 0.02f, 0.02f, 0.02f, 0.02f, 0.02f, 0.018f, 0.015f, 0.01f), 1f, 6)), Zero, null, Spark);
            Glow(bolt, Spark, 4f);
            crackle.Anchors.Add(bolt); if (tip != null) crackle.Anchors.Add(tip);
        }

        static List<Vector3> Spine(Vector3 root, Vector3 dir, float len, float bow)
        {
            var pts = new List<Vector3>(); dir.Normalize();
            for (int j = 0; j <= 7; j++) { float u = j / 7f; pts.Add(root + dir * len * u + new Vector3(0, bow * Mathf.Sin(u * Mathf.PI), 0)); }
            return pts;
        }
    }
}
