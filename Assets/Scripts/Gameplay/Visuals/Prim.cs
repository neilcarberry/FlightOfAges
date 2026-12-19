using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Toolkit for building models out of primitives (no imported art needed) and for texturing them.
    /// Era models in Content/Models are written with these calls. To use real art later, return a prefab
    /// instance from the same Func instead - nothing else cares how the model was made.
    ///
    /// Textures live in Resources/Art as e&lt;era&gt;_&lt;slot&gt;.png. PartT() asks for a slot; if that era has no texture yet
    /// it falls back to the flat colour, so half-finished eras still render.
    /// </summary>
    public static class Prim
    {
        public const PrimitiveType Cube = PrimitiveType.Cube, Sph = PrimitiveType.Sphere, Cyl = PrimitiveType.Cylinder, Cap = PrimitiveType.Capsule;
        public static readonly Vector3 Zero = Vector3.zero;

        /// <summary>Which era's textures PartT() looks in. Model builders set this first.</summary>
        public static int Era;

        static Material flat, glow;
        static readonly Dictionary<long, Material> colorMats = new Dictionary<long, Material>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> texMats = new Dictionary<string, Material>();
        /// <summary>World units covered by one repeat of each texture slot.</summary>
        static readonly Dictionary<string, float> tileSize = new Dictionary<string, float>
        { {"feather",1.6f}, {"skin",2.5f}, {"hide",2f}, {"scales",1.6f}, {"membrane",2.5f}, {"plumage",2.2f}, {"bone",2f} };

        static void LoadBase() { if (flat == null) { flat = Resources.Load<Material>("Flat"); glow = Resources.Load<Material>("Glow"); } }

        static Material ColorMat(Color c, bool emissive)
        {
            LoadBase();
            Color32 k = c;
            long key = (k.r << 16 | k.g << 8 | k.b) | ((long)(emissive ? 1 : 0) << 32);
            Material m;
            if (!colorMats.TryGetValue(key, out m)) { m = new Material(emissive ? glow : flat) { color = c }; colorMats[key] = m; }
            return m;
        }

        static Texture2D Tex(string slot)
        {
            string id = "e" + Era + "_" + slot; Texture2D t;
            if (!texCache.TryGetValue(id, out t)) { t = Resources.Load<Texture2D>("Art/" + id); texCache[id] = t; }
            return t;
        }

        static Material TexMat(string slot, Texture2D tex)
        {
            string key = "e" + Era + "_" + slot; Material m;
            if (!texMats.TryGetValue(key, out m)) { LoadBase(); m = new Material(flat) { mainTexture = tex, color = Color.white }; texMats[key] = m; }
            return m;
        }

        public static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; return g;
        }

        public static Transform Part(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Color c,
                                     Vector3 euler = default(Vector3), bool emissive = false, string name = null)
        {
            var go = GameObject.CreatePrimitive(t);
            Object.Destroy(go.GetComponent<Collider>());
            if (name != null) go.name = name;
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = pos; tr.localScale = scale; tr.localEulerAngles = euler;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = ColorMat(c, emissive);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }

        /// <summary>Textured part with UVs sized to the part. `fallback` is used until the slot's texture exists.</summary>
        public static Transform PartT(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, string slot, Color fallback,
                                      Vector3 euler = default(Vector3), string name = null)
        {
            var tex = Tex(slot);
            if (tex == null) return Part(parent, t, pos, scale, fallback, euler, false, name);
            var tr = Part(parent, t, pos, scale, Color.white, euler, false, name);
            float tile; if (!tileSize.TryGetValue(slot, out tile)) tile = 2f;
            tr.GetComponent<MeshFilter>().sharedMesh = UvMapper.Get(t, scale, tile);
            tr.GetComponent<Renderer>().sharedMaterial = TexMat(slot, tex);
            return tr;
        }

        public static Transform Shot(Color c, float size, bool oval)
        {
            var root = new GameObject("Shot").transform;
            Part(root, Sph, Zero, oval ? new Vector3(size * 2.2f, size * 0.7f, size * 0.7f) : Vector3.one * size, c, default(Vector3), true);
            return root;
        }

        public static Transform PickupModel()
        {
            var root = new GameObject("Pickup").transform;
            Part(root, Sph, Zero, Vector3.one * 0.7f, new Color(0.3f, 1f, 0.45f), default(Vector3), true);
            Part(root, Cube, Zero, new Vector3(0.45f, 0.14f, 0.14f), Color.white, default(Vector3), true);
            Part(root, Cube, Zero, new Vector3(0.14f, 0.45f, 0.14f), Color.white, default(Vector3), true);
            return root;
        }

        public static Transform Find(Transform t, string n)
        {
            if (t == null) return null;
            if (t.name == n) return t;
            for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), n); if (r != null) return r; }
            return null;
        }
    }
}