using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Smooth, organic meshes for characters: lumpy ellipsoids ("blobs"), swept tubes with rounded ends (limbs, hair locks,
    /// straps) and double-sided feather vanes. Everything is built at its real size with UVs in world units / tile, so a
    /// textured material repeats evenly however big the part is. Normals are welded across seams so shading stays smooth.
    /// </summary>
    public static class Sculpt
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Build a mesh once per key (models are rebuilt every level; their meshes are not).</summary>
        public static Mesh Cached(string key, Func<Mesh> make)
        {
            Mesh m; if (!cache.TryGetValue(key, out m) || m == null) { m = make(); m.name = key; cache[key] = m; }
            return m;
        }

        /// <summary>Put a mesh into a model as a part, with the era's texture for `slot` tinted (or the plain colour if none).</summary>
        public static Transform Part(Transform parent, string name, Mesh mesh, Vector3 pos, string slot, Color tint, float smooth = 0.15f, Vector3 euler = default(Vector3))
        {
            var go = new GameObject(name); var t = go.transform; t.SetParent(parent, false); t.localPosition = pos; t.localEulerAngles = euler;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Prim.SlotMat(slot, tint, smooth);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // ------------------------------------------------------------------ blobs

        /// <summary>
        /// An ellipsoid with radii `r`, its surface pushed in or out by `shape(dir)` (a radius multiplier for each unit direction;
        /// null = a plain ellipsoid).
        /// </summary>
        public static Mesh Blob(Vector3 r, float tile, Func<Vector3, float> shape = null, int lon = 28, int lat = 18)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float circ = Mathf.PI * (r.x + r.z), tall = Mathf.PI * r.y;
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = 2f * Mathf.PI * j / lon;
                    var dir = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    float k = shape != null ? shape(dir) : 1f;
                    v.Add(Vector3.Scale(dir * k, r)); uv.Add(new Vector2(j / (float)lon * circ / tile, i / (float)lat * tall / tile));
                }
            }
            for (int i = 0; i < lat; i++) for (int j = 0; j < lon; j++)
            {
                int a = i * (lon + 1) + j, b = a + lon + 1;
                tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1); tri.Add(b);
            }
            return Finish(v, uv, tri, true);
        }

        /// <summary>Where a direction from a blob's centre meets its surface (for laying straps and hair onto it).</summary>
        public static Vector3 Surface(Vector3 r, Func<Vector3, float> shape, Vector3 dir)
        {
            dir.Normalize(); float k = shape != null ? shape(dir) : 1f; return Vector3.Scale(dir * k, r);
        }

        // ------------------------------------------------------------------ tubes

        /// <summary>
        /// A tube swept along `spine` with a radius at each point, rounded off at both ends. `squash` flattens the cross-section
        /// (x across the `up` side, y along it), for straps and flat locks of hair.
        /// </summary>
        public static Mesh Tube(IList<Vector3> spine, IList<float> radii, float tile, int sides = 14, Vector2 squash = default(Vector2), Vector3 up = default(Vector3), bool caps = true)
        {
            if (squash == default(Vector2)) squash = Vector2.one;
            int n = spine.Count;
            var tans = new Vector3[n];
            for (int i = 0; i < n; i++) tans[i] = (spine[Mathf.Min(i + 1, n - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
            // rings: (centre, radius, frame); a dome of shrinking rings at each end
            var cs = new List<Vector3>(); var rs = new List<float>(); var ts = new List<Vector3>();
            float[] dome = { 0f, 0.38f, 0.7f, 0.92f };
            if (caps) foreach (var a in dome) { float ang = a * Mathf.PI * 0.5f; cs.Add(spine[0] - tans[0] * radii[0] * Mathf.Cos(ang) * 0.9f); rs.Add(radii[0] * Mathf.Sin(ang)); ts.Add(tans[0]); }
            for (int i = 0; i < n; i++) { cs.Add(spine[i]); rs.Add(radii[i]); ts.Add(tans[i]); }
            if (caps) for (int q = dome.Length - 1; q >= 0; q--) { float ang = dome[q] * Mathf.PI * 0.5f; cs.Add(spine[n - 1] + tans[n - 1] * radii[n - 1] * Mathf.Cos(ang) * 0.9f); rs.Add(radii[n - 1] * Mathf.Sin(ang)); ts.Add(tans[n - 1]); }

            // parallel-transported frame so the tube does not twist
            Vector3 hint = up == default(Vector3) ? (Mathf.Abs(Vector3.Dot(ts[0], Vector3.up)) > 0.9f ? Vector3.right : Vector3.up) : up;
            var nrm = Vector3.Cross(ts[0], hint).normalized; Vector3 prevT = ts[0];
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float len = 0f, avgR = 0f; foreach (var rr in radii) avgR += rr; avgR /= radii.Count;
            for (int i = 0; i < cs.Count; i++)
            {
                if (i > 0) { var q = Quaternion.FromToRotation(prevT, ts[i]); nrm = (q * nrm).normalized; prevT = ts[i]; len += Vector3.Distance(cs[i], cs[i - 1]); }
                var bin = Vector3.Cross(ts[i], nrm).normalized;
                for (int j = 0; j <= sides; j++)
                {
                    float a = 2f * Mathf.PI * j / sides;
                    v.Add(cs[i] + (nrm * Mathf.Cos(a) * squash.y + bin * Mathf.Sin(a) * squash.x) * rs[i]);
                    uv.Add(new Vector2(j / (float)sides * 2f * Mathf.PI * avgR / tile, len / tile));
                }
            }
            for (int i = 0; i < cs.Count - 1; i++) for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j, b = a + sides + 1;
                tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
            }
            return Finish(v, uv, tri, true);
        }

        /// <summary>A closed loop tube (a strap round a limb, a cord, a band).</summary>
        public static Mesh Ring(Vector3 centre, Vector3 axis, float radius, float thick, float tile, int segs = 20, Vector2 squash = default(Vector2))
        {
            axis.Normalize(); var a = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var b = Vector3.Cross(axis, a);
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= segs; i++) { float t = 2f * Mathf.PI * i / segs; pts.Add(centre + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * radius); rad.Add(thick); }
            pts[segs] = pts[0] + (pts[1] - pts[0]) * 0.001f;
            return Tube(pts, rad, tile, 8, squash, axis, false);
        }

        // ------------------------------------------------------------------ feathers

        /// <summary>
        /// A feather: a shallow V-shaped vane either side of a raised shaft, following `spine`, with its blade lying across
        /// `across`. Width swells then narrows to a rounded tip. Double-sided. UV v runs 0..1 down the feather.
        /// </summary>
        public static Mesh Vane(IList<Vector3> spine, float width, Vector3 across, float cup = 0.15f, float asym = 0.35f)
        {
            int n = spine.Count; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                var tan = (spine[Mathf.Min(i + 1, n - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
                var side = Vector3.ProjectOnPlane(across, tan).normalized; var up = Vector3.Cross(tan, side).normalized;
                float w = width * Mathf.Pow(Mathf.Sin(Mathf.Clamp(t, 0.02f, 1f) * Mathf.PI * 0.92f + 0.12f), 0.7f) * (t > 0.85f ? Mathf.Sqrt(Mathf.Max(0f, (1f - t) / 0.15f)) * 0.9f + 0.1f : 1f);
                float lead = w * (1f - asym) * 0.5f, trail = w * (1f + asym) * 0.5f;   // narrow leading edge, broad trailing edge
                var c = spine[i] + up * cup * w * 0.4f;                                              // the shaft stands up, the edges droop
                v.Add(spine[i] - side * lead - up * cup * lead * 0.3f); uv.Add(new Vector2(0f, t));
                v.Add(c); uv.Add(new Vector2(0.5f, t));
                v.Add(spine[i] + side * trail - up * cup * trail * 0.3f); uv.Add(new Vector2(1f, t));
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < 2; k++)
            {
                int a = i * 3 + k, b = a + 3;
                tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
            }
            // back face: the same vertices again, wound the other way, so the feather shows from both sides
            int baseN = v.Count; for (int i = 0; i < baseN; i++) { v.Add(v[i]); uv.Add(uv[i]); }
            int triN = tri.Count; for (int i = 0; i < triN; i += 3) { tri.Add(tri[i] + baseN); tri.Add(tri[i + 2] + baseN); tri.Add(tri[i + 1] + baseN); }
            return Finish(v, uv, tri, false);
        }

        // ------------------------------------------------------------------ membranes

        /// <summary>
        /// A skin stretched between two edges with the same number of points (a pterosaur wing: the arm and finger bones in
        /// front, the scalloped trailing edge behind), sagging by `sag` in the middle. Double-sided; UVs in world units.
        /// </summary>
        public static Mesh Membrane(IList<Vector3> lead, IList<Vector3> trail, float tile, float sag = 0.04f, int across = 5)
        {
            int n = lead.Count; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float along = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) along += Vector3.Distance(lead[i], lead[i - 1]);
                float edge = Mathf.Sin(Mathf.PI * i / (n - 1));                        // no sag where it meets the body or the tip
                for (int k = 0; k <= across; k++)
                {
                    float u = k / (float)across; var p = Vector3.Lerp(lead[i], trail[i], u);
                    p.y -= sag * Mathf.Sin(u * Mathf.PI) * (0.4f + 0.6f * edge);
                    v.Add(p); uv.Add(new Vector2(along / tile, u * Vector3.Distance(lead[i], trail[i]) / tile));
                }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < across; k++)
            {
                int a = i * (across + 1) + k, b = a + across + 1;
                tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1); tri.Add(b);
            }
            int baseN = v.Count; for (int i = 0; i < baseN; i++) { v.Add(v[i]); uv.Add(uv[i]); }
            int triN = tri.Count; for (int i = 0; i < triN; i += 3) { tri.Add(tri[i] + baseN); tri.Add(tri[i + 2] + baseN); tri.Add(tri[i + 1] + baseN); }
            return Finish(v, uv, tri, false);
        }

        /// <summary>Points along a polyline at evenly spaced fractions of its length (to pair two edges point for point).</summary>
        public static List<Vector3> Resample(IList<Vector3> line, int count)
        {
            var cum = new List<float> { 0f }; for (int i = 1; i < line.Count; i++) cum.Add(cum[i - 1] + Vector3.Distance(line[i], line[i - 1]));
            float total = cum[cum.Count - 1]; var res = new List<Vector3>(); int seg = 1;
            for (int k = 0; k < count; k++)
            {
                float d = total * k / (count - 1);
                while (seg < line.Count - 1 && cum[seg] < d) seg++;
                float t = Mathf.InverseLerp(cum[seg - 1], cum[seg], d); res.Add(Vector3.Lerp(line[seg - 1], line[seg], t));
            }
            return res;
        }

        // ------------------------------------------------------------------ shared

        static Mesh Finish(List<Vector3> v, List<Vector2> uv, List<int> tri, bool weld)
        {
            var m = new Mesh(); if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals();
            if (weld) WeldNormals(m);
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        /// <summary>Average the normals of vertices that share a position (UV seams, poles, tube tips) so they shade as one surface.</summary>
        static void WeldNormals(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var groups = new Dictionary<Vector3Int, Vector3>();
            Func<Vector3, Vector3Int> key = p => new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
            for (int i = 0; i < v.Length; i++) { var k = key(v[i]); Vector3 s; groups.TryGetValue(k, out s); groups[k] = s + n[i]; }
            for (int i = 0; i < v.Length; i++) n[i] = groups[key(v[i])].normalized;
            m.normals = n;
        }

        /// <summary>Smooth 0..1 step.</summary>
        public static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    }
}
