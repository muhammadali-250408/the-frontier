using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>In-memory <see cref="IEquipment"/> following the contract's swap and weight rules.</summary>
    public class FakeEquipment : IEquipment
    {
        public const string InventoryId = "equipment";

        private readonly IDefinitionCatalog _catalog;
        private readonly IEventBus _events;
        private readonly Dictionary<EquipSlot, InventorySlot> _slots = new Dictionary<EquipSlot, InventorySlot>();

        public FakeEquipment(IDefinitionCatalog catalog, IEventBus events = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _events = events;
        }

        public InventorySlot Get(EquipSlot slot) => _slots.TryGetValue(slot, out var s) ? s : InventorySlot.Empty;

        public bool IsOccupied(EquipSlot slot) => !Get(slot).IsEmpty;

        public bool CanEquip(string itemId, EquipSlot slot)
        {
            var tag = ItemTags.EquipTag(slot);
            return tag != null && itemId != null && _catalog.TryGet(itemId, out ItemDefinition def) && def.HasTag(tag);
        }

        public bool TryEquip(IInventory from, int inventorySlotIndex, EquipSlot slot)
        {
            if (from == null) return false;
            var source = from.GetSlot(inventorySlotIndex);
            if (source.IsEmpty || !CanEquip(source.ItemId, slot)) return false;

            var old = Get(slot);
            if (!from.TryTakeFromSlot(inventorySlotIndex, 1, out var item)) return false;
            if (!old.IsEmpty && !from.TryAdd(old, out var rest))
            {
                // Old item does not fit back: undo.
                if (rest.Count < old.Count) from.TryRemove(old.ItemId, old.Count - rest.Count);
                from.TryAdd(item, out _);
                return false;
            }
            _slots[slot] = item;
            if (!old.IsEmpty) _events?.Publish(new ItemUnequipped { Slot = slot, ItemId = old.ItemId });
            _events?.Publish(new ItemEquipped { Slot = slot, ItemId = item.ItemId });
            return true;
        }

        public bool TryUnequip(EquipSlot slot, IInventory to)
        {
            var item = Get(slot);
            if (item.IsEmpty || to == null || to.HowManyCanAdd(item.ItemId) < item.Count) return false;
            to.TryAdd(item, out _);
            _slots.Remove(slot);
            _events?.Publish(new ItemUnequipped { Slot = slot, ItemId = item.ItemId });
            return true;
        }

        public bool SetCondition(EquipSlot slot, float condition01)
        {
            var item = Get(slot);
            if (item.IsEmpty) return false;
            var updated = new InventorySlot(item.Stack, condition01, item.Freshness01);
            _slots[slot] = updated;
            if (updated.Condition01 <= 0f && item.Condition01 > 0f)
                _events?.Publish(new ItemBroken { InventoryId = InventoryId, ItemId = item.ItemId });
            return true;
        }

        public float TotalWeightKg
        {
            get
            {
                float total = 0f;
                foreach (var s in _slots.Values)
                    if (_catalog.TryGet(s.ItemId, out ItemDefinition def)) total += def.WeightKg * s.Count;
                return total;
            }
        }
    }
}
