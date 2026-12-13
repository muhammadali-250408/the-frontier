using UnityEngine;
using Frontier.Core;

namespace Frontier.Contracts
{
    /// <summary>Items entered an inventory (one event per call and item id).</summary>
    public struct ItemAdded : IGameEvent
    {
        public string InventoryId;
        public string ItemId;
        public int Count;
    }

    /// <summary>Items left an inventory (used, dropped, moved, consumed by a craft, spoiled).</summary>
    public struct ItemRemoved : IGameEvent
    {
        public string InventoryId;
        public string ItemId;
        public int Count;
    }

    /// <summary>A craft finished. Audio plays the recipe's sound, the journal records the first craft, skills gain use.</summary>
    public struct ItemCrafted : IGameEvent
    {
        public string RecipeId;
        public string CrafterId;
        public ItemStack[] Outputs;
        /// <summary>In-game seconds the craft took.</summary>
        public float CraftSeconds;
    }

    /// <summary>A recipe became known (taught, read in a book, worked out).</summary>
    public struct RecipeLearned : IGameEvent
    {
        public string RecipeId;
        public string CrafterId;
    }

    /// <summary>Perishables reached <see cref="FreshnessBand.Spoiled"/>. <see cref="SpoiledIntoItemId"/> is empty if they were removed.</summary>
    public struct ItemSpoiled : IGameEvent
    {
        public string InventoryId;
        public string ItemId;
        public int Count;
        public string SpoiledIntoItemId;
    }

    /// <summary>A tool, weapon or garment reached condition 0. It stays in place, unusable, until repaired or dropped.</summary>
    public struct ItemBroken : IGameEvent
    {
        /// <summary>Inventory id, or <c>equipment</c> for an equipped item.</summary>
        public string InventoryId;
        public string ItemId;
    }

    public struct ItemEquipped : IGameEvent
    {
        public EquipSlot Slot;
        public string ItemId;
    }

    public struct ItemUnequipped : IGameEvent
    {
        public EquipSlot Slot;
        public string ItemId;
    }

    /// <summary>The player set up a camp (bedroll, lean-to, tent). Spawning, wildlife and save react.</summary>
    public struct CampPlaced : IGameEvent
    {
        public string CampId;
        /// <summary>World position, metres.</summary>
        public Vector3 Position;
    }

    /// <summary>A fire started burning. The fire also registers as an <c>IHeatSource</c> (Survival) while lit.</summary>
    public struct FireLit : IGameEvent
    {
        public string FireId;
        public Vector3 Position;
    }

    public enum FireOutReason
    {
        BurnedOut = 0,
        Rain = 1,
        Doused = 2,
        Wind = 3,
    }

    public struct FireExtinguished : IGameEvent
    {
        public string FireId;
        public Vector3 Position;
        public FireOutReason Reason;
    }
}
