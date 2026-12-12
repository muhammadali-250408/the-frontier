namespace Frontier.Contracts
{
    /// <summary>
    /// What kind of harm a hit does. Decides which wound a hit can cause and which armour or clothing resists it.
    /// Numbers are pinned: they are written to save files and events. Add new values at the end, never renumber.
    /// </summary>
    public enum DamageType
    {
        Generic = 0,

        /// <summary>A single lead ball, Minié ball or conical bullet from a rifle, musket or revolver.</summary>
        Ballistic = 1,

        /// <summary>Shotgun pellets (bird or buck shot). Many small wounds, falls off fast with range.</summary>
        Shot = 2,

        /// <summary>Knife, axe or broken glass: cuts and lacerations.</summary>
        Slash = 3,

        /// <summary>Arrow, horn, antler, splinter or a knife thrust: deep, narrow punctures.</summary>
        Pierce = 4,

        /// <summary>Club, kick from a horse, falling rock, a fist.</summary>
        Blunt = 5,

        /// <summary>Teeth and claws (wolf, bear, cougar, dog). Prone to infection.</summary>
        Bite = 6,

        /// <summary>Falling from height. Fractures and sprains, mostly to the legs.</summary>
        Fall = 7,

        /// <summary>Wagon wheel, stampede, trampling, a falling tree. The most common trail accident.</summary>
        Crush = 8,

        /// <summary>Fire, embers, scalding water, a powder flash in the face.</summary>
        Burn = 9,

        /// <summary>Frostbite and freezing. Usually dealt by Survival as body temperature falls.</summary>
        Cold = 10,

        /// <summary>Heat stroke. Usually dealt by Survival.</summary>
        Heat = 11,

        /// <summary>Snake venom, poisonous plants, bad water. Damage over time.</summary>
        Venom = 12,

        Drowning = 13,
        Starvation = 14,
        Dehydration = 15,

        /// <summary>Damage from a disease or infection (cholera, gangrene). Dealt by Survival or the wound service.</summary>
        Disease = 16,

        /// <summary>Loss of blood from open wounds. Dealt by the wound service, never by a weapon directly.</summary>
        Bleeding = 17,

        /// <summary>A burst barrel, a powder keg or blasting powder.</summary>
        Explosion = 18,
    }
}
