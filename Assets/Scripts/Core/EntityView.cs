using System.Collections;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// The Unity side of an <see cref="Entity"/>: an empty root GameObject that follows the entity's position, with the
    /// model attached as a child. This is the only place an entity touches GameObjects, so the entity and its
    /// components stay plain C#.
    /// </summary>
    public sealed class EntityView
    {
        readonly GameObject go;
        readonly EntityHost host;

        internal EntityView(Entity e)
        {
            go = new GameObject(e.Kind);
            host = go.AddComponent<EntityHost>(); host.Entity = e;
            Place(e.Pos, e.Depth);
        }

        /// <summary>The root transform. Child objects added here move, hide and despawn with the entity.</summary>
        public Transform Root { get { return go.transform; } }

        /// <summary>False once the GameObject has been destroyed (despawned, or torn down with the scene).</summary>
        public bool Exists { get { return go != null; } }

        public bool Active
        {
            get { return go != null && go.activeSelf; }
            set { if (go != null) go.SetActive(value); }
        }

        internal void Attach(Transform visual)
        {
            visual.SetParent(go.transform, false);
            visual.localPosition = Vector3.zero;
        }

        internal void Place(Vector2 pos, float depth)
        {
            if (go != null) go.transform.position = new Vector3(pos.x, pos.y, depth);
        }

        /// <summary>
        /// Run a Unity coroutine on this entity. Like a MonoBehaviour's, it pauses while the entity is disabled and
        /// stops when it despawns.
        /// </summary>
        public Coroutine StartCoroutine(IEnumerator routine) { return host.StartCoroutine(routine); }
        public void StopCoroutine(Coroutine c) { if (c != null && host != null) host.StopCoroutine(c); }
        public void StopAllCoroutines() { if (host != null) host.StopAllCoroutines(); }

        internal void Destroy() { if (go != null) Object.Destroy(go); }
    }

    /// <summary>Sits on an entity's root GameObject: hosts its coroutines and links back to it (handy when debugging).</summary>
    public sealed class EntityHost : MonoBehaviour
    {
        public Entity Entity { get; internal set; }
    }
}
