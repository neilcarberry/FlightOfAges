using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// Owns every entity and system and ticks them in a fixed order each frame:
    ///   1. every entity's components (in the order they were added)   2. every system   3. sync transforms.
    /// Removal from the entity and team lists is deferred to the end of the frame, so loops over team lists are safe as
    /// long as they use index loops and skip entities where Alive is false. Removing a component mid-tick is safe too.
    /// </summary>
    public class World
    {
        public static World Instance { get; private set; }
        WorldDriver driver;

        readonly List<Entity> all = new List<Entity>();
        readonly List<Entity> snapshot = new List<Entity>();        // what Step ticks this frame
        readonly List<Entity> clearing = new List<Entity>();        // Clear's own copy, so a Clear during a Step never rewrites Step's list
        readonly List<Entity> dead = new List<Entity>();
        readonly List<Entity>[] teams = { new List<Entity>(), new List<Entity>(), new List<Entity>() };
        readonly List<ISystem> systems = new List<ISystem>();

        /// <summary>Make the world and the GameObject that ticks it every frame (unless <see cref="Manual"/>).</summary>
        public static World Create()
        {
            Instance = new World();
            Instance.driver = new GameObject("World").AddComponent<WorldDriver>();
            Instance.driver.World = Instance;
            return Instance;
        }

        /// <summary>Despawn everything and remove the world (test teardown, shutdown).</summary>
        public static void Shutdown()
        {
            if (Instance == null) return;
            // If Unity already destroyed the driver (scene torn down), its entities' objects are gone too: just drop it.
            if (Instance.driver != null) { Instance.Clear(); Object.DestroyImmediate(Instance.driver.gameObject); }
            Instance = null;
        }

        /// <summary>Raised at the end of <see cref="Clear"/>, so pooled effects that are not entities can clear too.</summary>
        public event System.Action Cleared;

        /// <summary>A transform that lives as long as the world: parent world-lifetime objects (pools) here.</summary>
        public Transform Anchor { get { return driver != null ? driver.transform : null; } }

        public List<Entity> TeamList(Team t) { return teams[(int)t]; }
        public int EntityCount { get { return all.Count; } }
        /// <summary>Steps taken so far.</summary>
        public int Frame { get; private set; }

        public void AddSystem(ISystem s) { systems.Add(s); }
        public void RemoveSystem(ISystem s) { systems.Remove(s); }

        internal void Register(Entity e) { all.Add(e); teams[(int)e.Team].Add(e); }
        internal void Unregister(Entity e) { dead.Add(e); }
        static readonly System.Predicate<Entity> IsDead = e => !e.Alive;

        /// <summary>Despawn every entity (systems stay).</summary>
        public void Clear()
        {
            clearing.Clear(); clearing.AddRange(all);
            foreach (var e in clearing) if (e.Alive) e.Despawn();
            clearing.Clear();
            Flush();
            if (Cleared != null) Cleared();
        }

        void Flush()
        {
            if (dead.Count == 0) return;
            // one pass per list (order kept) rather than a linear search for every entity that died this frame
            all.RemoveAll(IsDead);
            for (int t = 0; t < teams.Length; t++) teams[t].RemoveAll(IsDead);
            dead.Clear();
        }

        /// <summary>When true the world only advances when Step() is called (deterministic tests).</summary>
        public bool Manual;

        /// <summary>One simulation step. <see cref="WorldDriver"/> calls this every frame; tests call it directly with a fixed dt.</summary>
        public void Step(float dt, float cosmetic, float frame)
        {
            Frame++;

            snapshot.Clear(); snapshot.AddRange(all);
            for (int i = 0; i < snapshot.Count; i++)
            {
                var e = snapshot[i];
                if (!e.Alive || !e.Enabled) continue;
                var comps = e.Components;
                for (int c = 0; c < comps.Count && e.Alive; c++)
                {
                    var comp = comps[c];
                    if (!comp.Enabled) continue;
                    float d = comp.RunsWhilePaused ? cosmetic : dt;
                    if (d <= 0f) continue;
                    if (!comp.Started) { comp.Started = true; comp.OnStart(); }
                    comp.Tick(d);
                    // a component removed during that tick (this one or an earlier one) shifts the list: find our place again
                    if (c >= comps.Count || comps[c] != comp) { int at = comps.IndexOf(comp); c = at >= 0 ? at : c - 1; }
                }
            }
            for (int i = 0; i < systems.Count; i++)
            {
                var s = systems[i];
                float d = s.RunsWhilePaused ? cosmetic : dt;
                if (d > 0f) s.Tick(d);
            }
            Flush();

            // sync transforms and derive velocity (used for banking/tilt)
            frame = Mathf.Max(frame, 0.0001f);
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                e.Vel = (e.Pos - e.LastPos) / frame; e.LastPos = e.Pos;
                e.View.Place(e.Pos, e.Depth);
            }
        }
    }

    /// <summary>Ticks the <see cref="World"/> once per Unity frame, using the game clock.</summary>
    public sealed class WorldDriver : MonoBehaviour
    {
        public World World { get; internal set; }
        void Update() { if (World != null && !World.Manual) World.Step(GameTime.Delta, GameTime.CosmeticDelta, Time.deltaTime); }
    }
}
