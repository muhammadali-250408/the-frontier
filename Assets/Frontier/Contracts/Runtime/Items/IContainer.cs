using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>What kind of storage a container is. Drives UI icons, interaction prompts and default spoilage.</summary>
    public enum ContainerKind
    {
        Generic = 0,
        /// <summary>The player's own carried pack.</summary>
        PlayerPack = 1,
        /// <summary>Saddlebags or a pack animal's load; follows the animal.</summary>
        Saddlebags = 2,
        Crate = 3,
        Barrel = 4,
        /// <summary>A hidden cache, buried or hung in a tree.</summary>
        Cache = 5,
        /// <summary>A root cellar or springhouse; keeps food cool.</summary>
        Cellar = 6,
        /// <summary>A harvestable carcass whose yields are looted like a container.</summary>
        Carcass = 7,
        /// <summary>A trader's stock (read through the trade service, Phase 4).</summary>
        TraderStock = 8,
    }

    /// <summary>
    /// An inventory that exists at a place in the world. Containers register with
    /// <see cref="IInventoryService"/> when their cell loads and unregister when it unloads.
    /// </summary>
    public interface IContainer : IInventory
    {
        string DisplayName { get; }

        ContainerKind Kind { get; }

        /// <summary>World position in metres (Unity world space). Saddlebags report the animal's position.</summary>
        Vector3 Position { get; }

        /// <summary>
        /// Multiplies the freshness loss of perishables stored inside. 1 = open air; a cellar might be 0.5,
        /// a salt barrel 0.2. Fed into <see cref="SpoilageConditions.StorageMultiplier"/>.
        /// </summary>
        float SpoilageRateMultiplier { get; }
    }
}
