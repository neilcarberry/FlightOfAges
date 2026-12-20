using System;
using System.Collections;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    public enum FlightMode { Flap, Glide, Thrust }

    public class ShotStyle
    {
        public Color Color = Color.white; public float Size = 0.3f, Speed = 18f, Gravity; public bool Oval = true;
        /// <summary>Optional model for each shot (given the size), e.g. a thrown stone. Left out = a glowing pellet.</summary>
        public Func<float, Transform> Model;
        public Transform MakeVisual(float size) { return Model != null ? Model(size) : null; }
    }

    /// <summary>Everything that makes one era different. Content modules build these; nothing else hard-codes an era.</summary>
    public class EraDef : IHasId
    {
        public string Id { get; set; }
        public int Index;
        public string Name, Subtitle, Vehicle, Weapon, BossId;
        public FlightMode Flight;
        public Color SkyTop, SkyBottom, Ground, Accent, EnemyColor;
        public int Levels = 4;                       // the last level of every era is the boss fight
        public float ScrollSpeed = 5f, Gravity, FlapImpulse, LiftAccel, MoveSpeed, FireInterval;
        public bool HasGround = true;
        public int BaseShots = 1;
        public ShotStyle Shot = new ShotStyle();
        public Func<Transform> PlayerModel;
        public Func<Color, Transform> EnemyModel;
        /// <summary>Optional: a model per enemy type (its id, e.g. "dive"), so an era can field different species. Falls back to EnemyModel.</summary>
        public Func<string, Color, Transform> EnemyModelFor;
        public bool ProneFlapAxis;                   // arms hinge around local Y (the prone caveman)
        public float PlayerRadius = 0.8f;            // hit circle before ModelScale
        public SceneryDef Scenery;
        /// <summary>Optional opening scene for a level: the player is launched from a height. Null = the level just starts.</summary>
        public Func<int, LaunchDef> Launch;
        /// <summary>Optional modern look (painted sky, haze, post-processing). Null = the simple look.</summary>
        public LookDef Look;
        public string BossName { get { return ContentDb.Bosses.Get(BossId).Name; } }
    }

    // ------------------------------------------------------------------ enemies
    public class EnemyCtx
    {
        public EraDef Era; public float Speed; public Color Tint;
    }

    public class WaveCtx
    {
        public int Tier; public float X, Y, Lo, Hi;
    }

    /// <summary>
    /// An enemy type: how big/tough it is, which components make up its behaviour, and how it appears in waves.
    /// Compose is a recipe - add movement, guns, death effects to the entity.
    /// </summary>
    public class EnemyDef : IHasId
    {
        public string Id { get; set; }
        public string Name;
        public float Size = 1f, HpMul = 1f; public int Score = 100;
        public Func<Color, Color> TintFn;
        public Action<Entity, EnemyCtx> Compose;
        // wave info
        public int MinTier, Weight = 2;
        public Func<WaveCtx, IEnumerable<Vector2>> Formation;
    }

    // ------------------------------------------------------------------ bosses
    public interface IBossPattern
    {
        System.Collections.IEnumerator Run(BossBrain boss, int phase);
    }

    /// <summary>Optional: an attack that must not run right now (it would combine with another into something undodgeable).
    /// The fight puts it off and uses the next attack instead; it comes back as soon as it can run.</summary>
    public interface IConditionalPattern { bool CanRun(BossBrain boss); }

    /// <summary>
    /// How a boss fight plays out: the side-on duel (default), a top-down orbit, a trench chase... A stage owns the
    /// fight loop, the arena rules while the boss is alive, and cleaning up after itself.
    /// </summary>
    /// <summary>Optional: a stage that stages its own death scene (the boss crashes, sinks...) before the arena is restored.</summary>
    public interface IDyingStage { IEnumerator Dying(BossBrain b); }

    public interface IBossStage
    {
        System.Collections.IEnumerator Fight(BossBrain boss);   // the whole fight, from entrance to death
        void Tick(BossBrain boss, float dt);                    // idle behaviour every frame while alive
        void Exit(BossBrain boss);                              // restore arena rules and remove any decor (idempotent)
    }

    public class BossDef : IHasId
    {
        public string Id { get; set; }
        public string Name;
        public Func<Transform> Model;
        public Vector2 Half = new Vector2(3.5f, 2f);
        public Color ShotColor = Color.red, WarnColor = Color.red;
        public Func<List<IBossPattern>> Patterns;
        /// <summary>Fight style. Left out = the classic side-on duel.</summary>
        public Func<IBossStage> Stage;
        /// <summary>Seconds of ordinary waves before the boss appears on this boss level.</summary>
        public float LeadTime = 9f;
    }

    // ------------------------------------------------------------------ upgrades
    public class UpgradeCtx
    {
        public Entity Player; public PlayerStats Stats; public UpgradeDef Def;
    }

    /// <summary>Reusable effect (e.g. "extra projectile"). Era upgrades are themed wrappers around these.</summary>
    public class Mechanic
    {
        public string Id, Effect; public int Max, BaseCost; public float Growth; public bool Passive;
        public Action<UpgradeCtx, int> Apply;
    }

    public class UpgradeDef : IHasId
    {
        public string Id { get; set; }
        public string Name, Desc; public Mechanic Mech;
        public int EraIndex = -1;                    // -1 = general (works in every era)
        public int Max { get { return Mech.Max; } }
        public int BaseCost;
        public float Growth { get { return Mech.Growth; } }
        public bool General { get { return EraIndex < 0; } }
        public bool Passive { get { return General || Mech.Passive; } }
    }

    // ------------------------------------------------------------------ scenery
    public enum PieceKind { Hill, Mountain, Tower, Cloud, Star, Bump, Planet,
        // painted (modern look) pieces: procedural meshes with baked gradients, drawn with the SkyAges/Scenery shader
        Ridge, Volcano, HillRow, Tree, Fern, CloudSoft, Ground, Birds }
    public enum Anchor { Bottom, Sky, Floor }

    public class LayerDef
    {
        public PieceKind Kind; public Anchor Anchor;
        public float ZMin, ZMax, Spacing, SMin = 1, SMax = 1, YMin, YMax;
        public Color Color; public bool Glow;
        /// <summary>Secondary colour for painted pieces (snow, shadow side, soil...).</summary>
        public Color Color2 = Color.white;
        /// <summary>Tiles placed edge to edge at exactly Spacing, unscaled (seamless ground).</summary>
        public bool Exact;
    }

    public enum LaunchStyle { Rock, Grass, Stone, Snow }

    /// <summary>Where a level begins: a high place to leap from. `Height` is how far you fall before levelling out.</summary>
    public class LaunchDef
    {
        public string Name; public float Height; public LaunchStyle Style; public Color Body, Top;
    }

    public class SceneryDef
    {
        public readonly List<LayerDef> Layers = new List<LayerDef>();
        public SceneryDef Add(PieceKind kind, float z0, float z1, float spacing, Anchor anchor, Color c, float s0 = 1, float s1 = 1, float y0 = 0, float y1 = 0, bool glow = false)
        {
            Layers.Add(new LayerDef { Kind = kind, ZMin = z0, ZMax = z1, Spacing = spacing, Anchor = anchor, Color = c, SMin = s0, SMax = s1, YMin = y0, YMax = y1, Glow = glow });
            return this;
        }
        /// <summary>A painted layer with a second colour.</summary>
        public SceneryDef Paint(PieceKind kind, float z0, float z1, float spacing, Anchor anchor, Color c, Color c2, float s0 = 1, float s1 = 1, float y0 = 0, float y1 = 0, bool exact = false)
        {
            Layers.Add(new LayerDef { Kind = kind, ZMin = z0, ZMax = z1, Spacing = spacing, Anchor = anchor, Color = c, Color2 = c2, SMin = s0, SMax = s1, YMin = y0, YMax = y1, Exact = exact });
            return this;
        }
    }

    /// <summary>
    /// The "modern" look of an era: painted sky with a sun, atmospheric haze, rim + fill lighting and post-processing
    /// (bloom, colour grading, vignette, depth of field on the far background). Eras without one keep the simple look.
    /// </summary>
    public class LookDef
    {
        public Color SkyTop, SkyMid, Horizon, SunColor = new Color(1f, 0.85f, 0.55f), Haze;
        public Vector2 SunViewport = new Vector2(0.76f, 0.7f); public float SunSize = 2.6f;
        public float HazeStart = 12f, HazeEnd = 150f, HazeAmount = 0.85f;
        public Color AmbientSky = new Color(0.55f, 0.62f, 0.75f), AmbientEquator = new Color(0.6f, 0.52f, 0.45f), AmbientGround = new Color(0.25f, 0.2f, 0.15f);
        public Color SunLight = new Color(1f, 0.82f, 0.55f), FillLight = new Color(0.6f, 0.7f, 0.95f);
        public float SunIntensity = 1.6f, FillIntensity = 0.7f;
        public float Bloom = 0.8f, BloomThreshold = 0.95f, Vignette = 0.25f, Saturation = 10f, Contrast = 12f, Exposure = 0f;
        public Color ColorFilter = Color.white;
        public float DofStart = 60f, DofEnd = 160f, DofRadius = 1.1f;
        public bool Rays = true, Motes = true;
    }
}