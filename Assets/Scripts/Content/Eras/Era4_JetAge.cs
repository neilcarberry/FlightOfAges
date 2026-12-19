using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{    /// <summary>Era 5: jets and the Phantom Wing stealth bomber.</summary>
    public class Era4_JetAge : IContentModule
    {
        public int Order { get { return 14; } }
        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "jets", Name = "Jet Age", Subtitle = "Breaking the Sound Barrier", Vehicle = "Jet Fighter", Weapon = "Missiles",
                BossId = "phantom", Flight = FlightMode.Thrust, MoveSpeed = 11f, FireInterval = 0.16f, ScrollSpeed = 9f,
                SkyTop = C(0x14305E), SkyBottom = C(0x6FA8E0), Ground = C(0x555E66), Accent = C(0xE8EEF5), EnemyColor = C(0x2B2F36),
                BaseShots = 2, Shot = new ShotStyle { Color = new Color(0.9f, 0.95f, 1f), Size = 0.3f, Speed = 24f }
            });
            era.PlayerModel = () => Craft.Player(era);
            era.EnemyModel = tint => Craft.Enemy(4, tint);
            var g = era.Ground; var cloud = Mix(era.SkyBottom, Color.white, 0.6f);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Mountain, 60, 85, 32, Anchor.Bottom, g, 1.2f, 2f, -4f, 0f)
                .Add(PieceKind.Cloud, 15, 60, 8, Anchor.Sky, Mix(cloud, Color.white, 0.5f), 0.7f, 2f)
                .Add(PieceKind.Cloud, 6, 12, 22, Anchor.Sky, Mix(cloud, Color.white, 0.5f), 0.4f, 0.8f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "phantom", Name = "PHANTOM WING", Model = BuildBoss, Half = new Vector2(3.6f, 1.6f),
                ShotColor = new Color(1f, 0.2f, 0.4f), WarnColor = new Color(1f, 0.2f, 0.4f),
                // a trench run seen from behind: it flees and fires back (guns, mines, a gate with one hole), then swings behind you (pursuit)
                Stage = () => new ChaseStage(), LeadTime = 20f,
                Patterns = () => new List<IBossPattern> { new TrenchGunsPattern(), new MinePattern(), new GatePattern(), new PursuitPattern() }
            });

            Mechanics.Add(4, Mechanics.Dash, "Afterburner", "Light the afterburners.");
            Mechanics.Add(4, Mechanics.Homing, "Homing Missiles", "Heat-seeking.");
            Mechanics.Add(4, Mechanics.Shield, "Flare Screen", "Fool the missiles.");
            Mechanics.Add(4, Mechanics.Multi, "Cluster Missiles", "A full pod.");
            Mechanics.Add(4, Mechanics.Drone, "Escort Drones", "Robot wingmen.");
            Mechanics.Add(4, Mechanics.Bomb, "Sonic Boom", "Break the sound barrier.");
        }

        static Transform BuildBoss()
        {
            Prim.Era = 4;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var b = new Color(0.1f, 0.11f, 0.14f);
            PartT(m, Cube, Zero, new Vector3(3.5f, 0.5f, 3f), "stealth", b);
            PartT(m, Cube, new Vector3(0.5f, 0, 3.2f), new Vector3(4f, 0.25f, 4f), "stealth", b, new Vector3(0, -50, 0));
            PartT(m, Cube, new Vector3(0.5f, 0, -3.2f), new Vector3(4f, 0.25f, 4f), "stealth", b, new Vector3(0, 50, 0));
            Part(m, Sph, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.6f, 1f), new Color(1f, 0.15f, 0.15f), default(Vector3), true, "core");
            Part(m, Cube, new Vector3(-1.9f, 0, 0), new Vector3(1.1f, 0.12f, 0.9f), new Color(0.2f, 0.9f, 1f), new Vector3(0, 45, 0), true);
            return root;
        }
    }
}