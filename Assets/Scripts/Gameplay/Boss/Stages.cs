using System.Collections;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    // Boss fight styles. A stage owns the whole fight (entrance, attack loop) and the arena rules while it lasts.
    // To invent a new style: implement IBossStage, build whatever decor you need, and give it to a BossDef.

    /// <summary>The classic duel: the boss flies in from the right, hovers, and cycles through its attacks.</summary>
    public class SideStage : IBossStage
    {
        public IEnumerator Fight(BossBrain b)
        {
            Fx.Say(b.Def.Name, "WARNING");
            while (b.E.Pos.x > b.RestX) { b.E.Pos.x -= 7f * GameTime.Delta; yield return null; }
            b.Hp.Targetable = true;
            yield return b.Wait(1f);
            int i = 0;
            while (!b.Dead)
            {
                var p = b.Patterns[i++ % b.Patterns.Count];
                int ph = b.Phase;
                yield return b.Attack(p, ph);
                yield return b.Wait(Mathf.Lerp(1.6f, 0.7f, ph / 2f));
            }
        }

        public void Tick(BossBrain b, float dt)
        {
            if (!b.Hp.Targetable) return;
            // idle hover: drift toward TargetY, which wanders unless a pattern set it
            if (Mathf.Abs(b.TargetY - b.E.Pos.y) < 0.3f || b.Age % 5f < dt) b.TargetY = Random.Range(-Arena.HalfH * 0.4f, Arena.HalfH * 0.4f);
            b.E.Pos.y = Mathf.MoveTowards(b.E.Pos.y, b.TargetY, (2.5f + b.Phase) * dt);
        }

        public void Exit(BossBrain b) { }
    }

    /// <summary>
    /// The game turns top-down: the boss becomes a station at the centre, you circle it in a ring, your ship always
    /// faces it and your guns always fire at it. It answers with spirals, gapped rings and aimed fans.
    /// </summary>
    public class OrbitStage : IBossStage
    {
        OrbitRing ring; float scroll0, flakT;

        public IEnumerator Fight(BossBrain b)
        {
            var e = b.E; var vis = e.Visual; float full = vis.localScale.x; scroll0 = Arena.Scroll;
            Fx.Say(b.Def.Name, "ENTERING ORBIT"); Fx.Shake(0.7f); Hostiles.Clear();
            e.Pos = Arena.OrbitCentre; vis.localScale = Vector3.zero;
            ring = OrbitRing.Build(); Arena.Orbit = true;
            float t = 0, T = 2.6f;
            while (t < T)
            {
                t += GameTime.Delta; float k = Mathf.SmoothStep(0f, 1f, t / T);
                Arena.OrbitBlend = k; ring.Show(k);
                vis.localScale = Vector3.one * full * k; Arena.Scroll = Mathf.Lerp(scroll0, 1.2f, k);
                yield return null;
            }
            Arena.OrbitBlend = 1f; vis.localScale = Vector3.one * full;
            b.Hp.Targetable = true;
            yield return b.Wait(1f);
            int i = 0;
            while (!b.Dead)
            {
                var p = b.Patterns[i++ % b.Patterns.Count];
                int ph = b.Phase;
                yield return b.Attack(p, ph);
                yield return b.Wait(Mathf.Lerp(1.3f, 0.5f, ph / 2f));
            }
        }

        public void Tick(BossBrain b, float dt)
        {
            b.E.Pos = Arena.OrbitCentre;
            b.E.Visual.rotation = Quaternion.Euler(0, 0, b.Age * 7f);            // the station slowly turns
            // the price of flying in close: point-defence guns lock on to you
            var p = b.Player; flakT -= dt;
            if (p != null && Arena.OrbitBlend >= 1f && b.Hp.Targetable && !b.Dead)
            {
                Vector2 d = p.Pos - Arena.OrbitCentre; float r = d.magnitude;
                if (r < Arena.OrbitPointBlank && flakT <= 0f)
                {
                    flakT = Mathf.Lerp(1.3f, 0.6f, Mathf.InverseLerp(Arena.OrbitPointBlank, Arena.OrbitMin, r)) - 0.12f * b.Phase;
                    Vector2 n = d / Mathf.Max(r, 0.01f);
                    Projectile.Spawn(Team.Enemy, Arena.OrbitCentre + n * 2.7f, n * 11f, new Color(1f, 0.85f, 0.3f), 0.35f, 1f, false, b.E).Life = 2f;
                    Fx.Burst(Arena.OrbitCentre + n * 2.7f, new Color(1f, 0.85f, 0.3f), 4, 4f, 0.3f);
                }
            }
        }

        public void Exit(BossBrain b)
        {
            Arena.Orbit = false; Arena.OrbitBlend = 0f;
            if (scroll0 > 0f) Arena.Scroll = scroll0;
            if (ring != null) Object.Destroy(ring.gameObject);
            ring = null;
        }
    }

    /// <summary>
    /// A trench run, seen from behind your ship. You chase the boss down the trench and shoot it while it flees and
    /// fires back (a reticle shows where your shots will land at its distance). Every so often it banks hard and
    /// swings round BEHIND you: now you can't hit it, so you dodge shots coming from behind until the BANK bar fills,
    /// then barrel-roll off to one side so it overshoots and you are on its tail again.
    /// </summary>
    public class ChaseStage : IBossStage, IDyingStage
    {
        public const float TrenchH = 4.6f, TrenchW = 8.2f, AheadZ = 22f, BehindZ = -7f, BossScale = 1.7f, GhostAlpha = 0.55f;
        enum Mode { Entering, Ahead, Turning, Behind, Dying }
        Mode mode = Mode.Entering; TrenchTunnel tunnel; BankAbility bank; float scroll0; bool toldBank; float side = 1f, wanderX;

        // the boss model is built facing left (-x): turn it to fly away from the camera (+z) or toward it (-z)
        static Quaternion Away(float roll = 0f) { return Quaternion.Euler(0, 0, roll) * Quaternion.Euler(32f, 0, 0) * Quaternion.Euler(0, 90f, 0); }   // nose slightly down so you see its back, not just a thin edge
        static Quaternion Toward(float roll = 0f) { return Quaternion.Euler(0, 0, roll) * Quaternion.Euler(0, -90f, 0); }

        public IEnumerator Fight(BossBrain b)
        {
            var e = b.E; scroll0 = Arena.Scroll;
            Fx.Say(b.Def.Name, "TRENCH RUN"); Fx.Shake(0.6f); Hostiles.Clear();
            tunnel = TrenchTunnel.Build();
            Arena.Forward = true; Arena.ForwardBlend = 0f; Arena.TrenchLocked = false;
            Arena.TrenchHalf = Arena.HalfH + 3f; Arena.TrenchHalfW = Arena.HalfW + 3f;
            var player = Run.Player; bank = player != null ? (player.Get<BankAbility>() ?? player.Add<BankAbility>()) : null;
            float s = ModelScale.Boss * BossScale;
            e.Half = e.Half * BossScale; e.DepthReach = 2.5f;                       // the boss is bigger down the trench so it reads at a distance
            e.Visual.localScale = Vector3.one * s; e.Visual.rotation = Away();
            e.Pos = Vector2.zero; e.Depth = AheadZ + 40f; mode = Mode.Entering;

            float t = 0, T = 2.2f;
            while (t < T)
            {
                t += GameTime.Delta; float k = Mathf.SmoothStep(0f, 1f, t / T);
                Arena.ForwardBlend = k;
                Arena.TrenchHalf = Mathf.Lerp(Arena.HalfH + 3f, TrenchH, k); Arena.TrenchHalfW = Mathf.Lerp(Arena.HalfW + 3f, TrenchW, k);
                Arena.Scroll = Mathf.Lerp(scroll0, 1f, k);
                e.Depth = Mathf.Lerp(AheadZ + 40f, AheadZ, k);
                yield return null;
            }
            Arena.ForwardBlend = 1f; Arena.TrenchHalf = TrenchH; Arena.TrenchHalfW = TrenchW; Arena.TrenchLocked = true; e.Depth = AheadZ;
            mode = Mode.Ahead; b.Hp.Targetable = true;
            yield return b.Wait(1.2f);

            var ahead = new List<IBossPattern>(); var pursuit = new List<IBossPattern>();
            foreach (var p in b.Patterns) { if (p is IPursuitPattern) pursuit.Add(p); else ahead.Add(p); }
            int ai = 0;
            while (!b.Dead)
            {
                // ---- it flees and fires back; this is your chance to hit it
                int rounds = 2 + (b.Phase > 0 ? 1 : 0);
                for (int r = 0; r < rounds; r++)
                {
                    yield return b.Attack(ahead[ai++ % ahead.Count], b.Phase);
                    yield return b.Wait(Mathf.Lerp(1.0f, 0.5f, b.Phase / 2f));
                }
                for (var it = Turn(b); it.MoveNext();) yield return it.Current;      // hard bank: it ends up behind you
                for (var it = Behind(b, pursuit); it.MoveNext();) yield return it.Current;
                for (var it = Overtake(b); it.MoveNext();) yield return it.Current;
            }
        }

        // x position along a swoop: slides from a to b, bulging out to `lane` in the middle
        static float Swoop(float a, float b, float lane, float k)
        {
            float line = Mathf.Lerp(a, b, k); return line + (lane - line) * Mathf.Sin(k * Mathf.PI);
        }

        IEnumerator Turn(BossBrain b)
        {
            var e = b.E; mode = Mode.Turning; b.StopAttack(); b.Hp.Targetable = false;
            Fx.Say("HARD BANK!", "it is swinging round behind you"); Fx.Shake(0.4f);
            Prim.Ghost(e.Visual, GhostAlpha);                                       // see-through while it is behind you, so you can still read the trench and the rings
            var p = b.Player; side = p != null && p.Pos.x > 0 ? -1f : 1f;           // it passes you on the side away from you
            Vector2 from = e.Pos; float fromZ = e.Depth, pass = side * (TrenchW - 1.5f), rest = side * (TrenchW - 3.2f);
            float t = 0, T = 2.2f;
            while (t < T)
            {
                t += GameTime.Delta; float k = Mathf.SmoothStep(0f, 1f, t / T);
                e.Pos = new Vector2(Swoop(from.x, rest, pass, k), Mathf.Lerp(from.y, 0f, k));
                e.Depth = Mathf.Lerp(fromZ, BehindZ, k);
                e.Visual.rotation = k < 0.75f ? Toward(Mathf.Sin(k * Mathf.PI) * 60f * side) : Away(Mathf.Sin(k * Mathf.PI) * 60f * side);   // round it comes, then it lines up on you
                yield return null;
            }
            e.Visual.rotation = Away();
        }

        IEnumerator Behind(BossBrain b, List<IBossPattern> pursuit)
        {
            mode = Mode.Behind; b.Hp.Targetable = false;
            int banks0 = bank != null ? bank.Banks : 0;
            if (bank != null) bank.Arm(Mathf.Lerp(6.5f, 4.5f, b.Phase / 2f));
            if (!toldBank) { toldBank = true; Fx.Say("BEHIND YOU!", "dodge the rings, then press C to bank"); }
            float elapsed = 0f; int i = 0;
            while (elapsed < 24f && (bank == null || bank.Banks == banks0))
            {
                if (pursuit.Count > 0) b.Attack(pursuit[i++ % pursuit.Count], b.Phase);
                float w = 0f;
                while (w < 2.6f && elapsed < 24f && (bank == null || bank.Banks == banks0)) { w += GameTime.Delta; elapsed += GameTime.Delta; yield return null; }
                b.StopAttack();
            }
            b.StopAttack();
            if (bank != null && bank.Banks == banks0) bank.Disarm();                    // never banked: it gives up and flies on
        }

        IEnumerator Overtake(BossBrain b)
        {
            var e = b.E; mode = Mode.Turning; b.Hp.Targetable = false;
            float lane = bank != null ? -bank.Lane : -side;                            // it passes on the side you did not roll to
            Fx.Say("ON ITS TAIL!", ""); Fx.Shake(0.3f);
            Vector2 from = e.Pos; float pass = lane * (TrenchW - 1.5f);
            float t = 0, T = 1.8f;
            while (t < T)
            {
                t += GameTime.Delta; float k = Mathf.SmoothStep(0f, 1f, t / T);
                e.Pos = new Vector2(Swoop(from.x, 0f, pass, k), Mathf.Lerp(from.y, 0f, k));
                e.Depth = Mathf.Lerp(BehindZ, AheadZ, k);
                if (e.Depth > 0f) Prim.Solid(e.Visual);                              // solid again once it is past you
                e.Visual.rotation = Away(Mathf.Sin(k * Mathf.PI) * 50f * lane);
                yield return null;
            }
            e.Visual.rotation = Away(); mode = Mode.Ahead; b.Hp.Targetable = true; Prim.Solid(e.Visual);
        }

        public void Tick(BossBrain b, float dt)
        {
            var e = b.E; var p = b.Player;
            if (mode == Mode.Ahead)
            {
                float limX = Arena.TrenchHalfW - 2.4f, limY = Arena.TrenchHalf - 1.6f;
                if (Mathf.Abs(b.TargetY - e.Pos.y) < 0.3f || Mathf.Abs(b.TargetY) > limY) b.TargetY = Random.Range(-limY, limY);
                if (Mathf.Abs(wanderX - e.Pos.x) < 0.3f || Mathf.Abs(wanderX) > limX) wanderX = Random.Range(-limX, limX);
                e.Pos.x = Mathf.MoveTowards(e.Pos.x, wanderX, (2.4f + b.Phase) * dt);
                e.Pos.y = Mathf.MoveTowards(e.Pos.y, b.TargetY, (1.8f + b.Phase) * dt);
                e.Depth = Mathf.MoveTowards(e.Depth, AheadZ, 4f * dt);
                e.Visual.rotation = Away(Mathf.Clamp(-e.Vel.x * 3f, -30f, 30f));
            }
            else if (mode == Mode.Behind)
            {
                float ty = p != null ? p.Pos.y : 0f;
                e.Pos.x = Mathf.MoveTowards(e.Pos.x, side * (TrenchW - 3.2f), 4f * dt);
                e.Pos.y = Mathf.MoveTowards(e.Pos.y, ty, (3.0f + 1.4f * b.Phase) * dt);
                e.Depth = BehindZ;
            }
            // the reticle shows where your shots will arrive at the boss's distance
            if (tunnel != null) tunnel.SetReticle(p != null ? p.Pos : Vector2.zero, AheadZ, mode == Mode.Ahead && p != null);
        }

        /// <summary>Shot down: it tumbles, falls to the floor of the trench and skids along it, burning, before blowing up.</summary>
        public IEnumerator Dying(BossBrain b)
        {
            var e = b.E; mode = Mode.Dying; Prim.Solid(e.Visual);
            Arena.TrenchLocked = false;                                              // the walls stop hurting while it comes down
            if (bank != null) bank.Disarm();
            Fx.Say("DOWN!", ""); Fx.Shake(0.5f);
            Vector2 from = e.Pos; float fromZ = e.Depth, floor = -TrenchH + e.Half.y * 0.6f, endZ = Mathf.Max(fromZ - 9f, 12f);
            float spin = Random.value < 0.5f ? -1f : 1f, t = 0, fall = 1.7f, skid = 1.5f;
            // 1. it tumbles and drops
            while (t < fall)
            {
                t += GameTime.Delta; float k = t / fall, g = k * k;
                e.Pos = new Vector2(from.x + spin * 1.2f * k, Mathf.Lerp(from.y, floor, g));
                e.Depth = Mathf.Lerp(fromZ, fromZ - 5f, k);
                e.Visual.rotation = Quaternion.Euler(0, 0, spin * 540f * k * k) * Quaternion.Euler(Mathf.Lerp(32f, 75f, k), 0, 0) * Quaternion.Euler(0, 90f, 0);
                Smoke(e, 0.5f); yield return null;
            }
            // 2. it hits the floor: a burst of fire, then it skids on toward the camera, slowing
            Fx.Shake(1.2f); Fx.Burst(new Vector2(e.Pos.x, -TrenchH + 0.2f), new Color(1f, 0.55f, 0.15f), 50, 10f, 0.9f, e.Depth);
            Fx.Burst(new Vector2(e.Pos.x, -TrenchH + 0.2f), Color.white, 20, 7f, 0.5f, e.Depth);
            float z0 = e.Depth; Quaternion r0 = e.Visual.rotation; t = 0;
            while (t < skid)
            {
                t += GameTime.Delta; float k = t / skid, slow = 1f - (1f - k) * (1f - k);
                e.Pos = new Vector2(e.Pos.x, floor + Mathf.Sin(k * 14f) * 0.08f * (1f - k));
                e.Depth = Mathf.Lerp(z0, endZ, slow);
                e.Visual.rotation = Quaternion.Slerp(r0, Quaternion.Euler(0, 0, spin * 70f) * Quaternion.Euler(8f, 0, 0) * Quaternion.Euler(0, 90f, 0), Mathf.Min(1f, k * 3f));
                Fx.Burst(new Vector2(e.Pos.x, -TrenchH + 0.3f), new Color(1f, 0.7f, 0.2f), 3, 5f, 0.5f, e.Depth);   // sparks scraping along the floor
                Smoke(e, 1f); if (Random.value < 0.15f) Fx.Shake(0.3f); yield return null;
            }
            // 3. it blows apart along the floor
            for (int i = 0; i < 6; i++)
            {
                Fx.Burst(e.Pos + new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(-0.3f, 1.2f)), new Color(1f, 0.6f, 0.2f), 14, 10f, 0.7f, e.Depth + Random.Range(-1.5f, 1.5f));
                Fx.Shake(0.6f); float w = 0.1f; while (w > 0) { w -= GameTime.Delta; yield return null; }
            }
        }

        static void Smoke(Entity e, float rate)
        {
            if (Random.value < 0.6f * rate)
                Fx.Burst(e.Pos + new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(-0.4f, 0.8f)), Random.value < 0.5f ? new Color(0.25f, 0.25f, 0.28f) : new Color(1f, 0.5f, 0.1f), 3, 3f, 0.6f, e.Depth);
        }

        public void Exit(BossBrain b)
        {
            Arena.Forward = false; Arena.ForwardBlend = 0f; Arena.TrenchHalf = 0f; Arena.TrenchHalfW = 0f; Arena.TrenchLocked = false;
            if (scroll0 > 0f) Arena.Scroll = scroll0;
            if (tunnel != null) Object.Destroy(tunnel.gameObject);
            tunnel = null;
            if (bank != null && bank.E != null && bank.E.Alive) { bank.E.Visual.rotation = Quaternion.identity; bank.E.Remove(bank); }
            bank = null;
        }
    }
}