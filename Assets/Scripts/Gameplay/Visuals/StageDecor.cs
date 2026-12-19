using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>The glowing lane markers of the top-down orbit fight: an inner and an outer ring around the arena.</summary>
    public class OrbitRing : MonoBehaviour
    {
        public static OrbitRing Build()
        {
            var go = new GameObject("OrbitRing"); var r = go.AddComponent<OrbitRing>();
            go.transform.position = new Vector3(Arena.OrbitCentre.x, Arena.OrbitCentre.y, 1.5f); go.transform.localScale = Vector3.zero;
            var c = Run.Era != null ? Run.Era.Accent : Color.cyan; c = Color.Lerp(c, new Color(0.3f, 0.5f, 1f), 0.5f);
            foreach (float radius in new[] { Arena.OrbitMin - 0.35f, Arena.OrbitMax + 0.35f })
            {
                const int n = 72;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n, rad = a * Mathf.Deg2Rad;
                    Prim.Part(go.transform, Prim.Cube, new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0) * radius, new Vector3(0.12f, 0.5f, 0.05f), c * 0.8f, new Vector3(0, 0, a), true);
                }
            }
            return r;
        }

        public void Show(float k) { transform.localScale = Vector3.one * k; }
        void LateUpdate() { transform.Rotate(0, 0, 4f * GameTime.CosmeticDelta); }
    }

    /// <summary>
    /// The trench run seen from behind: four walls running away down the trench, lit strips along the corners and
    /// ribs that rush toward you for speed, plus the aiming reticle at the boss's distance.
    /// </summary>
    public class TrenchTunnel : MonoBehaviour
    {
        const int Segments = 22; const float SegLen = 8f, Near = -20f, Speed = 34f;
        class Seg { public Transform Floor, Ceil, Left, Right, Rib, Strips; public float Z; }
        readonly Seg[] segs = new Seg[Segments]; Transform reticle;

        public static TrenchTunnel Build()
        {
            var go = new GameObject("TrenchTunnel"); var t = go.AddComponent<TrenchTunnel>();
            var wall = new Color(0.13f, 0.15f, 0.19f); var light = Run.Era != null ? Run.Era.Accent : Color.white;
            for (int i = 0; i < Segments; i++)
            {
                var s = new Seg { Z = Near + i * SegLen }; float tint = (i % 2 == 0) ? 1f : 0.8f;
                s.Floor = Prim.Part(go.transform, Prim.Cube, Vector3.zero, Vector3.one, wall * tint);
                s.Ceil = Prim.Part(go.transform, Prim.Cube, Vector3.zero, Vector3.one, wall * tint);
                s.Left = Prim.Part(go.transform, Prim.Cube, Vector3.zero, Vector3.one, wall * (tint * 1.1f));
                s.Right = Prim.Part(go.transform, Prim.Cube, Vector3.zero, Vector3.one, wall * (tint * 1.1f));
                s.Rib = Prim.Part(go.transform, Prim.Cube, Vector3.zero, Vector3.one, light * 0.7f, default(Vector3), true);
                s.Strips = Prim.Pivot(go.transform, "strips", Vector3.zero);
                for (int k = 0; k < 4; k++) Prim.Part(s.Strips, Prim.Cube, Vector3.zero, Vector3.one, light, default(Vector3), true);
                t.segs[i] = s;
            }
            // reticle: a ring and a cross, sized to read at the boss's distance
            t.reticle = Prim.Pivot(go.transform, "reticle", Vector3.zero);
            var rc = new Color(0.4f, 1f, 0.6f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f, r = a * Mathf.Deg2Rad;
                Prim.Part(t.reticle, Prim.Cube, new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0) * 1.6f, new Vector3(0.1f, 0.5f, 0.1f), rc, new Vector3(0, 0, a), true);
            }
            Prim.Part(t.reticle, Prim.Cube, Vector3.zero, new Vector3(0.9f, 0.1f, 0.1f), rc, default(Vector3), true);
            Prim.Part(t.reticle, Prim.Cube, Vector3.zero, new Vector3(0.1f, 0.9f, 0.1f), rc, default(Vector3), true);
            t.reticle.gameObject.SetActive(false);
            t.LateUpdate();
            return t;
        }

        public void SetReticle(Vector2 pos, float depth, bool show)
        {
            if (reticle == null) return;
            if (reticle.gameObject.activeSelf != show) reticle.gameObject.SetActive(show);
            if (show) reticle.position = new Vector3(pos.x, pos.y, depth);
        }

        void LateUpdate()
        {
            float h = Arena.TrenchHalf, w = Arena.TrenchHalfW, v = Speed * GameTime.CosmeticDelta;
            if (h <= 0f || w <= 0f) return;
            float span = Segments * SegLen, thick = 1.2f, big = 40f;
            for (int i = 0; i < Segments; i++)
            {
                var s = segs[i]; s.Z -= v; if (s.Z < Near) s.Z += span;
                float len = SegLen - 0.15f, z = s.Z + SegLen / 2f;
                Set(s.Floor, new Vector3(0, -h - thick / 2f, z), new Vector3(w * 2f + big, thick, len));
                Set(s.Ceil, new Vector3(0, h + thick / 2f, z), new Vector3(w * 2f + big, thick, len));
                Set(s.Left, new Vector3(-w - thick / 2f, 0, z), new Vector3(thick, h * 2f + big, len));
                Set(s.Right, new Vector3(w + thick / 2f, 0, z), new Vector3(thick, h * 2f + big, len));
                Set(s.Rib, new Vector3(0, 0, s.Z), new Vector3(0.01f, 0.01f, 0.01f));
                // glowing strips along the four inner corners
                var corners = new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(-w, h), new Vector2(w, h) };
                for (int k = 0; k < 4; k++) Set(s.Strips.GetChild(k), new Vector3(corners[k].x, corners[k].y, z), new Vector3(0.18f, 0.18f, len * 0.7f));
            }
        }

        static void Set(Transform t, Vector3 pos, Vector3 scale) { t.position = pos; t.localScale = scale; }
    }
}