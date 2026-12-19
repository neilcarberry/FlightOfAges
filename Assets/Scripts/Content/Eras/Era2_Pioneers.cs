using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{    /// <summary>Era 3: the first airplanes, ending with the Iron Leviathan zeppelin.</summary>
    public class Era2_Pioneers : IContentModule
    {
        public int Order { get { return 12; } }
        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "pioneers", Name = "Pioneers", Subtitle = "The First Airplanes", Vehicle = "Biplane", Weapon = "Machine gun",
                BossId = "leviathan", Flight = FlightMode.Thrust, MoveSpeed = 8f, FireInterval = 0.22f, ScrollSpeed = 6f,
                SkyTop = C(0x3A7BD5), SkyBottom = C(0xBFE0F5), Ground = C(0x7BA05B), Accent = C(0xC73E3E), EnemyColor = C(0x596A7A),
                BaseShots = 1, Shot = new ShotStyle { Color = new Color(1f, 0.95f, 0.4f), Size = 0.3f, Speed = 21f }
            });
            era.PlayerModel = () => Craft.Player(era);
            era.EnemyModel = tint => Craft.Enemy(2, tint);
            var g = era.Ground; var cloud = Mix(era.SkyBottom, Color.white, 0.6f);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Hill, 30, 60, 20, Anchor.Bottom, g, 1f, 1.6f, -1f, 1f)
                .Add(PieceKind.Hill, 12, 22, 14, Anchor.Bottom, Mix(g, Color.black, 0.15f), 0.7f, 1.1f, -1f, 0.5f)
                .Add(PieceKind.Tower, 12, 26, 26, Anchor.Bottom, era.Accent, 0.5f, 0.9f, -0.5f, 0.5f)
                .Add(PieceKind.Cloud, 25, 70, 16, Anchor.Sky, cloud, 0.8f, 1.8f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "leviathan", Name = "IRON LEVIATHAN", Model = BuildBoss, Half = new Vector2(4.6f, 2.2f),
                ShotColor = new Color(1f, 0.7f, 0.3f), WarnColor = new Color(1f, 0.7f, 0.3f),
                Patterns = () => new List<IBossPattern> { new BombsPattern(), new AimedPattern(), new MinionsPattern(), new SpreadPattern() }
            });

            Mechanics.Add(2, Mechanics.Dash, "Barrel Roll", "Dodge like an ace.");
            Mechanics.Add(2, Mechanics.Multi, "Twin Guns", "A second gun.");
            Mechanics.Add(2, Mechanics.Burn, "Incendiary Rounds", "Tracer fire.");
            Mechanics.Add(2, Mechanics.Revive, "Spare Parachute", "Bail out and fight on.");
            Mechanics.Add(2, Mechanics.Drone, "Gunner Seat", "A co-pilot with a rifle.");
            Mechanics.Add(2, Mechanics.Magnet, "Salvage Hook", "Grab loose parts.");
        }

        static Transform BuildBoss()
        {
            Prim.Era = 2;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var red = new Color(0.75f, 0.2f, 0.2f);
            PartT(m, Sph, Zero, new Vector3(9f, 3.4f, 3.4f), "fabric", new Color(0.55f, 0.58f, 0.62f));
            PartT(m, Cube, new Vector3(0, -2.3f, 0), new Vector3(2.6f, 0.9f, 1.3f), "wood", new Color(0.35f, 0.25f, 0.18f));
            Part(m, Cube, new Vector3(0, -1.7f, 0), new Vector3(0.15f, 0.8f, 0.15f), Color.gray);
            PartT(m, Cube, new Vector3(4.2f, 1.2f, 0), new Vector3(1.6f, 1.6f, 0.15f), "metal", red);
            PartT(m, Cube, new Vector3(4.2f, -1.2f, 0), new Vector3(1.6f, 1.6f, 0.15f), "metal", red);
            PartT(m, Cube, new Vector3(4.2f, 0, 1.2f), new Vector3(1.6f, 0.15f, 1.6f), "metal", red);
            Part(m, Sph, new Vector3(-2.4f, -0.4f, 0), new Vector3(1.4f, 1.4f, 3.6f), new Color(1f, 0.55f, 0.2f), default(Vector3), true, "core");
            for (int i = 0; i < 2; i++)
                Part(m, Cyl, new Vector3(-1f + i * 3f, -1.4f, 1.9f), new Vector3(0.7f, 0.1f, 0.7f), Color.black, new Vector3(90, 0, 0)).name = "prop";
            return root;
        }
    }
}