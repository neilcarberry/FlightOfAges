using System;
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    public struct DamageInfo { public float Amount; public Entity Source; }

    /// <summary>Intercepts damage before it lands (shield, armour...). Return false to cancel the hit.</summary>
    public interface IDamageFilter { bool Filter(ref DamageInfo d); }

    /// <summary>Hit points. Everything that can be hurt has one; other components hook its events and filters.</summary>
    public class Health : EntityComponent
    {
        public float Hp, Max, Invuln, BurnMul = 1f;
        /// <summary>False while the entity cannot be hit at all (a boss that is still flying in).</summary>
        public bool Targetable = true;
        public bool DespawnOnDeath = true;
        public readonly List<IDamageFilter> Filters = new List<IDamageFilter>();
        /// <summary>Called when hp reaches zero; return true to cancel the death (revive).</summary>
        public readonly List<Func<Health, bool>> DeathInterceptors = new List<Func<Health, bool>>();
        public event Action<Health, DamageInfo> Damaged;
        public event Action<Health, DamageInfo> Died;
        bool dying;

        public bool Alive { get { return Hp > 0 && !dying; } }
        public float Fraction { get { return Max <= 0 ? 0 : Mathf.Clamp01(Hp / Max); } }

        public void Init(float max) { Max = Hp = max; }

        /// <summary>Apply a hit. `direct` skips invulnerability and filters (damage over time, bombs).</summary>
        public bool Damage(float amount, Entity source = null, bool direct = false)
        {
            if (!Alive || !Targetable) return false;
            var d = new DamageInfo { Amount = amount, Source = source };
            if (!direct)
            {
                if (Invuln > 0) return false;
                for (int i = 0; i < Filters.Count; i++) if (!Filters[i].Filter(ref d)) return false;
            }
            Hp -= d.Amount;
            if (Damaged != null) Damaged(this, d);
            if (Hp <= 0)
            {
                for (int i = 0; i < DeathInterceptors.Count; i++) if (DeathInterceptors[i](this)) return true;
                dying = true;
                if (Died != null) Died(this, d);
                EventBus.Publish(new EntityKilled { Victim = E, Killer = d.Source });
                if (DespawnOnDeath) E.Despawn();
            }
            return true;
        }

        public void Heal(float n) { Hp = Mathf.Min(Max, Hp + n); }
        public override void Tick(float dt) { if (Invuln > 0) Invuln -= dt; }
    }
}