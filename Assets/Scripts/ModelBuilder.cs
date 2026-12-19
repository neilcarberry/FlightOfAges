using System.Collections.Generic;
using UnityEngine;

namespace SkyAges
{
    /// <summary>Builds every in-game object out of primitives so the game runs with zero imported art.
    /// Swap these for real prefabs later: each Build* returns a root Transform with named child pivots.</summary>
    public static class ModelBuilder
    {
        static Material flat, glow;
        static readonly Dictionary<long, Material> cache = new Dictionary<long, Material>();

        static Material Mat(Color c, bool emissive)
        {
            if (flat == null) { flat = Resources.Load<Material>("Flat"); glow = Resources.Load<Material>("Glow"); }
            Color32 k = c;
            long key = (k.r << 16 | k.g << 8 | k.b) | ((long)(emissive ? 1 : 0) << 32);
            Material m;
            if (!cache.TryGetValue(key, out m))
            {
                m = new Material(emissive ? glow : flat) { color = c };
                cache[key] = m;
            }
            return m;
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
            r.sharedMaterial = Mat(c, emissive);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }

        static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; return g;
        }

        static readonly Vector3 Zero = Vector3.zero;
        const PrimitiveType Cube = PrimitiveType.Cube, Sph = PrimitiveType.Sphere, Cyl = PrimitiveType.Cylinder, Cap = PrimitiveType.Capsule;

        // ---------------------------------------------------------------- player
        public static Transform BuildPlayer(int era)
        {
            var e = Eras.All[era];
            var root = new GameObject("Player").transform;
            switch (era)
            {
                case 0: // feathered caveman: arms (pivots "wingL"/"wingR") covered in feathers
                {
                    var skin = new Color(0.85f, 0.6f, 0.4f);
                    Part(root, Cube, new Vector3(0, 0, 0), new Vector3(0.7f, 1f, 0.5f), skin);
                    Part(root, Cube, new Vector3(0, -0.45f, 0), new Vector3(0.75f, 0.35f, 0.55f), new Color(0.45f, 0.3f, 0.15f));
                    Part(root, Sph, new Vector3(0.1f, 0.85f, 0), Vector3.one * 0.6f, skin);
                    Part(root, Cube, new Vector3(0.1f, 1.05f, 0), new Vector3(0.62f, 0.2f, 0.62f), new Color(0.12f, 0.08f, 0.05f)); // hair
                    Part(root, Cube, new Vector3(-0.1f, -1f, 0.1f), new Vector3(0.22f, 0.8f, 0.22f), skin);
                    Part(root, Cube, new Vector3(-0.1f, -1f, -0.1f), new Vector3(0.22f, 0.8f, 0.22f), skin);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var arm = Pivot(root, side < 0 ? "wingL" : "wingR", new Vector3(0, 0.35f, side * 0.3f));
                        Part(arm, Cube, new Vector3(0, 0, side * 0.9f), new Vector3(0.2f, 0.2f, 1.8f), skin);
                        for (int i = 0; i < 6; i++)
                        {
                            var fc = i % 2 == 0 ? Color.white : e.accent;
                            Part(arm, Cube, new Vector3(-0.35f, 0, side * (0.3f + i * 0.28f)), new Vector3(0.9f, 0.05f, 0.24f), fc, new Vector3(0, side * 12f, 0));
                        }
                    }
                    break;
                }
                case 1: // wooden glider
                {
                    var wood = new Color(0.55f, 0.36f, 0.18f);
                    Part(root, Cube, new Vector3(0, -0.9f, 0), new Vector3(0.45f, 0.9f, 0.4f), new Color(0.3f, 0.35f, 0.6f));
                    Part(root, Sph, new Vector3(0, -0.25f, 0), Vector3.one * 0.5f, new Color(0.85f, 0.65f, 0.5f));
                    Part(root, Cyl, new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.9f, 0.12f), wood);
                    var w = Pivot(root, "wing", new Vector3(0, 0.55f, 0));
                    Part(w, Cube, Zero, new Vector3(1.8f, 0.08f, 5f), new Color(0.93f, 0.88f, 0.75f));
                    Part(w, Cube, new Vector3(0.9f, 0.02f, 0), new Vector3(0.1f, 0.12f, 5f), wood);
                    Part(w, Cube, new Vector3(-0.9f, 0.02f, 0), new Vector3(0.1f, 0.12f, 5f), wood);
                    Part(w, Cube, new Vector3(0, 0.02f, 0), new Vector3(1.8f, 0.1f, 0.1f), wood);
                    Part(root, Cube, new Vector3(-1.4f, 0.5f, 0), new Vector3(0.9f, 0.08f, 1.8f), new Color(0.93f, 0.88f, 0.75f));
                    break;
                }
                default: // powered aircraft / spaceships, scaled by era
                    BuildCraft(root, era, e.accent, new Color(0.85f, 0.87f, 0.9f), true);
                    break;
            }
            return root;
        }

        /// <summary>Generic aircraft/spaceship used for player and (recoloured, mirrored) for enemies.</summary>
        static void BuildCraft(Transform root, int era, Color accent, Color hull, bool player)
        {
            switch (era)
            {
                case 2: // biplane
                    Part(root, Cap, Zero, new Vector3(0.6f, 1.2f, 0.6f), accent, new Vector3(0, 0, 90));
                    Part(root, Cube, new Vector3(0.1f, 0.55f, 0), new Vector3(0.9f, 0.08f, 3.6f), hull);
                    Part(root, Cube, new Vector3(0.1f, -0.35f, 0), new Vector3(0.9f, 0.08f, 3.6f), hull);
                    Part(root, Cube, new Vector3(-1.2f, 0.3f, 0), new Vector3(0.6f, 0.08f, 1.3f), hull);
                    Part(root, Cube, new Vector3(-1.2f, 0.5f, 0), new Vector3(0.5f, 0.6f, 0.06f), accent);
                    Part(root, Cube, new Vector3(0.75f, 0, 0), new Vector3(0.06f, 1.5f, 0.12f), new Color(0.3f, 0.2f, 0.1f)).name = "prop";
                    break;
                case 3: // prop fighter
                    Part(root, Cap, Zero, new Vector3(0.7f, 1.5f, 0.7f), hull, new Vector3(0, 0, 90));
                    Part(root, Cube, new Vector3(-0.1f, -0.1f, 0), new Vector3(1.2f, 0.1f, 4.2f), hull);
                    Part(root, Cube, new Vector3(-1.4f, 0.2f, 0), new Vector3(0.7f, 0.08f, 1.6f), hull);
                    Part(root, Cube, new Vector3(-1.4f, 0.55f, 0), new Vector3(0.6f, 0.7f, 0.07f), accent);
                    Part(root, Sph, new Vector3(0.1f, 0.35f, 0), new Vector3(0.7f, 0.5f, 0.5f), new Color(0.4f, 0.6f, 0.8f));
                    Part(root, Cube, new Vector3(0.95f, 0, 0), new Vector3(0.06f, 1.8f, 0.14f), Color.black).name = "prop";
                    break;
                case 4: // jet
                    Part(root, Cap, Zero, new Vector3(0.55f, 1.9f, 0.55f), hull, new Vector3(0, 0, 90));
                    Part(root, Cube, new Vector3(-0.3f, -0.05f, 1f), new Vector3(1.6f, 0.07f, 1.4f), hull, new Vector3(0, -35, 0));
                    Part(root, Cube, new Vector3(-0.3f, -0.05f, -1f), new Vector3(1.6f, 0.07f, 1.4f), hull, new Vector3(0, 35, 0));
                    Part(root, Cube, new Vector3(-1.2f, 0.4f, 0), new Vector3(0.8f, 0.7f, 0.07f), accent, new Vector3(0, 0, -25));
                    Part(root, Sph, new Vector3(0.4f, 0.25f, 0), new Vector3(0.7f, 0.35f, 0.4f), new Color(0.2f, 0.7f, 1f), default(Vector3), true);
                    Part(root, Sph, new Vector3(-1.1f, 0, 0), new Vector3(0.4f, 0.3f, 0.3f), new Color(1f, 0.6f, 0.2f), default(Vector3), true);
                    break;
                case 5: // rocket
                    Part(root, Cap, Zero, new Vector3(0.8f, 1.7f, 0.8f), hull, new Vector3(0, 0, 90));
                    Part(root, Sph, new Vector3(1.55f, 0, 0), new Vector3(0.8f, 0.8f, 0.8f), accent);
                    for (int i = -1; i <= 1; i += 2)
                        Part(root, Cube, new Vector3(-1.1f, 0, i * 0.6f), new Vector3(0.8f, 0.14f, 0.7f), accent, new Vector3(0, i * 25f, 0));
                    Part(root, Cube, new Vector3(-1.1f, 0.6f, 0), new Vector3(0.8f, 0.7f, 0.1f), accent);
                    Part(root, Sph, new Vector3(0.5f, 0.15f, 0.38f), Vector3.one * 0.3f, new Color(0.5f, 0.85f, 1f), default(Vector3), true);
                    Part(root, Sph, new Vector3(-1.7f, 0, 0), new Vector3(0.9f, 0.5f, 0.5f), new Color(1f, 0.55f, 0.1f), default(Vector3), true);
                    break;
                default: // starship: sleek saucer-wing
                    Part(root, Sph, Zero, new Vector3(2.4f, 0.5f, 1.4f), hull);
                    Part(root, Sph, new Vector3(0.3f, 0.2f, 0), new Vector3(0.9f, 0.5f, 0.6f), accent, default(Vector3), true);
                    Part(root, Cube, new Vector3(-0.7f, 0, 1f), new Vector3(1.4f, 0.08f, 1.0f), hull, new Vector3(0, -30, 0));
                    Part(root, Cube, new Vector3(-0.7f, 0, -1f), new Vector3(1.4f, 0.08f, 1.0f), hull, new Vector3(0, 30, 0));
                    Part(root, Sph, new Vector3(-1.25f, 0, 0), new Vector3(0.5f, 0.3f, 0.5f), accent, default(Vector3), true);
                    break;
            }
        }

        // ---------------------------------------------------------------- enemies
        /// <summary>Enemies face -X (toward the player). Wing pivots are named "wingL"/"wingR" when they flap.</summary>
        public static Transform BuildEnemy(int era, int variant, Color tint)
        {
            var root = new GameObject("Enemy").transform;
            var inner = Pivot(root, "model", Zero);
            if (era <= 1) // creatures
            {
                bool bat = era == 1;
                Part(inner, Sph, Zero, new Vector3(1.1f, 0.7f, 0.7f), tint);
                Part(inner, Sph, new Vector3(-0.7f, 0.15f, 0), Vector3.one * 0.45f, tint * 0.85f);
                Part(inner, Cube, new Vector3(-1.05f, 0.1f, 0), new Vector3(0.45f, 0.1f, 0.12f), new Color(1f, 0.75f, 0.2f), new Vector3(0, 0, -10));
                Part(inner, Sph, new Vector3(-0.85f, 0.3f, 0.2f), Vector3.one * 0.1f, Color.white, default(Vector3), true);
                for (int s = -1; s <= 1; s += 2)
                {
                    var w = Pivot(inner, s < 0 ? "wingL" : "wingR", new Vector3(0, 0.15f, s * 0.3f));
                    Part(w, Cube, new Vector3(0, 0, s * 0.7f), new Vector3(bat ? 0.9f : 0.6f, 0.06f, 1.4f), tint * 0.7f, new Vector3(0, s * 10f, 0));
                }
                Part(inner, Cube, new Vector3(0.8f, 0, 0), new Vector3(0.7f, 0.1f, 0.3f), tint * 0.8f, new Vector3(0, 0, 10));
            }
            else
            {
                // enemy craft: reuse the player craft shapes, mirrored to face left and darkened
                var craft = Pivot(inner, "craft", Zero);
                craft.localScale = new Vector3(-0.75f, 0.75f, 0.75f);
                BuildCraft(craft, Mathf.Clamp(era, 2, 6), tint, tint * 1.2f, false);
                // mirrored scale flips normals; fine for flat-shaded placeholder art
            }
            return root;
        }

        public static Transform BuildProjectile(Color c, float size, bool oval)
        {
            var root = new GameObject("Shot").transform;
            Part(root, Sph, Zero, oval ? new Vector3(size * 2.2f, size * 0.7f, size * 0.7f) : Vector3.one * size, c, default(Vector3), true);
            return root;
        }

        public static Transform BuildPickup()
        {
            var root = new GameObject("Pickup").transform;
            Part(root, Sph, Zero, Vector3.one * 0.7f, new Color(0.3f, 1f, 0.45f), default(Vector3), true);
            Part(root, Cube, Zero, new Vector3(0.45f, 0.14f, 0.14f), Color.white, default(Vector3), true);
            Part(root, Cube, Zero, new Vector3(0.14f, 0.45f, 0.14f), Color.white, default(Vector3), true);
            return root;
        }

        // ---------------------------------------------------------------- bosses
        /// <summary>Bosses face -X. Pivots: "wingL"/"wingR" flap; "core" is the weak-point glow.</summary>
        public static Transform BuildBoss(BossKind kind)
        {
            var root = new GameObject("Boss").transform;
            var m = Pivot(root, "model", Zero);
            switch (kind)
            {
                case BossKind.Thunderbird:
                {
                    var dark = new Color(0.15f, 0.2f, 0.45f); var gold = new Color(1f, 0.8f, 0.2f); var red = new Color(0.9f, 0.25f, 0.2f);
                    Part(m, Sph, Zero, new Vector3(5f, 3.2f, 2.8f), dark);
                    Part(m, Sph, new Vector3(-2.8f, 1.2f, 0), Vector3.one * 2f, dark);
                    Part(m, Cube, new Vector3(-4f, 1f, 0), new Vector3(1.8f, 0.5f, 0.6f), gold, new Vector3(0, 0, -15)); // beak
                    Part(m, Cube, new Vector3(-3.6f, 1.5f, 0), new Vector3(0.9f, 0.18f, 0.6f), gold, new Vector3(0, 0, 25));
                    Part(m, Sph, new Vector3(-3.3f, 1.8f, 0.7f), Vector3.one * 0.4f, new Color(1f, 1f, 0.4f), default(Vector3), true);
                    Part(m, Sph, new Vector3(-3.3f, 1.8f, -0.7f), Vector3.one * 0.4f, new Color(1f, 1f, 0.4f), default(Vector3), true);
                    Part(m, Sph, new Vector3(0, 0, 0), new Vector3(1.4f, 1.4f, 3f), new Color(0.4f, 0.8f, 1f), default(Vector3), true, "core");
                    string[] n = { "wingL", "wingR" };
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var w = Pivot(m, n[s < 0 ? 0 : 1], new Vector3(0, 0.6f, s * 1.2f));
                        for (int i = 0; i < 5; i++)
                        {
                            var c = i % 2 == 0 ? red : gold;
                            Part(w, Cube, new Vector3(-0.4f + i * 0.35f, 0, s * (1.2f + i * 1.1f)), new Vector3(2.6f - i * 0.2f, 0.12f, 1.3f), c, new Vector3(0, s * (8f + i * 4f), 0));
                        }
                    }
                    for (int i = 0; i < 4; i++)
                        Part(m, Cube, new Vector3(3f, -0.5f + i * 0.5f, 0), new Vector3(2.4f, 0.14f, 0.5f), i % 2 == 0 ? red : gold, new Vector3(0, 0, (i - 1.5f) * 12f));
                    break;
                }
                case BossKind.Dragon:
                {
                    var g = new Color(0.25f, 0.55f, 0.25f); var belly = new Color(0.85f, 0.75f, 0.4f);
                    Part(m, Sph, Zero, new Vector3(4.5f, 2.2f, 2f), g);
                    Part(m, Sph, new Vector3(0.2f, -0.5f, 0), new Vector3(3.8f, 1.2f, 1.8f), belly);
                    Part(m, Cube, new Vector3(-2.8f, 1.2f, 0), new Vector3(1.8f, 0.5f, 0.5f), g, new Vector3(0, 0, 40));
                    Part(m, Sph, new Vector3(-3.7f, 1.9f, 0), new Vector3(1.7f, 1f, 1.1f), g);
                    Part(m, Cube, new Vector3(-4.6f, 1.8f, 0), new Vector3(0.8f, 0.4f, 0.8f), g);
                    Part(m, Sph, new Vector3(-3.7f, 2.3f, 0.5f), Vector3.one * 0.3f, new Color(1f, 0.3f, 0.1f), default(Vector3), true);
                    Part(m, Sph, new Vector3(-3.7f, 2.3f, -0.5f), Vector3.one * 0.3f, new Color(1f, 0.3f, 0.1f), default(Vector3), true);
                    Part(m, Cube, new Vector3(-3.4f, 2.8f, 0.3f), new Vector3(0.2f, 0.8f, 0.2f), belly, new Vector3(0, 0, 20));
                    Part(m, Cube, new Vector3(-3.4f, 2.8f, -0.3f), new Vector3(0.2f, 0.8f, 0.2f), belly, new Vector3(0, 0, 20));
                    Part(m, Cube, new Vector3(3.5f, -0.2f, 0), new Vector3(3f, 0.5f, 0.5f), g, new Vector3(0, 0, 15));
                    Part(m, Sph, new Vector3(0.5f, 0.4f, 0), new Vector3(1.2f, 1.2f, 2.2f), new Color(1f, 0.5f, 0.15f), default(Vector3), true, "core");
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var w = Pivot(m, s < 0 ? "wingL" : "wingR", new Vector3(0.2f, 0.9f, s * 0.9f));
                        Part(w, Cube, new Vector3(0, 0, s * 3f), new Vector3(3.2f, 0.1f, 6f), new Color(0.55f, 0.15f, 0.15f), new Vector3(0, s * 8f, 0));
                        Part(w, Cube, new Vector3(0.8f, 0.05f, s * 3f), new Vector3(0.15f, 0.15f, 6f), g);
                    }
                    break;
                }
                case BossKind.Zeppelin:
                {
                    Part(m, Sph, Zero, new Vector3(9f, 3.4f, 3.4f), new Color(0.55f, 0.58f, 0.62f));
                    Part(m, Cube, new Vector3(0, -2.3f, 0), new Vector3(2.6f, 0.9f, 1.3f), new Color(0.35f, 0.25f, 0.18f));
                    Part(m, Cube, new Vector3(0, -1.7f, 0), new Vector3(0.15f, 0.8f, 0.15f), Color.gray);
                    Part(m, Cube, new Vector3(4.2f, 1.2f, 0), new Vector3(1.6f, 1.6f, 0.15f), new Color(0.75f, 0.2f, 0.2f));
                    Part(m, Cube, new Vector3(4.2f, -1.2f, 0), new Vector3(1.6f, 1.6f, 0.15f), new Color(0.75f, 0.2f, 0.2f));
                    Part(m, Cube, new Vector3(4.2f, 0, 1.2f), new Vector3(1.6f, 0.15f, 1.6f), new Color(0.75f, 0.2f, 0.2f));
                    Part(m, Sph, new Vector3(-2.4f, -0.4f, 0), new Vector3(1.4f, 1.4f, 3.6f), new Color(1f, 0.55f, 0.2f), default(Vector3), true, "core");
                    for (int i = 0; i < 2; i++)
                        Part(m, Cyl, new Vector3(-1f + i * 3f, -1.4f, 1.9f), new Vector3(0.7f, 0.1f, 0.7f), Color.black, new Vector3(90, 0, 0)).name = "prop";
                    break;
                }
                case BossKind.Bomber:
                {
                    var h = new Color(0.5f, 0.55f, 0.5f);
                    Part(m, Cap, Zero, new Vector3(2f, 4.5f, 2f), h, new Vector3(0, 0, 90));
                    Part(m, Cube, new Vector3(0, 0, 0), new Vector3(2.4f, 0.3f, 10f), h);
                    Part(m, Cube, new Vector3(4.3f, 0.9f, 0), new Vector3(1.4f, 1.8f, 0.2f), h);
                    Part(m, Cube, new Vector3(4.5f, 0.2f, 0), new Vector3(1.4f, 0.2f, 4f), h);
                    Part(m, Sph, new Vector3(-3.4f, 0.3f, 0), new Vector3(1.4f, 1.1f, 1.1f), new Color(0.5f, 0.75f, 0.9f));
                    Part(m, Sph, new Vector3(0, 0.9f, 0), new Vector3(1.2f, 0.8f, 1.2f), new Color(1f, 0.3f, 0.2f), default(Vector3), true, "core");
                    for (int i = -2; i <= 2; i++)
                        if (i != 0) Part(m, Cyl, new Vector3(-0.8f, -0.2f, i * 2f), new Vector3(0.9f, 0.1f, 0.9f), Color.black, new Vector3(0, 0, 90)).name = "prop";
                    break;
                }
                case BossKind.Stealth:
                {
                    var b = new Color(0.1f, 0.11f, 0.14f);
                    Part(m, Cube, Zero, new Vector3(3.5f, 0.5f, 3f), b);
                    Part(m, Cube, new Vector3(0.5f, 0, 3.2f), new Vector3(4f, 0.25f, 4f), b, new Vector3(0, -50, 0));
                    Part(m, Cube, new Vector3(0.5f, 0, -3.2f), new Vector3(4f, 0.25f, 4f), b, new Vector3(0, 50, 0));
                    Part(m, Sph, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.6f, 1f), new Color(1f, 0.15f, 0.15f), default(Vector3), true, "core");
                    Part(m, Cube, new Vector3(-1.9f, 0, 0), new Vector3(1.1f, 0.12f, 0.9f), new Color(0.2f, 0.9f, 1f), new Vector3(0, 45, 0), true);
                    break;
                }
                case BossKind.Station:
                {
                    var h = new Color(0.7f, 0.72f, 0.78f);
                    Part(m, Cyl, Zero, new Vector3(2.5f, 2.2f, 2.5f), h, new Vector3(90, 0, 0)); // hub
                    Part(m, Cube, Zero, new Vector3(12f, 0.25f, 0.5f), h);
                    Part(m, Cube, new Vector3(0, 0, 0), new Vector3(0.5f, 8f, 0.25f), h);
                    Part(m, Cyl, new Vector3(0, 0, 0), new Vector3(7f, 0.15f, 7f), new Color(0.35f, 0.4f, 0.55f), new Vector3(90, 0, 0));
                    Part(m, Sph, Zero, Vector3.one * 1.8f, new Color(1f, 0.35f, 0.25f), default(Vector3), true, "core");
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Part(m, Cube, new Vector3(i * 5f, 0, 0), new Vector3(2f, 4f, 0.1f), new Color(0.15f, 0.25f, 0.6f));
                        Part(m, Sph, new Vector3(i * 2f, 0, 1.4f), Vector3.one * 0.4f, new Color(0.3f, 1f, 0.5f), default(Vector3), true);
                    }
                    break;
                }
                default: // Dreadnought: organic alien warship
                {
                    var o = new Color(0.25f, 0.4f, 0.2f); var glowC = new Color(0.5f, 1f, 0.3f);
                    Part(m, Sph, Zero, new Vector3(8f, 4f, 4f), o);
                    Part(m, Sph, new Vector3(-3.5f, 0, 0), new Vector3(3f, 2.4f, 2.4f), o * 1.2f);
                    Part(m, Sph, new Vector3(0, 0, 0), new Vector3(2.4f, 2.4f, 4.4f), glowC, default(Vector3), true, "core");
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        Part(m, Cube, new Vector3(2.5f + Mathf.Cos(a) * 1.2f, Mathf.Sin(a) * 2.4f, Mathf.Cos(a * 2) * 1.2f),
                             new Vector3(3.5f, 0.35f, 0.35f), o * 0.8f, new Vector3(0, 0, Mathf.Sin(a) * 25f));
                        Part(m, Sph, new Vector3(-1.6f + i * 0.8f, Mathf.Sin(a) * 2.2f, 1.5f), Vector3.one * 0.5f, glowC, default(Vector3), true);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var w = Pivot(m, s < 0 ? "wingL" : "wingR", new Vector3(0, 0, s * 1.8f));
                        Part(w, Cube, new Vector3(0.5f, 0, s * 2.2f), new Vector3(3f, 0.2f, 4.5f), o * 0.9f, new Vector3(0, s * 20f, 0));
                    }
                    break;
                }
            }
            return root;
        }

        /// <summary>Scene dressing pieces, tinted by the caller.</summary>
        public static Transform BuildScenery(Theme theme, int pick, Color c, out float height)
        {
            var root = new GameObject("Scenery").transform;
            height = 0;
            switch (pick)
            {
                case 0: // mountain / hill
                    Part(root, Sph, Vector3.zero, new Vector3(22f, 7f, 12f), c); height = 3.5f; break;
                case 1: // peaked mountain
                    Part(root, Cube, Vector3.zero, new Vector3(14f, 14f, 10f), c, new Vector3(0, 0, 45)); height = 9.9f; break;
                case 2: // tower / building / spire
                    Part(root, Cube, new Vector3(0, 3f, 0), new Vector3(2.5f, 6f, 2.5f), c);
                    Part(root, Cube, new Vector3(0, 6.6f, 0), new Vector3(3f, 0.6f, 3f), c * 0.8f); height = 7f; break;
                case 3: // cloud / asteroid / planet
                    Part(root, Sph, Vector3.zero, new Vector3(6f, 2f, 3f), c);
                    Part(root, Sph, new Vector3(2f, 0.3f, 0), new Vector3(4f, 1.8f, 2.5f), c);
                    Part(root, Sph, new Vector3(-2f, 0.2f, 0), new Vector3(4f, 1.5f, 2.5f), c); break;
                case 5: // small ground bump / bush
                    Part(root, Sph, Vector3.zero, new Vector3(3f, 0.9f, 1.6f), c); break;
                case 6: // planet
                    Part(root, Sph, Vector3.zero, Vector3.one * 18f, c);
                    Part(root, Cyl, Vector3.zero, new Vector3(28f, 0.1f, 28f), c * 1.3f, new Vector3(75, 0, 12)); break;
                default: // star / dust
                    Part(root, Sph, Vector3.zero, Vector3.one * 0.25f, c, default(Vector3), true); break;
            }
            return root;
        }
    }
}
