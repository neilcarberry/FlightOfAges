using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{    /// <summary>Era 6: rockets and the Orbital Bastion. No ground.</summary>
    public class Era5_SpaceRace : IContentModule
    {
        public int Order { get { return 15; } }
        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "space", Name = "Space Race", Subtitle = "Beyond the Sky", Vehicle = "Rocket", Weapon = "Plasma bolts",
                BossId = "bastion", Flight = FlightMode.Thrust, HasGround = false, MoveSpeed = 12f, FireInterval = 0.14f, ScrollSpeed = 10f,
                SkyTop = C(0x02030A), SkyBottom = C(0x0B1B3D), Ground = C(0x222222), Accent = C(0xFF7A3D), EnemyColor = C(0x8A8FA0),
                BaseShots = 3, Shot = new ShotStyle { Color = new Color(0.3f, 0.9f, 1f), Size = 0.3f, Speed = 25.5f }
            });
            era.PlayerModel = () => Craft.Player(era);
            era.EnemyModel = tint => Craft.Enemy(5, tint);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Star, 70, 120, 2.2f, Anchor.Sky, Color.white, 0.6f, 1.6f, 0, 0, true)
                .Add(PieceKind.Planet, 85, 100, 70, Anchor.Sky, Mix(era.Accent, era.SkyBottom, 0.4f), 0.8f, 1.5f)
                .Add(PieceKind.Cloud, 10, 40, 14, Anchor.Sky, Mix(Color.gray, era.SkyBottom, 0.3f), 0.3f, 0.8f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "bastion", Name = "ORBITAL BASTION", Model = BuildBoss, Half = new Vector2(3.4f, 3.4f),
                ShotColor = new Color(1f, 0.35f, 0.25f), WarnColor = new Color(1f, 0.35f, 0.25f),
                // the fight goes top-down around the station
                Stage = () => new OrbitStage(), LeadTime = 26f,
                Patterns = () => new List<IBossPattern> { new OrbitSpiralPattern(), new OrbitGapRingPattern(), new OrbitFanPattern() }
            });

            Mechanics.Add(5, Mechanics.Shield, "Plasma Barrier", "A crackling energy field.");
            Mechanics.Add(5, Mechanics.Drone, "Orbital Drones", "Satellites on your side.");
            Mechanics.Add(5, Mechanics.Magnet, "Tractor Beam", "Reel it all in.");
            Mechanics.Add(5, Mechanics.Dash, "Warp Jump", "Skip through space.");
            Mechanics.Add(5, Mechanics.Pierce, "Ion Lance", "Cuts through anything.");
            Mechanics.Add(5, Mechanics.Bomb, "Nova Charge", "A star in a bottle.");
        }

        static Transform BuildBoss()
        {
            Prim.Era = 5;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var h = new Color(0.7f, 0.72f, 0.78f);
            PartT(m, Cyl, Zero, new Vector3(2.5f, 2.2f, 2.5f), "hull", h, new Vector3(90, 0, 0));
            PartT(m, Cube, Zero, new Vector3(12f, 0.25f, 0.5f), "metal", h);
            PartT(m, Cube, Zero, new Vector3(0.5f, 8f, 0.25f), "metal", h);
            PartT(m, Cyl, Zero, new Vector3(7f, 0.15f, 7f), "metal", new Color(0.35f, 0.4f, 0.55f), new Vector3(90, 0, 0));
            Part(m, Sph, Zero, Vector3.one * 1.8f, new Color(1f, 0.35f, 0.25f), default(Vector3), true, "core");
            for (int i = -1; i <= 1; i += 2)
            {
                PartT(m, Cube, new Vector3(i * 5f, 0, 0), new Vector3(2f, 4f, 0.1f), "solar", new Color(0.15f, 0.25f, 0.6f));
                Part(m, Sph, new Vector3(i * 2f, 0, 1.4f), Vector3.one * 0.4f, new Color(0.3f, 1f, 0.5f), default(Vector3), true);
            }
            return root;
        }
    }
}