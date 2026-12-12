using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary><see cref="FakeInventory"/> placed in the world. Everything is a public setter so tests can move it.</summary>
    public class FakeContainer : FakeInventory, IContainer
    {
        public FakeContainer(string inventoryId, IDefinitionCatalog catalog, Vector3 position,
            ContainerKind kind = ContainerKind.Crate, int slotCount = 12, float maxWeightKg = float.PositiveInfinity,
            float spoilageRateMultiplier = 1f, IEventBus events = null)
            : base(inventoryId, catalog, slotCount, maxWeightKg, events)
        {
            Position = position;
            Kind = kind;
            SpoilageRateMultiplier = spoilageRateMultiplier;
            DisplayName = inventoryId;
        }

        public string DisplayName { get; set; }
        public ContainerKind Kind { get; set; }
        public Vector3 Position { get; set; }
        public float SpoilageRateMultiplier { get; set; }
    }
}
