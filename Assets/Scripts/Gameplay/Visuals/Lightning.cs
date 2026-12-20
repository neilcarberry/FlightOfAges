using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Jagged electric lines drawn with LineRenderers on glowing (bloom-bright) materials: bolts, arcs and warnings.
    /// </summary>
    public static class Bolt
    {
        static Material glow, glowAlpha;
        static readonly Dictionary<long, Material> mats = new Dictionary<long, Material>();

        /// <summary>A glowing material: `intensity` above 1 makes it bloom. `fade` = see-through (for warnings).</summary>
        public static Material Mat(Color c, float intensity, bool fade = false)
        {
            if (glow == null) { glow = Resources.Load<Material>("Glow"); glowAlpha = Resources.Load<Material>("GlowGhost"); }
            Color32 k = c; long key = (long)k.r << 32 | (long)k.g << 24 | (long)k.b << 16 | (long)Mathf.RoundToInt(intensity * 10f) << 1 | (fade ? 1L : 0L);
            Material m;
            if (!mats.TryGetValue(key, out m) || m == null)
            {
                var src = fade && glowAlpha != null ? glowAlpha : glow;
                var col = new Color(c.r * intensity, c.g * intensity, c.b * intensity, fade ? c.a : 1f);
                m = src != null ? new Material(src) { color = col } : new Material(Shader.Find("Sprites/Default")) { color = col };
                mats[key] = m;
            }
            return m;
        }

        public static LineRenderer Line(Transform parent, string name, Material mat, float width)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = mat; lr.useWorldSpace = true;
            lr.widthMultiplier = width; lr.numCapVertices = 2; lr.numCornerVertices = 1;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            return lr;
        }

        /// <summary>Lay a jagged path from a to b (`segments` kinks, sideways jitter up to `jitter`), tapering to the end.</summary>
        public static void Jag(LineRenderer lr, Vector3 a, Vector3 b, int segments, float jitter)
        {
            lr.positionCount = segments + 1; var d = b - a; var side = Vector3.Cross(d, Vector3.forward).normalized;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments, j = (i == 0 || i == segments) ? 0f : Random.Range(-jitter, jitter) * Mathf.Sin(t * Mathf.PI);
                lr.SetPosition(i, a + d * t + side * j);
            }
        }
    }

    /// <summary>
    /// A lightning strike at a column: a flickering warning line from the storm above for `Delay`, then a crashing
    /// jagged bolt (with branches, a flash of light and a jolt) that hurts anyone inside `Width` for `Life` seconds.
    /// </summary>
    public class LightningStrike : EntityComponent
    {
        public float Delay, Life, Width = 1.6f; public Color Color = new Color(0.65f, 0.85f, 1f);
        public bool Harmless;                      // for show (an entrance): flashes but hurts nobody
        LineRenderer warn, bolt, branchA, branchB; Light flash; float t, rejag; bool struck;

        public static LightningStrike Spawn(float x, Color c, float delay, float life, float width)
        {
            var e = Entity.Create("lightning", Team.Enemy, new Vector2(x, 0));
            e.SetVisual(new GameObject("LightningVisual").transform);
            var s = e.Add<LightningStrike>(); s.Delay = delay; s.Life = life; s.Width = width; s.Color = c;
            return s;
        }

        public override void OnStart()
        {
            var v = E.Visual;
            warn = Bolt.Line(v, "warning", Bolt.Mat(new Color(Color.r, Color.g, Color.b, 0.55f), 1.6f, true), 0.08f);
            bolt = Bolt.Line(v, "bolt", Bolt.Mat(Color.Lerp(Color, Color.white, 0.6f), 6f), 0.42f); bolt.widthCurve = AnimationCurve.Linear(0, 1f, 1, 0.55f); bolt.enabled = false;
            branchA = Bolt.Line(v, "branch", Bolt.Mat(Color, 4f), 0.16f); branchA.enabled = false;
            branchB = Bolt.Line(v, "branch", Bolt.Mat(Color, 4f), 0.12f); branchB.enabled = false;
            var lg = new GameObject("flash"); lg.transform.SetParent(v, false); flash = lg.AddComponent<Light>();
            flash.type = LightType.Point; flash.color = Color; flash.range = 18f; flash.intensity = 0f; flash.transform.localPosition = new Vector3(0, 0, -3f);
        }

        float Top { get { return Arena.HalfH + 1.5f; } }
        float Bottom { get { return Run.Era != null && Run.Era.HasGround ? Arena.FloorTop - Arena.GroundDrop : -Arena.HalfH - 1.5f; } }

        public override void Tick(float dt)
        {
            t += dt; float x = E.Pos.x;
            if (Delay > 0)
            {
                Delay -= dt;
                // the warning: a thin crackling line that flickers faster as the strike nears
                warn.enabled = Mathf.Sin(t * Mathf.Lerp(18f, 60f, 1f - Mathf.Clamp01(Delay))) > -0.3f;
                rejag -= dt; if (rejag <= 0) { rejag = 0.06f; Bolt.Jag(warn, new Vector3(x, Top, 0), new Vector3(x, Bottom, 0), 12, 0.25f); }
                if (Delay <= 0) Strike();
                return;
            }
            Life -= dt;
            rejag -= dt; if (rejag <= 0) { rejag = 0.045f; Jag(x); }
            flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, 60f * dt);
            if (Life <= 0) { E.Despawn(); return; }
            var p = Run.Player;
            if (!Harmless && p != null && p.Alive && Mathf.Abs(p.Pos.x - x) < Width * 0.5f + p.Radius * 0.6f) { var h = p.Get<Health>(); if (h != null) h.Damage(1, E); }
        }

        void Strike()
        {
            struck = true; warn.enabled = false; bolt.enabled = branchA.enabled = branchB.enabled = true; flash.intensity = 30f;
            Jag(E.Pos.x); Fx.Shake(0.22f);
            Fx.Burst(new Vector2(E.Pos.x, Bottom + 0.2f), Color.Lerp(Color, Color.white, 0.5f), 14, 9f, 0.25f);
        }

        void Jag(float x)
        {
            Bolt.Jag(bolt, new Vector3(x, Top, 0), new Vector3(x, Bottom, 0), 16, 0.9f);
            int ia = Random.Range(3, 8), ib = Random.Range(8, 13);
            var a = bolt.GetPosition(ia); var b = bolt.GetPosition(ib);
            Bolt.Jag(branchA, a, a + new Vector3(Random.Range(-3f, 3f), -Random.Range(1.5f, 3f), 0), 6, 0.4f);
            Bolt.Jag(branchB, b, b + new Vector3(Random.Range(-2.5f, 2.5f), -Random.Range(1f, 2.5f), 0), 5, 0.35f);
        }

        public bool Struck { get { return struck; } }
    }

    /// <summary>Electric arcs flickering over a model: short-lived jagged lines between random points of the given parts.</summary>
    public class Crackle : MonoBehaviour
    {
        public List<Transform> Anchors = new List<Transform>(); public Color Color = new Color(0.55f, 0.85f, 1f);
        public float Rate = 7f, Reach = 1.6f, Width = 0.06f;
        readonly List<LineRenderer> arcs = new List<LineRenderer>(); readonly List<float> lifes = new List<float>(); float next;

        void Start()
        {
            for (int i = 0; i < 4; i++) { var lr = Bolt.Line(transform, "arc", Bolt.Mat(Color, 5f), Width); lr.enabled = false; arcs.Add(lr); lifes.Add(0f); }
        }

        /// <summary>A burst of arcs all at once (a roar, a phase change).</summary>
        public void Surge() { next = 0f; for (int i = 0; i < arcs.Count; i++) Fire(i); }

        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta;
            for (int i = 0; i < arcs.Count; i++) { lifes[i] -= dt; if (lifes[i] <= 0 && arcs[i].enabled) arcs[i].enabled = false; }
            next -= dt;
            if (next <= 0 && Anchors.Count > 0)
            {
                next = Random.Range(0.4f, 1.6f) / Rate;
                for (int i = 0; i < arcs.Count; i++) if (!arcs[i].enabled) { Fire(i); break; }
            }
        }

        void Fire(int i)
        {
            if (Anchors.Count == 0) return;
            var from = Anchors[Random.Range(0, Anchors.Count)]; if (from == null) return;
            float s = transform.lossyScale.x;
            var a = from.position + Random.insideUnitSphere * 0.3f * s; var b = a + Random.insideUnitSphere * Reach * s;
            arcs[i].widthMultiplier = Width * s * 1.4f; Bolt.Jag(arcs[i], a, b, 6, 0.25f * s); arcs[i].enabled = true; lifes[i] = Random.Range(0.05f, 0.12f);
        }
    }

    /// <summary>Wind streaks blowing right to left across the screen while a gale lasts (cosmetic).</summary>
    public class WindStreaks : MonoBehaviour
    {
        class Streak { public LineRenderer L; public Vector3 P; public float Len, Speed; }
        readonly List<Streak> streaks = new List<Streak>(); float life;

        public static WindStreaks Blow(float seconds, int count = 22)
        {
            var go = new GameObject("Gale"); var w = go.AddComponent<WindStreaks>(); w.life = seconds;
            var mat = Bolt.Mat(new Color(1f, 1f, 1f, 0.35f), 1.1f, true);
            for (int i = 0; i < count; i++)
            {
                var lr = Bolt.Line(go.transform, "streak", mat, Random.Range(0.03f, 0.07f)); lr.positionCount = 2;
                w.streaks.Add(new Streak { L = lr, P = new Vector3(Random.Range(-Arena.HalfW, Arena.HalfW + 8f), Random.Range(-Arena.HalfH, Arena.HalfH), Random.Range(-3f, 2f)), Len = Random.Range(1.5f, 4f), Speed = Random.Range(18f, 30f) });
            }
            return w;
        }

        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta; life -= dt;
            foreach (var s in streaks)
            {
                s.P.x -= s.Speed * dt;
                if (s.P.x < -Arena.HalfW - 5f) { if (life > 0.4f) { s.P.x = Arena.HalfW + Random.Range(1f, 6f); s.P.y = Random.Range(-Arena.HalfH, Arena.HalfH); } }
                s.L.SetPosition(0, s.P); s.L.SetPosition(1, s.P + new Vector3(s.Len, Mathf.Sin(s.P.x * 0.6f) * 0.15f, 0));
            }
            if (life < -1.5f) Destroy(gameObject);
        }
    }

    /// <summary>On a projectile: after `After` seconds it bursts, into `Count` sparks flying outwards or, given a
    /// `RingRadius`, into a ring of electricity.</summary>
    public class SplitShot : EntityComponent
    {
        public float After = 1.4f, Speed = 6f, RingRadius; public int Count = 6; public Color Color = new Color(0.6f, 0.9f, 1f);
        /// <summary>Burst on reaching this x (flying left) instead of after a time. NaN = use `After`.</summary>
        public float StopX = float.NaN;
        public override void Tick(float dt)
        {
            if (!float.IsNaN(StopX)) { if (E.Pos.x > StopX) return; E.Pos = new Vector2(StopX, E.Pos.y); }
            else { After -= dt; if (After > 0) return; }
            if (RingRadius > 0f) { ElectricRing.Spawn(E.Pos, RingRadius, Color); Fx.Burst(E.Pos, Color.white, 12, 7f, 0.2f); Fx.Shake(0.12f); E.Despawn(); return; }
            float off = Random.value * 360f;
            for (int i = 0; i < Count; i++)
            {
                float a = (off + i * 360f / Count) * Mathf.Deg2Rad;
                Projectile.Spawn(Team.Enemy, E.Pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Speed, Color, 0.28f, 1f, true, null).Life = 3f;
            }
            Fx.Burst(E.Pos, Color, 10, 6f, 0.2f);
            E.Despawn();
        }
    }
    /// <summary>
    /// A storm wall sealing off the top or bottom of the screen. First a faint flickering warning over the half that is
    /// about to close; once <see cref="Arm"/>ed, a crackling fence of lightning along `FenceY`, spheres of charge where
    /// the orbs burst, arcs between them and a curtain of electricity beyond. Anyone on the far side of the fence is hurt
    /// until it fades (it blinks just before it goes).
    /// </summary>
    public class StormWall : EntityComponent
    {
        public int Side; public float FenceY; public Color Color = new Color(0.62f, 0.85f, 1f);
        public bool Armed { get { return armed; } }
        public float Remaining { get { return life; } }
        readonly List<Vector2> nodes = new List<Vector2>(); readonly List<LineRenderer> links = new List<LineRenderer>();
        Transform curtain, armedRoot; Material curtainMat; LineRenderer fence; bool armed; float t, life, rejag, sinceArm;

        /// <summary>A storm wall is up, or about to close.</summary>
        public static bool AnyActive()
        {
            var list = World.Instance.TeamList(Team.Enemy);
            for (int i = 0; i < list.Count; i++) if (list[i].Alive && list[i].Kind == "stormwall") return true;
            return false;
        }

        public static StormWall Spawn(int side, float fenceY, Color c)
        {
            var e = Entity.Create("stormwall", Team.Enemy, new Vector2(0, fenceY));
            e.SetVisual(new GameObject("StormWall").transform);
            var w = e.Add<StormWall>(); w.Side = side; w.FenceY = fenceY; w.Color = c;
            return w;
        }

        float Edge { get { return Side > 0 ? Arena.HalfH + 1.5f : -Arena.HalfH - 1.5f; } }

        public override void OnStart()
        {
            float h = Mathf.Abs(Edge - FenceY);
            curtain = Prim.Part(E.Visual, Prim.Cube, Vector3.zero, new Vector3(Arena.HalfW * 2f + 6f, h, 0.05f), Color, default(Vector3), true);
            curtain.position = new Vector3(0, (FenceY + Edge) * 0.5f, 1.5f); curtain.name = "curtain";
            curtainMat = new Material(Bolt.Mat(new Color(Color.r, Color.g, Color.b, 0.08f), 1.3f, true)); curtain.GetComponent<Renderer>().sharedMaterial = curtainMat;
            fence = Bolt.Line(E.Visual, "fence", Bolt.Mat(new Color(Color.r, Color.g, Color.b, 0.5f), 1.6f, true), 0.05f);
        }

        /// <summary>Close the wall: spheres of charge at `points` (where the orbs burst), for `seconds`.</summary>
        public void Arm(IList<Vector2> points, float seconds)
        {
            armed = true; life = seconds; sinceArm = 0f; nodes.Clear(); nodes.AddRange(points);
            armedRoot = new GameObject("charged").transform; armedRoot.SetParent(E.Visual, false);
            fence.sharedMaterial = Bolt.Mat(Color.Lerp(Color, Color.white, 0.5f), 5f); fence.widthMultiplier = 0.14f;
            var arc = Bolt.Mat(Color, 4f);
            foreach (var p in nodes)
            {
                var ball = Missiles.LightningBall(Color, 1.5f); ball.SetParent(armedRoot, false); ball.position = new Vector3(p.x, p.y, 0); ball.name = "sphere";
                links.Add(Bolt.Line(armedRoot, "link", arc, 0.07f));                        // sphere down to the fence
            }
            for (int i = 0; i + 1 < nodes.Count; i++) links.Add(Bolt.Line(armedRoot, "link", arc, 0.06f));   // sphere to sphere
            for (int i = 0; i < 3; i++) links.Add(Bolt.Line(armedRoot, "stray", arc, 0.04f));               // loose arcs in the curtain
            Fx.Shake(0.35f);
            Draw();
        }

        public override void Tick(float dt)
        {
            t += dt;
            if (!armed)
            {
                if (t > 6f) { E.Despawn(); return; }                        // its attack was cut short: never closed
                var c = curtainMat.color; c.a = 0.05f + 0.05f * Mathf.Abs(Mathf.Sin(t * 9f)); curtainMat.color = c;
                rejag -= dt; if (rejag <= 0) { rejag = 0.08f; Bolt.Jag(fence, new Vector3(-Arena.HalfW - 3f, FenceY, 0), new Vector3(Arena.HalfW + 3f, FenceY, 0), 24, 0.15f); }
                fence.enabled = Mathf.Sin(t * 14f) > 0f;
                return;
            }
            life -= dt; sinceArm += dt;
            if (life <= 0) { E.Despawn(); return; }
            var cc = curtainMat.color; cc.a = 0.15f + 0.07f * Mathf.PerlinNoise(t * 6f, 0.3f); curtainMat.color = cc;
            rejag -= dt; if (rejag <= 0) { rejag = 0.05f; Draw(); }
            E.Visual.gameObject.SetActive(life > 0.7f || Mathf.Sin(life * 40f) > 0f);         // blinks as it is about to fade
            var p = Run.Player;
            if (sinceArm > 0.15f && p != null && p.Alive && Blocks(p.Pos, p.Radius)) { var h = p.Get<Health>(); if (h != null) h.Damage(1, E); }
        }

        /// <summary>A point is on the sealed side of the fence.</summary>
        public bool Blocks(Vector2 pos, float radius = 0f)
        {
            return armed && (Side > 0 ? pos.y + radius * 0.5f > FenceY : pos.y - radius * 0.5f < FenceY);
        }

        void Draw()
        {
            float x0 = -Arena.HalfW - 3f, x1 = Arena.HalfW + 3f;
            Bolt.Jag(fence, new Vector3(x0, FenceY, 0), new Vector3(x1, FenceY, 0), 30, 0.35f);
            int k = 0;
            foreach (var n in nodes) Bolt.Jag(links[k++], new Vector3(n.x, n.y, 0), new Vector3(n.x + Random.Range(-1.5f, 1.5f), FenceY, 0), 8, 0.4f);
            for (int i = 0; i + 1 < nodes.Count; i++) Bolt.Jag(links[k++], new Vector3(nodes[i].x, nodes[i].y, 0), new Vector3(nodes[i + 1].x, nodes[i + 1].y, 0), 14, 0.7f);
            for (; k < links.Count; k++)
            {
                var a = new Vector3(Random.Range(x0, x1), Random.Range(FenceY, Edge), 0.5f);
                Bolt.Jag(links[k], a, a + new Vector3(Random.Range(-3f, 3f), Random.Range(-2f, 2f), 0), 6, 0.3f);
            }
        }

        public override void OnDespawn() { if (curtainMat != null) Object.Destroy(curtainMat); }
    }
}