# Contract: Biomes, foliage and harvesting

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 4.1, 4.2, 4.3, 4.4
- **Assembly:** Frontier.Biomes

## Provides

```csharp
public class BiomeDefinition : Definition { /* elevation/moisture/slope rules, species lists, ambience id, climate table id */ }
public struct BiomeId { /* wraps a BiomeDefinition Id */ }
public interface IHarvestable { HarvestYield Harvest(string toolItemId); }   // trees, branches, plants (4.3)
public struct HarvestYield { /* ItemStack[] */ }
```
4.2 implements `ICellContentProvider`. 4.4 documents the shader global names for wind here.

## Events

Published: `HarvestCompleted`. Consumed: `CellLoaded`/`CellUnloaded`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Placement on cell load; wind every frame (GPU).
- Threading: Placement may use jobs internally.

## Performance budget

Foliage ≤ 3 ms on the Laptop tier at the slice's density. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

Single test biome `biome.test_meadow`; harvestables return a fixed yield.

## Notes

Period-correct species only (no tumbleweed, cheatgrass, tamarisk, Himalayan blackberry): see `forests-vegetation-biomes.md` §2.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
