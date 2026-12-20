using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyAges.Core
{
    /// <summary>Put this on a MonoBehaviour that holds only build-time settings (no state that changes in play), so models carrying it can be pooled.
    /// Built-in components other than meshes (trails, lines, lights, particles) always keep a model out of the pool.</summary>
    public interface IPoolSafe { }

    /// <summary>
    /// Reuses models (any GameObject tree) instead of building and destroying them. A pooled model remembers how it was
    /// built - every part's local position, rotation, scale and active state, and every renderer's material and switch -
    /// and is put back exactly so when it is handed out again, so animation (flapping wings, banking, pulsing) never
    /// leaks from one use to the next. It is only reused if it still has the parts it was built with, and only models
    /// whose scripts are all <see cref="IPoolSafe"/> are pooled at all; anything else is destroyed as usual.
    /// The pool belongs to the current <see cref="World"/>: it lives under <see cref="World.Anchor"/> and goes with it.
    /// </summary>
    public static class ModelPool
    {
        static World owner; static Transform shelf;
        static readonly Dictionary<string, Stack<PooledModel>> free = new Dictionary<string, Stack<PooledModel>>();
        static readonly HashSet<string> unpoolable = new HashSet<string>();

        /// <summary>Since this world began: models built, and models handed out again instead of built.</summary>
        public static int Built { get; private set; }
        public static int Reused { get; private set; }

        /// <summary>Models waiting on the shelf to be reused (all keys).</summary>
        public static int Idle { get { int n = 0; if (Ready()) foreach (var s in free.Values) n += s.Count; return n; } }

        /// <summary>A model for `key`: a reused one if one is free, otherwise `build()`. The same key must always build the same model.</summary>
        public static Transform Get(string key, Func<Transform> build)
        {
            if (!Ready()) return build();
            Stack<PooledModel> s;
            if (free.TryGetValue(key, out s))
                while (s.Count > 0)
                {
                    var m = s.Pop(); if (m == null) continue;
                    m.Restore();
                    m.transform.SetParent(null, false);
                    m.gameObject.SetActive(true);
                    Reused++;
                    return m.transform;
                }
            var t = build(); Built++;
            if (!unpoolable.Contains(key)) { if (PooledModel.CanPool(t)) t.gameObject.AddComponent<PooledModel>().Capture(key); else unpoolable.Add(key); }
            return t;
        }

        /// <summary>Hand a model back. False if it is not a pooled model (or no longer reusable): then destroy it yourself.</summary>
        public static bool Release(Transform t)
        {
            if (t == null || !Ready()) return false;
            if (t.parent == shelf) return true;            // already handed back: never shelve it twice
            var m = t.GetComponent<PooledModel>();
            if (m == null || !m.Intact()) return false;
            t.gameObject.SetActive(false);
            t.SetParent(shelf, false);
            Stack<PooledModel> s; if (!free.TryGetValue(m.Key, out s)) free[m.Key] = s = new Stack<PooledModel>();
            s.Push(m);
            return true;
        }

        static bool Ready()
        {
            var w = World.Instance;
            if (w == null || w.Anchor == null) return false;
            if (owner != w || shelf == null)
            {
                free.Clear(); unpoolable.Clear(); owner = w; Built = Reused = 0;
                shelf = new GameObject("ModelPool").transform; shelf.SetParent(w.Anchor, false); shelf.gameObject.SetActive(false);
            }
            return true;
        }
    }

    /// <summary>A model's as-built pose, kept on its root so <see cref="ModelPool"/> can reset it for reuse.</summary>
    public sealed class PooledModel : MonoBehaviour
    {
        public string Key { get; private set; }
        Transform[] parts; Vector3[] pos, scale; Quaternion[] rot; bool[] active;
        Renderer[] rends; Material[] mats; bool[] rendOn;

        /// <summary>
        /// Only plain meshes and IPoolSafe scripts can be reset by <see cref="Restore"/>. Anything else may carry state
        /// that survives reuse (a trail's old points, a light's flash, a particle system's live particles), so refuse it.
        /// </summary>
        internal static bool CanPool(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Component>(true))
            {
                if (c is Transform || c is MeshFilter || c is IPoolSafe) continue;
                if (c is MeshRenderer && c.GetType() == typeof(MeshRenderer)) continue;
                return false;
            }
            return true;
        }

        internal void Capture(string key)
        {
            Key = key;
            parts = GetComponentsInChildren<Transform>(true);
            pos = new Vector3[parts.Length]; scale = new Vector3[parts.Length]; rot = new Quaternion[parts.Length]; active = new bool[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                pos[i] = p.localPosition; rot[i] = p.localRotation; scale[i] = p.localScale; active[i] = p.gameObject.activeSelf;
            }
            rends = GetComponentsInChildren<Renderer>(true);
            mats = new Material[rends.Length]; rendOn = new bool[rends.Length];
            for (int i = 0; i < rends.Length; i++) { mats[i] = rends[i].sharedMaterial; rendOn[i] = rends[i].enabled; }
        }

        /// <summary>Still has exactly the parts it was built with (nothing added, nothing destroyed)?</summary>
        internal bool Intact()
        {
            for (int i = 0; i < parts.Length; i++) if (parts[i] == null) return false;
            return Count(transform) == parts.Length;
        }

        static int Count(Transform t) { int n = 1; for (int i = 0; i < t.childCount; i++) n += Count(t.GetChild(i)); return n; }

        internal void Restore()
        {
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                p.localPosition = pos[i]; p.localRotation = rot[i]; p.localScale = scale[i];
                if (i > 0 && p.gameObject.activeSelf != active[i]) p.gameObject.SetActive(active[i]);   // the root is switched on by Get
            }
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r.sharedMaterial != mats[i]) r.sharedMaterial = mats[i];
                if (r.enabled != rendOn[i]) r.enabled = rendOn[i];
            }
        }
    }
}
