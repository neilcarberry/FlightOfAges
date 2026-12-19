using UnityEngine;

namespace SkyAges
{
    public class Player : MonoBehaviour
    {
        public Vector2 pos; public float radius = 0.8f;
        public int hp, maxHp = 5; public bool Alive { get { return hp > 0; } }
        EraDef era; int eraIndex; float vy, fireT, invuln, flapT, t;
        Transform wl, wr, wing, prop, visual;
        static readonly Color[] shotColors = {
            new Color(0.75f,0.75f,0.7f), new Color(0.8f,0.55f,0.25f), new Color(1f,0.95f,0.4f), new Color(1f,0.7f,0.2f),
            new Color(0.9f,0.95f,1f), new Color(0.3f,0.9f,1f), new Color(0.5f,1f,0.3f) };

        public static Player Create(int eraIndex)
        {
            var vis = ModelBuilder.BuildPlayer(eraIndex);
            var p = vis.gameObject.AddComponent<Player>();
            p.eraIndex = eraIndex; p.era = Eras.All[eraIndex];
            p.wl = Util.FindDeep(vis, "wingL"); p.wr = Util.FindDeep(vis, "wingR"); p.wing = Util.FindDeep(vis, "wing");
            p.prop = Util.FindDeep(vis, "prop");
            p.hp = p.maxHp; p.pos = new Vector2(-GameManager.I.HalfW * 0.6f, 0);
            p.invuln = 1.5f;
            return p;
        }

        /// <summary>Damage output per second at perfect accuracy; bosses are sized from this.</summary>
        public static float Dps(int eraIndex) { return ShotCount(eraIndex) / Eras.All[eraIndex].fireInterval; }
        public static int ShotCount(int eraIndex) { return eraIndex >= 5 ? 3 : eraIndex >= 3 ? 2 : 1; }

        public void Heal(int n) { hp = Mathf.Min(maxHp, hp + n); }

        public void Hit(int dmg)
        {
            if (invuln > 0 || !Alive) return;
            hp -= dmg; invuln = 1.6f;
            Debris.Burst(pos, new Color(1f, 0.3f, 0.2f), 10, 6f);
            GameManager.I.Shake(0.5f);
            if (hp <= 0)
            {
                Debris.Burst(pos, new Color(1f, 0.6f, 0.2f), 30, 10f, 0.5f);
                gameObject.SetActive(false);
                GameManager.I.PlayerDied();
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm.Running || !Alive) return;
            float dt = Time.deltaTime; t += dt;
            float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
            bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || v > 0.3f;
            bool jumpHeld = Input.GetButton("Jump");
            bool jumpDown = Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            bool fire = Input.GetButton("Fire1") || Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.X)
                        || (era.flight == FlightMode.Thrust && jumpHeld);

            pos.x += h * era.moveSpeed * dt;
            switch (era.flight)
            {
                case FlightMode.Flap:
                    vy -= era.gravity * dt;
                    if (jumpDown) { vy = era.flapImpulse; flapT = 0.35f; }
                    vy = Mathf.Clamp(vy, -14f, era.flapImpulse);
                    break;
                case FlightMode.Glide:
                    vy -= era.gravity * dt;
                    if (up || jumpHeld) { vy += era.liftAccel * dt; flapT = 0.1f; }
                    if (v < -0.3f) vy -= 8f * dt;
                    vy = Mathf.Clamp(vy, -9f, 7f);
                    break;
                default:
                    vy = Mathf.MoveTowards(vy, v * era.moveSpeed, 45f * dt);
                    break;
            }
            pos.y += vy * dt;

            float floor = era.hasGround ? -gm.HalfH + 1.2f + radius : -gm.HalfH + 0.8f;
            if (pos.y < floor)
            {
                pos.y = floor;
                if (era.hasGround && era.flight != FlightMode.Thrust) { vy = 8f; Hit(1); }
                else if (era.hasGround) { vy = 6f; Hit(1); }
                else vy = Mathf.Max(vy, 0);
            }
            if (pos.y > gm.HalfH - 0.8f) { pos.y = gm.HalfH - 0.8f; vy = Mathf.Min(vy, 0); }
            pos.x = Mathf.Clamp(pos.x, -gm.HalfW + 1.5f, gm.HalfW - 1.5f);

            fireT -= dt;
            if (fire && fireT <= 0) { fireT = era.fireInterval; Shoot(); }
            if (invuln > 0) invuln -= dt;

            // visuals
            transform.position = new Vector3(pos.x, pos.y, 0);
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(vy * 2.5f, -25f, 25f));
            if (wl != null) { float a = flapT > 0 ? Mathf.Sin((0.35f - flapT) / 0.35f * Mathf.PI) * 55f - 15f : -10f + Mathf.Sin(t * 3f) * 5f; Util.Flap(wl, wr, a); }
            if (wing != null) wing.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 3f, 0, 0);
            if (flapT > 0) flapT -= dt;
            if (prop != null) prop.Rotate(1800 * dt, 0, 0);
            bool show = invuln <= 0 || Mathf.FloorToInt(t * 20f) % 2 == 0;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = show;
        }

        void Shoot()
        {
            int n = ShotCount(eraIndex);
            Color c = shotColors[eraIndex];
            float speed = 18f + eraIndex * 1.5f;
            float size = eraIndex == 0 ? 0.4f : 0.3f;
            for (int i = 0; i < n; i++)
            {
                float ang = n == 1 ? 0 : (n == 2 ? (i == 0 ? -2f : 2f) : (i - 1) * 7f);
                float yoff = n == 2 ? (i == 0 ? -0.35f : 0.35f) : 0;
                var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var p = Projectile.Spawn(pos + new Vector2(1.2f, yoff), dir * speed, true, c, size, 1, eraIndex != 0);
                p.life = 2f;
                if (eraIndex == 0) p.gravity = 4f; // thrown stones arc slightly
            }
        }
    }
}
