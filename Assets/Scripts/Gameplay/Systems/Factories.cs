using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Builds enemy entities from definitions: the common parts first, then the type's own recipe.</summary>
    public static class EnemyFactory
    {
        public static Entity Spawn(EnemyDef def, EraDef era, Vector2 pos, float hpBase, float speed)
        {
            Color tint = def.TintFn != null ? def.TintFn(era.EnemyColor) : era.EnemyColor;
            float size = def.Size * ModelScale.Enemy;
            var e = Entity.Create("enemy:" + def.Id, Team.Enemy, pos);
            e.EraIndex = era.Index; e.Radius = Mathf.Max(0.4f, 0.9f * size);
            var visual = era.EnemyModel(tint); visual.localScale = Vector3.one * size; e.SetVisual(visual);

            e.Add<Health>().Init(Mathf.Max(1f, Mathf.Round(hpBase * def.HpMul)));
            e.Add<Bounty>().Score = def.Score;
            var burst = e.Add<DeathBurst>(); burst.Color = tint + new Color(0.3f, 0.2f, 0.1f); burst.Size = 0.3f * Mathf.Max(1f, size * 0.7f / 0.7f * 0.7f);
            e.Add<DamageSparks>(); e.Add<HpBar>();
            e.Add<ModelRig>().AutoFlap = true;
            e.Add<OffscreenDespawn>();
            e.Add<ContactDamage>();
            if (def.Compose != null) def.Compose(e, new EnemyCtx { Era = era, Speed = speed, BaseHp = hpBase, Tint = tint });
            return e;
        }
    }

    /// <summary>Builds the player from the era plus whatever upgrades have been bought.</summary>
    public static class PlayerFactory
    {
        public static Entity Create(EraDef era)
        {
            Prim.Era = era.Index;
            var e = Entity.Create("player", Team.Player, new Vector2(-Arena.HalfW * 0.6f, 0));
            e.EraIndex = era.Index; e.Radius = era.PlayerRadius * ModelScale.Player;
            var visual = era.PlayerModel(); visual.localScale = Vector3.one * ModelScale.Player; e.SetVisual(visual);

            var health = e.Add<Health>(); health.DespawnOnDeath = false;
            var stats = e.Add<PlayerStats>();
            var rig = e.Add<ModelRig>(); rig.YAxisFlap = era.ProneFlapAxis; rig.TiltFactor = 2.5f; rig.TiltMax = 25f; rig.PropSpin = 1800f;
            e.Add<FlightMotor>().Era = era;
            e.Add<PlayerWeapon>().Era = era;
            e.Add<PlayerView>();

            // apply every purchased upgrade that applies here: the general ones plus this era's own
            var ctx = new UpgradeCtx { Player = e, Stats = stats, Era = era };
            foreach (var def in ContentDb.Upgrades.All)
            {
                if (!def.General && def.EraIndex != era.Index) continue;
                int lv = Progress.Level(def);
                if (lv <= 0) continue;
                ctx.Def = def; def.Mech.Apply(ctx, lv);
            }
            health.Init(stats.MaxHp);
            health.Invuln = 1.5f;
            return e;
        }
    }

    public static class BossFactory
    {
        public static Entity Spawn(EraDef era)
        {
            var def = ContentDb.Bosses.Get(era.BossId);
            var e = Entity.Create("boss", Team.Enemy, new Vector2(Arena.HalfW + 10f, 0));
            e.EraIndex = era.Index;
            e.Half = def.Half * ModelScale.Boss;
            var visual = def.Model(); visual.localScale = Vector3.one * ModelScale.Boss; e.SetVisual(visual);

            var stats = Run.Stats; float power = stats != null ? stats.PowerFactor : 1f;
            var health = e.Add<Health>();
            health.Init(Mathf.Round(PlayerWeapon.Dps(era) * (18f + era.Index * 2f) * Mathf.Lerp(1f, power, 0.6f)));
            health.DespawnOnDeath = false; health.Targetable = false; health.BurnMul = 2.5f;
            var rig = e.Add<ModelRig>(); rig.AutoFlap = true; rig.FlapRate = 4f; rig.FlapAmp = 30f; rig.TiltFactor = 0f; rig.PropSpin = 1200f;
            e.Add<ContactDamage>().SelfDamage = 0f;
            e.Get<ContactDamage>().Cooldown = 0.05f;
            e.Add<BossBrain>().Def = def;
            Run.Boss = e;
            EventBus.Publish(new BossSpawned { Boss = e });
            return e;
        }
    }
}