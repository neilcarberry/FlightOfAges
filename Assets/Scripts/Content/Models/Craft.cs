using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;

namespace SkyAges.Content
{
    /// <summary>Powered aircraft and spaceships (eras 2-6). Used for the player and, mirrored and recoloured, for enemies.</summary>
    public static class Craft
    {
        public static Transform Player(EraDef era)
        {
            Prim.Era = era.Index;
            var root = new GameObject("Player").transform;
            Build(root, era.Index, era.Accent, new Color(0.85f, 0.87f, 0.9f));
            return root;
        }

        /// <summary>Enemies face -X: the same craft, mirrored and darkened.</summary>
        public static Transform Enemy(int era, Color tint)
        {
            Prim.Era = era;
            var root = new GameObject("Enemy").transform;
            var inner = Pivot(root, "model", Zero);
            var craft = Pivot(inner, "craft", Zero);
            craft.localScale = new Vector3(-0.75f, 0.75f, 0.75f);
            Build(craft, Mathf.Clamp(era, 2, 6), tint, tint * 1.2f);
            return root;
        }

        /// <summary>One part of a craft: textured by `slot` (when that era has the texture) and tinted by `tint`.</summary>
        static Transform P(Transform root, PrimitiveType t, Vector3 pos, Vector3 scale, string slot, Color tint, Vector3 euler = default(Vector3))
        {
            return PartTint(root, t, pos, scale, slot, tint, euler);
        }

        public static void Build(Transform root, int era, Color accent, Color hull)
        {
            switch (era)
            {
                case 2: // biplane: painted metal cowling, doped fabric wings, wooden propeller
                    P(root, Cap, Zero, new Vector3(0.6f, 1.2f, 0.6f), "metal", accent, new Vector3(0, 0, 90));
                    P(root, Cube, new Vector3(0.1f, 0.55f, 0), new Vector3(0.9f, 0.08f, 3.6f), "fabric", hull);
                    P(root, Cube, new Vector3(0.1f, -0.35f, 0), new Vector3(0.9f, 0.08f, 3.6f), "fabric", hull);
                    P(root, Cube, new Vector3(-1.2f, 0.3f, 0), new Vector3(0.6f, 0.08f, 1.3f), "fabric", hull);
                    P(root, Cube, new Vector3(-1.2f, 0.5f, 0), new Vector3(0.5f, 0.6f, 0.06f), "fabric", accent);
                    P(root, Cube, new Vector3(0.75f, 0, 0), new Vector3(0.06f, 1.5f, 0.12f), "wood", new Color(0.8f, 0.6f, 0.4f)).name = "prop";
                    break;
                case 3: // prop fighter: camouflaged fuselage, bare metal wings
                    P(root, Cap, Zero, new Vector3(0.7f, 1.5f, 0.7f), "camo", hull, new Vector3(0, 0, 90));
                    P(root, Cube, new Vector3(-0.1f, -0.1f, 0), new Vector3(1.2f, 0.1f, 4.2f), "metal", hull);
                    P(root, Cube, new Vector3(-1.4f, 0.2f, 0), new Vector3(0.7f, 0.08f, 1.6f), "metal", hull);
                    P(root, Cube, new Vector3(-1.4f, 0.55f, 0), new Vector3(0.6f, 0.7f, 0.07f), "camo", accent);
                    Part(root, Sph, new Vector3(0.1f, 0.35f, 0), new Vector3(0.7f, 0.5f, 0.5f), new Color(0.4f, 0.6f, 0.8f));
                    Part(root, Cube, new Vector3(0.95f, 0, 0), new Vector3(0.06f, 1.8f, 0.14f), Color.black).name = "prop";
                    break;
                case 4: // jet: panelled fuselage and wings, coated tail fin
                    P(root, Cap, Zero, new Vector3(0.55f, 1.9f, 0.55f), "hull", hull, new Vector3(0, 0, 90));
                    P(root, Cube, new Vector3(-0.3f, -0.05f, 1f), new Vector3(1.6f, 0.07f, 1.4f), "hull", hull, new Vector3(0, -35, 0));
                    P(root, Cube, new Vector3(-0.3f, -0.05f, -1f), new Vector3(1.6f, 0.07f, 1.4f), "hull", hull, new Vector3(0, 35, 0));
                    P(root, Cube, new Vector3(-1.2f, 0.4f, 0), new Vector3(0.8f, 0.7f, 0.07f), "stealth", accent, new Vector3(0, 0, -25));
                    Part(root, Sph, new Vector3(0.4f, 0.25f, 0), new Vector3(0.7f, 0.35f, 0.4f), new Color(0.2f, 0.7f, 1f), default(Vector3), true);
                    Part(root, Sph, new Vector3(-1.1f, 0, 0), new Vector3(0.4f, 0.3f, 0.3f), new Color(1f, 0.6f, 0.2f), default(Vector3), true);
                    break;
                case 5: // rocket: heat-tiled body, steel fins
                    P(root, Cap, Zero, new Vector3(0.8f, 1.7f, 0.8f), "hull", hull, new Vector3(0, 0, 90));
                    P(root, Sph, new Vector3(1.55f, 0, 0), new Vector3(0.8f, 0.8f, 0.8f), "metal", accent);
                    for (int i = -1; i <= 1; i += 2)
                        P(root, Cube, new Vector3(-1.1f, 0, i * 0.6f), new Vector3(0.8f, 0.14f, 0.7f), "metal", accent, new Vector3(0, i * 25f, 0));
                    P(root, Cube, new Vector3(-1.1f, 0.6f, 0), new Vector3(0.8f, 0.7f, 0.1f), "metal", accent);
                    Part(root, Sph, new Vector3(0.5f, 0.15f, 0.38f), Vector3.one * 0.3f, new Color(0.5f, 0.85f, 1f), default(Vector3), true);
                    Part(root, Sph, new Vector3(-1.7f, 0, 0), new Vector3(0.9f, 0.5f, 0.5f), new Color(1f, 0.55f, 0.1f), default(Vector3), true);
                    break;
                default: // starship: sleek saucer-wing in alien alloy
                    P(root, Sph, Zero, new Vector3(2.4f, 0.5f, 1.4f), "hull", hull);
                    Part(root, Sph, new Vector3(0.3f, 0.2f, 0), new Vector3(0.9f, 0.5f, 0.6f), accent, default(Vector3), true);
                    P(root, Cube, new Vector3(-0.7f, 0, 1f), new Vector3(1.4f, 0.08f, 1.0f), "hull", hull, new Vector3(0, -30, 0));
                    P(root, Cube, new Vector3(-0.7f, 0, -1f), new Vector3(1.4f, 0.08f, 1.0f), "hull", hull, new Vector3(0, 30, 0));
                    Part(root, Sph, new Vector3(-1.25f, 0, 0), new Vector3(0.5f, 0.3f, 0.5f), accent, default(Vector3), true);
                    break;
            }
        }
    }
}