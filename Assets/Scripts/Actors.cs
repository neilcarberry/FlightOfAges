using System.Collections.Generic;
using UnityEngine;

namespace SkyAges
{
    public static class Util
    {
        public static Transform FindDeep(Transform t, string n)
        {
            if (t.name == n) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), n); if (r != null) return r; }
            return null;
        }
        public static void Flap(Transform l, Transform r, float angle)
        {
            if (l != null) l.localRotation = Quaternion.Euler(angle, 0, 0);
            if (r != null) r.localRotation = Quaternion.Euler(-angle, 0, 0);
        }
    }

    /// <summary>Little cubes that fly apart. Used for explosions and hit sparks.</summary>
    public class Debris : MonoBehaviour
    {
        Vector3 vel; float life, max;
        public static void Burst(Vector2 pos, Color c, int count, float power = 6f, float size = 0.3f)
        {
            for (int i = 0; i < count; i++)
            {
                var t = ModelBuilder.Part(null, PrimitiveType.Cube, pos, Vector3.one * size * Random.Range(0.5f, 1.4f), c,
                                          Random.insideUnitSphere * 360f, true);
                var d = t.gameObject.AddComponent<Debris>();
                d.vel = Random.insideUnitSphere * power; d.max = d.life = Random.Range(0.4f, 0.9f);
            }
        }
        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0) { Destroy(gameObject); return; }
            transform.position += vel * Time.deltaTime;
            transform.Rotate(300 * Time.deltaTime, 200 * Time.deltaTime, 0);
            transform.localScale *= 1f - 1.5f * Time.deltaTime;
        }
    }

    public class Projectile : MonoBehaviour
    {
        public Vector2 pos, vel;
        public float radius = 0.3f, damage = 1, life = 5, gravity;
        public bool friendly;
        // vertical danger column (lightning / laser): harmless warning line for `delay` seconds, then deadly for `life`
        public bool column; public float delay, width = 2f;
        Transform vis;

        public static Projectile Spawn(Vector2 pos, Vector2 vel, bool friendly, Color c, float size = 0.35f, float damage = 1, bool oval = true)
        {
            var vis = ModelBuilder.BuildProjectile(c, size, oval);
            var p = vis.gameObject.AddComponent<Projectile>();
            p.vis = vis; p.pos = pos; p.vel = vel; p.friendly = friendly; p.damage = damage; p.radius = size * 0.8f;
            if (vel.sqrMagnitude > 0.01f) vis.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            p.Place();
            return p;
        }

        public static Projectile Column(float x, Color c, float delay, float duration, float width)
        {
            var root = new GameObject("Column").transform;
            var p = root.gameObject.AddComponent<Projectile>();
            p.vis = ModelBuilder.Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 40f, 0.3f), c, default(Vector3), true);
            p.column = true; p.pos = new Vector2(x, 0); p.delay = delay; p.life = duration; p.width = width; p.friendly = false;
            p.Place();
            return p;
        }

        void Place() { transform.position = new Vector3(pos.x, pos.y, 0); }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || !gm.Running) return;
            float dt = Time.deltaTime;
            if (column)
            {
                if (delay > 0) { delay -= dt; if (delay <= 0) vis.localScale = new Vector3(width, 40f, 0.6f); Place(); return; }
                life -= dt; if (life <= 0) { Destroy(gameObject); return; }
                var pl = gm.Player;
                if (pl != null && pl.Alive && Mathf.Abs(pl.pos.x - pos.x) < width * 0.5f + pl.radius) pl.Hit(1);
                return;
            }
            vel.y -= gravity * dt;
            pos += vel * dt;
            life -= dt;
            if (life <= 0 || Mathf.Abs(pos.x) > gm.HalfW + 3 || Mathf.Abs(pos.y) > gm.HalfH + 3) { Destroy(gameObject); return; }
            Place();
            if (friendly)
            {
                for (int i = 0; i < gm.Enemies.Count; i++)
                {
                    var e = gm.Enemies[i];
                    if ((e.pos - pos).sqrMagnitude < (e.radius + radius) * (e.radius + radius)) { e.Hit(damage); Destroy(gameObject); return; }
                }
                var b = gm.Boss;
                if (b != null && b.Targetable && Mathf.Abs(b.pos.x - pos.x) < b.half.x + radius && Mathf.Abs(b.pos.y - pos.y) < b.half.y + radius)
                { b.Hit(damage); Debris.Burst(pos, Color.white, 3, 4f, 0.15f); Destroy(gameObject); }
            }
            else
            {
                var pl = gm.Player;
                if (pl != null && pl.Alive && (pl.pos - pos).sqrMagnitude < (pl.radius + radius) * (pl.radius + radius))
                { pl.Hit(1); Destroy(gameObject); }
            }
        }
    }

    public enum Move { Straight, Wave, Dive, Shooter, Zigzag }

    public class Enemy : MonoBehaviour
    {
        public Vector2 pos; public float radius = 0.9f; public int hp = 1;
        public Move move; public float speed = 4f; public int score = 100;
        int era; float t, baseY, fireT, amp, phase; bool dived; Transform wl, wr, model, prop; Color color;
        float holdX;

        public static Enemy Spawn(int era, Move move, Vector2 pos, int hp, float speed, Color tint)
        {
            var vis = ModelBuilder.BuildEnemy(era, 0, tint);
            var e = vis.gameObject.AddComponent<Enemy>();
            e.era = era; e.move = move; e.pos = pos; e.baseY = pos.y; e.hp = hp; e.speed = speed; e.color = tint;
            e.wl = Util.FindDeep(vis, "wingL"); e.wr = Util.FindDeep(vis, "wingR"); e.prop = Util.FindDeep(vis, "prop");
            e.model = Util.FindDeep(vis, "model");
            e.amp = Random.Range(1.5f, 3f); e.phase = Random.value * 6f;
            e.fireT = Random.Range(0.8f, 1.8f);
            e.holdX = GameManager.I.HalfW - Random.Range(2f, 7f);
            e.transform.position = pos;
            GameManager.I.Enemies.Add(e);
            return e;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm.Running) return;
            float dt = Time.deltaTime; t += dt;
            float vy = 0;
            switch (move)
            {
                case Move.Straight: pos.x -= speed * dt; break;
                case Move.Wave:
                    pos.x -= speed * dt; float ny = baseY + Mathf.Sin(t * 2.2f + phase) * amp; vy = (ny - pos.y) / Mathf.Max(dt, 0.001f); pos.y = ny; break;
                case Move.Zigzag:
                    pos.x -= speed * dt; vy = Mathf.Sign(Mathf.Sin(t * 1.6f + phase)) * speed * 0.8f; pos.y += vy * dt; break;
                case Move.Dive:
                    pos.x -= speed * dt * (dived ? 1.4f : 0.8f);
                    if (!dived && pos.x < gm.HalfW * 0.7f && gm.Player != null) dived = true;
                    if (dived && gm.Player != null) { vy = Mathf.Clamp(gm.Player.pos.y - pos.y, -1f, 1f) * speed * 0.9f; pos.y += vy * dt; }
                    break;
                case Move.Shooter:
                    if (pos.x > holdX) pos.x -= speed * 1.4f * dt; else if (t > 9f) pos.x -= speed * dt;
                    pos.y = baseY + Mathf.Sin(t * 1.3f + phase) * 1.2f;
                    fireT -= dt;
                    if (fireT <= 0 && pos.x < gm.HalfW - 1 && gm.Player != null)
                    {
                        fireT = Random.Range(1.4f, 2.2f);
                        Vector2 d = (gm.Player.pos - pos).normalized;
                        Projectile.Spawn(pos + d, d * (6f + era), false, color + new Color(0.4f, 0.4f, 0.4f), 0.3f);
                    }
                    break;
            }
            if (pos.x < -gm.HalfW - 4 || pos.y < -gm.HalfH - 4 || pos.y > gm.HalfH + 4) { Remove(); return; }
            transform.position = new Vector3(pos.x, pos.y, 0);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(vy * 4f, -30f, 30f));
            Util.Flap(wl, wr, Mathf.Sin(t * 12f + phase) * 35f);
            if (prop != null) prop.Rotate(1500 * dt, 0, 0);

            var pl = gm.Player;
            if (pl != null && pl.Alive && (pl.pos - pos).sqrMagnitude < (pl.radius + radius) * (pl.radius + radius))
            { pl.Hit(1); Die(false); }
        }

        void Remove() { GameManager.I.Enemies.Remove(this); Destroy(gameObject); }

        public void Hit(float dmg)
        {
            hp -= Mathf.CeilToInt(dmg);
            Debris.Burst(pos, Color.white, 3, 4f, 0.15f);
            if (hp <= 0) Die(true);
        }

        void Die(bool byPlayer)
        {
            Debris.Burst(pos, color + new Color(0.3f, 0.2f, 0.1f), 12, 7f);
            Debris.Burst(pos, new Color(1f, 0.7f, 0.2f), 6, 5f, 0.4f);
            if (byPlayer)
            {
                GameManager.I.AddScore(score);
                if (Random.value < 0.08f) Pickup.Spawn(pos);
            }
            Remove();
        }
    }

    public class Pickup : MonoBehaviour
    {
        Vector2 pos; float t;
        public static void Spawn(Vector2 pos)
        {
            var v = ModelBuilder.BuildPickup(); var p = v.gameObject.AddComponent<Pickup>(); p.pos = pos; v.position = pos;
        }
        void Update()
        {
            var gm = GameManager.I; if (!gm.Running) return;
            t += Time.deltaTime; pos.x -= 3.5f * Time.deltaTime; pos.y += Mathf.Sin(t * 3f) * 0.02f;
            transform.position = pos; transform.Rotate(0, 120 * Time.deltaTime, 0);
            if (pos.x < -gm.HalfW - 2) { Destroy(gameObject); return; }
            var pl = gm.Player;
            if (pl != null && pl.Alive && (pl.pos - pos).magnitude < 1.5f) { pl.Heal(1); gm.AddScore(50); Destroy(gameObject); }
        }
    }
}
