using System;
using System.Collections.Generic;

namespace SkyAges.Core
{
    public interface IHasId { string Id { get; } }

    /// <summary>Id-keyed collection of definitions (enemies, bosses, upgrades...) that content modules fill in.</summary>
    public class Registry<T> where T : class, IHasId
    {
        readonly Dictionary<string, T> map = new Dictionary<string, T>();
        readonly List<T> list = new List<T>();

        public IReadOnlyList<T> All { get { return list; } }
        public int Count { get { return list.Count; } }

        public T Add(T item)
        {
            if (map.ContainsKey(item.Id)) throw new InvalidOperationException("Duplicate " + typeof(T).Name + " id: " + item.Id);
            map[item.Id] = item; list.Add(item); return item;
        }
        public T Get(string id)
        {
            T t; if (!map.TryGetValue(id, out t)) throw new KeyNotFoundException(typeof(T).Name + " not found: " + id); return t;
        }
        public bool TryGet(string id, out T item) { return map.TryGetValue(id, out item); }
        public void Clear() { map.Clear(); list.Clear(); }
    }
}