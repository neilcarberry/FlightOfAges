using System.Collections.Generic;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.Gameplay.Prim;
using static SkyAges.Content.Col;

namespace SkyAges.Content
{
    /// <summary>Era 1: the Stone Age. A caveman with feathered arms flaps through prehistoric skies to fight the Thunderbird.</summary>
    public class Era0_DawnOfFlight : IContentModule
    {
        public int Order { get { return 10; } }

        public void Register()
        {
            var era = ContentDb.AddEra(new EraDef
            {
                Id = "dawn", Name = "Dawn of Flight", Subtitle = "The Stone Age", Vehicle = "Feathered Caveman", Weapon = "Thrown stones",
                BossId = "thunderbird", Flight = FlightMode.Flap,
                Gravity = 16f, FlapImpulse = 9f, MoveSpeed = 7f, FireInterval = 0.4f, ScrollSpeed = 4.5f,
                SkyTop = C(0xE98B4A), SkyBottom = C(0xF7D9A0), Ground = C(0x6B4A2B), Accent = C(0xC8A06A), EnemyColor = C(0x7A5C8A),
                BaseShots = 1, PlayerRadius = 1.0f, ProneFlapAxis = true,
                Shot = new ShotStyle { Color = new Color(0.75f, 0.75f, 0.7f), Size = 0.4f, Speed = 18f, Gravity = 4f, Oval = false, Model = Stones.Build }
            });
            era.PlayerModel = () => Caveman.Build(era.Accent);
            era.EnemyModel = tint => Beasts.StoneAge("straight", tint);
            era.EnemyModelFor = Beasts.StoneAge;                                 // pteranodons, eagles and giant quetzalcoatlus by type
            era.Scenery = Scenery(era);
            era.Look = Look();
            era.Launch = LaunchFor;

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "thunderbird", Name = "THUNDERBIRD", Model = Thunderbird.Build, Half = new Vector2(3.4f, 2.4f),
                ShotColor = new Color(1f, 0.85f, 0.2f), WarnColor = new Color(0.6f, 0.85f, 1f),
                Stage = () => new StormStage(),
                Patterns = () => new List<IBossPattern> { new StormFeathersPattern(), new ThunderStrikePattern(), new GalePattern(), new BallLightningPattern(), new SwoopPattern() }
            });

            Mechanics.Add(0, Mechanics.Wings, "Feather Wings", "Bigger, stronger feathers.");
            Mechanics.Add(0, Mechanics.Multi, "Cluster Stones", "Throw a handful at once.");
            Mechanics.Add(0, Mechanics.Pierce, "Flint Tips", "Razor-sharp flint.");
            Mechanics.Add(0, Mechanics.Burn, "Fire Torch", "Flaming stones.");
            Mechanics.Add(0, Mechanics.Shield, "Mammoth Hide", "A thick hide cloak.");
            Mechanics.Add(0, Mechanics.Bomb, "Thunder Drum", "Call down the storm.");
        }

        /// <summary>Every level starts with a leap, each from higher than the last: a rock, a hill, a mountain, then (the boss) a snowy peak.</summary>
        static LaunchDef LaunchFor(int level)
        {
            switch (Mathf.Clamp(level, 0, 3))
            {
                case 0: return new LaunchDef { Name = "a big rock", Height = 4f, Style = LaunchStyle.Rock, Body = C(0x8A8173), Top = C(0xA39A8A) };
                case 1: return new LaunchDef { Name = "a grassy hill", Height = 15f, Style = LaunchStyle.Grass, Body = C(0x7A5A38), Top = C(0x6E9B3F) };
                case 2: return new LaunchDef { Name = "a mountain", Height = 28f, Style = LaunchStyle.Stone, Body = C(0x6F6A66), Top = C(0x857F79) };
                default: return new LaunchDef { Name = "a snowy mountain", Height = 44f, Style = LaunchStyle.Snow, Body = C(0x55505A), Top = C(0xF4F8FB) };
            }
        }

        /// <summary>Golden hour in a prehistoric valley: low sun behind the mountains, warm haze, cool shadows.</summary>
        static LookDef Look()
        {
            return new LookDef
            {
                SkyTop = C(0x3F6EA3), SkyMid = C(0xEDB487), Horizon = C(0xFBDDA6), Haze = C(0xF3CFA2),
                SunColor = C(0xFFE3AA), SunViewport = new Vector2(0.78f, 0.74f), SunSize = 2.4f,
                HazeStart = 14f, HazeEnd = 175f, HazeAmount = 0.66f,
                AmbientSky = new Color(0.62f, 0.7f, 0.86f), AmbientEquator = new Color(0.78f, 0.64f, 0.5f), AmbientGround = new Color(0.32f, 0.27f, 0.2f),
                SunLight = C(0xFFD7A0), SunIntensity = 1.5f, FillLight = C(0xAFC4FF), FillIntensity = 0.8f,
                Bloom = 0.9f, BloomThreshold = 0.95f, Vignette = 0.3f, Saturation = 16f, Contrast = 18f, Exposure = -0.05f,
                DofStart = 70f, DofEnd = 170f, DofRadius = 1.2f
            };
        }

        static SceneryDef Scenery(EraDef e)
        {
            if (true) return new SceneryDef()
                .Paint(PieceKind.Ridge, 120, 145, 45, Anchor.Bottom, C(0x5F6E9E), C(0xF6F0EE), 1.6f, 2.3f, 4.5f, 7f)
                .Paint(PieceKind.Volcano, 100, 110, 220, Anchor.Bottom, C(0x4B4048), C(0xFF6A20), 1.1f, 1.3f, 2f, 3f)
                .Paint(PieceKind.Ridge, 75, 95, 38, Anchor.Bottom, C(0x4D5877), new Color(0, 0, 0, 0), 1.2f, 1.6f, 2.5f, 4f)
                .Paint(PieceKind.CloudSoft, 50, 120, 30, Anchor.Sky, C(0xFFF5E8), C(0xE6B29E), 1.6f, 3f)
                .Paint(PieceKind.Birds, 45, 70, 90, Anchor.Sky, C(0x3A3042), C(0x3A3042), 1f, 1.2f)
                .Paint(PieceKind.HillRow, 30, 50, 35, Anchor.Bottom, C(0x93AA5A), C(0x41593A), 1f, 1.6f, 0f, 1.5f)
                .Paint(PieceKind.HillRow, 16, 24, 28, Anchor.Bottom, C(0x72A04A), C(0x2F4B2D), 0.8f, 1.2f, -0.5f, 0.5f)
                .Paint(PieceKind.Tree, 6, 14, 12, Anchor.Bottom, C(0x3F6E35), C(0x5A3F2A), 0.6f, 1.0f, 1.1f, 1.3f)
                .Paint(PieceKind.Ground, 0.6f, 0.6f, 16, Anchor.Floor, C(0x7DB24A), C(0x6B4A2E), 1f, 1f, 0f, 0f, true)
                .Paint(PieceKind.Fern, -7, -4.5f, 6, Anchor.Bottom, C(0x1E2C1B), C(0x3C5A2E), 0.45f, 0.7f, -0.3f, 0f);
            // (the simple look, kept for reference)
            var g = e.Ground; var cloud = Mix(e.SkyBottom, Color.white, 0.6f);
            return new SceneryDef()
                .Add(PieceKind.Mountain, 55, 80, 26, Anchor.Bottom, Mix(g, Color.gray, 0.4f), 1.1f, 1.8f, -3f, 0f)
                .Add(PieceKind.Hill, 20, 40, 18, Anchor.Bottom, Mix(g, e.Accent, 0.3f), 0.8f, 1.4f, -1f, 1f)
                .Add(PieceKind.Cloud, 25, 70, 22, Anchor.Sky, cloud, 0.8f, 1.6f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);
        }

    }
}