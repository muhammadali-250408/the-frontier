# Items, inventory and crafting contract

Owner: WS7 (Inventory, crafting and camps). Code: `Assets/Frontier/Contracts/Runtime/Items/` (namespace `Frontier.Contracts`).
Fakes: `Assets/Frontier/Fakes/Runtime/Items/`. Builds on the `Data/` types `ItemDefinition`, `ItemStack`, `RecipeDefinition`
and `IDefinitionCatalog`.

## Types

| Type | Kind | Purpose |
|---|---|---|
| `InventorySlot` | struct | A stack plus runtime state: `Condition01` (durability, 1 = new) and `Freshness01` (1 = fresh). Save-file shape of a slot. `InventorySlot.Merge` is the one merge rule. |
| `IInventory` | service-like | Slot- and weight-limited bag: player pack, saddlebags, crate. |
| `IContainer : IInventory` | interface | An inventory at a world position, with a `ContainerKind` and a `SpoilageRateMultiplier`. |
| `IInventoryService` | service | Registry of live inventories, `Player`, `FindContainersNear`, `Transfer`. Saves each inventory under `inventory.<InventoryId>`. |
| `IEquipment`, `EquipSlot` | service | Worn and in-hand items. An item fits a slot if it has `ItemTags.EquipTag(slot)`. |
| `ICraftingService` | service | Learned recipes, `Check`, `TryCraft`, `FindCraftable`. |
| `CraftingContext`, `CraftCheck`, `CraftBlockReason`, `CraftResult` | structs/enum | Inputs and answers for crafting. |
| `SpoilageProfile`, `SpoilageConditions`, `IPerishableItem`, `ISpoilageModel`, `Freshness`, `FreshnessBand` | data | Spoilage rate and bands. |
| `PerishableItemDefinition` | ScriptableObject | `ItemDefinition` that spoils (raw meat, fish, berries, green hides). |
| `ItemTags` | constants | Tags more than one module reads (`edge_tool`, `food`, `fuel`, `equip_*`...). |

## Units

Weight in kilograms (`WeightKg`, `TotalWeightKg`, `MaxWeightKg`). Craft time in in-game seconds (`CraftSeconds`).
Shelf life in game hours at 20 °C. Temperatures in °C. Positions and radii in metres. State values 0–1 end in `01`.

## Inventory rules

- Only ids that resolve to an `ItemDefinition` in the catalog are accepted.
- Add fills existing stacks of the same item first (up to `MaxStack`), then the lowest empty slots. It never exceeds
  `SlotCount` or `MaxWeightKg`; the rest comes back as the remainder. `TryAdd` returns true only if everything fit.
- Remove by id is all-or-nothing and takes the least fresh, then lowest condition, then lowest index slot first.
- Merging stacks: counts add, freshness is the count-weighted average, condition is the lower one.
- Each change publishes one `ItemAdded` or `ItemRemoved` per call and item id. `SetSlotState` publishes nothing.
- `MaxWeightKg` is a hard limit. Encumbrance (slowing the player) is the player module's soft limit, read from `TotalWeightKg`
  plus `IEquipment.TotalWeightKg`.
- Main thread only. Slot indices are stable.

## Spoilage

Reference model (the fake implements it):
`loss per game hour = 1 / ShelfLifeHoursAt20C × Q10^((T − 20) / 10) × StorageMultiplier`, × `FrozenRateMultiplier` at or below 0 °C.
With a 48 h shelf life and Q10 = 2, fresh venison lasts about 1 day at 30 °C (desert summer) and about 8 days at 0 °C.

The Inventory module ages every registered inventory on `HourPassed` (and for the whole span on `TimeSkipped`), using
`IWeatherService.Sample(position).AirTemperatureC` and the container's multiplier. At freshness 0 a stack becomes
`SpoilsIntoItemId` (or is removed) and `ItemSpoiled` is published. Bands: fresh ≥ 0.35 > stale > 0 = spoiled.
Preserved food (jerky, pemmican, smoked fish) is a separate item made by a recipe, not a flag.

## Crafting rules

- Checks run in this order and report the first failure: recipe exists → learned → station in range → tools (by tag, in the
  source inventory) → inputs → room for outputs.
- A craft is atomic: if it is blocked nothing is consumed. Inputs are consumed least fresh first; tools are not consumed.
  Outputs are new and fully fresh.
- `TryCraft` completes instantly and returns `CraftSeconds`. The caller (player or UI) plays the action and advances game
  time; the service never touches the clock.
- Stations are tags reported by the camp and fire module: `campfire`, `smoking_rack`, `tanning_frame`, `workbench`.

## Events (`ItemsEvents.cs`)

`ItemAdded`, `ItemRemoved`, `ItemCrafted`, `RecipeLearned`, `ItemSpoiled`, `ItemBroken`, `ItemEquipped`, `ItemUnequipped`,
`CampPlaced`, `FireLit`, `FireExtinguished` (+ `FireOutReason`).

## Fakes

| Fake | Behaviour |
|---|---|
| `FakeInventory` | Follows every inventory rule above. Optional `IEventBus`. `Clear()` for tests. |
| `FakeContainer` | `FakeInventory` with public `Position`, `Kind`, `SpoilageRateMultiplier`. |
| `FakeInventoryService` | Creates a 20-slot, 30 kg `player` inventory. No saving. |
| `FakeCraftingService` | Every catalog recipe is learned by default (`learnAll: true`); pass false to test learning. |
| `FakeSpoilageModel` | Reference model plus `Apply(inventory, catalog, hours, conditions, events)`. |
| `FakeEquipment` | Swap-on-equip, unequip needs room, `ItemBroken` when condition hits 0. |

`ItemsFakeInstaller` (order 100) offers all of the above, ages perishables in every registered inventory on `HourPassed` and
`TimeSkipped` using the weather service's air temperature, and adds the debug commands `items.give <item id> [count]` and
`items.list`. It uses the registered `IDefinitionCatalog` (if none is registered it warns and registers an empty shared one).

## Open questions

- Tool wear per craft: `RecipeDefinition` has no wear field yet. Proposed: an optional `toolWear01` on the recipe (Data owner).
- Food nutrition lives with Survival; its food definition should subclass `PerishableItemDefinition` or implement `IPerishableItem`.
- Clothing insulation (WS7.4) will add a `ClothingDefinition` here in Phase 2.
