using System;
using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Deterministic <see cref="IHealth"/> for tests and for modules built before the health module exists.
    /// Subtracts the raw <see cref="DamageInfo.Amount"/> (no region or protection multipliers unless a test sets
    /// <see cref="RegionMultiplier"/>), records every hit, and never opens wounds unless <see cref="Wounds"/> is set.
    /// Raises plain C# events; it does not publish on the event bus (no installer until the bus is on main).
    /// </summary>
    public sealed class FakeHealth : IHealth
    {
        private readonly List<DamageInfo> _hits = new List<DamageInfo>();
        private float _health;
        private float _maxHealth;

        public FakeHealth(string id = "player", float maxHealth = HealthLimits.DefaultMaxHealth)
        {
            DamageableId = id ?? string.Empty;
            _maxHealth = Mathf.Max(HealthLimits.MinMaxHealth, maxHealth);
            _health = _maxHealth;
        }

        public string DamageableId { get; }

        public float Health => _health;
        public float MaxHealth => _maxHealth;
        public float Health01 => HealthLimits.To01(_health, _maxHealth);
        public bool IsDead => _health <= 0f;

        /// <summary>When true every hit is ignored (debug god mode, cutscenes).</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Optional per-region multiplier for tests (for example head x3). Null means x1 everywhere.</summary>
        public Func<BodyRegion, float> RegionMultiplier { get; set; }

        /// <summary>Optional wound service; when set, located hits without <see cref="DamageFlags.NoWound"/> open a
        /// wound chosen by <see cref="WoundFor"/>.</summary>
        public IWoundService Wounds { get; set; }

        /// <summary>Every hit received, including ignored ones, in order.</summary>
        public IReadOnlyList<DamageInfo> Hits => _hits;

        /// <summary>Raised for every hit that was not ignored.</summary>
        public event Action<DamageInfo, DamageResult> Damaged;

        /// <summary>Raised once when health reaches zero.</summary>
        public event Action<DamageInfo> Died;

        public DamageResult TakeDamage(in DamageInfo damage)
        {
            _hits.Add(damage);
            if (IsDead || Invulnerable)
                return DamageResult.IgnoredHit(_health);

            var multiplier = RegionMultiplier != null ? Mathf.Max(0f, RegionMultiplier(damage.Region)) : 1f;
            var before = _health;
            _health = HealthLimits.Clamp(_health - Mathf.Max(0f, damage.Amount) * multiplier, _maxHealth);

            var woundId = WoundState.NoWound;
            if (Wounds != null && damage.Region != BodyRegion.None && !damage.Has(DamageFlags.NoWound)
                && !damage.Has(DamageFlags.OverTime))
            {
                var type = WoundFor(damage.Type);
                if (type != WoundType.None)
                {
                    var severity = Mathf.Clamp01(damage.Amount / _maxHealth);
                    var retained = damage.Type == DamageType.Ballistic && damage.Has(DamageFlags.Projectile);
                    woundId = Wounds.Open(type, damage.Region, severity,
                        string.IsNullOrEmpty(damage.WeaponId) ? damage.SourceId : damage.WeaponId, retained);
                }
            }

            var result = new DamageResult
            {
                Applied = before - _health,
                Remaining = _health,
                Killed = before > 0f && _health <= 0f,
                WoundId = woundId,
            };
            Damaged?.Invoke(damage, result);
            if (result.Killed)
                Died?.Invoke(damage);
            return result;
        }

        public float Heal(float amount, string sourceId)
        {
            if (IsDead || amount <= 0f)
                return 0f;
            var before = _health;
            _health = HealthLimits.Clamp(_health + amount, _maxHealth);
            return _health - before;
        }

        public void Kill(DamageType cause, string sourceId)
        {
            if (IsDead)
                return;
            var info = DamageInfo.Unlocated(_health, cause, sourceId).With(DamageFlags.IgnoresProtection);
            _health = 0f;
            Died?.Invoke(info);
        }

        public void Revive(float health)
        {
            _health = HealthLimits.Clamp(Mathf.Max(HealthLimits.MinMaxHealth, health), _maxHealth);
        }

        /// <summary>Test setter. Clamped to 0..max.</summary>
        public void SetHealth(float health)
        {
            _health = HealthLimits.Clamp(health, _maxHealth);
        }

        /// <summary>Test setter. Health is clamped to the new max.</summary>
        public void SetMaxHealth(float maxHealth)
        {
            _maxHealth = Mathf.Max(HealthLimits.MinMaxHealth, maxHealth);
            _health = HealthLimits.Clamp(_health, _maxHealth);
        }

        /// <summary>The simple damage-to-wound table the fake uses. The real health module will weigh severity,
        /// region and weapon too.</summary>
        public static WoundType WoundFor(DamageType type)
        {
            switch (type)
            {
                case DamageType.Ballistic:
                case DamageType.Shot:
                    return WoundType.Gunshot;
                case DamageType.Slash: return WoundType.Laceration;
                case DamageType.Pierce: return WoundType.Puncture;
                case DamageType.Blunt: return WoundType.Bruise;
                case DamageType.Bite: return WoundType.Bite;
                case DamageType.Fall:
                case DamageType.Crush:
                    return WoundType.Fracture;
                case DamageType.Burn:
                case DamageType.Explosion:
                    return WoundType.Burn;
                case DamageType.Cold: return WoundType.Frostbite;
                case DamageType.Venom: return WoundType.Snakebite;
                default: return WoundType.None;
            }
        }
    }
}
