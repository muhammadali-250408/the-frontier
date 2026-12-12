using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// A slot-based, weight-limited bag of items: the player's pack, a horse's saddlebags, a crate, a cache.
    /// Implemented by the Inventory module (WS7.1); <c>Frontier.Fakes.FakeInventory</c> is the stand-in.
    /// <para><b>Rules every implementation follows</b> (consumers may rely on them):</para>
    /// <list type="bullet">
    /// <item>Items are looked up in <see cref="IDefinitionCatalog"/> by id. An id that is not an
    /// <see cref="ItemDefinition"/> is never accepted.</item>
    /// <item>Adding fills existing stacks of the same item first (up to <see cref="ItemDefinition.MaxStack"/>,
    /// merging state with <see cref="InventorySlot.Merge"/>), then the lowest-index empty slots.</item>
    /// <item>Adding never exceeds <see cref="SlotCount"/> or <see cref="MaxWeightKg"/>; whatever does not fit is
    /// returned as the remainder. Partial adds happen: the method returns true only when everything fit.</item>
    /// <item>Removing by item id takes from the least fresh slot first, then the lowest condition, then the
    /// lowest index, so food is eaten oldest first. Removal by id is all-or-nothing.</item>
    /// <item>Every change publishes <see cref="ItemAdded"/> or <see cref="ItemRemoved"/> on the event bus
    /// (one event per call and item id, not per slot). State-only changes (<see cref="SetSlotState"/>) do not.</item>
    /// <item>Main thread only. Slot indices are stable: items do not move unless a caller moves them.</item>
    /// </list>
    /// </summary>
    public interface IInventory
    {
        /// <summary>Stable id, also the save key suffix. Examples: <c>player</c>, <c>horse.saddlebags</c>, <c>container.cabin_chest_01</c>.</summary>
        string InventoryId { get; }

        int SlotCount { get; }

        /// <summary>Hard carry limit in kilograms. <c>float.PositiveInfinity</c> = no limit. The player's encumbrance
        /// slowdown is a soft limit owned by the player module and read from <see cref="TotalWeightKg"/>.</summary>
        float MaxWeightKg { get; }

        /// <summary>Sum of count x <see cref="ItemDefinition.WeightKg"/> over all slots, in kilograms.</summary>
        float TotalWeightKg { get; }

        /// <summary>The slot at <paramref name="index"/> (0..SlotCount-1); <see cref="InventorySlot.Empty"/> if unused.</summary>
        InventorySlot GetSlot(int index);

        /// <summary>Total units of <paramref name="itemId"/> across all slots.</summary>
        int Count(string itemId);

        /// <summary>Total units of all items whose definition has <paramref name="tag"/> (see <see cref="ItemTags"/>).</summary>
        int CountWithTag(string tag);

        /// <summary>Index of the first non-empty slot whose item has <paramref name="tag"/>, or -1.</summary>
        int FindFirstWithTag(string tag);

        /// <summary>How many units of <paramref name="itemId"/> would fit right now (0 for unknown ids).</summary>
        int HowManyCanAdd(string itemId);

        /// <summary>Adds new, fully fresh items. Returns true if all fit; <paramref name="remainder"/> holds what did not.</summary>
        bool TryAdd(ItemStack stack, out ItemStack remainder);

        /// <summary>Adds items keeping their condition and freshness (transfers, loot, crafted outputs).</summary>
        bool TryAdd(InventorySlot item, out InventorySlot remainder);

        /// <summary>Removes exactly <paramref name="count"/> units, or nothing if there are fewer.</summary>
        bool TryRemove(string itemId, int count);

        /// <summary>
        /// Like <see cref="TryRemove"/> but appends what was taken, with its state, to <paramref name="taken"/>
        /// (one entry per source slot). Use it when the state matters, for example crafting or moving food.
        /// </summary>
        bool TryTakeItem(string itemId, int count, List<InventorySlot> taken);

        /// <summary>Takes up to <paramref name="count"/> units from one slot (UI drag and drop). False if the slot is empty.</summary>
        bool TryTakeFromSlot(int index, int count, out InventorySlot taken);

        /// <summary>Sets durability and freshness of one slot (wear, spoilage, repair). False if the slot is empty.
        /// Values are clamped to 0–1. Does not remove broken or spoiled items; the caller decides.</summary>
        bool SetSlotState(int index, float condition01, float freshness01);
    }
}
