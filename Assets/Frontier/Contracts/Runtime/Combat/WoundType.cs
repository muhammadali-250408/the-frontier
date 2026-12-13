namespace Frontier.Contracts
{
    /// <summary>
    /// A located injury. Disease is not a wound: it lives in Survival as a condition (<c>IConditionService</c>).
    /// Numbers are pinned (saves). Add new values at the end.
    /// </summary>
    public enum WoundType
    {
        None = 0,

        /// <summary>Shallow cut or graze. Bleeds a little, closes by itself.</summary>
        Cut = 1,

        /// <summary>Deep, ragged cut. Bleeds hard; needs a bandage, ideally stitches.</summary>
        Laceration = 2,

        /// <summary>Ball or bullet wound. May keep the ball inside (<see cref="WoundFlags.ProjectileRetained"/>),
        /// which must be extracted or the wound will not heal and will fester.</summary>
        Gunshot = 3,

        /// <summary>Arrow, horn, splinter or stab. Narrow and deep; high infection risk.</summary>
        Puncture = 4,

        /// <summary>Broken bone. Needs a splint; heals over days.</summary>
        Fracture = 5,

        /// <summary>Twisted ankle or wrist. Heals by itself; a bandage helps.</summary>
        Sprain = 6,

        Burn = 7,

        /// <summary>Animal bite or mauling. Bleeds and infects easily.</summary>
        Bite = 8,

        /// <summary>Rattlesnake bite: venom damage over time. Hartshorn and rest are the period remedies.</summary>
        Snakebite = 9,

        /// <summary>Frozen tissue on hands, feet or face. Opened by Survival when the body is very cold.</summary>
        Frostbite = 10,

        /// <summary>Bruise from a blunt hit. Pain only, no bleeding.</summary>
        Bruise = 11,
    }

    /// <summary>State and treatments on a wound. Combine with |.</summary>
    [System.Flags]
    public enum WoundFlags
    {
        None = 0,

        /// <summary>A ball, pellet or arrowhead is still in the wound.</summary>
        ProjectileRetained = 1 << 0,
        Bandaged = 1 << 1,

        /// <summary>Washed with whiskey, boiled water or a herbal wash. Slows infection.</summary>
        Cleaned = 1 << 2,
        Stitched = 1 << 3,
        Cauterised = 1 << 4,
        Splinted = 1 << 5,

        /// <summary>A herbal poultice (yarrow, plantain) is on it.</summary>
        Poultice = 1 << 6,

        /// <summary>Infection has set in (<see cref="WoundState.Infection01"/> above zero and rising).</summary>
        Infected = 1 << 7,

        /// <summary>The bandage is soaked through (heavy bleeding, river crossing) and should be changed.</summary>
        BandageSoiled = 1 << 8,
    }

    /// <summary>
    /// Snapshot of one wound. Plain data: the wound service owns the real state and hands out copies.
    /// <para>Units: severity, infection and healing are 0 to 1. Bleeding is health points per game hour.
    /// Times are game hours since the start of the save (the same scale as Core's game clock).</para>
    /// </summary>
    [System.Serializable]
    public struct WoundState
    {
        /// <summary>Id meaning "no wound" in <see cref="DamageResult.WoundId"/> and events.</summary>
        public const int NoWound = 0;

        /// <summary>Unique, increasing per save, never reused. Never <see cref="NoWound"/> for a real wound.</summary>
        public int Id;

        public WoundType Type;

        public BodyRegion Region;

        /// <summary>How bad it is when opened: 0 trivial, 1 life-threatening. Healing lowers it.</summary>
        public float Severity01;

        /// <summary>Health lost per game hour while untreated. Bandages and stitches cut it; cautery stops it.</summary>
        public float BleedingPerHour;

        /// <summary>0 clean, 1 gangrene or blood poisoning. Rises over time on dirty, open wounds.</summary>
        public float Infection01;

        /// <summary>How far the wound has healed, 0 fresh to 1 closed (the wound is then removed).</summary>
        public float Healing01;

        public WoundFlags Flags;

        /// <summary>Game hours since save start when the wound was opened.</summary>
        public double OpenedAtGameHours;

        /// <summary>What opened it ("weapon.hawken_rifle", "species.grizzly_bear", "hazard.wagon").</summary>
        public string SourceId;

        public bool Has(WoundFlags flag)
        {
            return (Flags & flag) == flag;
        }

        public bool IsBleeding => BleedingPerHour > 0f;

        public bool IsInfected => Has(WoundFlags.Infected);
    }
}
