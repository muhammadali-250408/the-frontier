using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// How a weapon fights: damage, ballistics, loading and black-powder failure rates. Read-only at runtime.
    /// The thing the player carries is an <see cref="ItemDefinition"/> (<see cref="ItemId"/>, for weight, slot and
    /// trade); this asset holds the combat numbers and is what <see cref="DamageInfo.WeaponId"/> and
    /// <see cref="ShotFired.WeaponId"/> refer to (<c>weapon.hawken_rifle</c>).
    /// <para>Units: damage in health points (a healthy adult has <see cref="HealthLimits.DefaultMaxHealth"/>), speeds
    /// in metres per second, ranges in metres, times in seconds, loudness in dB at 1 m, chances 0 to 1 per shot.</para>
    /// <para>Owned by the weapons workstream (WS9) for content; the type is part of Combat.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Combat/Weapon Definition", fileName = "Weapon_New", order = 0)]
    public class WeaponDefinition : Definition
    {
        public const string Prefix = "weapon";

        [Tooltip("The inventory item for this weapon, e.g. item.hawken_rifle.")]
        [SerializeField] private string itemId;

        [SerializeField] private WeaponClass weaponClass = WeaponClass.MuzzleloadingRifle;
        [SerializeField] private IgnitionSystem ignition = IgnitionSystem.PercussionCap;
        [SerializeField] private DamageType damageType = DamageType.Ballistic;

        [Tooltip("Damage per projectile at the muzzle (or per blow for melee), in health points.")]
        [Min(0f)] [SerializeField] private float baseDamage = 60f;

        [Tooltip("Projectiles per shot: 1 for a ball, 8-12 for buckshot. 0 for melee.")]
        [Min(0)] [SerializeField] private int projectilesPerShot = 1;

        [Tooltip("Muzzle velocity in m/s. 0 for melee. Round balls lose speed fast.")]
        [Min(0f)] [SerializeField] private float muzzleVelocityMetresPerSecond = 500f;

        [Tooltip("Range in metres where an average shooter still makes clean hits (or reach, for melee).")]
        [Min(0f)] [SerializeField] private float effectiveRangeMetres = 150f;

        [Tooltip("Cone of shot spread or inaccuracy, full angle in degrees.")]
        [Min(0f)] [SerializeField] private float spreadDegrees = 0.5f;

        [Tooltip("Shots before reloading: 1 single barrel, 2 double barrel, 6 revolver, 15 Henry. 0 for melee.")]
        [Min(0)] [SerializeField] private int capacity = 1;

        [Tooltip("Seconds to reload one shot (muzzle-loaders: 20-30 s; Sharps about 12 s).")]
        [Min(0f)] [SerializeField] private float reloadSecondsPerShot = 25f;

        [Tooltip("Items one shot uses, e.g. item.black_powder, item.lead_ball_50, item.percussion_cap.")]
        [SerializeField] private List<ItemStack> ammunitionPerShot = new List<ItemStack>();

        [Tooltip("Chance per trigger pull of a misfire with dry powder.")]
        [Range(0f, 1f)] [SerializeField] private float misfireChanceDry01 = 0.02f;

        [Tooltip("Chance per trigger pull of a misfire when fully wet. Flintlocks are far worse than caps.")]
        [Range(0f, 1f)] [SerializeField] private float misfireChanceWet01 = 0.3f;

        [Tooltip("Fouling added per shot (0-1). At 1 the gun needs cleaning before it fires reliably.")]
        [Range(0f, 1f)] [SerializeField] private float foulingPerShot01 = 0.05f;

        [Tooltip("Loudness in dB at 1 m, for the noise service. A rifle is about 160.")]
        [Min(0f)] [SerializeField] private float loudnessDb = 160f;

        [Tooltip("True for black powder: smoke cloud after each shot.")]
        [SerializeField] private bool blackPowder = true;

        public override string IdPrefix => Prefix;

        public string ItemId => itemId;
        public WeaponClass WeaponClass => weaponClass;
        public IgnitionSystem Ignition => ignition;
        public DamageType DamageType => damageType;
        public float BaseDamage => baseDamage;
        public int ProjectilesPerShot => projectilesPerShot;
        public float MuzzleVelocityMetresPerSecond => muzzleVelocityMetresPerSecond;
        public float EffectiveRangeMetres => effectiveRangeMetres;
        public float SpreadDegrees => spreadDegrees;
        public int Capacity => capacity;
        public float ReloadSecondsPerShot => reloadSecondsPerShot;
        public IReadOnlyList<ItemStack> AmmunitionPerShot => ammunitionPerShot;
        public float MisfireChanceDry01 => misfireChanceDry01;
        public float MisfireChanceWet01 => misfireChanceWet01;
        public float FoulingPerShot01 => foulingPerShot01;
        public float LoudnessDb => loudnessDb;
        public bool BlackPowder => blackPowder;

        /// <summary>True for guns and bows (anything with projectiles); false for knives, hatchets and clubs.</summary>
        public bool IsRanged => projectilesPerShot > 0;

        /// <summary>Misfire chance for powder wetness 0 (dry) to 1 (soaked): a straight blend of the two rates.</summary>
        public float MisfireChance(float wetness01)
        {
            return Mathf.Lerp(misfireChanceDry01, misfireChanceWet01, Mathf.Clamp01(wetness01));
        }

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (!DefinitionIds.HasPrefix(itemId, ItemDefinition.Prefix))
                errors.Add($"{Describe()}: itemId '{itemId}' must be an item id like 'item.hawken_rifle'.");
            if (weaponClass == WeaponClass.None || weaponClass == WeaponClass.Animal || weaponClass == WeaponClass.Environment)
                errors.Add($"{Describe()}: weapon class {weaponClass} is not a carried weapon.");
            if (baseDamage <= 0f) errors.Add($"{Describe()}: baseDamage must be above 0.");

            bool firearm = ignition != IgnitionSystem.None;
            if (firearm && (projectilesPerShot < 1 || capacity < 1))
                errors.Add($"{Describe()}: a firearm needs at least 1 projectile per shot and a capacity of at least 1.");
            if (firearm && muzzleVelocityMetresPerSecond <= 0f)
                errors.Add($"{Describe()}: a firearm needs a muzzle velocity above 0 m/s.");
            if (firearm && ammunitionPerShot.Count == 0)
                errors.Add($"{Describe()}: a firearm needs ammunitionPerShot (powder, ball or shot, cap).");
            if (!firearm && blackPowder)
                errors.Add($"{Describe()}: blackPowder is set but ignition is None.");
            if (misfireChanceWet01 < misfireChanceDry01)
                errors.Add($"{Describe()}: wet misfire chance must not be below the dry chance.");
            foreach (var stack in ammunitionPerShot)
            {
                if (stack.IsEmpty || !DefinitionIds.HasPrefix(stack.ItemId, ItemDefinition.Prefix))
                    errors.Add($"{Describe()}: ammunition entry '{stack}' must be an item id with a count of at least 1.");
            }
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetForAuthoring(string newItemId, WeaponClass newClass, IgnitionSystem newIgnition, DamageType newType,
            float newBaseDamage, int newProjectiles, int newCapacity, float newMuzzleVelocity, bool newBlackPowder,
            params ItemStack[] ammo)
        {
            itemId = newItemId;
            weaponClass = newClass;
            ignition = newIgnition;
            damageType = newType;
            baseDamage = newBaseDamage;
            projectilesPerShot = newProjectiles;
            capacity = newCapacity;
            muzzleVelocityMetresPerSecond = newMuzzleVelocity;
            blackPowder = newBlackPowder;
            ammunitionPerShot = new List<ItemStack>(ammo ?? new ItemStack[0]);
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetMisfireForAuthoring(float dry01, float wet01)
        {
            misfireChanceDry01 = dry01;
            misfireChanceWet01 = wet01;
        }
    }
}
