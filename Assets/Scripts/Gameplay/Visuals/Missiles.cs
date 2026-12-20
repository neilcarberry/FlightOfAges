using SkyAges.Core;
using UnityEngine;
using S = SkyAges.Gameplay.Sculpt;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Projectile models that are more than a coloured ball: a burning feather, a ball of lightning, and the trails and
    /// spin they share. Hand one to <see cref="Projectile.Spawn"/> as its `visual`.
    /// </summary>
    public static class Missiles
    {
        /// <summary>A short glowing streak behind a shot, tapering to nothing. Starts once the shot is in place.</summary>
        public static TrailRenderer Trail(Transform parent, Color c, float intensity, float width, float time)
        {
            var go = new GameObject("trail"); go.transform.SetParent(parent, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = Bolt.Mat(c, intensity, true); tr.time = time; tr.widthMultiplier = width;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)); tr.minVertexDistance = 0.05f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false; tr.emitting = false;
            go.AddComponent<TrailStart>();
            return tr;
        }

        /// <summary>A small feather on fire: a bright feather (quill first), a flickering halo of flame and a fiery trail.</summary>
        public static Transform FireFeather(Color c, float size) { return FireFeather(c, size, new Color(1f, Mathf.Min(1f, c.g * 0.6f + 0.1f), 0.05f)); }

        /// <summary>A glowing feather wreathed in `flame` (orange fire, or blue charge for a storm feather).</summary>
        public static Transform FireFeather(Color c, float size, Color flame)
        {
            var root = new GameObject("FireFeather").transform;
            var body = Prim.Pivot(root, "feather", Vector3.zero);
            var mesh = S.Cached("missile_feather", () => S.Vane(Line(0.5f, -0.5f), 0.36f, Vector3.up, 0.12f, 0.25f));
            var halo = S.Part(body, "flame", mesh, new Vector3(0.04f, 0, 0.03f), null, c); halo.localScale = new Vector3(1.15f, 1.45f, 1f);
            halo.GetComponent<Renderer>().sharedMaterial = Bolt.Mat(new Color(flame.r, flame.g, flame.b, 0.42f), 1.8f, true);
            var vane = S.Part(body, "vane", mesh, Vector3.zero, null, c);
            vane.GetComponent<Renderer>().sharedMaterial = FeatherMat(c);
            var shaft = S.Part(body, "shaft", S.Cached("missile_shaft", () => S.Tube(Line(0.55f, -0.45f, 2), new[] { 0.025f, 0.012f }, 1f, 6)), Vector3.zero, null, Color.white);
            shaft.GetComponent<Renderer>().sharedMaterial = Bolt.Mat(new Color(1f, 0.95f, 0.8f), 1.6f);
            body.localScale = Vector3.one * size * 2.8f;
            var fl = root.gameObject.AddComponent<Flicker>(); fl.Target = halo; fl.Amount = 0.18f; fl.Rate = 26f;
            Trail(root, new Color(flame.r, flame.g * 0.75f, flame.b, 0.6f), 1.6f, size * 0.55f, 0.14f);
            return root;
        }

        static readonly System.Collections.Generic.Dictionary<Color, Material> featherMats = new System.Collections.Generic.Dictionary<Color, Material>();
        /// <summary>The feather picture (barbs, shaft, splits) glowing gently in `c`: bright, but not so bright the shape blooms away.</summary>
        static Material FeatherMat(Color c)
        {
            Material m;
            if (featherMats.TryGetValue(c, out m) && m != null) return m;
            m = new Material(Bolt.Mat(c, 1.3f)); var tex = Resources.Load<Texture2D>("Art/e0_tbfeather");
            if (tex != null) { m.mainTexture = tex; m.color = Color.Lerp(c, Color.white, 0.15f) * 1.35f; }
            featherMats[c] = m; return m;
        }

        /// <summary>A crackling ball of lightning: a white-hot core, a pulsing see-through shell and arcs leaping off it.</summary>
        public static Transform LightningBall(Color c, float size)
        {
            var root = new GameObject("LightningBall").transform;
            var core = Prim.Part(root, Prim.Sph, Vector3.zero, Vector3.one * size * 0.5f, Color.white, default(Vector3), true);
            core.GetComponent<Renderer>().sharedMaterial = Bolt.Mat(Color.Lerp(c, Color.white, 0.35f), 2.2f); core.name = "core";
            var shell = Prim.Part(root, Prim.Sph, Vector3.zero, Vector3.one * size * 1.15f, c, default(Vector3), true);
            shell.GetComponent<Renderer>().sharedMaterial = Bolt.Mat(new Color(c.r * 0.55f, c.g * 0.8f, c.b, 0.35f), 1.2f, true); shell.name = "shell";
            var cr = root.gameObject.AddComponent<Crackle>(); cr.Anchors.Add(core); cr.Color = c; cr.Rate = 24f; cr.Reach = size * 1.3f; cr.Width = 0.06f;
            var fl = root.gameObject.AddComponent<Flicker>(); fl.Target = shell; fl.Amount = 0.15f; fl.Rate = 9f;
            Trail(root, new Color(c.r, c.g, c.b, 0.5f), 2f, size * 0.7f, 0.25f);
            return root;
        }

        static Vector3[] Line(float from, float to, int n = 8)
        {
            var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = new Vector3(Mathf.Lerp(from, to, i / (n - 1f)), 0, 0); return p;
        }
    }

    /// <summary>Spins `Target` about `Axis` (a tumbling stone). Stops while the game is paused.</summary>
    public class Spin : MonoBehaviour
    {
        public Transform Target; public Vector3 Axis = Vector3.forward; public float Rate = 360f;
        void LateUpdate() { if (Target != null) Target.Rotate(Axis, Rate * GameTime.Delta, Space.World); }
    }

    /// <summary>Jitters `Target`'s scale: flames dancing, a shell of charge throbbing.</summary>
    public class Flicker : MonoBehaviour
    {
        public Transform Target; public float Amount = 0.15f, Rate = 20f; Vector3 baseScale; float seed;
        void Start() { if (Target != null) baseScale = Target.localScale; seed = Random.value * 100f; }
        void LateUpdate()
        {
            if (Target == null) return; float t = Time.time * Rate + seed;
            Target.localScale = baseScale * (1f + Amount * (Mathf.PerlinNoise(t, seed) - 0.5f) * 2f);
        }
    }

    /// <summary>A trail is made before its shot is placed: wipe the jump from the origin, then start drawing.</summary>
    public class TrailStart : MonoBehaviour
    {
        int frames;
        void LateUpdate()
        {
            if (++frames < 2) return;
            var t = GetComponent<TrailRenderer>(); t.Clear(); t.emitting = true; Destroy(this);
        }
    }

    /// <summary>
    /// A ring of electricity bursting outwards from a point: a jagged crackling circle that grows to `Radius` and hurts
    /// the player when its edge sweeps over them. Stay outside it, or slip through before it arrives.
    /// </summary>
    public class ElectricRing : EntityComponent
    {
        public float Radius = 3f, Duration = 0.55f, Band = 0.35f; public Color Color = new Color(0.62f, 0.85f, 1f);
        LineRenderer main, glow; float t, rejag; const int N = 48;

        public static ElectricRing Spawn(Vector2 at, float radius, Color c, float duration = 0.55f)
        {
            var e = Entity.Create("ring", Team.Enemy, at);
            e.SetVisual(new GameObject("ElectricRing").transform);
            var r = e.Add<ElectricRing>(); r.Radius = radius; r.Color = c; r.Duration = duration;
            return r;
        }

        public float Current { get { float u = Mathf.Clamp01(t / Duration); return Radius * (1f - (1f - u) * (1f - u)); } }

        public override void OnStart()
        {
            glow = Bolt.Line(E.Visual, "glow", Bolt.Mat(new Color(Color.r, Color.g, Color.b, 0.35f), 2f, true), 0.45f); glow.loop = true;
            main = Bolt.Line(E.Visual, "ring", Bolt.Mat(Color.Lerp(Color, Color.white, 0.5f), 5f), 0.1f); main.loop = true;
            Draw();
        }

        public override void Tick(float dt)
        {
            t += dt;
            rejag -= dt; if (rejag <= 0) { rejag = 0.04f; Draw(); }
            if (t > Duration) { float k = 1f - (t - Duration) / 0.2f; main.widthMultiplier = 0.1f * k; glow.widthMultiplier = 0.45f * k; if (k <= 0) E.Despawn(); return; }
            var p = Run.Player;
            if (p != null && p.Alive && Mathf.Abs((p.Pos - E.Pos).magnitude - Current) < Band + p.Radius * 0.5f) { var h = p.Get<Health>(); if (h != null) h.Damage(1, E); }
        }

        void Draw()
        {
            float r = Mathf.Max(0.05f, Current); var c = new Vector3(E.Pos.x, E.Pos.y, 0);
            main.positionCount = N; glow.positionCount = N;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                main.SetPosition(i, c + d * (r + Random.Range(-0.22f, 0.22f)));
                glow.SetPosition(i, c + d * r);
            }
        }
    }
}
