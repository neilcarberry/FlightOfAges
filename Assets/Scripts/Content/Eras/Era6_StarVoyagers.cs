using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{    /// <summary>Era 7: starships versus the Hive Dreadnought. No ground.</summary>
    public class Era6_StarVoyagers : IContentModule
    {
        public int Order { get { return 16; } }
        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "stars", Name = "Star Voyagers", Subtitle = "Among the Stars", Vehicle = "Starship", Weapon = "Pulse lasers",
                BossId = "dreadnought", Flight = FlightMode.Thrust, HasGround = false, MoveSpeed = 14f, FireInterval = 0.12f, ScrollSpeed = 12f,
                SkyTop = C(0x0A0020), SkyBottom = C(0x3A0F5C), Ground = C(0x222222), Accent = C(0x4DF0FF), EnemyColor = C(0x6BE04A),
                BaseShots = 3, Shot = new ShotStyle { Color = new Color(0.5f, 1f, 0.3f), Size = 0.3f, Speed = 27f }
            });
            era.PlayerModel = () => Craft.Player(era);
            era.EnemyModel = tint => Craft.Enemy(6, tint);
            era.Scenery = new SceneryDef()
                .Add(PieceKind.Star, 70, 120, 2f, Anchor.Sky, Color.white, 0.6f, 1.6f, 0, 0, true)
                .Add(PieceKind.Planet, 95, 120, 80, Anchor.Sky, Mix(era.EnemyColor, era.SkyBottom, 0.6f), 0.8f, 1.4f)
                .Add(PieceKind.Cloud, 30, 80, 20, Anchor.Sky, Mix(era.Accent, era.SkyTop, 0.7f), 1.5f, 3f, 0, 0, true)
                .Add(PieceKind.Cloud, 10, 30, 16, Anchor.Sky, Mix(Color.gray, era.SkyBottom, 0.4f), 0.3f, 0.9f);

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "dreadnought", Name = "HIVE DREADNOUGHT", Model = BuildBoss, Half = new Vector2(4.6f, 2.6f),
                ShotColor = new Color(0.6f, 1f, 0.3f), WarnColor = new Color(0.6f, 1f, 0.3f),
                Patterns = () => new List<IBossPattern> { new RingPattern(), new SpreadPattern(), new LightningPattern(), new MinionsPattern(), new ChargePattern() }
            });

            Mechanics.Add(6, Mechanics.Multi, "Pulse Array", "Banks of lasers.");
            Mechanics.Add(6, Mechanics.Bomb, "Singularity", "A pocket black hole.");
            Mechanics.Add(6, Mechanics.Dash, "Phase Shift", "Slip between moments.");
            Mechanics.Add(6, Mechanics.Homing, "Seeker Swarm", "Living missiles.");
            Mechanics.Add(6, Mechanics.Burn, "Corrosive Spores", "Alien acid.");
            Mechanics.Add(6, Mechanics.Revive, "Rebirth Core", "Reboot the ship.");
        }

        static Transform BuildBoss()
        {
            Prim.Era = 6;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var o = new Color(0.25f, 0.4f, 0.2f); var glowC = new Color(0.5f, 1f, 0.3f);
            PartT(m, Sph, Zero, new Vector3(8f, 4f, 4f), "organic", o);
            PartT(m, Sph, new Vector3(-3.5f, 0, 0), new Vector3(3f, 2.4f, 2.4f), "organic", o * 1.2f);
            Part(m, Sph, Zero, new Vector3(2.4f, 2.4f, 4.4f), glowC, default(Vector3), true, "core");
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                PartT(m, Cube, new Vector3(2.5f + Mathf.Cos(a) * 1.2f, Mathf.Sin(a) * 2.4f, Mathf.Cos(a * 2) * 1.2f),
                     new Vector3(3.5f, 0.35f, 0.35f), "organic", o * 0.8f, new Vector3(0, 0, Mathf.Sin(a) * 25f));
                Part(m, Sph, new Vector3(-1.6f + i * 0.8f, Mathf.Sin(a) * 2.2f, 1.5f), Vector3.one * 0.5f, glowC, default(Vector3), true);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var w = Pivot(m, s < 0 ? "wingL" : "wingR", new Vector3(0, 0, s * 1.8f));
                PartT(w, Cube, new Vector3(0.5f, 0, s * 2.2f), new Vector3(3f, 0.2f, 4.5f), "organic", o * 0.9f, new Vector3(0, s * 20f, 0));
            }
            return root;
        }
    }
}