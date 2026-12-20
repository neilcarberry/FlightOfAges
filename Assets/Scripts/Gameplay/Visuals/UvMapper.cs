using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Generates UV maps for the primitive parts used by ModelBuilder.
    /// Unity's stock primitive UVs stretch a texture over each face, so a long thin wing would smear it.
    /// Here UVs are sized in world units instead: `tile` world units = one repeat of the texture.
    ///   Cube      : box projection per face (continuous, no stretching, no seams visible on a tiling texture)
    ///   Others    : the primitive's own UV layout, repeated a whole number of times so the seam still closes
    /// Results are cached per (shape, scale, tile).
    /// </summary>
    public static class UvMapper
    {
        static readonly Dictionary<PrimitiveType, Mesh> source = new Dictionary<PrimitiveType, Mesh>();
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Unity's stock mesh for a primitive shape (fetched once; parts share it instead of each making a primitive with a collider).</summary>
        public static Mesh Source(PrimitiveType t)
        {
            Mesh m;
            if (source.TryGetValue(t, out m) && m != null) return m;
            var go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            source[t] = m;
            return m;
        }

        public static Mesh Get(PrimitiveType t, Vector3 scale, float tile)
        {
            string key = t + "|" + scale.x.ToString("F2") + "|" + scale.y.ToString("F2") + "|" + scale.z.ToString("F2") + "|" + tile.ToString("F2");
            Mesh m;
            if (cache.TryGetValue(key, out m) && m != null) return m;

            var src = Source(t);
            m = Object.Instantiate(src);
            m.name = "UV_" + key;
            var v = src.vertices; var n = src.normals; var uv0 = src.uv;
            var uv = new Vector2[v.Length];

            if (t == PrimitiveType.Cube)
            {
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                    Vector3 p = v[i];
                    Vector2 u;
                    if (a.x >= a.y && a.x >= a.z) u = new Vector2(p.z * scale.z * Mathf.Sign(n[i].x), p.y * scale.y);
                    else if (a.y >= a.z) u = new Vector2(p.x * scale.x * Mathf.Sign(n[i].y), p.z * scale.z);
                    else u = new Vector2(-p.x * scale.x * Mathf.Sign(n[i].z), p.y * scale.y);
                    uv[i] = u / tile;
                }
            }
            else
            {
                float ring = Mathf.PI * (scale.x + scale.z) * 0.5f;            // circumference of the part
                float height = t == PrimitiveType.Sphere ? Mathf.PI * scale.y * 0.5f
                             : t == PrimitiveType.Capsule ? scale.y * 2f + Mathf.PI * 0.5f * (scale.x + scale.z) * 0.5f
                             : scale.y * 2f;
                float ru = Mathf.Max(1, Mathf.Round(ring / tile)), rv = Mathf.Max(1, Mathf.Round(height / tile));
                for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(uv0[i].x * ru, uv0[i].y * rv);
            }
            m.uv = uv;
            cache[key] = m;
            return m;
        }
    }
}
