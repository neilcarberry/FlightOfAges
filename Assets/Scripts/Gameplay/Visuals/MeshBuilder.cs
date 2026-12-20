using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Builds flat, vertex-coloured shapes for the painted scenery: silhouettes with a wavy top, discs with a radial
    /// or vertical gradient, fans and quads. Each shape can sit a little in front of the last (`z`) so overlapping shapes
    /// of one piece never flicker.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public int Count { get { return v.Count; } }

        /// <summary>
        /// A silhouette: columns at `xs` with tops `tops`, filled down to `bottom`. `color(x, y, top)` paints each vertex;
        /// `rows` extra rows give room for vertical gradients.
        /// </summary>
        public void Silhouette(float[] xs, float[] tops, float bottom, Func<float, float, float, Color> color, float z = 0f, int rows = 6)
        {
            int start = v.Count, cols = xs.Length, per = rows + 1;
            for (int i = 0; i < cols; i++)
                for (int r = 0; r <= rows; r++)
                {
                    float k = r / (float)rows; float y = Mathf.Lerp(bottom, tops[i], k * k * (3f - 2f * k) * 0.35f + k * 0.65f);   // rows bunch up near the top
                    if (r == rows) y = tops[i];
                    v.Add(new Vector3(xs[i], y, z)); c.Add(color(xs[i], y, tops[i]));
                }
            for (int i = 0; i < cols - 1; i++)
                for (int r = 0; r < rows; r++)
                {
                    int a = start + i * per + r, b = a + per;
                    t.Add(a); t.Add(a + 1); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(b);
                }
        }

        /// <summary>A disc; `color(dx, dy, r01)` paints each vertex (r01 = 0 at the centre, 1 at the rim).</summary>
        public void Disc(Vector2 centre, float rx, float ry, Func<float, float, float, Color> color, float z = 0f, int segs = 28)
        {
            int start = v.Count;
            v.Add(new Vector3(centre.x, centre.y, z)); c.Add(color(0f, 0f, 0f));
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f; float dx = Mathf.Cos(a) * rx, dy = Mathf.Sin(a) * ry;
                v.Add(new Vector3(centre.x + dx, centre.y + dy, z)); c.Add(color(dx, dy, 1f));
            }
            for (int i = 0; i < segs; i++) { t.Add(start); t.Add(start + 1 + i + 1); t.Add(start + 1 + i); }
        }

        /// <summary>A ring of soft glow: opaque-ish inner edge fading to nothing at the outer edge (for alpha materials).</summary>
        public void Glow(Vector2 centre, float r0, float r1, Color inner, Color outer, float z = 0f, int segs = 40)
        {
            int start = v.Count;
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v.Add(new Vector3(centre.x + d.x * r0, centre.y + d.y * r0, z)); c.Add(inner);
                v.Add(new Vector3(centre.x + d.x * r1, centre.y + d.y * r1, z)); c.Add(outer);
            }
            for (int i = 0; i < segs; i++) { int a = start + i * 2; t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3); }
        }

        /// <summary>A convex polygon as a fan from its first point.</summary>
        public void Fan(IList<Vector2> pts, Func<Vector2, Color> color, float z = 0f)
        {
            int start = v.Count;
            foreach (var p in pts) { v.Add(new Vector3(p.x, p.y, z)); c.Add(color(p)); }
            for (int i = 1; i < pts.Count - 1; i++) { t.Add(start); t.Add(start + i + 1); t.Add(start + i); }
        }

        /// <summary>A quad from four corners (bottom-left, bottom-right, top-right, top-left) with a colour each.</summary>
        public void Quad(Vector2 bl, Vector2 br, Vector2 tr, Vector2 tl, Color cbl, Color cbr, Color ctr, Color ctl, float z = 0f)
        {
            int s = v.Count;
            v.Add(new Vector3(bl.x, bl.y, z)); v.Add(new Vector3(br.x, br.y, z)); v.Add(new Vector3(tr.x, tr.y, z)); v.Add(new Vector3(tl.x, tl.y, z));
            c.Add(cbl); c.Add(cbr); c.Add(ctr); c.Add(ctl);
            t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2);
        }

        /// <summary>A tapering strip along a curve (branches, fronds, grass blades): width w0 at the start, w1 at the end.</summary>
        public void Strand(IList<Vector2> spine, float w0, float w1, Color c0, Color c1, float z = 0f)
        {
            int s = v.Count, n = spine.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = (i < n - 1 ? spine[i + 1] - spine[i] : spine[i] - spine[i - 1]).normalized, side = new Vector2(-dir.y, dir.x);
                float k = i / (float)(n - 1), w = Mathf.Lerp(w0, w1, k) * 0.5f; var col = Color.Lerp(c0, c1, k);
                v.Add((Vector3)(spine[i] - side * w) + Vector3.forward * z); v.Add((Vector3)(spine[i] + side * w) + Vector3.forward * z); c.Add(col); c.Add(col);
            }
            for (int i = 0; i < n - 1; i++) { int a = s + i * 2; t.Add(a); t.Add(a + 1); t.Add(a + 3); t.Add(a); t.Add(a + 3); t.Add(a + 2); }
        }

        public Mesh ToMesh(string name = "painted")
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>A GameObject drawing this mesh with one of the scenery materials.</summary>
        public Transform ToObject(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        // ---- small helpers
        /// <summary>Smooth value noise in 0..1, layered (fractal) for natural ridgelines.</summary>
        public static float Fbm(float x, int seed, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, f = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++) { sum += amp * Noise(x * f, seed + o * 31); norm += amp; amp *= 0.5f; f *= 2.1f; }
            return sum / norm;
        }
        static float Noise(float x, int seed)
        {
            int i = Mathf.FloorToInt(x); float f = x - i; f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), f);
        }
        static float Hash(int i, int seed) { unchecked { uint h = (uint)(i * 374761393 + seed * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / (float)uint.MaxValue; } }
        public static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        public static Color WithA(Color c, float a) { c.a = a; return c; }
    }
}
