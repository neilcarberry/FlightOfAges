using System;
using System.Collections.Generic;

namespace SkyAges.Core
{
    /// <summary>
    /// Tiny service locator. Bootstrap registers implementations once; everything else asks for an interface,
    /// so (for example) the input source or save store can be swapped without touching gameplay code.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> map = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class { map[typeof(T)] = service; }
        public static T Get<T>() where T : class
        {
            object s; if (map.TryGetValue(typeof(T), out s)) return (T)s;
            throw new InvalidOperationException("Service not registered: " + typeof(T).Name);
        }
        public static bool TryGet<T>(out T service) where T : class
        {
            object s; bool ok = map.TryGetValue(typeof(T), out s); service = ok ? (T)s : null; return ok;
        }
        public static void Clear() { map.Clear(); }
    }
}