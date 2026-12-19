using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// Owns every entity and system and ticks them in a fixed order each frame:
    ///   1. every entity's components (in the order they were added)   2. every system   3. sync transforms.
    /// Removal is deferred to the end of the frame, so loops over team lists are safe as long as they use
    /// index loops and skip entities where Alive is false.
    /// </summary>
    public class World : MonoBehaviour
    {
        public static World Instance { get; private set; }

        readonly List<Entity> all = new List<Entity>();
        readonly List<Entity> snapshot = new List<Entity>();
        readonly List<Entity> dead = new List<Entity>();
        readonly List<Entity>[] teams = { new List<Entity>(), new List<Entity>(), new List<Entity>() };
        readonly List<ISystem> systems = new List<ISystem>();

        public static World Create()
        {
            var go = new GameObject("World");
            Instance = go.AddComponent<World>();
            return Instance;
        }

        public List<Entity> TeamList(Team t) { return teams[(int)t]; }
        public int EntityCount { get { return all.Count; } }

        public void AddSystem(ISystem s) { systems.Add(s); }
        public void RemoveSystem(ISystem s) { systems.Remove(s); }

        internal void Register(Entity e) { all.Add(e); teams[(int)e.Team].Add(e); }
        internal void Unregister(Entity e) { dead.Add(e); }

        /// <summary>Despawn everything (optionally keeping entities the predicate accepts).</summary>
        public void Clear()
        {
            snapshot.Clear(); snapshot.AddRange(all);
            foreach (var e in snapshot) if (e != null && e.Alive) e.Despawn();
            Flush();
        }

        void Flush()
        {
            if (dead.Count == 0) return;
            foreach (var e in dead) { all.Remove(e); teams[(int)e.Team].Remove(e); }
            dead.Clear();
        }

        /// <summary>When true the world only advances when Step() is called (deterministic tests).</summary>
        public bool Manual;

        void Update() { if (!Manual) Step(GameTime.Delta, GameTime.CosmeticDelta, Time.deltaTime); }

        /// <summary>One simulation step. Update() calls this every frame; tests call it directly with a fixed dt.</summary>
        public void Step(float dt, float cosmetic, float frame)
        {

            snapshot.Clear(); snapshot.AddRange(all);
            for (int i = 0; i < snapshot.Count; i++)
            {
                var e = snapshot[i];
                if (e == null || !e.Alive || !e.Enabled) continue;
                var comps = e.Components;
                for (int c = 0; c < comps.Count && e.Alive; c++)
                {
                    var comp = comps[c];
                    if (comp == null || !comp.enabled) continue;
                    float d = comp.RunsWhilePaused ? cosmetic : dt;
                    if (d <= 0f) continue;
                    if (!comp.Started) { comp.Started = true; comp.OnStart(); }
                    comp.Tick(d);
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
                if (e == null) continue;
                e.Vel = (e.Pos - e.LastPos) / frame; e.LastPos = e.Pos;
                e.transform.position = new Vector3(e.Pos.x, e.Pos.y, e.Depth);
            }
        }
    }
}