using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using S = SkyAges.Gameplay.Sculpt;

namespace SkyAges.Content
{
    /// <summary>
    /// The Stone Age's sculpted wildlife. Each enemy type gets a species: crested pteranodons for the rank and file, eagles for
    /// the fast, aggressive types, and giant long-necked quetzalcoatlus for the heavies. The type's tint colours each one
    /// (skin and wings for the pterosaurs, the plumage for eagles), so types stay easy to tell apart.
    ///
    /// Like every enemy they face -x. The pivots the rig needs: "model" (the body) and "wingL"/"wingR" (flapped about the
    /// body's long axis). The body is rolled a little towards the camera so the tops of the wings show.
    /// </summary>
    public static class Beasts
    {
        public enum Species { Pteranodon, Eagle, Quetzalcoatlus, Mosquito }

        public static Species For(string kind)
        {
            switch (kind)
            {
                case "swarm": return Species.Mosquito;
                case "dive": case "charger": return Species.Eagle;
                case "bomber": case "tank": return Species.Quetzalcoatlus;
                default: return Species.Pteranodon;
            }
        }

        public static Transform StoneAge(string kind, Color tint)
        {
            switch (For(kind))
            {
                case Species.Eagle: return Eagle(tint);
                case Species.Mosquito: return Mosquito(tint);
                case Species.Quetzalcoatlus: return Pterosaur(tint, true);
                default: return Pterosaur(tint, false);
            }
        }

        static Mesh M(string key, System.Func<Mesh> make) { return S.Cached("beast_" + key, make); }
        static List<Vector3> L(params Vector3[] p) { return new List<Vector3>(p); }
        static List<float> F(params float[] f) { return new List<float>(f); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static Color Mix(Color a, Color b, float t) { var c = Color.Lerp(a, b, t); c.a = 1f; return c; }

        static Transform Root(string name, out Transform model, float rate, float amp, float glide)
        {
            Era = 0;
            var root = new GameObject(name).transform;
            var fs = root.gameObject.AddComponent<FlapStyle>(); fs.Rate = rate; fs.Amp = amp; fs.Glide = glide;
            model = Pivot(root, "model", Zero); model.localEulerAngles = V(-22f, 0, 0);
            return root;
        }

        // ------------------------------------------------------------------ pterosaurs

        /// <summary>A pteranodon (swept-back crest, toothless beak) or, `giant`, a quetzalcoatlus (long neck, huge straight beak).</summary>
        static Transform Pterosaur(Color tint, bool giant)
        {
            Transform m; var root = Root(giant ? "Quetzalcoatlus" : "Pteranodon", out m, giant ? 4.2f : 7f, giant ? 24f : 32f, giant ? 1.4f : 0.6f);
            string k = giant ? "q" : "p";
            bool tex = HasTex("ptero");
            Color skin = tex ? Mix(tint, Color.white, 0.25f) : tint, belly = Mix(skin, new Color(0.95f, 0.9f, 0.8f), 0.45f);
            Color wing = HasTex("wing") ? Mix(tint, new Color(1f, 0.85f, 0.7f), 0.35f) : Mix(tint, Color.white, 0.2f);
            Color beak = new Color(0.93f, 0.78f, 0.45f), crest = Mix(tint, new Color(0.95f, 0.4f, 0.15f), 0.6f);

            S.Part(m, "body", M(k + "body", () => S.Blob(V(0.42f, 0.2f, 0.19f), 0.45f, d => 1f + 0.18f * Mathf.Max(0f, -d.x) - 0.1f * Mathf.Max(0f, d.x))), Zero, "ptero", skin, 0.2f);
            S.Part(m, "belly", M(k + "belly", () => S.Blob(V(0.32f, 0.12f, 0.15f), 0.9f)), V(-0.05f, -0.08f, 0), "ptero", belly, 0.2f);
            if (giant)
            {
                S.Part(m, "neck", M("qneck", () => S.Tube(L(V(-0.3f, 0.04f, 0), V(-0.55f, 0.2f, 0), V(-0.78f, 0.36f, 0), V(-0.92f, 0.42f, 0)), F(0.12f, 0.09f, 0.075f, 0.075f), 0.9f)), Zero, "ptero", skin, 0.2f);
                S.Part(m, "head", M("qhead", () => S.Blob(V(0.17f, 0.1f, 0.085f), 0.9f)), V(-1.0f, 0.44f, 0), "ptero", skin, 0.2f);
                S.Part(m, "beak", M("qbeak", () => S.Tube(L(V(-1.1f, 0.42f, 0), V(-1.4f, 0.32f, 0), V(-1.72f, 0.2f, 0)), F(0.075f, 0.045f, 0.006f), 0.9f, 12, new Vector2(0.75f, 1f), V(0, 1, 0))), Zero, null, beak, 0.45f);
                S.Part(m, "crest", M("qcrest", () => S.Blob(V(0.16f, 0.09f, 0.025f), 0.9f, d => 1f + 0.3f * Mathf.Max(0f, d.y))), V(-1.0f, 0.55f, 0), null, crest, 0.35f, V(0, 0, 25f));
                Eyes(m, V(-1.04f, 0.47f, 0.075f));
            }
            else
            {
                S.Part(m, "neck", M("pneck", () => S.Tube(L(V(-0.32f, 0.04f, 0), V(-0.5f, 0.12f, 0), V(-0.62f, 0.18f, 0)), F(0.11f, 0.085f, 0.08f), 0.9f)), Zero, "ptero", skin, 0.2f);
                S.Part(m, "head", M("phead", () => S.Blob(V(0.19f, 0.11f, 0.09f), 0.9f)), V(-0.72f, 0.21f, 0), "ptero", skin, 0.2f);
                S.Part(m, "beak", M("pbeak", () => S.Tube(L(V(-0.84f, 0.19f, 0), V(-1.1f, 0.13f, 0), V(-1.38f, 0.06f, 0)), F(0.07f, 0.04f, 0.006f), 0.9f, 12, new Vector2(0.7f, 1f), V(0, 1, 0))), Zero, null, beak, 0.45f);
                S.Part(m, "crest", M("pcrest", () => S.Tube(L(V(-0.7f, 0.27f, 0), V(-0.5f, 0.4f, 0), V(-0.24f, 0.5f, 0)), F(0.075f, 0.045f, 0.01f), 0.9f, 12, new Vector2(0.3f, 1f), V(0, 0, 1))), Zero, null, crest, 0.35f);
                Eyes(m, V(-0.76f, 0.25f, 0.08f));
            }
            S.Part(m, "tail", M(k + "tail", () => S.Tube(L(V(0.34f, 0.0f, 0), V(0.62f, 0.03f, 0)), F(0.08f, 0.01f), 0.9f, 10)), Zero, "ptero", skin, 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                S.Part(m, "leg", M(k + "leg" + side, () => S.Tube(L(V(0.22f, -0.1f, s * 0.08f), V(0.45f, -0.14f, s * 0.12f), V(0.62f, -0.13f, s * 0.13f)), F(0.045f, 0.03f, 0.018f), 0.9f, 8)), Zero, "ptero", skin, 0.2f);
                PteroWing(Pivot(m, s < 0 ? "wingL" : "wingR", V(-0.16f, 0.08f, s * 0.14f)), s, giant, skin, wing);
            }
            return root;
        }

        /// <summary>The arm and the long fourth finger along the front, the membrane stretched back to the legs in a scalloped edge.</summary>
        static void PteroWing(Transform w, int s, bool giant, Color bone, Color skin)
        {
            string k = (giant ? "q" : "p") + (s < 0 ? "L" : "R");
            float span = giant ? 2.1f : 1.75f, chord = giant ? 0.62f : 0.5f;
            var arm = L(V(0, 0, s * 0.02f), V(-0.16f, 0.02f, s * 0.42f), V(-0.06f, 0.035f, s * 0.78f), V(0.18f, 0.02f, s * (0.78f + (span - 0.78f) * 0.55f)), V(0.38f, 0f, s * span));
            S.Part(w, "arm", M(k + "arm", () => S.Tube(arm, F(0.055f, 0.045f, 0.04f, 0.022f, 0.006f), 0.9f, 8)), Zero, "ptero", bone, 0.2f);
            S.Part(w, "claw", M(k + "claw", () => S.Tube(L(V(-0.06f, 0.035f, s * 0.78f), V(-0.17f, 0.05f, s * 0.82f), V(-0.2f, 0.02f, s * 0.84f)), F(0.022f, 0.014f, 0.004f), 0.5f, 6)), Zero, null, new Color(0.25f, 0.2f, 0.18f), 0.4f);
            S.Part(w, "membrane", M(k + "mem", () =>
            {
                // broad where it joins the body (back to the legs), tapering to a point at the finger tip, the trailing
                // edge slanting in towards the body and scalloped between the two
                const int N = 14; var lead = S.Resample(arm, N); var trail = new List<Vector3>();
                for (int i = 0; i < N; i++)
                {
                    float t = i / (float)(N - 1), width = chord * Mathf.Pow(1f - t, 0.75f) + 0.12f * (1f - t) * (1f - t);
                    float scallop = 0.06f * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t);
                    trail.Add(lead[i] + new Vector3(width - scallop, -0.01f, -s * width * 0.35f));
                }
                return S.Membrane(lead, trail, 1.1f, giant ? 0.07f : 0.05f, 6);
            }), Zero, "wing", skin, 0.12f);
        }

        static void Eyes(Transform m, Vector3 at)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3(at.x, at.y, s * at.z);
                S.Part(m, "eye", M("eye", () => S.Blob(Vector3.one * 0.032f, 1f, null, 12, 8)), p, null, new Color(1f, 0.78f, 0.2f), 0.85f);
                S.Part(m, "pupil", M("pupil", () => S.Blob(Vector3.one * 0.018f, 1f, null, 10, 6)), p + new Vector3(-0.015f, 0, s * 0.02f), null, new Color(0.05f, 0.03f, 0.02f), 0.9f);
            }
        }

        // ------------------------------------------------------------------ eagle

        static Transform Eagle(Color tint)
        {
            Transform m; var root = Root("Eagle", out m, 9f, 30f, 1.1f);
            bool tex = HasTex("plume");
            Color brown = tex ? Mix(new Color(0.85f, 0.7f, 0.6f), tint, 0.35f) : Mix(new Color(0.42f, 0.28f, 0.17f), tint, 0.35f);
            Color dark = Mix(brown, Color.black, 0.35f), white = new Color(0.97f, 0.95f, 0.9f), yellow = new Color(1f, 0.78f, 0.2f);

            S.Part(m, "body", M("ebody", () => S.Blob(V(0.4f, 0.22f, 0.21f), 0.6f, d => 1f + 0.15f * Mathf.Max(0f, -d.x) * Mathf.Max(0f, -d.y + 0.3f) - 0.12f * Mathf.Max(0f, d.x))), Zero, "plume", brown, 0.15f);
            S.Part(m, "neck", M("eneck", () => S.Blob(V(0.19f, 0.17f, 0.16f), 0.6f)), V(-0.33f, 0.08f, 0), "quill", white, 0.15f);
            S.Part(m, "head", M("ehead", () => S.Blob(V(0.17f, 0.15f, 0.14f), 0.6f, d => 1f + 0.1f * Mathf.Max(0f, d.x) * Mathf.Max(0f, d.y))), V(-0.48f, 0.15f, 0), "quill", white, 0.15f);
            S.Part(m, "beak", M("ebeak", () => S.Tube(L(V(-0.6f, 0.17f, 0), V(-0.7f, 0.16f, 0), V(-0.77f, 0.11f, 0), V(-0.76f, 0.05f, 0)), F(0.065f, 0.05f, 0.03f, 0.006f), 0.6f, 12, new Vector2(0.75f, 1f), V(0, 1, 0))), Zero, null, yellow, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = V(-0.56f, 0.2f, s * 0.105f);
                S.Part(m, "eye", M("eeye", () => S.Blob(Vector3.one * 0.03f, 1f, null, 12, 8)), p, null, new Color(1f, 0.7f, 0.15f), 0.85f);
                S.Part(m, "pupil", M("pupil", () => S.Blob(Vector3.one * 0.018f, 1f, null, 10, 6)), p + V(-0.014f, 0, s * 0.018f), null, new Color(0.05f, 0.03f, 0.02f), 0.9f);
                string side = s < 0 ? "L" : "R";
                S.Part(m, "brow", M("ebrow" + side, () => S.Tube(L(V(-0.62f, 0.23f, s * 0.085f), V(-0.52f, 0.25f, s * 0.115f)), F(0.022f, 0.016f), 0.6f, 8)), Zero, "quill", white * 0.9f, 0.15f);
                // talons tucked under the tail
                S.Part(m, "leg", M("eleg" + side, () => S.Tube(L(V(0.12f, -0.17f, s * 0.07f), V(0.3f, -0.21f, s * 0.07f)), F(0.045f, 0.035f), 0.6f, 8)), Zero, null, yellow, 0.4f);
                for (int c = 0; c < 3; c++)
                {
                    int ci = c; float cz = s * (0.04f + c * 0.025f);
                    S.Part(m, "talon", M("etal" + side + ci, () => S.Tube(L(V(0.3f, -0.21f, cz), V(0.37f, -0.24f, cz), V(0.38f, -0.29f, cz)), F(0.018f, 0.012f, 0.003f), 0.5f, 6)), Zero, null, new Color(0.15f, 0.12f, 0.1f), 0.6f);
                }
                EagleWing(Pivot(m, s < 0 ? "wingL" : "wingR", V(-0.06f, 0.1f, s * 0.15f)), s, brown, dark);
            }
            // a fanned white tail
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 12f * Mathf.Deg2Rad; var dir = V(Mathf.Cos(a), 0.02f, Mathf.Sin(a)); int idx = i;
                S.Part(m, "tailfeather", M("etail" + idx, () => S.Vane(Spine(V(0.3f, 0.02f, 0), dir, 0.48f, 0.03f), 0.15f, V(-dir.z, 0, dir.x), 0.2f, 0.1f)), Zero, "quill", white, 0.2f);
            }
            return root;
        }

        /// <summary>A broad wing: a row of coverts along the arm, flight feathers behind, and splayed "finger" primaries at the tip.</summary>
        static void EagleWing(Transform w, int s, Color brown, Color dark)
        {
            string k = s < 0 ? "L" : "R";
            S.Part(w, "arm", M("earm" + k, () => S.Tube(L(V(0, 0, s * 0.02f), V(-0.06f, 0.02f, s * 0.5f), V(-0.02f, 0.01f, s * 0.95f)), F(0.075f, 0.055f, 0.03f), 0.6f, 10)), Zero, "plume", brown, 0.15f);
            const int N = 9;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1), z = Mathf.Lerp(0.06f, 0.92f, t);
                var dir = V(1f, -0.02f, s * Mathf.Lerp(0.05f, 0.55f, t * t)); float len = Mathf.Lerp(0.5f, 0.62f, t); int idx = i;
                S.Part(w, "feather", M("efl" + k + idx, () => S.Vane(Spine(V(-0.02f + idx * 0.004f, -0.01f - idx * 0.003f, s * z), dir, len, 0.04f), 0.2f, V(0, 0, s), 0.2f, 0.25f)), Zero, "quill", dark, 0.2f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(35f, 80f, i / 4f) * Mathf.Deg2Rad; var dir = V(Mathf.Cos(a), 0f, s * Mathf.Sin(a)); int idx = i;
                S.Part(w, "primary", M("epr" + k + idx, () => S.Vane(Spine(V(-0.02f + idx * 0.01f, -0.005f, s * 0.93f), dir, 0.62f - idx * 0.03f, 0.05f), 0.12f, Vector3.Cross(Vector3.up, dir) * -s, 0.25f, 0.4f)), Zero, "quill", dark * 0.9f, 0.2f);
            }
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f, z = Mathf.Lerp(0.08f, 0.85f, t); int idx = i;
                S.Part(w, "covert", M("ecv" + k + idx, () => S.Vane(Spine(V(-0.08f, 0.03f, s * z), V(1f, 0f, s * 0.1f), 0.3f, 0.03f), 0.18f, V(0, 0, s), 0.25f, 0.2f)), Zero, "plume", brown, 0.15f);
            }
        }

        // ------------------------------------------------------------------ mosquito

        /// <summary>
        /// A giant prehistoric mosquito: humped thorax, a long abdomen banded in the type's colour, big red compound eyes, a
        /// needle proboscis, six dangling legs and glassy wings that buzz.
        /// </summary>
        static Transform Mosquito(Color tint)
        {
            Transform m; var root = Root("Mosquito", out m, 42f, 28f, 0f);
            m.localScale = Vector3.one * 1.3f;                                    // swarm enemies are small: draw them a little larger than their hitbox so they read
            Color shell = new Color(0.24f, 0.2f, 0.18f), band = Mix(tint, Color.white, 0.15f), leg = new Color(0.18f, 0.15f, 0.13f);
            S.Part(m, "thorax", M("mthorax", () => S.Blob(V(0.24f, 0.2f, 0.17f), 0.45f, d => 1f + 0.2f * Mathf.Max(0f, d.y))), V(0, 0.04f, 0), "ptero", shell, 0.45f);
            S.Part(m, "head", M("mhead", () => S.Blob(V(0.11f, 0.1f, 0.1f), 0.45f)), V(-0.27f, 0.02f, 0), "ptero", shell, 0.45f);
            for (int s = -1; s <= 1; s += 2)
                S.Part(m, "eye", M("meye", () => S.Blob(V(0.075f, 0.085f, 0.06f), 1f, d => 1f + 0.04f * Mathf.Sin(d.x * 30f) * Mathf.Sin(d.y * 30f), 16, 12)), V(-0.3f, 0.05f, s * 0.07f), null, new Color(0.75f, 0.12f, 0.08f), 0.9f);
            S.Part(m, "proboscis", M("mprob", () => S.Tube(L(V(-0.36f, 0.0f, 0), V(-0.6f, -0.06f, 0), V(-0.82f, -0.14f, 0)), F(0.022f, 0.014f, 0.003f), 0.45f, 8)), Zero, null, leg, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "L" : "R";
                S.Part(m, "antenna", M("mant" + side, () => S.Tube(L(V(-0.33f, 0.07f, s * 0.04f), V(-0.45f, 0.17f, s * 0.08f), V(-0.52f, 0.2f, s * 0.1f)), F(0.012f, 0.008f, 0.003f), 0.45f, 6)), Zero, null, leg, 0.3f);
            }
            // the abdomen: a long tapering tube curving slightly down, ringed in the tint
            var abd = L(V(0.18f, 0.0f, 0), V(0.42f, -0.04f, 0), V(0.66f, -0.1f, 0), V(0.84f, -0.18f, 0));
            S.Part(m, "abdomen", M("mabd", () => S.Tube(abd, F(0.12f, 0.115f, 0.085f, 0.03f), 0.45f, 14)), Zero, "ptero", shell, 0.45f);
            var ring = S.Resample(abd, 7);
            for (int i = 1; i < 6; i++)
            {
                int idx = i; var c = ring[i]; var axis = (ring[i + 1] - ring[i - 1]).normalized; float r = Mathf.Lerp(0.118f, 0.06f, i / 6f);
                S.Part(m, "band", M("mband" + idx, () => S.Ring(c, axis, r, 0.022f, 0.45f, 18, new Vector2(1.8f, 0.6f))), Zero, null, band, 0.4f);
            }
            // six long jointed legs, dangling down and back
            for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 3; j++)
            {
                string key = "mleg" + (s < 0 ? "L" : "R") + j; float x0 = -0.1f + j * 0.1f, back = 0.12f + j * 0.18f;
                var pts = L(V(x0, -0.1f, s * 0.08f), V(x0 + back * 0.4f, -0.28f, s * 0.24f), V(x0 + back, -0.6f, s * 0.3f), V(x0 + back * 1.4f, -0.78f, s * 0.32f));
                S.Part(m, "leg", M(key, () => S.Tube(pts, F(0.016f, 0.013f, 0.009f, 0.004f), 0.45f, 6)), Zero, null, leg, 0.4f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var w = Pivot(m, s < 0 ? "wingL" : "wingR", V(0.02f, 0.18f, s * 0.08f)); string k = s < 0 ? "L" : "R";
                S.Part(w, "wing", M("mwing" + k, () => S.Vane(Spine(Vector3.zero, V(0.35f, 0.02f, s * 1f), 0.85f, 0.02f), 0.26f, V(1, 0, 0), 0.05f, 0.1f)), Zero, null, Color.white, 0.8f)
                 .GetComponent<Renderer>().sharedMaterial = Prim.GlassMat(new Color(0.85f, 0.9f, 0.95f, 0.38f));
            }
            return root;
        }

        static List<Vector3> Spine(Vector3 root, Vector3 dir, float len, float bow)
        {
            var pts = new List<Vector3>(); dir.Normalize();
            for (int j = 0; j <= 7; j++) { float u = j / 7f; pts.Add(root + dir * len * u + V(0, bow * Mathf.Sin(u * Mathf.PI), 0)); }
            return pts;
        }
    }
}
