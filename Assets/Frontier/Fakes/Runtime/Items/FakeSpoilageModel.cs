using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// The reference spoilage model from <see cref="SpoilageProfile"/>, plus <see cref="Apply"/>, which does what the
    /// Inventory module will do each game hour. Deterministic.
    /// </summary>
    public class FakeSpoilageModel : ISpoilageModel
    {
        public float FreshnessLossPerHour(in SpoilageProfile profile, in SpoilageConditions conditions)
        {
            if (!profile.IsPerishable) return 0f;
            float q10 = Math.Max(1f, profile.Q10);
            float rate = (1f / profile.ShelfLifeHoursAt20C) * (float)Math.Pow(q10, (conditions.TemperatureC - 20f) / 10f);
            if (conditions.TemperatureC <= 0f) rate *= Clamp01(profile.FrozenRateMultiplier);
            return rate * Math.Max(0f, conditions.StorageMultiplier);
        }

        /// <summary>
        /// Ages every perishable slot of <paramref name="inventory"/> by <paramref name="hours"/>. Spoiled stacks are
        /// replaced by <see cref="SpoilageProfile.SpoilsIntoItemId"/> (or removed) and <see cref="ItemSpoiled"/> is published.
        /// <paramref name="conditions"/>.StorageMultiplier is multiplied by the container's own multiplier if it is one.
        /// </summary>
        public void Apply(IInventory inventory, IDefinitionCatalog catalog, float hours, SpoilageConditions conditions,
            IEventBus events = null)
        {
            if (inventory == null || catalog == null || hours <= 0f) return;
            if (inventory is IContainer c) conditions.StorageMultiplier *= c.SpoilageRateMultiplier;

            var spoiled = new List<Spoiled>();
            for (int i = 0; i < inventory.SlotCount; i++)
            {
                var s = inventory.GetSlot(i);
                if (s.IsEmpty || !catalog.TryGet(s.ItemId, out ItemDefinition def) || !(def is IPerishableItem p)) continue;
                var profile = p.Spoilage;
                float fresh = s.Freshness01 - FreshnessLossPerHour(profile, conditions) * hours;
                if (Freshness.BandOf(fresh) == FreshnessBand.Spoiled) spoiled.Add(new Spoiled { Index = i, Slot = s, Profile = profile });
                else inventory.SetSlotState(i, s.Condition01, fresh);
            }

            foreach (var sp in spoiled)
            {
                var slot = sp.Slot;
                if (!inventory.TryTakeFromSlot(sp.Index, slot.Count, out _)) continue;
                string into = sp.Profile.SpoilsIntoItemId ?? string.Empty;
                if (into.Length > 0) inventory.TryAdd(new ItemStack(into, slot.Count), out _);
                events?.Publish(new ItemSpoiled
                {
                    InventoryId = inventory.InventoryId, ItemId = slot.ItemId, Count = slot.Count, SpoiledIntoItemId = into,
                });
            }
        }

        private struct Spoiled
        {
            public int Index;
            public InventorySlot Slot;
            public SpoilageProfile Profile;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
