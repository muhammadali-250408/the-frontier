# Contract: Terrain, cells and world queries

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 2.1, 2.2, 2.3
- **Assembly:** Frontier.Terrain

## Provides

```csharp
public interface IWorldQuery {
    float HeightAt(Vector3 worldPos);          // metres, world Y of the ground
    SurfaceType SurfaceAt(Vector3 worldPos);   // Dirt, Sand, Rock, Snow, Mud, Grass, Water, ...
    BiomeId BiomeAt(Vector3 worldPos);         // delegated to biome data (4.1)
    bool IsCellLoaded(Vector3 worldPos);
}
public struct CellCoord { public int X, Z; }   // cell grid index; cell size fixed by 2.1
public interface ICellContentProvider { /* called when a cell loads/unloads so modules attach content */ }
```

## Events

Published: `CellLoaded`, `CellUnloaded`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Queries on demand. Streaming decisions at `Sim` rate.
- Threading: Queries main thread; height sampling may be made job-safe later (Requested).

## Performance budget

`HeightAt` < 1 µs; streaming hitches < 2 ms/frame. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeWorldQuery`: flat ground at y = 0, `SurfaceType.Grass` everywhere, every cell loaded.

## Notes

Cell size, tile format and coordinate origin are defined by 2.1 and recorded here before Phase 2.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
