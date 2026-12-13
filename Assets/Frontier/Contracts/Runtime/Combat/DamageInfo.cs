using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Extra facts about a hit that the receiver may care about. Combine with |.</summary>
    [Flags]
    public enum DamageFlags
    {
        None = 0,

        /// <summary>Dealt by a projectile (ball, bullet, pellet, arrow).</summary>
        Projectile = 1 << 0,

        /// <summary>The shooter did not mean it: accidental discharge, a fumble while loading.</summary>
        Accidental = 1 << 1,

        /// <summary>The damage repeats over time (bleeding, venom, burning). Do not play a hit reaction for it.</summary>
        OverTime = 1 << 2,

        /// <summary>The hit is too weak to break the skin (spent ball, padded by a buffalo coat). No wound.</summary>
        NoWound = 1 << 3,

        /// <summary>Self-inflicted: burst barrel, falling, the player's own fire.</summary>
        SelfInflicted = 1 << 4,

        /// <summary>Ignores armour and clothing (bleeding, disease, drowning).</summary>
        IgnoresProtection = 1 << 5,
    }

    /// <summary>
    /// One hit, as the attacker or hazard reports it. The receiver (<see cref="IDamageable"/>) decides what it does:
    /// how much health is lost after protection and region multipliers, and which wound, if any, it opens.
    /// <para>Units: <see cref="Amount"/> is raw health points before multipliers (a healthy adult has
    /// <see cref="HealthLimits.DefaultMaxHealth"/>). Positions are world space metres. Speed in metres per second.</para>
    /// <para>Plain data, safe to copy and to put in events. Ids are strings so saves and logs can store them.</para>
    /// </summary>
    [Serializable]
    public struct DamageInfo
    {
        /// <summary>Raw damage in health points, before the receiver's region and protection multipliers. Never negative.</summary>
        public float Amount;

        public DamageType Type;

        /// <summary>Where it landed. <see cref="BodyRegion.None"/> for whole-body damage.</summary>
        public BodyRegion Region;

        /// <summary>World-space impact point. Zero when the damage is not located.</summary>
        public Vector3 Point;

        /// <summary>Normalised direction the hit travelled (attacker towards target). Zero when not located.</summary>
        public Vector3 Direction;

        /// <summary>Projectile speed at impact in metres per second; 0 for melee and non-projectile damage.</summary>
        public float ImpactSpeedMetresPerSecond;

        /// <summary>Stable id of whoever or whatever caused it: "player", an animal agent id, "hazard.wagon".
        /// Empty when unknown.</summary>
        public string SourceId;

        /// <summary><see cref="WeaponDefinition"/> id ("weapon.hawken_rifle"), or empty for no weapon.</summary>
        public string WeaponId;

        public WeaponClass WeaponClass;

        public DamageFlags Flags;

        public bool Has(DamageFlags flag)
        {
            return (Flags & flag) == flag;
        }

        /// <summary>Whole-body damage with no location, such as bleeding, starvation or drowning.</summary>
        public static DamageInfo Unlocated(float amount, DamageType type, string sourceId)
        {
            return new DamageInfo
            {
                Amount = Mathf.Max(0f, amount),
                Type = type,
                Region = BodyRegion.None,
                SourceId = sourceId ?? string.Empty,
                WeaponId = string.Empty,
                WeaponClass = WeaponClass.None,
                Flags = DamageFlags.None,
            };
        }

        /// <summary>A located hit, such as a ball in the leg or a wolf bite on the arm.</summary>
        public static DamageInfo Hit(float amount, DamageType type, BodyRegion region, Vector3 point,
            Vector3 direction, string sourceId, string weaponId, WeaponClass weaponClass)
        {
            return new DamageInfo
            {
                Amount = Mathf.Max(0f, amount),
                Type = type,
                Region = region,
                Point = point,
                Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector3.zero,
                SourceId = sourceId ?? string.Empty,
                WeaponId = weaponId ?? string.Empty,
                WeaponClass = weaponClass,
                Flags = DamageFlags.None,
            };
        }

        /// <summary>Copy with flags added. <c>DamageInfo.Hit(...).With(DamageFlags.Projectile)</c>.</summary>
        public DamageInfo With(DamageFlags flags)
        {
            var copy = this;
            copy.Flags |= flags;
            return copy;
        }
    }

    /// <summary>What a hit actually did, returned by <see cref="IDamageable.TakeDamage"/>.</summary>
    public struct DamageResult
    {
        /// <summary>Health actually removed, after multipliers and clamping at zero.</summary>
        public float Applied;

        /// <summary>Health left afterwards.</summary>
        public float Remaining;

        /// <summary>This hit killed the target (false if it was already dead).</summary>
        public bool Killed;

        /// <summary>Id of the wound this hit opened, or <see cref="WoundState.NoWound"/>.</summary>
        public int WoundId;

        /// <summary>The target ignored the hit (already dead, invulnerable in a cutscene, debug god mode).</summary>
        public bool Ignored;

        public static DamageResult IgnoredHit(float remaining)
        {
            return new DamageResult { Remaining = remaining, Ignored = true, WoundId = WoundState.NoWound };
        }
    }
}
