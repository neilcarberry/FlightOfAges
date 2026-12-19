using System.Collections;
using UnityEngine;

namespace SkyAges
{
    public class Boss : MonoBehaviour
    {
        public Vector2 pos, half; public float hp, maxHp;
        public bool Targetable { get; private set; }
        BossKind kind; int era; Transform model, wl, wr, core; Renderer[] rends;
        float t, targetY, punch; bool dead; float restX;
        enum Pat { Aimed, Spread, Lightning, Bombs, Charge, Minions, Ring }
        Pat[] pats;
        Color shotColor, warnColor;

        public int Phase { get { float r = hp / maxHp; return r > 0.66f ? 0 : r > 0.33f ? 1 : 2; } }

        public static Boss Spawn(int era)
        {
            var def = Eras.All[era];
            var vis = ModelBuilder.BuildBoss(def.boss);
            var b = vis.gameObject.AddComponent<Boss>();
            b.kind = def.boss; b.era = era;
            b.model = Util.FindDeep(vis, "model");
            b.wl = Util.FindDeep(vis, "wingL"); b.wr = Util.FindDeep(vis, "wingR"); b.core = Util.FindDeep(vis, "core");
            b.rends = vis.GetComponentsInChildren<Renderer>();
            b.maxHp = b.hp = Mathf.Round(Player.Dps(era) * (18f + era * 2f));
            b.Setup();
            b.pos = new Vector2(GameManager.I.HalfW + 10f, 0);
            vis.position = b.pos;
            GameManager.I.Boss = b;
            b.StartCoroutine(b.Run());
            return b;
        }

        void Setup()
        {
            Pat[][] table = {
                new[]{ Pat.Spread, Pat.Lightning, Pat.Aimed, Pat.Charge },            // thunderbird
                new[]{ Pat.Aimed, Pat.Spread, Pat.Charge, Pat.Minions },              // dragon
                new[]{ Pat.Bombs, Pat.Aimed, Pat.Minions, Pat.Spread },               // zeppelin
                new[]{ Pat.Bombs, Pat.Spread, Pat.Minions, Pat.Aimed },               // bomber
                new[]{ Pat.Aimed, Pat.Lightning, Pat.Charge, Pat.Ring },              // stealth
                new[]{ Pat.Ring, Pat.Lightning, Pat.Minions, Pat.Spread },            // station
                new[]{ Pat.Ring, Pat.Spread, Pat.Lightning, Pat.Minions, Pat.Charge } // dreadnought
            };
            pats = table[(int)kind];
            Vector2[] halves = { new Vector2(3.4f, 2.4f), new Vector2(3.8f, 2.2f), new Vector2(4.6f, 2.2f), new Vector2(4.2f, 1.6f),
                                 new Vector2(3.6f, 1.6f), new Vector2(3.4f, 3.4f), new Vector2(4.6f, 2.6f) };
            half = halves[(int)kind];
            Color[] shots = { new Color(1f, 0.85f, 0.2f), new Color(1f, 0.45f, 0.1f), new Color(1f, 0.7f, 0.3f), new Color(1f, 0.4f, 0.3f),
                              new Color(1f, 0.2f, 0.4f), new Color(1f, 0.35f, 0.25f), new Color(0.6f, 1f, 0.3f) };
            shotColor = shots[(int)kind];
            warnColor = kind == BossKind.Thunderbird ? new Color(0.6f, 0.85f, 1f) : shotColor;
            restX = GameManager.I.HalfW - half.x - 1.5f;
        }

        IEnumerator Run()
        {
            var gm = GameManager.I;
            gm.Announce(Eras.All[era].bossName, "WARNING");
            while (pos.x > restX) { Glide(); pos.x -= 7f * Time.deltaTime; yield return null; while (!gm.Running) yield return null; }
            Targetable = true;
            yield return Wait(1f);
            int i = 0;
            while (!dead)
            {
                var p = pats[i++ % pats.Length];
                int ph = Phase;
                yield return Do(p, ph);
                yield return Wait(Mathf.Lerp(1.6f, 0.7f, ph / 2f));
            }
        }

        IEnumerator Wait(float s)
        {
            while (s > 0) { if (GameManager.I.Running) s -= Time.deltaTime; yield return null; }
        }

        Vector2 Muzzle() { return pos + new Vector2(-half.x, 0); }

        IEnumerator Do(Pat p, int ph)
        {
            var gm = GameManager.I;
            switch (p)
            {
                case Pat.Aimed:
                    for (int i = 0; i < 4 + ph * 2; i++)
                    {
                        if (gm.Player != null) { Vector2 d = (gm.Player.pos - Muzzle()).normalized; Projectile.Spawn(Muzzle(), d * (9f + ph * 1.5f), false, shotColor, 0.45f); }
                        yield return Wait(0.3f);
                    }
                    break;
                case Pat.Spread:
                    for (int w = 0; w < 2 + ph; w++)
                    {
                        int n = 5 + ph * 2; float arc = 70f;
                        for (int i = 0; i < n; i++)
                        {
                            float a = 180f + Mathf.Lerp(-arc / 2, arc / 2, i / (float)(n - 1));
                            Projectile.Spawn(Muzzle(), new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 7.5f, false, shotColor, 0.4f);
                        }
                        yield return Wait(0.8f);
                    }
                    break;
                case Pat.Lightning:
                    for (int i = 0; i < 3 + ph * 2; i++)
                    {
                        float x = gm.Player != null && i % 2 == 0 ? gm.Player.pos.x : Random.Range(-gm.HalfW + 2, gm.HalfW - 2);
                        Projectile.Column(x, warnColor, 1.0f, 0.35f, 2.2f);
                        yield return Wait(0.55f);
                    }
                    yield return Wait(0.8f);
                    break;
                case Pat.Bombs:
                    for (int i = 0; i < 5 + ph * 2; i++)
                    {
                        var b = Projectile.Spawn(pos + new Vector2(Random.Range(-half.x, half.x), -half.y * 0.5f), new Vector2(-2f, 0), false, shotColor, 0.5f, 1, false);
                        b.gravity = 9f; b.life = 4f;
                        yield return Wait(0.4f);
                    }
                    break;
                case Pat.Charge:
                {
                    float ty = gm.Player != null ? gm.Player.pos.y : 0;
                    targetY = Mathf.Clamp(ty, -gm.HalfH + half.y + 1.5f, gm.HalfH - half.y);
                    yield return Wait(0.9f);
                    float dashTo = -gm.HalfW + half.x + 1f;
                    while (pos.x > dashTo) { if (gm.Running) pos.x -= (16f + ph * 3f) * Time.deltaTime; yield return null; }
                    yield return Wait(0.3f);
                    while (pos.x < restX) { if (gm.Running) pos.x += 8f * Time.deltaTime; yield return null; }
                    pos.x = restX;
                    break;
                }
                case Pat.Minions:
                    for (int i = 0; i < 2 + ph; i++)
                    {
                        int e = Mathf.Max(0, era);
                        var en = Enemy.Spawn(e, Move.Dive, pos + new Vector2(-half.x, Random.Range(-2f, 2f)), 1 + era / 2, 6f, Eras.All[e].enemyColor);
                        yield return Wait(0.5f);
                    }
                    break;
                case Pat.Ring:
                    for (int w = 0; w < 2 + ph; w++)
                    {
                        int n = 10 + ph * 3; float off = Random.value * 360f;
                        for (int i = 0; i < n; i++)
                        {
                            float a = off + i * 360f / n;
                            Projectile.Spawn(pos, new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 6.5f, false, shotColor, 0.4f, 1, false).life = 6f;
                        }
                        yield return Wait(0.9f);
                    }
                    break;
            }
        }

        void Glide()
        {
            transform.position = new Vector3(pos.x, pos.y, 0);
            Util.Flap(wl, wr, Mathf.Sin(t * 4f) * 30f);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm.Running || dead) return;
            float dt = Time.deltaTime; t += dt;
            if (Targetable)
            {
                // idle hover: drift toward targetY, which wanders unless a pattern set it
                if (Mathf.Abs(targetY - pos.y) < 0.3f || t % 5f < dt) targetY = Random.Range(-gm.HalfH * 0.4f, gm.HalfH * 0.4f);
                pos.y = Mathf.MoveTowards(pos.y, targetY, (2.5f + Phase) * dt);
                var pl = gm.Player;
                if (pl != null && pl.Alive && Mathf.Abs(pl.pos.x - pos.x) < half.x + pl.radius && Mathf.Abs(pl.pos.y - pos.y) < half.y + pl.radius) pl.Hit(1);
            }
            float s = 1f + (punch > 0 ? 0.04f : 0f); punch -= dt;
            if (model != null) model.localScale = Vector3.one * s;
            if (core != null) core.localScale = core.localScale; // placeholder for future core pulse
            Glide();
            var prop = Util.FindDeep(transform, "prop"); if (prop != null) prop.Rotate(1200 * dt, 0, 0);
        }

        public void Hit(float dmg)
        {
            if (dead || !Targetable) return;
            hp -= dmg; punch = 0.06f;
            if (hp <= 0) StartCoroutine(Die());
        }

        IEnumerator Die()
        {
            dead = true; Targetable = false;
            var gm = GameManager.I;
            gm.ClearHostiles();
            for (int i = 0; i < 18; i++)
            {
                Debris.Burst(pos + new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y)), new Color(1f, 0.6f, 0.2f), 10, 9f, 0.6f);
                gm.Shake(0.4f);
                float w = 0.12f; while (w > 0) { w -= Time.deltaTime; yield return null; }
            }
            Debris.Burst(pos, Color.white, 60, 14f, 0.7f);
            gm.AddScore(5000);
            gm.Boss = null;
            Destroy(gameObject);
            gm.BossDefeated();
        }
    }
}
