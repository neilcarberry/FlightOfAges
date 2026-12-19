using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{    /// <summary>Era 4: propeller fighters versus the Sky Fortress.</summary>
    public class Era3_Warbirds : IContentModule
    {
        public int Order { get { return 13; } }
        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "warbirds", Name = "Warbirds", Subtitle = "Propeller Fighters", Vehicle = "Prop Fighter", Weapon = "Twin cannons",
                BossId = "fortress", Flight = FlightMode.Thrust, MoveSpeed = 9f, FireInterval = 0.18f, ScrollSpeed = 7f,
                SkyTop = C(0x4B5F7A), SkyBottom = C(0xC9C2B0), Ground = C(0x4A5A3A), Accent = C(0xA9B0B8), EnemyColor = C(0x4F5B3A),
                BaseShots = 2, Shot = new ShotStyle { Color = new Color(1f, 0.7f, 0.2f), Size = 0.3f, Speed = 22.5f }
            });
            era.PlayerModel = () => Craft.Player(era);
            era.EnemyModel = tint => Craft.Enemy(3, tint);
            var g = era.Ground; var cloud = Mix(era.SkyBottom, Color.white, 0.6f);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Hill, 30, 60, 20, Anchor.Bottom, g, 1f, 1.6f, -1f, 1f)
                .Add(PieceKind.Tower, 10, 28, 12, Anchor.Bottom, Mix(Color.gray, g, 0.4f), 0.6f, 1.3f, -0.5f, 0.5f)
                .Add(PieceKind.Cloud, 20, 60, 12, Anchor.Sky, Mix(cloud, Color.gray, 0.5f), 0.8f, 1.8f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "fortress", Name = "SKY FORTRESS", Model = BuildBoss, Half = new Vector2(4.2f, 1.6f),
                ShotColor = new Color(1f, 0.4f, 0.3f), WarnColor = new Color(1f, 0.4f, 0.3f),
                Patterns = () => new List<IBossPattern> { new BombsPattern(), new SpreadPattern(), new MinionsPattern(), new AimedPattern() }
            });

            Mechanics.Add(3, Mechanics.Bomb, "Flak Burst", "Sky-clearing shells.");
            Mechanics.Add(3, Mechanics.Drone, "Wingmen", "Fly in formation.");
            Mechanics.Add(3, Mechanics.Shield, "Armor Plating", "Bolted-on steel.");
            Mechanics.Add(3, Mechanics.Pierce, "Tracer Rounds", "Armour-piercing ammo.");
            Mechanics.Add(3, Mechanics.Multi, "Quad Cannons", "More barrels.");
            Mechanics.Add(3, Mechanics.Revive, "Ejector Seat", "Live to fly again.");
        }

        static Transform BuildBoss()
        {
            Prim.Era = 3;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var h = new Color(0.5f, 0.55f, 0.5f);
            PartT(m, Cap, Zero, new Vector3(2f, 4.5f, 2f), "camo", h, new Vector3(0, 0, 90));
            PartT(m, Cube, Zero, new Vector3(2.4f, 0.3f, 10f), "metal", h);
            PartT(m, Cube, new Vector3(4.3f, 0.9f, 0), new Vector3(1.4f, 1.8f, 0.2f), "camo", h);
            PartT(m, Cube, new Vector3(4.5f, 0.2f, 0), new Vector3(1.4f, 0.2f, 4f), "metal", h);
            Part(m, Sph, new Vector3(-3.4f, 0.3f, 0), new Vector3(1.4f, 1.1f, 1.1f), new Color(0.5f, 0.75f, 0.9f));
            Part(m, Sph, new Vector3(0, 0.9f, 0), new Vector3(1.2f, 0.8f, 1.2f), new Color(1f, 0.3f, 0.2f), default(Vector3), true, "core");
            for (int i = -2; i <= 2; i++)
                if (i != 0) Part(m, Cyl, new Vector3(-0.8f, -0.2f, i * 2f), new Vector3(0.9f, 0.1f, 0.9f), Color.black, new Vector3(0, 0, 90)).name = "prop";
            return root;
        }
    }
}