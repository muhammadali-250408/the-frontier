# Contract: Content definitions (ScriptableObject data)

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 1.2 (Phase 0 thread 0.C)
- **Assembly:** Frontier.Contracts (Data/)

## Provides

```csharp
public abstract class Definition : ScriptableObject { public string Id; } // lowercase, kind-prefixed: "item.hardtack"
public class ItemDefinition : Definition   { /* WeightKg, MaxStack, tags */ }
public class RecipeDefinition : Definition { /* inputs, outputs, tools required, time cost in game minutes */ }
public struct ItemStack { public string ItemId; public int Count; }
public interface IDefinitionCatalog { /* look up any Definition by Id */ }
```
Other definition types derive from `Definition` and live with the page that owns them: `BiomeDefinition` (biomes), `WeatherPreset` (weather), `ConditionDefinition` (survival), `SpeciesDefinition` (wildlife), `WeaponDefinition` (combat), `DialogueDefinition` (settlements), `AudioEventDefinition` (audio).

## Events

None.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Loaded at boot; read-only at runtime.
- Threading: Read from any thread once loaded; never mutate at runtime.

## Performance budget

Lookup by Id O(1). (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

Tests create definitions in memory with `ScriptableObject.CreateInstance`.

## Notes

Ids are referenced by save files. Changing an `Id` is a breaking change ([ADR-0004](../adr/0004-communication-mechanisms.md)). Id prefixes: `item.`, `recipe.`, `biome.`, `weather.`, `condition.`, `species.`, `weapon.`, `dialogue.`, `audio.`, `faction.`.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
