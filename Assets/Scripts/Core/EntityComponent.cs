using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>
    /// Base class for everything an entity can do. Override Tick for per-frame behaviour.
    /// Components never use Unity's Update(); the World ticks them (so pausing and ordering are central).
    /// </summary>
    public abstract class EntityComponent : MonoBehaviour
    {
        public Entity E { get; private set; }
        internal bool Started;
        internal void Bind(Entity e) { E = e; }

        /// <summary>Called once, just before the first Tick (after the creator has finished configuring fields).</summary>
        public virtual void OnStart() { }
        public virtual void Tick(float dt) { }
        public virtual void OnDespawn() { }
        /// <summary>Cosmetic components (debris) keep running when gameplay is paused.</summary>
        public virtual bool RunsWhilePaused { get { return false; } }
    }
}