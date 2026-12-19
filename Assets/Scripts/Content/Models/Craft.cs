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

        public static void Build(Transform root, int era, Color accent, Color hull)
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
    }
}