using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{
    /// <summary>Era 2: wooden gliders and a wyvern king.</summary>
    public class Era1_AgeOfWings : IContentModule
    {
        public int Order { get { return 11; } }

        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "wings", Name = "Age of Wings", Subtitle = "Wooden Gliders", Vehicle = "Da Vinci Glider", Weapon = "Crossbow bolts",
                BossId = "wyvern", Flight = FlightMode.Glide,
                Gravity = 5f, LiftAccel = 13f, MoveSpeed = 7f, FireInterval = 0.32f, ScrollSpeed = 5f,
                SkyTop = C(0x5E8FC9), SkyBottom = C(0xDDEBF5), Ground = C(0x3E6B3A), Accent = C(0xA8743C), EnemyColor = C(0x8B2E2E),
                BaseShots = 1, Shot = new ShotStyle { Color = new Color(0.8f, 0.55f, 0.25f), Size = 0.3f, Speed = 19.5f }
            });
            era.PlayerModel = BuildPlayer;
            era.EnemyModel = tint => Creatures.Enemy(1, tint);
            var g = era.Ground; var cloud = Mix(era.SkyBottom, Color.white, 0.6f);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Mountain, 55, 80, 28, Anchor.Bottom, Mix(g, Color.gray, 0.5f), 1f, 1.6f, -3f, 0f)
                .Add(PieceKind.Hill, 20, 40, 18, Anchor.Bottom, g, 0.8f, 1.3f, -1f, 1f)
                .Add(PieceKind.Tower, 14, 30, 30, Anchor.Bottom, Mix(Color.gray, era.Accent, 0.3f), 0.8f, 1.5f, -0.5f, 0.5f)
                .Add(PieceKind.Cloud, 25, 70, 20, Anchor.Sky, cloud, 0.8f, 1.6f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "wyvern", Name = "WYVERN KING", Model = BuildBoss, Half = new Vector2(3.8f, 2.2f),
                ShotColor = new Color(1f, 0.45f, 0.1f), WarnColor = new Color(1f, 0.45f, 0.1f),
                Patterns = () => new List<IBossPattern> { new AimedPattern(), new SpreadPattern(), new ChargePattern(), new MinionsPattern() }
            });

            Mechanics.Add(1, Mechanics.Wings, "Wing Trim", "Better-balanced canvas.");
            Mechanics.Add(1, Mechanics.Multi, "Crossbow Volley", "Repeating bolts.");
            Mechanics.Add(1, Mechanics.Burn, "Greek Fire", "Bolts dipped in fire.");
            Mechanics.Add(1, Mechanics.Shield, "Wooden Buckler", "A brace of shields.");
            Mechanics.Add(1, Mechanics.Dash, "Updraft Burst", "Catch a thermal.");
            Mechanics.Add(1, Mechanics.Bomb, "Powder Keg", "A very loud barrel.");
        }

        static Transform BuildPlayer()
        {
            Prim.Era = 1;
            var root = new GameObject("Player").transform;
            var wood = new Color(0.55f, 0.36f, 0.18f); var cloth = new Color(0.93f, 0.88f, 0.75f);
            PartT(root, Cube, new Vector3(0, -0.9f, 0), new Vector3(0.45f, 0.9f, 0.4f), "canvas", new Color(0.3f, 0.35f, 0.6f));
            Part(root, Sph, new Vector3(0, -0.25f, 0), Vector3.one * 0.5f, new Color(0.85f, 0.65f, 0.5f));
            PartT(root, Cyl, new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.9f, 0.12f), "wood", wood);
            var w = Pivot(root, "wing", new Vector3(0, 0.55f, 0));
            PartT(w, Cube, Zero, new Vector3(1.8f, 0.08f, 5f), "canvas", cloth);
            PartT(w, Cube, new Vector3(0.9f, 0.02f, 0), new Vector3(0.1f, 0.12f, 5f), "wood", wood);
            PartT(w, Cube, new Vector3(-0.9f, 0.02f, 0), new Vector3(0.1f, 0.12f, 5f), "wood", wood);
            PartT(w, Cube, new Vector3(0, 0.02f, 0), new Vector3(1.8f, 0.1f, 0.1f), "wood", wood);
            PartT(root, Cube, new Vector3(-1.4f, 0.5f, 0), new Vector3(0.9f, 0.08f, 1.8f), "canvas", cloth);
            return root;
        }

        static Transform BuildBoss()
        {
            Prim.Era = 1;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var g = new Color(0.25f, 0.55f, 0.25f); var belly = new Color(0.85f, 0.75f, 0.4f); var eye = new Color(1f, 0.3f, 0.1f);
            PartT(m, Sph, Zero, new Vector3(4.5f, 2.2f, 2f), "scales", g);
            PartT(m, Sph, new Vector3(0.2f, -0.5f, 0), new Vector3(3.8f, 1.2f, 1.8f), "bone", belly);
            PartT(m, Cube, new Vector3(-2.8f, 1.2f, 0), new Vector3(1.8f, 0.5f, 0.5f), "scales", g, new Vector3(0, 0, 40));
            PartT(m, Sph, new Vector3(-3.7f, 1.9f, 0), new Vector3(1.7f, 1f, 1.1f), "scales", g);
            PartT(m, Cube, new Vector3(-4.6f, 1.8f, 0), new Vector3(0.8f, 0.4f, 0.8f), "scales", g);
            Part(m, Sph, new Vector3(-3.7f, 2.3f, 0.5f), Vector3.one * 0.3f, eye, default(Vector3), true);
            Part(m, Sph, new Vector3(-3.7f, 2.3f, -0.5f), Vector3.one * 0.3f, eye, default(Vector3), true);
            PartT(m, Cube, new Vector3(-3.4f, 2.8f, 0.3f), new Vector3(0.2f, 0.8f, 0.2f), "bone", belly, new Vector3(0, 0, 20));
            PartT(m, Cube, new Vector3(-3.4f, 2.8f, -0.3f), new Vector3(0.2f, 0.8f, 0.2f), "bone", belly, new Vector3(0, 0, 20));
            PartT(m, Cube, new Vector3(3.5f, -0.2f, 0), new Vector3(3f, 0.5f, 0.5f), "scales", g, new Vector3(0, 0, 15));
            Part(m, Sph, new Vector3(0.5f, 0.4f, 0), new Vector3(1.2f, 1.2f, 2.2f), new Color(1f, 0.5f, 0.15f), default(Vector3), true, "core");
            for (int s = -1; s <= 1; s += 2)
            {
                var w = Pivot(m, s < 0 ? "wingL" : "wingR", new Vector3(0.2f, 0.9f, s * 0.9f));
                PartT(w, Cube, new Vector3(0, 0, s * 3f), new Vector3(3.2f, 0.1f, 6f), "membrane", new Color(0.55f, 0.15f, 0.15f), new Vector3(0, s * 8f, 0));
                PartT(w, Cube, new Vector3(0.8f, 0.05f, s * 3f), new Vector3(0.15f, 0.15f, 6f), "scales", g);
            }
            return root;
        }
    }
}