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
                Shot = new ShotStyle { Color = new Color(0.75f, 0.75f, 0.7f), Size = 0.4f, Speed = 18f, Gravity = 4f, Oval = false }
            });
            era.PlayerModel = () => BuildPlayer(era);
            era.EnemyModel = tint => Creatures.Enemy(0, tint);
            era.Scenery = Scenery(era);
            era.Launch = LaunchFor;

            ContentDb.Bosses.Add(new BossDef
            {
                Id = "thunderbird", Name = "THUNDERBIRD", Model = BuildBoss, Half = new Vector2(3.4f, 2.4f),
                ShotColor = new Color(1f, 0.85f, 0.2f), WarnColor = new Color(0.6f, 0.85f, 1f),
                Patterns = () => new List<IBossPattern> { new SpreadPattern(), new LightningPattern(), new AimedPattern(), new ChargePattern() }
            });

            Mechanics.Add(0, Mechanics.Wings, "Feather Wings", "Bigger, stronger feathers.");
            Mechanics.Add(0, Mechanics.Multi, "Cluster Stones", "Throw a handful at once.");
            Mechanics.Add(0, Mechanics.Pierce, "Flint Tips", "Razor-sharp flint.");
            Mechanics.Add(0, Mechanics.Burn, "Fire Torch", "Flaming stones.");
            Mechanics.Add(0, Mechanics.Shield, "Mammoth Hide", "A thick hide cloak.");
            Mechanics.Add(0, Mechanics.Bomb, "Thunder Drum", "Call down the storm.");
        }

        /// <summary>Every level starts with a leap, each from higher than the last: a rock, a crag, a hill, then mountains.</summary>
        static LaunchDef LaunchFor(int level)
        {
            switch (Mathf.Clamp(level, 0, 5))
            {
                case 0: return new LaunchDef { Name = "a big rock", Height = 4f, Style = LaunchStyle.Rock, Body = C(0x8A8173), Top = C(0xA39A8A) };
                case 1: return new LaunchDef { Name = "a rocky crag", Height = 9f, Style = LaunchStyle.Rock, Body = C(0x7A6F62), Top = C(0x8E8473) };
                case 2: return new LaunchDef { Name = "a grassy hill", Height = 15f, Style = LaunchStyle.Grass, Body = C(0x7A5A38), Top = C(0x6E9B3F) };
                case 3: return new LaunchDef { Name = "a mountain", Height = 24f, Style = LaunchStyle.Stone, Body = C(0x6F6A66), Top = C(0x857F79) };
                case 4: return new LaunchDef { Name = "a great mountain", Height = 34f, Style = LaunchStyle.Stone, Body = C(0x5E5A5E), Top = C(0xE8EEF2) };
                default: return new LaunchDef { Name = "a snowy mountain", Height = 44f, Style = LaunchStyle.Snow, Body = C(0x55505A), Top = C(0xF4F8FB) };
            }
        }

        static SceneryDef Scenery(EraDef e)
        {
            var g = e.Ground; var cloud = Mix(e.SkyBottom, Color.white, 0.6f);
            return new SceneryDef()
                .Add(PieceKind.Mountain, 55, 80, 26, Anchor.Bottom, Mix(g, Color.gray, 0.4f), 1.1f, 1.8f, -3f, 0f)
                .Add(PieceKind.Hill, 20, 40, 18, Anchor.Bottom, Mix(g, e.Accent, 0.3f), 0.8f, 1.4f, -1f, 1f)
                .Add(PieceKind.Cloud, 25, 70, 22, Anchor.Sky, cloud, 0.8f, 1.6f)
                .Add(PieceKind.Bump, 0, 0, 5, Anchor.Floor, Mix(g, Color.white, 0.12f), 0.6f, 1.4f);
        }

        /// <summary>Feathered caveman: arms (pivots "wingL"/"wingR") covered in feathers, laid flat in a flying pose.</summary>
        static Transform BuildPlayer(EraDef e)
        {
            Prim.Era = 0;
            var root = new GameObject("Player").transform;
            var skin = new Color(0.85f, 0.6f, 0.4f); var hair = new Color(0.12f, 0.08f, 0.05f);
            // built upright, then laid flat in a superman-style flying pose (head forward, legs trailing)
            var pose = Pivot(root, "pose", Zero); pose.localEulerAngles = new Vector3(0, 0, -84f);
            PartT(pose, Cube, Zero, new Vector3(0.7f, 1f, 0.5f), "skin", skin);
            PartT(pose, Cube, new Vector3(0, -0.45f, 0), new Vector3(0.75f, 0.35f, 0.55f), "hide", new Color(0.45f, 0.3f, 0.15f));
            // head on its own pivot, counter-rotated against the body lean so the face looks straight ahead
            var head = Pivot(pose, "head", new Vector3(0.05f, 0.85f, 0)); head.localEulerAngles = new Vector3(0, 0, 84f);
            PartT(head, Sph, Zero, Vector3.one * 0.6f, "skin", skin);
            PartT(head, Cube, new Vector3(0, 0.2f, 0), new Vector3(0.62f, 0.2f, 0.62f), "hide", hair);
            PartT(head, Cube, new Vector3(-0.14f, 0f, 0), new Vector3(0.28f, 0.45f, 0.56f), "hide", hair);
            Part(head, Sph, new Vector3(0.25f, 0.07f, 0.15f), Vector3.one * 0.11f, new Color(0.08f, 0.05f, 0.03f));
            Part(head, Sph, new Vector3(0.25f, 0.07f, -0.15f), Vector3.one * 0.11f, new Color(0.08f, 0.05f, 0.03f));
            Part(head, Cube, new Vector3(0.3f, -0.04f, 0), new Vector3(0.12f, 0.1f, 0.09f), skin * 0.85f);
            Part(head, Cube, new Vector3(0.24f, 0.15f, 0), new Vector3(0.1f, 0.05f, 0.4f), hair);
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Pivot(pose, side < 0 ? "legL" : "legR", new Vector3(-0.1f, -0.6f, -side * 0.1f));      // hinged at the hip
                PartT(leg, Cube, new Vector3(0, -0.4f, 0), new Vector3(0.22f, 0.8f, 0.22f), "skin", skin);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Pivot(pose, side < 0 ? "wingL" : "wingR", new Vector3(0, 0.35f, side * 0.3f));
                PartT(arm, Cube, new Vector3(0, 0, side * 0.9f), new Vector3(0.2f, 0.2f, 1.8f), "skin", skin);
                for (int i = 0; i < 6; i++)
                {
                    var fc = i % 2 == 0 ? Color.white : e.Accent;
                    PartT(arm, Cube, new Vector3(0, -0.35f, side * (0.3f + i * 0.28f)), new Vector3(0.05f, 0.9f, 0.24f), "feather", fc, new Vector3(-side * 12f, 0, 0));
                }
            }
            return root;
        }

        static Transform BuildBoss()
        {
            Prim.Era = 0;
            var root = new GameObject("Boss").transform; var m = Pivot(root, "model", Zero);
            var dark = new Color(0.15f, 0.2f, 0.45f); var gold = new Color(1f, 0.8f, 0.2f); var red = new Color(0.9f, 0.25f, 0.2f);
            PartT(m, Sph, Zero, new Vector3(5f, 3.2f, 2.8f), "plumage", dark);
            PartT(m, Sph, new Vector3(-2.8f, 1.2f, 0), Vector3.one * 2f, "plumage", dark);
            PartT(m, Cube, new Vector3(-4f, 1f, 0), new Vector3(1.8f, 0.5f, 0.6f), "bone", gold, new Vector3(0, 0, -15));
            PartT(m, Cube, new Vector3(-3.6f, 1.5f, 0), new Vector3(0.9f, 0.18f, 0.6f), "bone", gold, new Vector3(0, 0, 25));
            Part(m, Sph, new Vector3(-3.3f, 1.8f, 0.7f), Vector3.one * 0.4f, new Color(1f, 1f, 0.4f), default(Vector3), true);
            Part(m, Sph, new Vector3(-3.3f, 1.8f, -0.7f), Vector3.one * 0.4f, new Color(1f, 1f, 0.4f), default(Vector3), true);
            Part(m, Sph, Zero, new Vector3(1.4f, 1.4f, 3f), new Color(0.4f, 0.8f, 1f), default(Vector3), true, "core");
            for (int s = -1; s <= 1; s += 2)
            {
                var w = Pivot(m, s < 0 ? "wingL" : "wingR", new Vector3(0, 0.6f, s * 1.2f));
                for (int i = 0; i < 5; i++)
                    PartT(w, Cube, new Vector3(-0.4f + i * 0.35f, 0, s * (1.2f + i * 1.1f)), new Vector3(2.6f - i * 0.2f, 0.12f, 1.3f), "plumage", i % 2 == 0 ? red : gold, new Vector3(0, s * (8f + i * 4f), 0));
            }
            for (int i = 0; i < 4; i++)
                PartT(m, Cube, new Vector3(3f, -0.5f + i * 0.5f, 0), new Vector3(2.4f, 0.14f, 0.5f), "plumage", i % 2 == 0 ? red : gold, new Vector3(0, 0, (i - 1.5f) * 12f));
            return root;
        }
    }
}