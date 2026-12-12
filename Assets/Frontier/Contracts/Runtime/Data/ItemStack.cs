using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// A count of one item, referenced by id. This is the runtime and save-file shape;
    /// inventories, loot, trade and crafting results all pass items around as stacks.
    /// </summary>
    [Serializable]
    public struct ItemStack : IEquatable<ItemStack>
    {
        public string ItemId;
        public int Count;

        public ItemStack(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        public static ItemStack Empty => default;

        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Count <= 0;

        public ItemStack WithCount(int count) => new ItemStack(ItemId, count);

        public bool Equals(ItemStack other) => Count == other.Count && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);

        public override int GetHashCode()
        {
            unchecked { return ((ItemId != null ? ItemId.GetHashCode() : 0) * 397) ^ Count; }
        }

        public static bool operator ==(ItemStack a, ItemStack b) => a.Equals(b);

        public static bool operator !=(ItemStack a, ItemStack b) => !a.Equals(b);

        public override string ToString() => IsEmpty ? "(empty)" : $"{Count}x {ItemId}";
    }
}
