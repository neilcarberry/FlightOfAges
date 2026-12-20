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
        { {"feather",1.6f}, {"skin",2.5f}, {"hide",2f}, {"scales",1.6f}, {"membrane",2.5f}, {"plumage",2.2f}, {"bone",2f},
          {"pelt",0.9f}, {"ptero",0.45f}, {"wing",1.1f}, {"plume",0.6f}, {"tbbody",0.5f}, {"hair",0.7f}, {"leather",0.8f}, {"quill",1f},
          {"canvas",2.5f}, {"wood",2.5f}, {"fabric",2.5f}, {"metal",3f}, {"camo",4f}, {"hull",3.5f}, {"stealth",3.5f}, {"solar",2.5f}, {"organic",3f} };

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

        /// <summary>The shared flat (or glowing) material for a colour, as <see cref="Part"/> uses.</summary>
        public static Material Mat(Color c, bool emissive = false) { return ColorMat(c, emissive); }

        /// <summary>This era has a texture for `slot`.</summary>
        public static bool HasTex(string slot) { return Tex(slot) != null; }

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

        // ---- see-through models
        static Material flatGhost, glowGhost;
        static readonly Dictionary<KeyValuePair<Material, int>, Material> ghostMats = new Dictionary<KeyValuePair<Material, int>, Material>();

        /// <summary>
        /// Make every part of a model translucent (lit parts at `alpha`, glowing parts at `glowAlpha`).
        /// Uses the transparent twins of the shared materials; does nothing if they are missing.
        /// </summary>
        public static void Ghost(Transform model, float alpha, float glowAlpha = 0.85f)
        {
            if (flatGhost == null) { flatGhost = Resources.Load<Material>("FlatGhost"); glowGhost = Resources.Load<Material>("GlowGhost"); }
            if (flatGhost == null || glowGhost == null) return;
            var saved = model.GetComponent<GhostRestore>() ?? model.gameObject.AddComponent<GhostRestore>();
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var src = saved.Originals.ContainsKey(r) ? saved.Originals[r] : r.sharedMaterial; if (src == null) continue;
                if (!saved.Originals.ContainsKey(r)) saved.Originals[r] = src;
                bool glowing = src.shader == glowGhost.shader || src.shader.name.Contains("Unlit");
                float a = glowing ? glowAlpha : alpha;
                var key = new KeyValuePair<Material, int>(src, Mathf.RoundToInt(a * 100f));
                Material m;
                if (!ghostMats.TryGetValue(key, out m) || m == null)
                {
                    var c = src.color; c.a = a;
                    m = new Material(glowing ? glowGhost : flatGhost) { color = c };
                    if (src.mainTexture != null) { m.mainTexture = src.mainTexture; m.mainTextureScale = src.mainTextureScale; }
                    ghostMats[key] = m;
                }
                r.sharedMaterial = m;
            }
        }

        /// <summary>Undo Ghost: put the model back to its solid materials.</summary>
        public static void Solid(Transform model)
        {
            var saved = model.GetComponent<GhostRestore>(); if (saved == null) return;
            foreach (var kv in saved.Originals) if (kv.Key != null) kv.Key.sharedMaterial = kv.Value;
            saved.Originals.Clear();
        }

        class GhostRestore : MonoBehaviour { public readonly Dictionary<Renderer, Material> Originals = new Dictionary<Renderer, Material>(); }

        public static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; return g;
        }

        public static Transform Part(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Color c,
                                     Vector3 euler = default(Vector3), bool emissive = false, string name = null)
        {
            // a bare mesh object: no collider to create and throw away (and none needed - collisions are done in code)
            var go = new GameObject(name ?? t.ToString());
            go.AddComponent<MeshFilter>().sharedMesh = UvMapper.Source(t); go.AddComponent<MeshRenderer>();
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

        static readonly Dictionary<string, Material> tintMats = new Dictionary<string, Material>();

        /// <summary>
        /// Textured part that keeps its colour: the era's texture for `slot`, multiplied by `tint` (so enemies stay recoloured
        /// and accents stay accents). Falls back to a plain coloured part while the texture does not exist yet.
        /// </summary>
        public static Transform PartTint(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, string slot, Color tint,
                                         Vector3 euler = default(Vector3), string name = null)
        {
            var tex = Tex(slot);
            if (tex == null) return Part(parent, t, pos, scale, tint, euler, false, name);
            var tr = Part(parent, t, pos, scale, Color.white, euler, false, name);
            float tile; if (!tileSize.TryGetValue(slot, out tile)) tile = 2f;
            tr.GetComponent<MeshFilter>().sharedMesh = UvMapper.Get(t, scale, tile);
            Color32 k = tint; string key = "e" + Era + "_" + slot + "|" + k.r + "," + k.g + "," + k.b; Material m;
            if (!tintMats.TryGetValue(key, out m) || m == null) { LoadBase(); m = new Material(flat) { mainTexture = tex, color = tint }; tintMats[key] = m; }
            tr.GetComponent<Renderer>().sharedMaterial = m;
            return tr;
        }

        static readonly Dictionary<string, Material> slotMats = new Dictionary<string, Material>();

        /// <summary>
        /// A material for custom meshes (which carry their own UVs): the era's texture for `slot` multiplied by `tint`, with a
        /// little sheen; the plain tint if the slot has no texture (or `slot` is null).
        /// </summary>
        public static Material SlotMat(string slot, Color tint, float smooth = 0.15f)
        {
            var tex = slot != null ? Tex(slot) : null;
            Color32 k = tint; string key = "e" + Era + "_" + (tex != null ? slot : "-") + "|" + k.r + "," + k.g + "," + k.b + "|" + Mathf.RoundToInt(smooth * 100f); Material m;
            if (!slotMats.TryGetValue(key, out m) || m == null)
            {
                LoadBase(); m = new Material(flat) { color = tint }; if (tex != null) m.mainTexture = tex;
                m.SetFloat("_Smoothness", smooth); slotMats[key] = m;
            }
            return m;
        }

        static readonly Dictionary<long, Material> glassMats = new Dictionary<long, Material>();

        /// <summary>A see-through lit material (insect wings): the colour's alpha is its opacity. Opaque if the transparent material is missing.</summary>
        public static Material GlassMat(Color c)
        {
            if (flatGhost == null) { flatGhost = Resources.Load<Material>("FlatGhost"); glowGhost = Resources.Load<Material>("GlowGhost"); }
            Color32 k = c; long key = (long)k.r << 24 | (long)k.g << 16 | (long)k.b << 8 | k.a; Material m;
            if (!glassMats.TryGetValue(key, out m) || m == null)
            {
                m = flatGhost != null ? new Material(flatGhost) { color = c } : ColorMat(c, false);
                if (flatGhost != null) m.SetFloat("_Smoothness", 0.85f);
                glassMats[key] = m;
            }
            return m;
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