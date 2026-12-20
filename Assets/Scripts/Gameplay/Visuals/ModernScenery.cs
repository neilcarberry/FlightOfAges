using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MB = SkyAges.Gameplay.MeshBuilder;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// The painted, "modern" look: procedural silhouettes with baked gradients (mountain ridges, a smoking volcano,
    /// rolling hills, prehistoric trees, foreground ferns, soft clouds, grassy ground), a sky with a glowing sun and
    /// light shafts, floating dust, rim + fill lighting and a post-processing volume. Used by eras that have a LookDef.
    /// </summary>
    public static class ModernScenery
    {
        static Material opaque, alpha, add;
        static void Load() { if (opaque == null) { opaque = Resources.Load<Material>("Scenery"); alpha = Resources.Load<Material>("SceneryAlpha"); add = Resources.Load<Material>("SceneryAdd"); } }
        /// <summary>The shaders and materials exist (they are created by the editor setup).</summary>
        public static bool Available { get { Load(); return opaque != null && alpha != null && add != null; } }
        public static Material Opaque { get { Load(); return opaque; } }
        public static Material Alpha { get { Load(); return alpha; } }
        public static Material Additive { get { Load(); return add; } }

        public static bool IsPainted(PieceKind k) { return k >= PieceKind.Ridge; }

        static Color Lit(Color c, float k) { return Color.Lerp(c, Color.white, k); }

        // ================================================================== lighting, haze, post-processing
        public static void ApplyLook(LookDef look, GameView view, Transform owner)
        {
            Shader.SetGlobalColor("_SkyHazeColor", look.Haze);
            Shader.SetGlobalVector("_SkyHazeParams", new Vector4(look.HazeStart, look.HazeEnd, look.HazeAmount, 0));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = look.AmbientSky; RenderSettings.ambientEquatorColor = look.AmbientEquator; RenderSettings.ambientGroundColor = look.AmbientGround;
            // the sun is behind the scene (upper right of the sky), so it rims everything; a cool fill lights the front
            Vector3 sunDir = new Vector3(look.SunViewport.x > 0.5f ? -0.55f : 0.55f, -0.45f, -0.7f).normalized;
            view.Sun.transform.rotation = Quaternion.LookRotation(sunDir); view.Sun.color = look.SunLight; view.Sun.intensity = look.SunIntensity;
            var fill = new GameObject("FillLight").AddComponent<Light>(); fill.transform.SetParent(owner, false);
            fill.type = LightType.Directional; fill.color = look.FillLight; fill.intensity = look.FillIntensity; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(new Vector3(-sunDir.x * 0.8f, -0.3f, 0.85f).normalized);

            if (view.Cam != null) { var data = view.Cam.GetUniversalAdditionalCameraData(); if (data != null) data.renderPostProcessing = true; }
            var vol = new GameObject("PostFX").AddComponent<Volume>(); vol.transform.SetParent(owner, false); vol.isGlobal = true; vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var bl = p.Add<Bloom>(true); bl.intensity.Override(look.Bloom); bl.threshold.Override(look.BloomThreshold); bl.scatter.Override(0.72f);
            var ca = p.Add<ColorAdjustments>(true); ca.saturation.Override(look.Saturation); ca.contrast.Override(look.Contrast); ca.postExposure.Override(look.Exposure); ca.colorFilter.Override(look.ColorFilter);
            var vg = p.Add<Vignette>(true); vg.intensity.Override(look.Vignette); vg.smoothness.Override(0.45f);
            if (look.DofRadius > 0f)
            {
                var dof = p.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(look.DofStart); dof.gaussianEnd.Override(look.DofEnd); dof.gaussianMaxRadius.Override(look.DofRadius); dof.highQualitySampling.Override(true);
            }
            vol.sharedProfile = p;
        }

        /// <summary>Back to the simple look's lighting (another era is showing).</summary>
        public static void ClearLook(GameView view)
        {
            Shader.SetGlobalVector("_SkyHazeParams", Vector4.zero);
            if (view.Cam != null) { var data = view.Cam.GetUniversalAdditionalCameraData(); if (data != null) data.renderPostProcessing = false; }
            view.Sun.transform.rotation = Quaternion.Euler(40, -30, 0); view.Sun.intensity = 1.1f;
        }

        // ================================================================== sky
        /// <summary>Gradient sky, sun with glow and light shafts. Returns the sky (scaled to fill the view) plus the other camera-attached parts.</summary>
        public static Transform BuildSky(LookDef look, Camera cam, List<Transform> extras)
        {
            var skyMat = new Material(Opaque); skyMat.SetFloat("_Haze", 0f);
            var b = new MB();
            Color top = look.SkyTop, mid = look.SkyMid, hor = look.Horizon, low = Color.Lerp(look.Horizon, look.SkyMid, 0.35f);
            float[] ys = { -0.5f, -0.12f, 0.08f, 0.5f }; Color[] cs = { low, hor, mid, top };
            for (int i = 0; i < 3; i++) b.Quad(new Vector2(-0.5f, ys[i]), new Vector2(0.5f, ys[i]), new Vector2(0.5f, ys[i + 1]), new Vector2(-0.5f, ys[i + 1]), cs[i], cs[i], cs[i + 1], cs[i + 1]);
            var sky = b.ToObject("PaintedSky", cam.transform, skyMat); sky.localPosition = new Vector3(0, 0, 300f);

            // the sun: a hot core (bright enough to bloom) inside layers of soft glow
            var sunRoot = new GameObject("Sun").transform; sunRoot.SetParent(cam.transform, false);
            Vector3 at = ViewportAt(cam, look.SunViewport, 290f); sunRoot.localPosition = at; extras.Add(sunRoot);
            float r = look.SunSize * 290f / 160f;
            var core = new MB(); core.Disc(Vector2.zero, r, r, (dx, dy, k) => look.SunColor * Mathf.Lerp(3.2f, 2.2f, k), 0f, 40);
            core.ToObject("SunCore", sunRoot, skyMat);
            var glowMat = new Material(Alpha); glowMat.SetFloat("_Haze", 0f);
            var g = new MB();
            g.Glow(Vector2.zero, r * 0.98f, r * 3.2f, MB.WithA(look.SunColor * 1.4f, 0.75f), MB.WithA(look.SunColor, 0f), -0.5f);
            g.Glow(Vector2.zero, r * 1.5f, r * 11f, MB.WithA(look.SunColor, 0.22f), MB.WithA(look.SunColor, 0f), -1f);
            g.ToObject("SunGlow", sunRoot, glowMat);

            if (look.Rays)
            {
                var rays = new GameObject("SunRays").transform; rays.SetParent(cam.transform, false); extras.Add(rays);
                rays.localPosition = ViewportAt(cam, look.SunViewport, 70f);
                var rm = new MB(); var rnd = new System.Random(5);
                float baseAng = look.SunViewport.x > 0.5f ? 215f : -35f;
                for (int i = 0; i < 7; i++)
                {
                    float a = (baseAng + (i - 3) * 9f + (float)rnd.NextDouble() * 5f) * Mathf.Deg2Rad, len = 70f + (float)rnd.NextDouble() * 40f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var side = new Vector2(-dir.y, dir.x);
                    float w0 = 0.6f, w1 = 6f + (float)rnd.NextDouble() * 8f; var c0 = MB.WithA(look.SunColor, 0.09f); var c1 = MB.WithA(look.SunColor, 0f);
                    rm.Quad(-side * w0, side * w0, dir * len + side * w1, dir * len - side * w1, c0, c0, c1, c1, i * -0.01f);
                }
                var addMat = new Material(Additive); addMat.SetFloat("_Haze", 0f);
                rm.ToObject("Shafts", rays, addMat); rays.gameObject.AddComponent<SunRays>();
            }
            return sky;
        }

        static Vector3 ViewportAt(Camera cam, Vector2 vp, float dist)
        {
            float h = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist, w = h * cam.aspect;
            return new Vector3((vp.x * 2f - 1f) * w, (vp.y * 2f - 1f) * h, dist);
        }

        // ================================================================== pieces
        /// <summary>Build one painted piece. Local origin: x = centre, y = 0 = the line it stands on. `halfWidth` is for culling.</summary>
        public static Transform Build(LayerDef d, EraDef era, float scale, System.Random rnd, out float halfWidth)
        {
            var root = new GameObject(d.Kind.ToString()).transform; halfWidth = 10f * scale;
            switch (d.Kind)
            {
                case PieceKind.Ridge: halfWidth = Ridge(root, d, scale, rnd); break;
                case PieceKind.Volcano: halfWidth = Volcano(root, d, scale, rnd); break;
                case PieceKind.HillRow: halfWidth = Hills(root, d, scale, rnd); break;
                case PieceKind.Tree: halfWidth = Tree(root, d, scale, rnd); break;
                case PieceKind.Fern: halfWidth = Ferns(root, d, scale, rnd); break;
                case PieceKind.CloudSoft: halfWidth = Cloud(root, d, scale, rnd); break;
                case PieceKind.Ground: halfWidth = Ground(root, d, rnd); break;
                case PieceKind.Birds: halfWidth = Birds(root, d, scale, rnd); break;
            }
            return root;
        }

        /// <summary>A painted cloud on its own (for scenes outside the scenery layers).</summary>
        public static Transform CloudPiece(Color top, Color bottom, float scale, int seed)
        {
            var root = new GameObject("CloudSoft").transform;
            Cloud(root, new LayerDef { Kind = PieceKind.CloudSoft, Color = top, Color2 = bottom }, scale, new System.Random(seed)); return root;
        }

        /// <summary>A painted prehistoric tree on its own (leaf and trunk colours).</summary>
        public static Transform TreePiece(Color leaf, Color trunk, float scale, int seed)
        {
            var root = new GameObject("Tree").transform; Tree(root, new LayerDef { Kind = PieceKind.Tree, Color = leaf, Color2 = trunk }, scale, new System.Random(seed)); return root;
        }

        static float R(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        static float Ridge(Transform root, LayerDef d, float s, System.Random rnd)
        {
            float w = R(rnd, 55f, 95f) * s, h = R(rnd, 14f, 26f) * s; int cols = 72, seed = rnd.Next(1000);
            float rough = R(rnd, 3f, 5.5f); bool snow = d.Color2.a > 0.5f;
            var xs = new float[cols]; var tops = new float[cols];
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)(cols - 1); xs[i] = (u - 0.5f) * w;
                float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.65f);
                tops[i] = h * env * (0.32f + 0.68f * MB.Fbm(u * rough + seed, seed, 5));
            }
            var b = new MB();
            b.Silhouette(xs, tops, -60f, (x, y, top) =>
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((x / w + 0.5f) * (cols - 1)), 1, cols - 2);
                float slope = (tops[i + 1] - tops[i - 1]) / (2f * w / cols);
                float face = Mathf.Clamp(-slope, -1f, 1f) * 0.14f;                    // faces turned toward the sun (right) are lighter
                float k = Mathf.Clamp01(y / h);
                var c = Color.Lerp(MB.Shade(d.Color, 0.82f), Lit(d.Color, 0.25f), Mathf.Pow(k, 0.8f)) * (1f + face);
                if (snow && y > h * 0.62f && top - y < h * 0.22f) c = Color.Lerp(c, d.Color2 * (1f + face * 0.6f), Mathf.Clamp01((y - h * 0.62f) / (h * 0.12f)));
                c.a = 1; return c;
            }, 0f, 7);
            b.ToObject("ridge", root, Opaque);
            return w * 0.5f;
        }

        static float Volcano(Transform root, LayerDef d, float s, System.Random rnd)
        {
            float w = 60f * s, h = 30f * s; int cols = 80;
            var xs = new float[cols]; var tops = new float[cols];
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)(cols - 1); xs[i] = (u - 0.5f) * w; float dx = Mathf.Abs(u - 0.5f) * 2f;
                float cone = Mathf.Pow(Mathf.Clamp01(1f - dx), 1.35f), crater = dx < 0.09f ? (0.09f - dx) / 0.09f * 0.06f : 0f;
                tops[i] = h * (cone * (0.9f + 0.1f * MB.Fbm(u * 9f, 77, 3)) - crater);
            }
            var b = new MB();
            b.Silhouette(xs, tops, -60f, (x, y, top) =>
            {
                float k = Mathf.Clamp01(y / h), face = x > 0 ? 1.12f : 0.88f;
                var c = Color.Lerp(MB.Shade(d.Color, 0.75f), Lit(d.Color, 0.12f), k) * face; c.a = 1; return c;
            });
            // glowing lava runs down from the crater
            var lava = d.Color2 * 2.6f; lava.a = 1;
            for (int i = 0; i < 4; i++)
            {
                var spine = new List<Vector2>(); float x0 = R(rnd, -0.05f, 0.05f) * w, side = i % 2 == 0 ? 1f : -1f, len = R(rnd, 0.2f, 0.45f) * h;
                for (int k = 0; k <= 8; k++) { float t = k / 8f; float y = h * 0.93f - t * len; float xx = x0 + side * t * len * 0.75f + Mathf.Sin(t * 9f + i) * 0.6f; spine.Add(new Vector2(xx, y)); }
                b.Strand(spine, 0.9f, 0.15f, lava, MB.Shade(lava, 0.45f), -0.05f);
            }
            b.ToObject("volcano", root, Opaque);
            var glow = new MB(); glow.Glow(new Vector2(0, h * 0.95f), 0.5f, 9f, MB.WithA(d.Color2, 0.55f), MB.WithA(d.Color2, 0f), -0.2f);
            var gm = new Material(Additive); gm.SetFloat("_Haze", 0.5f); glow.ToObject("craterGlow", root, gm);
            var smoke = new GameObject("smoke").transform; smoke.SetParent(root, false); smoke.localPosition = new Vector3(0, h * 0.96f, -0.5f);
            smoke.gameObject.AddComponent<SmokePlume>().Init(s, Color.Lerp(d.Color, new Color(0.35f, 0.32f, 0.33f), 0.5f));
            return w * 0.5f;
        }

        static float Hills(Transform root, LayerDef d, float s, System.Random rnd)
        {
            float w = R(rnd, 38f, 60f) * s, h = R(rnd, 4f, 8f) * s; int cols = 48, seed = rnd.Next(1000);
            var xs = new float[cols]; var tops = new float[cols];
            for (int i = 0; i < cols; i++)
            {
                float u = i / (float)(cols - 1); xs[i] = (u - 0.5f) * w;
                tops[i] = h * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.45f) * (0.6f + 0.4f * MB.Fbm(u * 2.2f + seed, seed, 2));
            }
            var b = new MB(); var dark = d.Color2; var grass = d.Color;
            b.Silhouette(xs, tops, -40f, (x, y, top) =>
            {
                float depth = top - y; float rim = Mathf.Clamp01(1f - depth / 0.6f);     // a sunlit edge along the crest
                var c = Color.Lerp(dark, grass, Mathf.Clamp01(1f - depth / (h * 1.2f)));
                c = Color.Lerp(c, Lit(grass, 0.35f), rim * 0.8f); c.a = 1; return c;
            }, 0f, 8);
            // a few trees standing on the crest
            int trees = rnd.Next(2, 7);
            for (int t = 0; t < trees; t++)
            {
                float u = R(rnd, 0.15f, 0.85f); int i = Mathf.RoundToInt(u * (cols - 1)); float x = xs[i], y = tops[i] - 0.15f, th = R(rnd, 1.6f, 3.2f) * s;
                var tc = MB.Shade(dark, R(rnd, 0.75f, 0.95f));
                b.Quad(new Vector2(x - 0.12f * s, y), new Vector2(x + 0.12f * s, y), new Vector2(x + 0.08f * s, y + th * 0.4f), new Vector2(x - 0.08f * s, y + th * 0.4f), tc, tc, tc, tc, -0.05f);
                for (int k = 0; k < 3; k++)
                {
                    float ty = y + th * (0.3f + k * 0.22f), tw = th * (0.42f - k * 0.1f);
                    var lc = Color.Lerp(tc, Lit(grass, 0.1f), 0.15f + k * 0.12f);
                    b.Fan(new[] { new Vector2(x - tw, ty), new Vector2(x + tw, ty), new Vector2(x, ty + th * 0.38f) }, p => lc, -0.06f - k * 0.01f);
                }
            }
            b.ToObject("hills", root, Opaque);
            return w * 0.5f;
        }

        static float Tree(Transform root, LayerDef d, float s, System.Random rnd)
        {
            var b = new MB(); var leaf = d.Color; var trunk = d.Color2; int type = rnd.Next(3);
            Color leafDark = MB.Shade(leaf, 0.65f), leafLit = Lit(leaf, 0.3f);
            if (type == 0)          // cycad: a stout scaly trunk under a crown of arching fronds
            {
                float th = R(rnd, 1.6f, 2.8f) * s; var spine = new List<Vector2>();
                for (int k = 0; k <= 6; k++) { float t = k / 6f; spine.Add(new Vector2(Mathf.Sin(t * 2f) * 0.15f * s, t * th)); }
                b.Strand(spine, 0.75f * s, 0.55f * s, MB.Shade(trunk, 0.7f), trunk, 0f);
                for (int k = 0; k < 6; k++) { float y = th * (k + 0.5f) / 6f; var rc = MB.Shade(trunk, 0.6f); b.Quad(new Vector2(-0.36f * s, y), new Vector2(0.36f * s, y), new Vector2(0.36f * s, y + 0.06f), new Vector2(-0.36f * s, y + 0.06f), rc, rc, rc, rc, -0.01f); }
                Crown(b, new Vector2(spine[6].x, th), 13, R(rnd, 2.2f, 3.2f) * s, 0.45f * s, leafDark, leafLit, rnd, 0.9f);
                return Done(b, root, 3.5f * s);
            }
            if (type == 1)          // tree fern: a tall thin trunk and drooping fronds
            {
                float th = R(rnd, 4.5f, 7f) * s; var spine = new List<Vector2>(); float lean = R(rnd, -0.6f, 0.6f) * s;
                for (int k = 0; k <= 8; k++) { float t = k / 8f; spine.Add(new Vector2(lean * t * t, t * th)); }
                b.Strand(spine, 0.42f * s, 0.3f * s, MB.Shade(trunk, 0.6f), trunk, 0f);
                Crown(b, spine[8], 10, R(rnd, 2.6f, 3.6f) * s, 0.4f * s, leafDark, leafLit, rnd, 1.4f);
                return Done(b, root, 4f * s);
            }
            // conifer (araucaria): tiers of flat tufts up a straight trunk
            float h = R(rnd, 6f, 9f) * s;
            b.Quad(new Vector2(-0.22f * s, 0), new Vector2(0.22f * s, 0), new Vector2(0.12f * s, h), new Vector2(-0.12f * s, h), MB.Shade(trunk, 0.6f), MB.Shade(trunk, 0.6f), trunk, trunk, 0f);
            int tiers = 6;
            for (int k = 0; k < tiers; k++)
            {
                float t = k / (float)(tiers - 1), y = h * (0.28f + 0.62f * t), tw = Mathf.Lerp(2.1f, 0.55f, t) * s, th2 = Mathf.Lerp(1.9f, 1.3f, t) * s;
                Color lo = Color.Lerp(leafDark, leaf, t * 0.35f), hi = Color.Lerp(leaf, leafLit, 0.35f + t * 0.4f);
                var pts = new List<Vector2> { new Vector2(0, y + th2) }; int teeth = 7;
                for (int j = 0; j <= teeth; j++)
                {
                    float u = j / (float)teeth, x = Mathf.Lerp(-tw, tw, u), droop = (1f - Mathf.Abs(u - 0.5f) * 2f) * 0.25f * s;
                    pts.Add(new Vector2(x, y - (j % 2 == 0 ? 0.35f * s : 0.05f * s) + droop * 0.5f - Mathf.Abs(u - 0.5f) * 0.5f * s));
                }
                float top = y + th2, bottom = y - 0.6f * s;
                b.Fan(pts, p => { var c = Color.Lerp(lo, hi, Mathf.InverseLerp(bottom, top, p.y)); return c * (1f + p.x / tw * 0.08f); }, -0.02f - k * 0.01f);
            }
            return Done(b, root, 2.3f * s);
        }

        /// <summary>Fronds radiating from a point, arching up then drooping.</summary>
        static void Crown(MB b, Vector2 at, int n, float len, float width, Color dark, Color lit, System.Random rnd, float droop)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-10f, 190f, (i + 0.5f) / n) + R(rnd, -8f, 8f); var spine = new List<Vector2>();
                float l = len * R(rnd, 0.8f, 1.1f);
                for (int k = 0; k <= 7; k++)
                {
                    float t = k / 7f; float ang = (a + (a < 90f ? -1f : 1f) * t * 35f * droop) * Mathf.Deg2Rad;
                    Vector2 p = at + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * (l * t * 0.6f) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (l * t * 0.4f);
                    p.y -= droop * t * t * l * 0.35f; spine.Add(p);
                }
                float face = Mathf.Sin(a * Mathf.Deg2Rad);
                b.Strand(spine, width, 0.04f, Color.Lerp(dark, lit, 0.2f + 0.3f * face), Color.Lerp(dark, lit, 0.55f + 0.4f * face), -0.03f - i * 0.002f);
            }
        }

        static float Done(MB b, Transform root, float half) { b.ToObject("tree", root, Opaque); return half; }

        static float Ferns(Transform root, LayerDef d, float s, System.Random rnd)
        {
            var b = new MB(); int n = rnd.Next(7, 13); var dark = d.Color; var tip = d.Color2;
            for (int i = 0; i < n; i++)
            {
                var spine = new List<Vector2>(); float x0 = R(rnd, -2.5f, 2.5f) * s, l = R(rnd, 3f, 5.5f) * s, a = R(rnd, 55f, 125f) * Mathf.Deg2Rad, bend = R(rnd, 0.2f, 0.6f) * (a > Mathf.PI / 2 ? 1f : -1f);
                for (int k = 0; k <= 9; k++)
                {
                    float t = k / 9f; float ang = a + bend * t * 1.6f;
                    Vector2 prev = k == 0 ? new Vector2(x0, -2.5f * s) : spine[k - 1];
                    spine.Add(k == 0 ? prev : prev + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (l / 9f));
                }
                b.Strand(spine, R(rnd, 0.5f, 0.9f) * s, 0.05f, MB.Shade(dark, 0.7f), Color.Lerp(dark, tip, R(rnd, 0.3f, 0.7f)), -i * 0.003f);
                // little leaflets along the frond
                for (int k = 2; k < 9; k++)
                {
                    Vector2 p = spine[k], dir = (spine[k + 1] - spine[k - 1]).normalized, side = new Vector2(-dir.y, dir.x); float lw = (1f - k / 9f) * 0.5f * s + 0.08f;
                    var lc = Color.Lerp(dark, tip, k / 12f);
                    b.Fan(new[] { p, p + side * lw + dir * lw * 0.6f, p + dir * 0.18f * s }, q => lc, -i * 0.003f - 0.001f);
                    b.Fan(new[] { p, p + dir * 0.18f * s, p - side * lw + dir * lw * 0.6f }, q => lc, -i * 0.003f - 0.001f);
                }
            }
            b.ToObject("ferns", root, Opaque);
            return 4f * s;
        }

        static float Cloud(Transform root, LayerDef d, float s, System.Random rnd)
        {
            var b = new MB(); int n = rnd.Next(6, 11); float w = R(rnd, 7f, 14f) * s;
            var puffs = new List<Vector4>(); float minY = 0f, maxY = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, x = (u - 0.5f) * w, r = Mathf.Lerp(0.9f, 2.4f, Mathf.Sin(u * Mathf.PI)) * s * R(rnd, 0.8f, 1.2f);
                float y = r * R(rnd, 0.35f, 0.7f); puffs.Add(new Vector4(x, y, r, 0)); maxY = Mathf.Max(maxY, y + r);
            }
            minY = -0.4f * s; var top = d.Color; var bottom = d.Color2;
            System.Func<float, Color> at = y => { var c = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(minY, maxY * 0.85f, y))); c.a = 1; return c; };
            foreach (var p in puffs) b.Disc(new Vector2(p.x, p.y), p.z, p.z, (dx, dy, k) => at(p.y + dy), 0f, 24);
            b.Disc(new Vector2(0, 0.2f * s), w * 0.52f, 0.7f * s, (dx, dy, k) => at(0.2f * s + dy), 0f, 32);           // a flat-ish base
            b.ToObject("cloud", root, Opaque);
            return w * 0.6f;
        }

        static float Ground(Transform root, LayerDef d, System.Random rnd)
        {
            float w = d.Spacing + 0.06f; int cols = 40; var b = new MB(); var grass = d.Color; var soil = d.Color2;
            var xs = new float[cols]; var tops = new float[cols];
            for (int i = 0; i < cols; i++) { float u = i / (float)(cols - 1); xs[i] = (u - 0.5f) * w; tops[i] = TopAt(u); }
            b.Silhouette(xs, tops, -9f, (x, y, top) =>
            {
                float depth = top - y; Color c;
                if (depth < 0.32f) c = Color.Lerp(Lit(grass, 0.25f), grass, depth / 0.32f);
                else if (depth < 0.55f) c = Color.Lerp(MB.Shade(grass, 0.55f), MB.Shade(soil, 0.85f), (depth - 0.32f) / 0.23f);
                else c = Color.Lerp(MB.Shade(soil, 0.85f), MB.Shade(soil, 0.45f), Mathf.Clamp01((depth - 0.55f) / 3f));
                c.a = 1; return c;
            }, 0f, 9);
            // grass blades along the top, a few pebbles and flowers
            for (int i = 0; i < 70; i++)
            {
                float u = R(rnd, 0.01f, 0.99f), x = (u - 0.5f) * w, y = TopAt(u) - 0.05f, hgt = R(rnd, 0.18f, 0.55f), lean = R(rnd, -0.25f, 0.25f);
                var c0 = MB.Shade(grass, R(rnd, 0.7f, 0.9f)); var c1 = Lit(grass, R(rnd, 0.1f, 0.4f));
                b.Strand(new[] { new Vector2(x, y), new Vector2(x + lean * 0.5f, y + hgt * 0.55f), new Vector2(x + lean, y + hgt) }, 0.09f, 0.01f, c0, c1, -0.02f);
            }
            for (int i = 0; i < 3; i++)
            {
                float u = R(rnd, 0.05f, 0.95f), x = (u - 0.5f) * w, y = TopAt(u) - 0.25f, rr = R(rnd, 0.18f, 0.4f); var rc = new Color(0.55f, 0.52f, 0.48f);
                b.Disc(new Vector2(x, y), rr * 1.4f, rr, (dx, dy, k) => Color.Lerp(MB.Shade(rc, 0.7f), Lit(rc, 0.2f), Mathf.Clamp01(dy / rr * 0.5f + 0.5f)), -0.015f, 16);
            }
            for (int i = 0; i < 5; i++)
            {
                float u = R(rnd, 0.05f, 0.95f), x = (u - 0.5f) * w, y = TopAt(u) + R(rnd, 0.1f, 0.35f);
                var fc = i % 2 == 0 ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.45f, 0.35f);
                b.Disc(new Vector2(x, y), 0.07f, 0.07f, (dx, dy, k) => fc, -0.025f, 8);
            }
            b.ToObject("ground", root, Opaque);
            return w * 0.5f;
        }

        /// <summary>Wavy top of a ground tile: periodic over the tile, so tiles join seamlessly.</summary>
        static float TopAt(float u) { return 0.1f * Mathf.Sin(u * Mathf.PI * 4f) + 0.05f * Mathf.Sin(u * Mathf.PI * 10f + 1f); }

        static float Birds(Transform root, LayerDef d, float s, System.Random rnd)
        {
            int n = rnd.Next(3, 7);
            for (int i = 0; i < n; i++)
            {
                var b = new MB(); var c = d.Color; float span = R(rnd, 0.8f, 1.3f) * s;
                b.Fan(new[] { new Vector2(0, 0), new Vector2(-span, 0.35f * s), new Vector2(-span * 0.4f, 0.05f) }, p => c);
                b.Fan(new[] { new Vector2(0, 0), new Vector2(span * 0.4f, 0.05f), new Vector2(span, 0.35f * s) }, p => c);
                b.Fan(new[] { new Vector2(-0.12f * s, -0.04f), new Vector2(0.5f * s, 0f), new Vector2(-0.12f * s, 0.06f) }, p => c);    // body and long beak
                var bird = b.ToObject("pterosaur", root, Opaque);
                bird.localPosition = new Vector3(i * R(rnd, 1.6f, 2.4f) * s - n * s, R(rnd, -1.2f, 1.2f) * s, 0);
            }
            root.gameObject.AddComponent<BirdFlock>();
            return n * 2.5f * s;
        }
    }

    // ================================================================== little animated pieces (cosmetic, run on GameTime.CosmeticDelta)

    /// <summary>Light shafts from the sun, gently breathing.</summary>
    public class SunRays : MonoBehaviour
    {
        float t;
        void LateUpdate()
        {
            t += GameTime.CosmeticDelta;
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.25f) * 2.5f);
            float k = 1f + Mathf.Sin(t * 0.6f) * 0.12f; transform.localScale = new Vector3(k, k, 1f);
        }
    }

    /// <summary>Smoke puffs rising from a volcano: they swell, drift with the wind and fade.</summary>
    public class SmokePlume : MonoBehaviour
    {
        class Puff { public Transform T; public float Age, Life, Size; public Vector2 Drift; public MaterialPropertyBlock Mpb; public Renderer R; }
        readonly List<Puff> puffs = new List<Puff>(); float scale = 1f, spawn; Color color;

        public void Init(float s, Color c)
        {
            scale = s; color = c;
            var mat = new Material(ModernScenery.Alpha); mat.SetFloat("_Haze", 0.25f);
            for (int i = 0; i < 16; i++)
            {
                var b = new MeshBuilder(); b.Disc(Vector2.zero, 1f, 1f, (dx, dy, k) => new Color(1, 1, 1, Mathf.Lerp(1f, 0f, k * k)), 0f, 20);
                var t = b.ToObject("puff", transform, mat); t.localPosition = new Vector3(0, 0, -i * 0.01f);
                var p = new Puff { T = t, Life = Random.Range(5f, 8f), Mpb = new MaterialPropertyBlock(), R = t.GetComponent<Renderer>() };
                p.Age = i / 16f * p.Life; Reset(p, false); puffs.Add(p);
            }
        }

        void Reset(Puff p, bool fresh)
        {
            if (fresh) p.Age = 0f;
            p.Size = Random.Range(1.5f, 2.8f) * scale; p.Drift = new Vector2(Random.Range(-1.6f, -0.4f), Random.Range(1.6f, 2.4f)) * scale;
        }

        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta;
            foreach (var p in puffs)
            {
                p.Age += dt; if (p.Age > p.Life) Reset(p, true);
                float k = p.Age / p.Life;
                p.T.localPosition = new Vector3(p.Drift.x * p.Age * (0.4f + k), p.Drift.y * p.Age, p.T.localPosition.z);
                float size = p.Size * (0.5f + k * 2.2f); p.T.localScale = new Vector3(size, size * 0.8f, 1f);
                var c = Color.Lerp(color * 1.1f, color * 0.9f, k); c.a = Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI) * 0.7f;
                p.Mpb.SetColor("_BaseColor", c); p.R.SetPropertyBlock(p.Mpb);
            }
        }
    }

    /// <summary>A flock of distant pterosaurs flapping lazily and drifting a little against the scroll.</summary>
    public class BirdFlock : MonoBehaviour
    {
        float t, phase;
        void Start() { phase = Random.value * 10f; }
        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta; t += dt;
            int i = 0;
            foreach (Transform b in transform)
            {
                float f = Mathf.Sin(t * 5f + phase + i * 1.3f); b.localScale = new Vector3(1f, 0.35f + 0.65f * Mathf.Abs(f) * Mathf.Sign(f + 0.3f), 1f);
                b.localPosition += new Vector3(0, Mathf.Sin(t * 0.8f + i) * 0.15f * dt, 0); i++;
            }
        }
    }

    /// <summary>Dust and pollen drifting through the light, in front of and behind the action.</summary>
    public class MoteField : MonoBehaviour
    {
        class Mote { public Transform T; public float Z, Phase, Speed; }
        readonly List<Mote> motes = new List<Mote>(); float t;

        public static MoteField Build(Transform parent, Color c, int count)
        {
            var go = new GameObject("Motes"); go.transform.SetParent(parent, false); var f = go.AddComponent<MoteField>();
            var mat = new Material(ModernScenery.Additive); mat.SetFloat("_Haze", 0f);
            var b = new MeshBuilder(); b.Disc(Vector2.zero, 1f, 1f, (dx, dy, k) => new Color(c.r, c.g, c.b, Mathf.Lerp(0.8f, 0f, k)), 0f, 12);
            var mesh = b.ToMesh("mote");
            for (int i = 0; i < count; i++)
            {
                var t = new GameObject("mote").transform; t.SetParent(go.transform, false);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
                float z = Random.Range(-4f, 26f), fz = (Arena.CamDist + z) / Arena.CamDist;
                t.position = new Vector3(Random.Range(-Arena.HalfW, Arena.HalfW) * fz, Random.Range(-Arena.HalfH, Arena.HalfH) * fz, z);
                t.localScale = Vector3.one * Random.Range(0.04f, 0.11f) * Mathf.Sqrt(fz);
                f.motes.Add(new Mote { T = t, Z = z, Phase = Random.value * 10f, Speed = Random.Range(0.2f, 0.6f) });
            }
            return f;
        }

        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta; t += dt;
            foreach (var m in motes)
            {
                float fz = (Arena.CamDist + m.Z) / Arena.CamDist; var p = m.T.position;
                p.x -= (Arena.Scroll * 0.35f + m.Speed) * dt; p.y += Mathf.Sin(t * m.Speed * 2f + m.Phase) * 0.25f * dt;
                if (p.x < -Arena.HalfW * fz - 1f) { p.x = Arena.HalfW * fz + 1f; p.y = Random.Range(-Arena.HalfH, Arena.HalfH) * fz; }
                m.T.position = p;
            }
        }
    }
}
