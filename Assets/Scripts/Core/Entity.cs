using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    public enum Team { Neutral, Player, Enemy }

    /// <summary>
    /// An Entity is just a handle: a position, a team, a visual and a list of components.
    /// All behaviour lives in <see cref="EntityComponent"/>s, ticked in order by the <see cref="World"/>.
    /// It is a plain C# object; its Unity side (a GameObject placed at <see cref="Pos"/> with the model as a child)
    /// lives in <see cref="View"/>. Gameplay uses a 2D plane (x = right, y = up).
    /// </summary>
    public class Entity
    {
        public Vector2 Pos, Vel;
        /// <summary>
        /// Distance along the view axis (0 = the play plane). Only the straight-ahead trench fight uses it: things far
        /// down the trench have a large Depth and only collide with things at about the same depth.
        /// </summary>
        public float Depth, DepthReach = 1f;
        public float Radius = 0.5f;
        /// <summary>If non-zero the entity collides as a box (bosses) instead of a circle.</summary>
        public Vector2 Half;
        public Team Team;
        public string Kind = "";
        /// <summary>The Unity side of this entity: its root GameObject.</summary>
        public EntityView View { get; private set; }
        /// <summary>The model, a child of <see cref="View"/>'s root. Null once despawned (the model may already belong to another entity).</summary>
        public Transform Visual { get; private set; }
        public bool Alive { get; private set; }
        /// <summary>Disabled entities are not ticked and are hidden (e.g. the player after dying).</summary>
        public bool Enabled { get { return enabled && View.Exists; } set { enabled = value; View.Active = value; } }
        bool enabled = true;        // mirrors the root's active state, so the hot loops never ask Unity

        internal readonly List<EntityComponent> Components = new List<EntityComponent>();
        internal Vector2 LastPos;

        Entity() { }

        public static Entity Create(string kind, Team team, Vector2 pos)
        {
            var e = new Entity { Kind = kind, Team = team, Pos = pos, LastPos = pos, Alive = true };
            e.View = new EntityView(e);
            World.Instance.Register(e);
            return e;
        }

        /// <summary>Attach the model. It becomes a child so rotating/scaling it never disturbs the entity itself.</summary>
        public void SetVisual(Transform visual)
        {
            Visual = visual;
            View.Attach(visual);
        }

        /// <summary>Attach the model at a uniform scale.</summary>
        public void SetVisual(Transform visual, float scale)
        {
            visual.localScale = Vector3.one * scale;
            SetVisual(visual);
        }

        /// <summary>Take a component off this entity again (e.g. an ability that only exists for one boss fight).</summary>
        public void Remove(EntityComponent c)
        {
            if (c == null) return;
            Components.Remove(c); c.Enabled = false;
        }

        public T Add<T>() where T : EntityComponent, new()
        {
            var c = new T();
            c.Bind(this);
            Components.Add(c);
            c.OnAdded();
            return c;
        }

        /// <summary>First component of this type (classes or interfaces), or null.</summary>
        public T Get<T>() where T : class
        {
            for (int i = 0; i < Components.Count; i++) { var t = Components[i] as T; if (t != null) return t; }
            return null;
        }

        public List<T> GetAll<T>() where T : class { var r = new List<T>(); GetAll(r); return r; }

        /// <summary>Every component of this type, into `results` (cleared first). No allocation: for code that runs every frame.</summary>
        public void GetAll<T>(List<T> results) where T : class
        {
            results.Clear();
            for (int i = 0; i < Components.Count; i++) { var t = Components[i] as T; if (t != null) results.Add(t); }
        }

        public void Despawn()
        {
            if (!Alive) return;
            Alive = false;
            for (int i = 0; i < Components.Count; i++) Components[i].OnDespawn();
            World.Instance.Unregister(this);
            View.Release();
            Visual = null;
        }

        public override string ToString() { return Kind + (Alive ? "" : " (despawned)"); }
    }
}
