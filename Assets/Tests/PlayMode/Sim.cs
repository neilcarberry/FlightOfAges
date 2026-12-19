using System.Collections.Generic;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>Input you control from a test.</summary>
    public class ScriptedInput : IInputSource
    {
        public Vector2 MoveV; public bool Up, Flap, Jump, Fire, Dash, Bomb, Bank;
        public Vector2 Move { get { return MoveV; } }
        public bool UpHeld { get { return Up; } }
        public bool FlapPressed { get { return Flap; } }
        public bool JumpHeld { get { return Jump; } }
        public bool FireHeld { get { return Fire; } }
        public bool DashPressed { get { return Dash; } }
        public bool BombPressed { get { return Bomb; } }
        public bool BankPressed { get { return Bank; } }
        public void Update(float dt) { }
        public void ClearEdges() { Flap = Dash = Bomb = Bank = false; }
    }

    /// <summary>
    /// Test harness: builds a clean game world with a memory save and scripted input.
    /// Manual mode (default) only advances when you call Step(), so simulations are deterministic.
    /// </summary>
    public static class Sim
    {
        public const float Dt = 1f / 60f;
        public static ScriptedInput Input;
        public static MemoryStore Save;

        public static void Setup(bool manual = true)
        {
            TearDown();
            Random.InitState(12345);            // deterministic spawns, spreads and AI
            Services.Clear(); EventBus.Reset(); Rewards.Reset();
            Save = new MemoryStore(); Services.Register<ISaveStore>(Save);
            Input = new ScriptedInput(); Services.Register<IInputSource>(Input);
            Progress.Reload();
            ContentLoader.LoadAll();
            Arena.HalfW = 12.9f; Arena.HalfH = 7.3f; Arena.Scroll = 3f; Arena.HasGround = true;
            GameTime.Paused = false; GameTime.Frozen = false;
            var w = World.Create(); w.Manual = manual;
            Rewards.Init();
            Run.BeginLevel(ContentDb.Era(0), 0); Run.Score = 0;
        }

        public static void TearDown()
        {
            if (World.Instance != null) { World.Instance.Clear(); Object.DestroyImmediate(World.Instance.gameObject); }
            Time.timeScale = 1f; GameTime.Paused = true; GameTime.Frozen = false;
            Services.Clear(); EventBus.Reset(); Rewards.Reset();
        }

        /// <summary>Advance the simulation. One-frame inputs (flap/dash/bomb) fire on the first step only.</summary>
        public static void Step(float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 0; i < n; i++) { World.Instance.Step(Dt, Dt, Dt); if (i == 0) Input.ClearEdges(); }
        }
        public static void Frame() { World.Instance.Step(Dt, Dt, Dt); Input.ClearEdges(); }

        // ---- building blocks
        public static EraDef Era(int i) { return ContentDb.Era(i); }

        /// <summary>A bare combatant with just a hit circle and health.</summary>
        public static Entity Dummy(Team team, Vector2 pos, float hp = 10f, float radius = 0.5f)
        {
            var e = Entity.Create("dummy", team, pos); e.Radius = radius; e.Add<Health>().Init(hp); return e;
        }

        public static Entity Enemy(string id, Vector2 pos, float hp = 5f, float speed = 4f, int era = 0)
        {
            Prim.Era = era;
            return EnemyFactory.Spawn(ContentDb.Enemies.Get(id), ContentDb.Era(era), pos, hp, speed);
        }

        /// <summary>Buy upgrades for free, e.g. Own("e0_Shield", 1).</summary>
        public static void Own(string upgradeId, int level)
        {
            var def = ContentDb.Upgrades.Get(upgradeId);
            Progress.Shards = 100000000;
            for (int i = 0; i < level; i++) Progress.TryBuy(def);
        }

        /// <summary>Start the player in an era. `still` switches off movement so gravity/floor don't interfere.</summary>
        public static Entity Player(int era = 0, bool still = true, int level = 0)
        {
            Run.BeginLevel(ContentDb.Era(era), level);
            var p = PlayerFactory.Create(ContentDb.Era(era)); Run.Player = p;
            p.Get<Health>().Invuln = 0f;
            if (still) p.Get<FlightMotor>().enabled = false;
            return p;
        }

        public static List<Entity> Of(Team t, string kindPrefix)
        {
            var r = new List<Entity>(); foreach (var e in World.Instance.TeamList(t)) if (e.Alive && e.Kind.StartsWith(kindPrefix)) r.Add(e); return r;
        }

        /// <summary>Most bullets of a team alive at the same moment while stepping `seconds`.</summary>
        public static int PeakShots(Team t, float seconds)
        {
            int peak = 0, n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) { Frame(); peak = Mathf.Max(peak, Shots(t)); }
            return peak;
        }

        public static int Shots(Team t) { return Of(t, "shot").Count; }

        public static List<T> Events<T>() { var l = new List<T>(); EventBus.Subscribe<T>(l.Add); return l; }
    }
}