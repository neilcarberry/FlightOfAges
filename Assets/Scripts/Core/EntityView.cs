using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// The Unity side of an <see cref="Entity"/>: an empty root GameObject that follows the entity's position, with the
    /// model attached as a child. This is the only place an entity touches GameObjects, so the entity and its
    /// components stay plain C#.
    /// Roots are pooled: when an entity despawns its model goes back to <see cref="ModelPool"/> (if it came from there),
    /// anything else hung on it is destroyed, and the empty root waits for the next entity.
    /// </summary>
    public sealed class EntityView
    {
        GameObject go;              // null once released: a stale view can never move or hide the root's next owner
        Transform tr;               // go.transform, cached (asking for it is a call into Unity)
        readonly Entity entity;
        EntityHost host;            // only made when the entity first runs a coroutine (most never do)

        internal EntityView(Entity e)
        {
            entity = e;
            if (!RootPool.Take(e.Kind, out go, out host)) go = new GameObject(e.Kind);
            tr = go.transform;
            if (host != null) host.Entity = e;
            Place(e.Pos, e.Depth);
        }

        /// <summary>The root transform (null once despawned). Child objects added here move, hide and despawn with the entity.</summary>
        public Transform Root { get { return go != null ? tr : null; } }

        /// <summary>False once the entity has despawned (or Unity destroyed its GameObject with the scene).</summary>
        public bool Exists { get { return go != null; } }

        public bool Active
        {
            get { return go != null && go.activeSelf; }
            set { if (go != null) go.SetActive(value); }
        }

        internal void Attach(Transform visual)
        {
            visual.SetParent(tr, false);
            visual.localPosition = Vector3.zero;
        }

        internal void Place(Vector2 pos, float depth)
        {
            if (go != null) tr.position = new Vector3(pos.x, pos.y, depth);
        }

        /// <summary>
        /// Run a Unity coroutine on this entity. Like a MonoBehaviour's, it pauses while the entity is disabled and
        /// stops when it despawns.
        /// </summary>
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            if (go == null) return null;            // despawned: never start work on a root that may have a new owner
            if (host == null) { host = go.AddComponent<EntityHost>(); host.Entity = entity; }
            return host.StartCoroutine(routine);
        }
        public void StopCoroutine(Coroutine c) { if (c != null && host != null) host.StopCoroutine(c); }
        public void StopAllCoroutines() { if (host != null) host.StopAllCoroutines(); }

        /// <summary>The entity has despawned: hand back the model and the root.</summary>
        internal void Release()
        {
            if (go == null) return;
            if (host != null) { host.StopAllCoroutines(); host.Entity = null; }
            var root = tr;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                if (ModelPool.Release(child)) continue;
                child.gameObject.SetActive(false);          // out of sight at once; destroyed at the end of the frame
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }
            if (!RootPool.Put(go, host)) Object.Destroy(go);
            go = null; tr = null; host = null;
        }

        /// <summary>Empty entity roots waiting for reuse, kept switched off under the current world's anchor.</summary>
        static class RootPool
        {
            struct Root { public GameObject Go; public EntityHost Host; }
            static World owner; static Transform shelf;
            static readonly Stack<Root> free = new Stack<Root>();

            static bool Ready()
            {
                var w = World.Instance;
                if (w == null || w.Anchor == null) return false;
                if (owner != w || shelf == null)
                {
                    free.Clear(); owner = w;
                    shelf = new GameObject("EntityPool").transform; shelf.SetParent(w.Anchor, false);
                }
                return true;
            }

            public static bool Take(string name, out GameObject go, out EntityHost host)
            {
                go = null; host = null;
                if (!Ready()) return false;
                while (free.Count > 0)
                {
                    var r = free.Pop(); if (r.Go == null) continue;
                    go = r.Go; host = r.Host != null ? r.Host : null;
                    var t = go.transform;
                    t.SetParent(null, false); t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                    go.name = name; go.SetActive(true);
                    return true;
                }
                return false;
            }

            public static bool Put(GameObject go, EntityHost host)
            {
                if (!Ready()) return false;
                go.SetActive(false);
                go.transform.SetParent(shelf, false);
                free.Push(new Root { Go = go, Host = host });
                return true;
            }
        }
    }

    /// <summary>Added to an entity's root GameObject when it first runs a coroutine: hosts them and links back to the entity.</summary>
    public sealed class EntityHost : MonoBehaviour
    {
        public Entity Entity { get; internal set; }
    }
}
