using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Simple, deterministic <see cref="IInventory"/> that follows every rule in the contract.
    /// Good enough for other modules' tests and sandbox scenes; the Inventory module replaces it.
    /// </summary>
    public class FakeInventory : IInventory
    {
        private readonly IDefinitionCatalog _catalog;
        private readonly IEventBus _events;
        private readonly InventorySlot[] _slots;

        /// <param name="events">Optional. When null, no events are published.</param>
        public FakeInventory(string inventoryId, IDefinitionCatalog catalog, int slotCount = 20,
            float maxWeightKg = float.PositiveInfinity, IEventBus events = null)
        {
            if (string.IsNullOrEmpty(inventoryId)) throw new ArgumentException("Inventory id required.", nameof(inventoryId));
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            InventoryId = inventoryId;
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _events = events;
            _slots = new InventorySlot[slotCount];
            MaxWeightKg = maxWeightKg;
        }

        public string InventoryId { get; }
        public int SlotCount => _slots.Length;
        public float MaxWeightKg { get; set; }

        public float TotalWeightKg
        {
            get
            {
                float total = 0f;
                foreach (var s in _slots)
                    if (!s.IsEmpty && TryItem(s.ItemId, out var def)) total += def.WeightKg * s.Count;
                return total;
            }
        }

        public InventorySlot GetSlot(int index) => index >= 0 && index < _slots.Length ? _slots[index] : InventorySlot.Empty;

        public int Count(string itemId)
        {
            int n = 0;
            foreach (var s in _slots)
                if (!s.IsEmpty && string.Equals(s.ItemId, itemId, StringComparison.Ordinal)) n += s.Count;
            return n;
        }

        public int CountWithTag(string tag)
        {
            int n = 0;
            foreach (var s in _slots)
                if (!s.IsEmpty && TryItem(s.ItemId, out var def) && def.HasTag(tag)) n += s.Count;
            return n;
        }

        public int FindFirstWithTag(string tag)
        {
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty && TryItem(_slots[i].ItemId, out var def) && def.HasTag(tag)) return i;
            return -1;
        }

        public int HowManyCanAdd(string itemId)
        {
            if (!TryItem(itemId, out var def)) return 0;
            long bySlots = 0;
            foreach (var s in _slots)
            {
                if (s.IsEmpty) bySlots += def.MaxStack;
                else if (string.Equals(s.ItemId, itemId, StringComparison.Ordinal)) bySlots += Math.Max(0, def.MaxStack - s.Count);
            }
            long byWeight = long.MaxValue;
            if (!float.IsPositiveInfinity(MaxWeightKg) && def.WeightKg > 0f)
            {
                float free = MaxWeightKg - TotalWeightKg;
                // Small epsilon so 10 x 0.1 kg fits in exactly 1 kg.
                byWeight = free <= 0f ? 0 : (long)Math.Floor(free / def.WeightKg + 1e-4);
            }
            return (int)Math.Min(int.MaxValue, Math.Min(bySlots, byWeight));
        }

        public bool TryAdd(ItemStack stack, out ItemStack remainder)
        {
            bool all = TryAdd(InventorySlot.New(stack), out var rest);
            remainder = rest.Stack;
            return all;
        }

        public bool TryAdd(InventorySlot item, out InventorySlot remainder)
        {
            remainder = item;
            if (item.IsEmpty) { remainder = InventorySlot.Empty; return true; }
            if (!TryItem(item.ItemId, out var def)) return false;

            int toAdd = Math.Min(item.Count, HowManyCanAdd(item.ItemId));
            int left = toAdd;
            // 1. Top up existing stacks of the same item.
            if (def.MaxStack > 1)
            {
                for (int i = 0; i < _slots.Length && left > 0; i++)
                {
                    var s = _slots[i];
                    if (s.IsEmpty || !string.Equals(s.ItemId, item.ItemId, StringComparison.Ordinal)) continue;
                    int n = Math.Min(left, def.MaxStack - s.Count);
                    if (n <= 0) continue;
                    _slots[i] = InventorySlot.Merge(s, item.WithCount(n));
                    left -= n;
                }
            }
            // 2. Fill empty slots, lowest index first.
            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (!_slots[i].IsEmpty) continue;
                int n = Math.Min(left, def.MaxStack);
                _slots[i] = item.WithCount(n);
                left -= n;
            }

            int added = toAdd - left;
            if (added > 0) _events?.Publish(new ItemAdded { InventoryId = InventoryId, ItemId = item.ItemId, Count = added });
            int rest = item.Count - added;
            remainder = rest > 0 ? item.WithCount(rest) : InventorySlot.Empty;
            return rest == 0;
        }

        public bool TryRemove(string itemId, int count) => TryTakeItem(itemId, count, null);

        public bool TryTakeItem(string itemId, int count, List<InventorySlot> taken)
        {
            if (count <= 0) return true;
            if (Count(itemId) < count) return false;

            // Least fresh, then lowest condition, then lowest index.
            var order = new List<int>();
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty && string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal)) order.Add(i);
            order.Sort((a, b) =>
            {
                int c = _slots[a].Freshness01.CompareTo(_slots[b].Freshness01);
                if (c != 0) return c;
                c = _slots[a].Condition01.CompareTo(_slots[b].Condition01);
                return c != 0 ? c : a.CompareTo(b);
            });

            int left = count;
            foreach (int i in order)
            {
                if (left == 0) break;
                var s = _slots[i];
                int n = Math.Min(left, s.Count);
                taken?.Add(s.WithCount(n));
                _slots[i] = n == s.Count ? InventorySlot.Empty : s.WithCount(s.Count - n);
                left -= n;
            }
            _events?.Publish(new ItemRemoved { InventoryId = InventoryId, ItemId = itemId, Count = count });
            return true;
        }

        public bool TryTakeFromSlot(int index, int count, out InventorySlot taken)
        {
            taken = InventorySlot.Empty;
            var s = GetSlot(index);
            if (s.IsEmpty || count <= 0) return false;
            int n = Math.Min(count, s.Count);
            taken = s.WithCount(n);
            _slots[index] = n == s.Count ? InventorySlot.Empty : s.WithCount(s.Count - n);
            _events?.Publish(new ItemRemoved { InventoryId = InventoryId, ItemId = s.ItemId, Count = n });
            return true;
        }

        public bool SetSlotState(int index, float condition01, float freshness01)
        {
            var s = GetSlot(index);
            if (s.IsEmpty) return false;
            _slots[index] = new InventorySlot(s.Stack, condition01, freshness01);
            return true;
        }

        /// <summary>Test helper: empties every slot without publishing events.</summary>
        public void Clear() => Array.Clear(_slots, 0, _slots.Length);

        private bool TryItem(string itemId, out ItemDefinition def)
        {
            def = null;
            return !string.IsNullOrEmpty(itemId) && _catalog.TryGet(itemId, out def);
        }
    }
}
