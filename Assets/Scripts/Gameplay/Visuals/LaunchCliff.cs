using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// The high place the player leaps from, drawn side-on. Local origin = the lip of the top (x = 0 is the edge, y = 0 the
    /// running surface); it extends far to the left and far down so it fills the screen below you as you fall away from it.
    /// </summary>
    public static class LaunchCliff
    {
        public static Transform Build(LaunchDef d, float edgeX, float topY)
        {
            if (Run.Era != null && Run.Era.Look != null && ModernScenery.Available) return BuildPainted(d, edgeX, topY);
            var root = new GameObject("LaunchCliff").transform; root.position = new Vector3(edgeX, topY, 0f);
            var body = d.Body; var top = d.Top; var rnd = new System.Random(17 + (int)(d.Height * 10f));
            Color Shade(Color c, float k) { return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k)); }
            float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
            const float Z = 2.6f, Depth = 4.4f;                                    // the front face sits just behind the player's plane

            // the mass of the place, and its running surface
            Prim.Part(root, Prim.Cube, new Vector3(-24f, -48f, Z), new Vector3(48f, 96f, Depth), body);
            float topH = d.Style == LaunchStyle.Snow ? 1.4f : d.Style == LaunchStyle.Grass ? 1.0f : 0.7f;
            Prim.Part(root, Prim.Cube, new Vector3(-24f, -topH * 0.5f, Z - 0.15f), new Vector3(48f, topH, Depth + 0.3f), top);

            // a ragged, lumpy edge down the side you leap from
            int lumps = 9 + (int)(d.Height / 3f);
            for (int i = 0; i < lumps; i++)
            {
                float y = -1.3f - i * 2.5f + R(-0.5f, 0.5f);
                var c = Shade(body, R(0.8f, 1.15f));
                if (d.Style == LaunchStyle.Snow && y > -9f) c = Color.Lerp(top, body, Mathf.Clamp01((-y - 2f) / 9f));
                if (d.Style == LaunchStyle.Grass && i < 2) c = Shade(top, R(0.8f, 1f));
                Prim.Part(root, Prim.Sph, new Vector3(R(-0.6f, 0.15f), y, Z - 0.5f), new Vector3(R(2.2f, 4.2f), R(2.2f, 3.8f), 2.4f), c);
            }

            // layers of rock running across the face, and cracks down it, so a tall face does not look like a flat wall
            for (float y = -3f; y > -90f; y -= R(3f, 6.5f))
                Prim.Part(root, Prim.Cube, new Vector3(-24f, y, Z - 0.28f), new Vector3(48f, R(0.3f, 0.8f), Depth + 0.1f), Shade(body, R(0.78f, 0.93f)));
            for (int i = 0; i < 16; i++)
                Prim.Part(root, Prim.Cube, new Vector3(-R(1.5f, 30f), -R(3f, 70f), Z - 0.3f), new Vector3(R(0.1f, 0.22f), R(3f, 9f), Depth), Shade(body, R(0.62f, 0.78f)), new Vector3(0, 0, R(-12f, 12f)));
            if (d.Style == LaunchStyle.Snow)                                       // snow down the upper slopes, streaking into the rock
            {
                Prim.Part(root, Prim.Cube, new Vector3(-24f, -6f, Z - 0.32f), new Vector3(48f, 11f, Depth + 0.1f), top);
                for (int i = 0; i < 14; i++)
                    Prim.Part(root, Prim.Cube, new Vector3(-R(1f, 30f), -R(11f, 22f), Z - 0.34f), new Vector3(R(0.5f, 1.6f), R(4f, 12f), Depth), Color.Lerp(top, body, R(0.05f, 0.35f)));
            }
            switch (d.Style)
            {
                case LaunchStyle.Rock:                                             // boulders resting on the top, and a few behind
                    for (int i = 0; i < 4; i++)
                        Prim.Part(root, Prim.Sph, new Vector3(-R(3f, 20f), R(-0.1f, 0.5f), Z - 1.0f), new Vector3(R(1.2f, 2.6f), R(0.8f, 1.6f), 1.6f), Shade(body, R(0.85f, 1.1f)));
                    break;
                case LaunchStyle.Grass:                                            // tufts and a scrubby tree
                    for (int i = 0; i < 14; i++)
                        Prim.Part(root, Prim.Cube, new Vector3(-R(1f, 22f), 0.25f, Z - 2.3f), new Vector3(0.12f, R(0.4f, 0.9f), 0.12f), Shade(top, R(0.8f, 1.15f)), new Vector3(0, 0, R(-20f, 20f)));
                    Prim.Part(root, Prim.Cyl, new Vector3(-16f, 2.2f, Z + 0.6f), new Vector3(0.5f, 2.2f, 0.5f), new Color(0.35f, 0.24f, 0.14f));
                    Prim.Part(root, Prim.Sph, new Vector3(-16f, 5.2f, Z + 0.6f), new Vector3(3.6f, 3f, 2.6f), Shade(top, 0.75f));
                    break;
                case LaunchStyle.Stone:
                case LaunchStyle.Snow:                                             // jagged peaks rising behind the summit
                    for (int i = 0; i < 6; i++)
                    {
                        float h = R(3f, 8f), w = h * R(0.9f, 1.3f); bool snowy = d.Style == LaunchStyle.Snow || (d.Style == LaunchStyle.Stone && d.Top.r > 0.8f);
                        var peak = Prim.Part(root, Prim.Cube, new Vector3(-R(5f, 24f), h * 0.3f, Z + 1.8f), new Vector3(w, w, 2f), Shade(body, R(0.7f, 0.95f)), new Vector3(0, 0, 45f));
                        if (snowy) Prim.Part(root, Prim.Cube, peak.localPosition + new Vector3(0, w * 0.42f, -0.3f), new Vector3(w * 0.42f, w * 0.42f, 2f), top, new Vector3(0, 0, 45f));
                    }
                    break;
            }
            return root;
        }

        /// <summary>The same place in the painted style: a sunlit top, layered rock with cracks, a ragged lit face, and per-style dressing.</summary>
        static Transform BuildPainted(LaunchDef d, float edgeX, float topY)
        {
            var root = new GameObject("LaunchCliff").transform; root.position = new Vector3(edgeX, topY, 0f);
            var rnd = new System.Random(17 + (int)(d.Height * 10f)); float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
            Color body = d.Body, top = d.Top; Color Lit(Color c, float k) { return Color.Lerp(c, Color.white, k); }
            var b = new MeshBuilder(); const float Z = 0.6f, Bottom = -96f, Left = -48f;

            // the mass: lit just under the top, falling into shadow lower down
            int cols = 60; var xs = new float[cols]; var tops = new float[cols];
            for (int i = 0; i < cols; i++) { float u = i / (float)(cols - 1); xs[i] = Mathf.Lerp(Left, 0f, u); tops[i] = d.Style == LaunchStyle.Rock ? Mathf.Sin(u * 23f) * 0.06f : 0f; }
            b.Silhouette(xs, tops, Bottom, (x, y, t) =>
            {
                float depth = t - y; var c = Color.Lerp(Lit(body, 0.18f), MeshBuilder.Shade(body, 0.55f), Mathf.Clamp01(depth / 26f));
                c *= 1f - Mathf.Clamp01((x + 4f) / 4f) * 0.0f; c.a = 1; return c;
            }, Z, 10);
            // the ragged face you leap from, turned to the sun
            float prevX = 0.3f;
            for (float y = 0f; y > Bottom; y -= 1.6f)
            {
                float nx = R(-0.2f, 1.1f), y2 = y - 1.6f; var c0 = Color.Lerp(Lit(body, 0.3f), body, Mathf.Clamp01(-y / 30f)); var c1 = Color.Lerp(Lit(body, 0.3f), body, Mathf.Clamp01(-y2 / 30f));
                b.Quad(new Vector2(-1.5f, y2), new Vector2(nx, y2), new Vector2(prevX, y), new Vector2(-1.5f, y), MeshBuilder.Shade(c1, 0.92f), c1, c0, MeshBuilder.Shade(c0, 0.92f), Z - 0.03f);
                prevX = nx;
            }
            // rock layers and cracks
            for (float y = -2.5f; y > Bottom + 10f; y -= R(2.5f, 5.5f))
            {
                float thick = R(0.15f, 0.45f); var sc = MeshBuilder.Shade(Color.Lerp(body, MeshBuilder.Shade(body, 0.55f), Mathf.Clamp01(-y / 26f)), 0.82f);
                b.Quad(new Vector2(Left, y - thick), new Vector2(0.2f, y - thick + R(-0.2f, 0.2f)), new Vector2(0.2f, y + R(-0.2f, 0.2f)), new Vector2(Left, y), sc, sc, sc, sc, Z - 0.02f);
            }
            for (int i = 0; i < 18; i++)
            {
                float x = -R(1f, 26f), y = -R(1.5f, 40f), len = R(2f, 6f); var cc = MeshBuilder.Shade(body, 0.45f);
                b.Strand(new[] { new Vector2(x, y), new Vector2(x + R(-0.5f, 0.5f), y - len * 0.5f), new Vector2(x + R(-0.8f, 0.8f), y - len) }, 0.16f, 0.02f, cc, cc, Z - 0.025f);
            }
            // the top surface: a lit band of grass, rock or snow
            float band = d.Style == LaunchStyle.Snow ? 1.4f : d.Style == LaunchStyle.Grass ? 0.6f : 0.35f;
            var tb = new MeshBuilder(); var txs = new float[cols + 4]; var ttops = new float[cols + 4];
            for (int i = 0; i < txs.Length; i++) { float u = i / (float)(txs.Length - 1); txs[i] = Mathf.Lerp(Left, 1.0f, u); ttops[i] = (i < cols ? tops[Mathf.Min(i, cols - 1)] : 0f) + 0.05f; }
            b.Silhouette(txs, ttops, -band, (x, y, t) => { var c = Color.Lerp(MeshBuilder.Shade(top, 0.75f), Lit(top, 0.25f), Mathf.Clamp01((y + band) / band)); c.a = 1; return c; }, Z - 0.05f, 3);
            if (d.Style == LaunchStyle.Snow)                                     // snow spilling down the face in drifts
                for (int i = 0; i < 26; i++)
                {
                    float x = -R(0f, 28f), y = -band + 0.1f, len = R(0.5f, 2.2f), w = R(0.4f, 1.1f); var sc = Color.Lerp(top, body, R(0.05f, 0.25f));
                    b.Fan(new[] { new Vector2(x - w, y), new Vector2(x + w, y), new Vector2(x + R(-0.3f, 0.3f), y - len) }, p => sc, Z - 0.045f);
                }
            switch (d.Style)
            {
                case LaunchStyle.Rock:
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -R(2.5f, 22f), r = R(0.6f, 1.4f); var rc = MeshBuilder.Shade(body, R(0.85f, 1.05f));
                        b.Disc(new Vector2(x, r * 0.45f), r * 1.3f, r, (dx, dy, k) => Color.Lerp(MeshBuilder.Shade(rc, 0.7f), Lit(rc, 0.25f), Mathf.Clamp01(dy / r * 0.5f + 0.5f + dx / r * 0.15f)), Z - 0.3f, 20);
                    }
                    break;
                case LaunchStyle.Grass:
                    for (int i = 0; i < 90; i++)
                    {
                        float x = -R(0.2f, 30f), h = R(0.2f, 0.6f), lean = R(-0.25f, 0.25f);
                        b.Strand(new[] { new Vector2(x, 0f), new Vector2(x + lean * 0.5f, h * 0.55f), new Vector2(x + lean, h) }, 0.1f, 0.01f, MeshBuilder.Shade(top, 0.75f), Lit(top, R(0.1f, 0.4f)), Z - 0.32f);
                    }
                    var tree = ModernScenery.TreePiece(new Color(0.25f, 0.43f, 0.21f), new Color(0.35f, 0.25f, 0.17f), 1f, 7);
                    tree.SetParent(root, false); tree.localPosition = new Vector3(-14f, 0f, Z + 0.4f);
                    break;
                default:                                                         // stone and snow: jagged peaks rising behind the summit
                    var pk = new MeshBuilder(); int pc = 50; var px = new float[pc]; var pt = new float[pc];
                    for (int i = 0; i < pc; i++) { float u = i / (float)(pc - 1); px[i] = Mathf.Lerp(-34f, -2f, u); pt[i] = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.8f) * (3f + 6f * MeshBuilder.Fbm(u * 5f, 11, 4)); }
                    bool snowy = d.Style == LaunchStyle.Snow || d.Top.r > 0.8f;
                    pk.Silhouette(px, pt, -1f, (x, y, t) =>
                    {
                        var c = Color.Lerp(MeshBuilder.Shade(body, 0.7f), Lit(body, 0.1f), Mathf.Clamp01(y / 8f));
                        if (snowy && t - y < 1.6f && y > 2.2f) c = Color.Lerp(c, top, 0.9f); c.a = 1; return c;
                    }, 0f, 5);
                    var peaks = pk.ToObject("peaks", root, ModernScenery.Opaque); peaks.localPosition = new Vector3(0, 0, Z + 1.5f);
                    break;
            }
            b.ToObject("cliff", root, ModernScenery.Opaque);
            return root;
        }
    }
}
