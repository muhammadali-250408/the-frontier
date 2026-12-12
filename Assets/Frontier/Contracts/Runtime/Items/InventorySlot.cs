using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// One occupied (or empty) slot of an <see cref="IInventory"/>: a stack plus the runtime state that
    /// <see cref="ItemDefinition"/> deliberately does not hold. This is also the save-file shape of a slot.
    /// <list type="bullet">
    /// <item><see cref="Condition01"/>: durability, 1 = new, 0 = broken. Only meaningful for items that do not
    /// stack (<see cref="ItemDefinition.MaxStack"/> = 1, such as tools, weapons and clothing). Stackable items keep 1.</item>
    /// <item><see cref="Freshness01"/>: 1 = fresh, 0 = spoiled. Non-perishable items keep 1.
    /// See <see cref="Freshness"/> for the bands and <see cref="ISpoilageModel"/> for the rate.</item>
    /// </list>
    /// </summary>
    [Serializable]
    public struct InventorySlot : IEquatable<InventorySlot>
    {
        public ItemStack Stack;
        public float Condition01;
        public float Freshness01;

        public InventorySlot(ItemStack stack, float condition01 = 1f, float freshness01 = 1f)
        {
            Stack = stack;
            Condition01 = Clamp01(condition01);
            Freshness01 = Clamp01(freshness01);
        }

        /// <summary>A brand-new, fully fresh slot holding <paramref name="stack"/>.</summary>
        public static InventorySlot New(ItemStack stack) => new InventorySlot(stack, 1f, 1f);

        public static InventorySlot Empty => default;

        public bool IsEmpty => Stack.IsEmpty;
        public string ItemId => Stack.ItemId;
        public int Count => Stack.Count;

        public InventorySlot WithCount(int count) => new InventorySlot(Stack.WithCount(count), Condition01, Freshness01);

        /// <summary>
        /// The state two stacks of the same item get when merged: counts add, freshness is the count-weighted
        /// average, condition is the lower of the two. Throws if the item ids differ.
        /// Every <see cref="IInventory"/> implementation must use this so merges agree across modules.
        /// </summary>
        public static InventorySlot Merge(InventorySlot a, InventorySlot b)
        {
            if (a.IsEmpty) return b;
            if (b.IsEmpty) return a;
            if (!string.Equals(a.ItemId, b.ItemId, StringComparison.Ordinal))
                throw new ArgumentException($"Cannot merge {a.ItemId} with {b.ItemId}.");
            int total = a.Count + b.Count;
            float fresh = (a.Freshness01 * a.Count + b.Freshness01 * b.Count) / total;
            return new InventorySlot(new ItemStack(a.ItemId, total), Math.Min(a.Condition01, b.Condition01), fresh);
        }

        public bool Equals(InventorySlot other) =>
            Stack.Equals(other.Stack) && Condition01.Equals(other.Condition01) && Freshness01.Equals(other.Freshness01);

        public override bool Equals(object obj) => obj is InventorySlot other && Equals(other);

        public override int GetHashCode()
        {
            unchecked { return (Stack.GetHashCode() * 397) ^ Condition01.GetHashCode() ^ (Freshness01.GetHashCode() << 1); }
        }

        public static bool operator ==(InventorySlot a, InventorySlot b) => a.Equals(b);

        public static bool operator !=(InventorySlot a, InventorySlot b) => !a.Equals(b);

        public override string ToString() =>
            IsEmpty ? "(empty)" : $"{Stack} (condition {Condition01:0.##}, freshness {Freshness01:0.##})";

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : (float.IsNaN(v) ? 0f : v));
    }
}
