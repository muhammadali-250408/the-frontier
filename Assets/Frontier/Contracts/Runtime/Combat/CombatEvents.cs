using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Any <see cref="IDamageable"/> took a hit that was not ignored. Published by the damaged thing's module.
    /// Consumers: hit markers and blood effects, audio, wildlife (flee, blood trail), journal, AI aggro.
    /// Not published for <see cref="DamageFlags.OverTime"/> ticks, to keep the bus quiet.
    /// </summary>
    public struct DamageDealt : IGameEvent
    {
        public string TargetId;
        public DamageInfo Damage;
        public DamageResult Result;
    }

    /// <summary>
    /// The player took a hit (including over-time ticks of at least 1 point). Published by the health module.
    /// Consumers: HUD (vignette, direction), camera shake, voice, audio.
    /// </summary>
    public struct PlayerDamaged : IGameEvent
    {
        public DamageInfo Damage;
        public float Applied;
        public float HealthAfter;
        public float MaxHealth;
    }

    /// <summary>The player died. Published once by the health module. Consumers: game flow, save, journal, UI.</summary>
    public struct PlayerDied : IGameEvent
    {
        public DamageType Cause;
        public BodyRegion Region;
        public string SourceId;
        public string WeaponId;
        public Vector3 Position;
    }

    /// <summary>A wound was opened on the player. Published by the wound service.</summary>
    public struct WoundOpened : IGameEvent
    {
        public WoundState Wound;
    }

    /// <summary>A treatment was attempted on one of the player's wounds, whatever the outcome.</summary>
    public struct WoundTreated : IGameEvent
    {
        public int WoundId;
        public TreatmentKind Kind;
        public TreatmentOutcome Outcome;
        public string ItemId;
    }

    /// <summary>Infection set in on a wound (the <see cref="WoundFlags.Infected"/> flag turned on).
    /// Consumers: Survival (fever condition), voice, journal.</summary>
    public struct WoundInfected : IGameEvent
    {
        public int WoundId;
        public WoundType Type;
        public BodyRegion Region;
    }

    /// <summary>A wound healed and was removed (or was removed by <see cref="IWoundService.Remove"/>).</summary>
    public struct WoundClosed : IGameEvent
    {
        public int WoundId;
        public WoundType Type;
        public BodyRegion Region;

        /// <summary>True if it healed; false if it was removed by script or debug.</summary>
        public bool Healed;
    }

    /// <summary>
    /// A firearm went off (or a bow loosed). Published by the weapon module. Consumers: noise and wildlife
    /// (a shot spooks game for hundreds of metres), audio, black-powder smoke effects, AI.
    /// </summary>
    public struct ShotFired : IGameEvent
    {
        public string ShooterId;
        public string WeaponId;
        public WeaponClass WeaponClass;
        public Vector3 Muzzle;
        public Vector3 Direction;

        /// <summary>Number of projectiles (1 for a ball, many for shot).</summary>
        public int Projectiles;

        /// <summary>True for black powder: leaves a smoke cloud that gives the shooter away and blocks the view.</summary>
        public bool BlackPowderSmoke;
    }

    /// <summary>The trigger was pulled but the gun did not fire properly. Published by the weapon module.</summary>
    public struct WeaponMisfired : IGameEvent
    {
        public string ShooterId;
        public string WeaponId;
        public MisfireReason Reason;
    }

    /// <summary>Something was harvested. Published by the harvestable's module. Consumers: journal, skills, audio, quests.</summary>
    public struct HarvestCompleted : IGameEvent
    {
        public string HarvestableId;
        public HarvestKind Kind;
        public string SourceDefinitionId;
        public string HarvesterId;
        public string ToolItemId;
        public ItemStack[] Items;
        public float Quality01;
        public bool Depleted;
    }
}
