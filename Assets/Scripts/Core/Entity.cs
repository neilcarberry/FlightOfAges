using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    public enum Team { Neutral, Player, Enemy }

    /// <summary>
    /// An Entity is just a handle: a position, a team, a visual and a list of components.
    /// All behaviour lives in <see cref="EntityComponent"/>s, ticked in order by the <see cref="World"/>.
    /// Gameplay uses a 2D plane (x = right, y = up); the transform is synced from <see cref="Pos"/> each frame.
    /// </summary>
    public class Entity : MonoBehaviour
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
        public Transform Visual { get; private set; }
        public bool Alive { get; private set; }
        /// <summary>Disabled entities are not ticked and are hidden (e.g. the player after dying).</summary>
        public bool Enabled { get { return gameObject.activeSelf; } set { gameObject.SetActive(value); } }

        internal readonly List<EntityComponent> Components = new List<EntityComponent>();
        internal Vector2 LastPos;

        public static Entity Create(string kind, Team team, Vector2 pos)
        {
            var go = new GameObject(kind);
            var e = go.AddComponent<Entity>();
            e.Kind = kind; e.Team = team; e.Pos = pos; e.LastPos = pos; e.Alive = true;
            go.transform.position = new Vector3(pos.x, pos.y, 0);
            World.Instance.Register(e);
            return e;
        }

        /// <summary>Attach the model. It becomes a child so rotating/scaling it never disturbs the entity itself.</summary>
        public void SetVisual(Transform visual)
        {
            Visual = visual;
            visual.SetParent(transform, false);
            visual.localPosition = Vector3.zero;
        }

        /// <summary>Take a component off this entity again (e.g. an ability that only exists for one boss fight).</summary>
        public void Remove(EntityComponent c)
        {
            if (c == null) return;
            Components.Remove(c); Destroy(c);
        }

        public T Add<T>() where T : EntityComponent
        {
            var c = gameObject.AddComponent<T>();
            c.Bind(this);
            Components.Add(c);
            return c;
        }

        /// <summary>First component of this type (classes or interfaces), or null.</summary>
        public T Get<T>() where T : class
        {
            for (int i = 0; i < Components.Count; i++) { var t = Components[i] as T; if (t != null) return t; }
            return null;
        }

        public List<T> GetAll<T>() where T : class
        {
            var r = new List<T>();
            for (int i = 0; i < Components.Count; i++) { var t = Components[i] as T; if (t != null) r.Add(t); }
            return r;
        }

        public void Despawn()
        {
            if (!Alive) return;
            Alive = false;
            for (int i = 0; i < Components.Count; i++) if (Components[i] != null) Components[i].OnDespawn();
            World.Instance.Unregister(this);
            Destroy(gameObject);
        }
    }

}