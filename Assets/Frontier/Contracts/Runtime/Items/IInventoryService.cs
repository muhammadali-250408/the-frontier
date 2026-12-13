using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Registry of every live inventory and the one place that moves items between them.
    /// Registered as a service: <c>Services.Get&lt;IInventoryService&gt;()</c>. Main thread only.
    /// Implemented by the Inventory module (WS7.1); <c>Frontier.Fakes.FakeInventoryService</c> is the stand-in.
    /// The service also saves every registered inventory through <c>ISaveable</c> under <c>inventory.&lt;InventoryId&gt;</c>.
    /// </summary>
    public interface IInventoryService
    {
        /// <summary>The player's carried inventory. Never null once the service is registered.</summary>
        IInventory Player { get; }

        bool TryGet(string inventoryId, out IInventory inventory);

        /// <summary>Adds an inventory. False if another inventory already uses its id.</summary>
        bool Register(IInventory inventory);

        bool Unregister(string inventoryId);

        /// <summary>Appends every registered <see cref="IContainer"/> within <paramref name="radiusMetres"/> of
        /// <paramref name="position"/> to <paramref name="results"/>, nearest first.</summary>
        void FindContainersNear(Vector3 position, float radiusMetres, List<IContainer> results);

        /// <summary>
        /// Moves up to <paramref name="count"/> units from one slot of <paramref name="from"/> into <paramref name="to"/>,
        /// keeping condition and freshness. Whatever does not fit stays in <paramref name="from"/>.
        /// Returns the number of units moved.
        /// </summary>
        int Transfer(IInventory from, int slotIndex, int count, IInventory to);
    }
}
