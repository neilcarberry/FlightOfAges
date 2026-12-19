using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;

namespace SkyAges.Content
{
    /// <summary>Flying creatures for the first two eras (pterodactyls, bats). Enemies face -X.</summary>
    public static class Creatures
    {
        public static Transform Enemy(int era, Color tint)
        {
            Prim.Era = era;
            var root = new GameObject("Enemy").transform;
            var inner = Pivot(root, "model", Zero);
            bool bat = era == 1;
            PartT(inner, Sph, Zero, new Vector3(1.1f, 0.7f, 0.7f), "scales", tint);
            PartT(inner, Sph, new Vector3(-0.7f, 0.15f, 0), Vector3.one * 0.45f, "scales", tint * 0.85f);
            PartT(inner, Cube, new Vector3(-1.05f, 0.1f, 0), new Vector3(0.45f, 0.1f, 0.12f), "bone", new Color(1f, 0.75f, 0.2f), new Vector3(0, 0, -10));
            Part(inner, Sph, new Vector3(-0.85f, 0.3f, 0.2f), Vector3.one * 0.1f, Color.white, default(Vector3), true);
            for (int s = -1; s <= 1; s += 2)
            {
                var w = Pivot(inner, s < 0 ? "wingL" : "wingR", new Vector3(0, 0.15f, s * 0.3f));
                PartT(w, Cube, new Vector3(0, 0, s * 0.7f), new Vector3(bat ? 0.9f : 0.6f, 0.06f, 1.4f), "membrane", tint * 0.7f, new Vector3(0, s * 10f, 0));
            }
            PartT(inner, Cube, new Vector3(0.8f, 0, 0), new Vector3(0.7f, 0.1f, 0.3f), "scales", tint * 0.8f, new Vector3(0, 0, 10));
            return root;
        }
    }
}