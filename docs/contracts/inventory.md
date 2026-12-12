# Contract: Items, crafting, camps and clothing

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 7.1, 7.2, 7.3, 7.4
- **Assembly:** Frontier.Inventory

## Provides

```csharp
public interface IInventory {
    bool TryAdd(ItemStack s, out ItemStack remainder);
    bool TryRemove(string itemId, int count);
    int Count(string itemId);
    float TotalWeightKg { get; }
}
public interface ICraftingService { /* can craft? craft(recipeId) -> takes game minutes, publishes ItemCrafted */ }
public enum EquipmentSlot { /* Head, Torso, Legs, Feet, Hands, Outer, ... */ }
public interface IEquipment { /* equip/unequip; total insulation and wetness for 6.2 */ }
```
Item and recipe base types are on the [data page](data.md). 7.3 provides `IHeatSource` implementations (campfires).

## Events

Published: `ItemAdded`, `ItemRemoved`, `ItemCrafted`, `CampPlaced`, `FireLit`, `FireExtinguished`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Event-driven; fire fuel at `Sim` rate.
- Threading: Main thread.

## Performance budget

< 0.1 ms/frame. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeInventory`: unlimited capacity dictionary; debug `give item.hardtack 3`.

## Notes

Insulation units for clothing are agreed with 6.2 and written here before Phase 2.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
