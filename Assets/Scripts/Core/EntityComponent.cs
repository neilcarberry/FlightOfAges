using System.Collections;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// Base class for everything an entity can do. Override Tick for per-frame behaviour.
    /// A plain C# object, not a MonoBehaviour: the World creates and ticks components (so pausing and ordering are central).
    /// </summary>
    public abstract class EntityComponent
    {
        public Entity E { get; private set; }
        /// <summary>Switched-off components are skipped by the World (e.g. a test holding the player still).</summary>
        public bool Enabled = true;
        internal bool Started;
        internal void Bind(Entity e) { E = e; }

        /// <summary>Called as soon as the component is added, before its creator configures it.</summary>
        public virtual void OnAdded() { }
        /// <summary>Called once, just before the first Tick (after the creator has finished configuring fields).</summary>
        public virtual void OnStart() { }
        public virtual void Tick(float dt) { }
        public virtual void OnDespawn() { }
        /// <summary>Cosmetic components (debris) keep running when gameplay is paused.</summary>
        public virtual bool RunsWhilePaused { get { return false; } }

        /// <summary>Run a Unity coroutine on the entity (see <see cref="EntityView.StartCoroutine"/>).</summary>
        public Coroutine StartCoroutine(IEnumerator routine) { return E.View.StartCoroutine(routine); }
        public void StopCoroutine(Coroutine c) { E.View.StopCoroutine(c); }
        /// <summary>Stop every coroutine running on this component's entity.</summary>
        public void StopAllCoroutines() { E.View.StopAllCoroutines(); }
    }
}
