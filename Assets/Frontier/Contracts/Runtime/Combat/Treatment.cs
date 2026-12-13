namespace Frontier.Contracts
{
    /// <summary>
    /// A period field treatment the player (or a doctor NPC) can apply to one wound. Items are consumed by the
    /// caller (inventory), not by the wound service. Medicines taken by mouth (laudanum, quinine, calomel) are
    /// Survival conditions and stat modifiers, not treatments. Numbers are pinned. Add new values at the end.
    /// </summary>
    public enum TreatmentKind
    {
        None = 0,

        /// <summary>Cloth bandage or a torn shirt. Cuts bleeding.</summary>
        Bandage = 1,

        /// <summary>Wash with whiskey, boiled water or a herbal wash. Slows infection.</summary>
        Clean = 2,

        /// <summary>Needle and thread. Closes a laceration or gunshot wound; stops most bleeding.</summary>
        Stitch = 3,

        /// <summary>Hot iron or knife blade, or powder burned in the wound. Stops bleeding, hurts, leaves a burn.</summary>
        Cauterise = 4,

        /// <summary>Set the bone and bind it to a straight stick or rifle stock.</summary>
        Splint = 5,

        /// <summary>Dig out a retained ball or arrowhead with a knife or bullet probe. Can fail and make it worse.</summary>
        ExtractProjectile = 6,

        /// <summary>Herbal poultice (yarrow, plantain, willow bark). Slows bleeding and infection a little.</summary>
        Poultice = 7,

        /// <summary>Snow, cold water or a cool cloth on a burn, sprain or bruise.</summary>
        ColdCompress = 8,

        /// <summary>Hartshorn (ammonia) or suction on a snakebite. Slows the venom.</summary>
        TreatVenom = 9,

        /// <summary>Warm frostbitten tissue slowly (not by the fire).</summary>
        Rewarm = 10,
    }

    /// <summary>Outcome of <see cref="IWoundService.Treat"/>.</summary>
    public enum TreatmentOutcome
    {
        /// <summary>Applied as intended.</summary>
        Applied = 0,

        /// <summary>This treatment does nothing for this wound type (see <see cref="TreatmentRules.Applies"/>).</summary>
        NotApplicable = 1,

        /// <summary>Already done and repeating it does nothing (the wound is already stitched).</summary>
        AlreadyApplied = 2,

        /// <summary>No wound with that id.</summary>
        UnknownWound = 3,

        /// <summary>Tried and botched: an extraction that tore the wound, a crooked splint. The wound got worse.</summary>
        Failed = 4,

        /// <summary>Something must happen first (extract the ball before stitching).</summary>
        Blocked = 5,
    }

    /// <summary>A request to treat one wound.</summary>
    public struct TreatmentRequest
    {
        public int WoundId;
        public TreatmentKind Kind;

        /// <summary>Item used ("item.bandage", "item.whiskey"), or empty. For logs, journal and quality tiers.</summary>
        public string ItemId;

        /// <summary>Who treated it ("player", an NPC doctor id).</summary>
        public string TreaterId;

        /// <summary>0 untrained to 1 a trained surgeon. The real module decides how much it helps; the fake ignores it.</summary>
        public float Skill01;

        public TreatmentRequest(int woundId, TreatmentKind kind, string itemId = "", string treaterId = "player",
            float skill01 = 0f)
        {
            WoundId = woundId;
            Kind = kind;
            ItemId = itemId ?? string.Empty;
            TreaterId = treaterId ?? string.Empty;
            Skill01 = skill01 < 0f ? 0f : (skill01 > 1f ? 1f : skill01);
        }
    }

    /// <summary>
    /// Which treatment can help which wound, and what it marks on the wound. Shared so the treatment UI, the
    /// real wound module and the fake agree. Effects (how much bleeding drops) belong to the health module.
    /// </summary>
    public static class TreatmentRules
    {
        /// <summary>True if <paramref name="kind"/> does anything for <paramref name="wound"/>.</summary>
        public static bool Applies(TreatmentKind kind, WoundType wound)
        {
            switch (kind)
            {
                case TreatmentKind.Bandage:
                    return wound == WoundType.Cut || wound == WoundType.Laceration || wound == WoundType.Gunshot
                        || wound == WoundType.Puncture || wound == WoundType.Bite || wound == WoundType.Burn
                        || wound == WoundType.Sprain || wound == WoundType.Snakebite;
                case TreatmentKind.Clean:
                case TreatmentKind.Poultice:
                    return wound == WoundType.Cut || wound == WoundType.Laceration || wound == WoundType.Gunshot
                        || wound == WoundType.Puncture || wound == WoundType.Bite || wound == WoundType.Burn
                        || wound == WoundType.Snakebite;
                case TreatmentKind.Stitch:
                case TreatmentKind.Cauterise:
                    return wound == WoundType.Laceration || wound == WoundType.Gunshot || wound == WoundType.Bite;
                case TreatmentKind.Splint:
                    return wound == WoundType.Fracture;
                case TreatmentKind.ExtractProjectile:
                    return wound == WoundType.Gunshot || wound == WoundType.Puncture;
                case TreatmentKind.ColdCompress:
                    return wound == WoundType.Burn || wound == WoundType.Sprain || wound == WoundType.Bruise;
                case TreatmentKind.TreatVenom:
                    return wound == WoundType.Snakebite;
                case TreatmentKind.Rewarm:
                    return wound == WoundType.Frostbite;
                default:
                    return false;
            }
        }

        /// <summary>The flag a successful treatment sets, or <see cref="WoundFlags.None"/> when it sets none
        /// (extraction clears <see cref="WoundFlags.ProjectileRetained"/> instead; compresses, venom and rewarming
        /// only change numbers).</summary>
        public static WoundFlags FlagFor(TreatmentKind kind)
        {
            switch (kind)
            {
                case TreatmentKind.Bandage: return WoundFlags.Bandaged;
                case TreatmentKind.Clean: return WoundFlags.Cleaned;
                case TreatmentKind.Stitch: return WoundFlags.Stitched;
                case TreatmentKind.Cauterise: return WoundFlags.Cauterised;
                case TreatmentKind.Splint: return WoundFlags.Splinted;
                case TreatmentKind.Poultice: return WoundFlags.Poultice;
                default: return WoundFlags.None;
            }
        }

        /// <summary>True when the wound must be treated another way first: you cannot stitch or cauterise over a
        /// ball that is still inside.</summary>
        public static bool IsBlocked(TreatmentKind kind, in WoundState wound)
        {
            if (!wound.Has(WoundFlags.ProjectileRetained))
                return false;
            return kind == TreatmentKind.Stitch || kind == TreatmentKind.Cauterise;
        }
    }
}
