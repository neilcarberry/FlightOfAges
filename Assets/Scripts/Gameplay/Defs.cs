using System;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    public enum FlightMode { Flap, Glide, Thrust }

    public class ShotStyle
    {
        public Color Color = Color.white; public float Size = 0.3f, Speed = 18f, Gravity; public bool Oval = true;
    }

    /// <summary>Everything that makes one era different. Content modules build these; nothing else hard-codes an era.</summary>
    public class EraDef : IHasId
    {
        public string Id { get; set; }
        public int Index;
        public string Name, Subtitle, Vehicle, Weapon, BossId;
        public FlightMode Flight;
        public Color SkyTop, SkyBottom, Ground, Accent, EnemyColor;
        public int Levels = 6;                       // the last level of every era is the boss fight
        public float ScrollSpeed = 5f, Gravity, FlapImpulse, LiftAccel, MoveSpeed, FireInterval;
        public bool HasGround = true;
        public int BaseShots = 1;
        public ShotStyle Shot = new ShotStyle();
        public Func<Transform> PlayerModel;
        public Func<Color, Transform> EnemyModel;
        public bool ProneFlapAxis;                   // arms hinge around local Y (the prone caveman)
        public float PlayerRadius = 0.8f;            // hit circle before ModelScale
        public SceneryDef Scenery;
        public string BossName { get { return ContentDb.Bosses.Get(BossId).Name; } }
    }

    // ------------------------------------------------------------------ enemies
    public class EnemyCtx
    {
        public EraDef Era; public float Speed, BaseHp; public Color Tint;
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

    public class BossDef : IHasId
    {
        public string Id { get; set; }
        public string Name;
        public Func<Transform> Model;
        public Vector2 Half = new Vector2(3.5f, 2f);
        public Color ShotColor = Color.red, WarnColor = Color.red;
        public Func<List<IBossPattern>> Patterns;
    }

    // ------------------------------------------------------------------ upgrades
    public class UpgradeCtx
    {
        public Entity Player; public PlayerStats Stats; public EraDef Era; public UpgradeDef Def;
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
    public enum PieceKind { Hill, Mountain, Tower, Cloud, Star, Bump, Planet }
    public enum Anchor { Bottom, Sky, Floor }

    public class LayerDef
    {
        public PieceKind Kind; public Anchor Anchor;
        public float ZMin, ZMax, Spacing, SMin = 1, SMax = 1, YMin, YMax;
        public Color Color; public bool Glow;
    }

    public class SceneryDef
    {
        public readonly List<LayerDef> Layers = new List<LayerDef>();
        public SceneryDef Add(PieceKind kind, float z0, float z1, float spacing, Anchor anchor, Color c, float s0 = 1, float s1 = 1, float y0 = 0, float y1 = 0, bool glow = false)
        {
            Layers.Add(new LayerDef { Kind = kind, ZMin = z0, ZMax = z1, Spacing = spacing, Anchor = anchor, Color = c, SMin = s0, SMax = s1, YMin = y0, YMax = y1, Glow = glow });
            return this;
        }
    }
}