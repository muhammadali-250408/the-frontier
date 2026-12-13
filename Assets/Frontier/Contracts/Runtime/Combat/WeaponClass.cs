namespace Frontier.Contracts
{
    /// <summary>
    /// Broad family of the thing that dealt a hit, for hit reactions, wound rules and the journal ("shot by a
    /// Sharps"). The exact weapon is <see cref="DamageInfo.WeaponId"/>. Period: 1840s to 1860s, so firearms are
    /// muzzle-loaders, percussion revolvers and early breech-loaders. Numbers are pinned. Add new values at the end.
    /// </summary>
    public enum WeaponClass
    {
        /// <summary>Not a weapon: falls, fire, the environment, disease.</summary>
        None = 0,
        Unarmed = 1,
        Knife = 2,
        Hatchet = 3,
        Club = 4,
        Bow = 5,

        /// <summary>Muzzle-loading rifled long gun (Hawken plains rifle, Kentucky long rifle).</summary>
        MuzzleloadingRifle = 6,

        /// <summary>Muzzle-loading smoothbore musket, flintlock or percussion. Cheap, inaccurate, everywhere.</summary>
        SmoothboreMusket = 7,

        /// <summary>Muzzle-loading shotgun, single or double barrel. The everyday survival gun.</summary>
        Shotgun = 8,

        /// <summary>Cap-and-ball revolver (Colt Dragoon, 1851 Navy), loaded chamber by chamber.</summary>
        PercussionRevolver = 9,

        /// <summary>Single-shot breech-loader with paper or linen cartridges (Sharps, patented 1848).</summary>
        BreechloadingRifle = 10,

        /// <summary>Metallic-cartridge repeater (Henry, 1860). Rare and late; behind a feature flag.</summary>
        CartridgeRepeater = 11,

        /// <summary>An animal's teeth, claws, hooves, horns or antlers.</summary>
        Animal = 12,

        /// <summary>Wagons, falling trees, rockfall, river debris.</summary>
        Environment = 13,
    }

    /// <summary>How a firearm sets off its charge. Decides how rain and damp powder cause misfires.</summary>
    public enum IgnitionSystem
    {
        /// <summary>Not a firearm.</summary>
        None = 0,

        /// <summary>Flint strikes a frizzen over an open priming pan. Misfires often in rain and wind.</summary>
        Flintlock = 1,

        /// <summary>Hammer strikes a percussion cap on a nipple. Much more reliable when damp.</summary>
        PercussionCap = 2,

        /// <summary>Self-contained metallic cartridge (rimfire). Weatherproof.</summary>
        MetallicCartridge = 3,
    }

    /// <summary>Why pulling the trigger did not fire a shot, or fired badly.</summary>
    public enum MisfireReason
    {
        None = 0,

        /// <summary>Powder or priming got wet (rain, wading, a dunking at a river ford).</summary>
        DampPowder = 1,

        /// <summary>Flash in the pan: the priming burned but the main charge did not catch (flintlock).</summary>
        FlashInThePan = 2,

        /// <summary>Cap missing, dud or fell off (percussion).</summary>
        BadCap = 3,

        /// <summary>Not loaded, or loaded without powder.</summary>
        NotLoaded = 4,

        /// <summary>Black-powder fouling blocked the nipple or barrel; the gun needs cleaning.</summary>
        Fouled = 5,

        /// <summary>The barrel burst (overcharge, obstruction, a cheap gun). Hurts the shooter.</summary>
        BurstBarrel = 6,

        /// <summary>Hang fire: the charge went off late, after a delay.</summary>
        HangFire = 7,

        /// <summary>Chain fire: a revolver fired several chambers at once.</summary>
        ChainFire = 8,
    }
}
