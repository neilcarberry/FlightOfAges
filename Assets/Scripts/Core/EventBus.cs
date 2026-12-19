using System;
using System.Collections.Generic;

namespace SkyAges.Core
{
    /// <summary>
    /// Typed publish/subscribe. Systems talk through events instead of referencing each other:
    ///   EventBus.Subscribe&lt;EntityKilled&gt;(OnKilled);   EventBus.Publish(new EntityKilled(...));
    /// Any struct/class works as an event. Adding a feature (achievements, audio, analytics) is just a new subscriber.
    /// </summary>
    public static class EventBus
    {
        static readonly List<Action> resets = new List<Action>();

        static class Box<T> { public static Action<T> Handlers; static Box() { resets.Add(() => Handlers = null); } }

        public static void Subscribe<T>(Action<T> handler) { Box<T>.Handlers += handler; }
        public static void Unsubscribe<T>(Action<T> handler) { Box<T>.Handlers -= handler; }
        public static void Publish<T>(T evt) { var h = Box<T>.Handlers; if (h != null) h(evt); }

        /// <summary>Drop every subscriber (used when restarting the game without a domain reload).</summary>
        public static void Reset() { foreach (var r in resets) r(); }
    }
}