using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// In-memory <see cref="IInventoryService"/>. Creates a 20-slot, 30 kg player inventory with id <c>player</c>
    /// unless one is passed in. Does not save.
    /// </summary>
    public class FakeInventoryService : IInventoryService
    {
        public const string PlayerInventoryId = "player";

        private readonly Dictionary<string, IInventory> _byId = new Dictionary<string, IInventory>(StringComparer.Ordinal);

        public FakeInventoryService(IDefinitionCatalog catalog, IEventBus events = null, IInventory player = null)
        {
            Player = player ?? new FakeInventory(PlayerInventoryId, catalog, 20, 30f, events);
            Register(Player);
        }

        public IInventory Player { get; }

        /// <summary>Every registered inventory, in registration order (fake only, not part of the contract).</summary>
        public IEnumerable<IInventory> All => _byId.Values;

        public bool TryGet(string inventoryId, out IInventory inventory)
        {
            inventory = null;
            return inventoryId != null && _byId.TryGetValue(inventoryId, out inventory);
        }

        public bool Register(IInventory inventory)
        {
            if (inventory == null || string.IsNullOrEmpty(inventory.InventoryId)) return false;
            if (_byId.TryGetValue(inventory.InventoryId, out var existing)) return ReferenceEquals(existing, inventory);
            _byId.Add(inventory.InventoryId, inventory);
            return true;
        }

        public bool Unregister(string inventoryId)
        {
            if (inventoryId == null || (Player != null && inventoryId == Player.InventoryId)) return false;
            return _byId.Remove(inventoryId);
        }

        public void FindContainersNear(Vector3 position, float radiusMetres, List<IContainer> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            float r2 = radiusMetres * radiusMetres;
            var found = new List<IContainer>();
            foreach (var inv in _byId.Values)
                if (inv is IContainer c && (c.Position - position).sqrMagnitude <= r2) found.Add(c);
            found.Sort((a, b) =>
            {
                int d = (a.Position - position).sqrMagnitude.CompareTo((b.Position - position).sqrMagnitude);
                return d != 0 ? d : string.CompareOrdinal(a.InventoryId, b.InventoryId);
            });
            results.AddRange(found);
        }

        public int Transfer(IInventory from, int slotIndex, int count, IInventory to)
        {
            if (from == null || to == null || count <= 0 || ReferenceEquals(from, to)) return 0;
            var source = from.GetSlot(slotIndex);
            if (source.IsEmpty) return 0;
            int n = Math.Min(count, Math.Min(source.Count, to.HowManyCanAdd(source.ItemId)));
            if (n <= 0) return 0;
            if (!from.TryTakeFromSlot(slotIndex, n, out var taken)) return 0;
            to.TryAdd(taken, out var rest);
            if (!rest.IsEmpty) from.TryAdd(rest, out _); // should not happen: we checked room first
            return n - rest.Count;
        }
    }
}
