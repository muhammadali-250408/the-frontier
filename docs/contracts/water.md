# Contract: Rivers and water

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 3.1, 3.2, 3.3
- **Assembly:** Frontier.Water

## Provides

```csharp
public interface IWaterQuery {
    bool TryGetWater(Vector3 worldPos, out WaterSample s);
}
public struct WaterSample {
    public float DepthMetres, SurfaceHeightMetres;
    public Vector3 FlowMetresPerSecond;        // world space
    public bool IsPotable;                     // false for standing, alkali or fouled water
    public float TemperatureC;
}
```

## Events

Published: `PlayerEnteredWater`, `PlayerExitedWater` (3.3). Consumed: `CellLoaded`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Queries on demand.
- Threading: Main thread.

## Performance budget

`TryGetWater` < 2 µs. Water rendering (3.2) ≤ 1.5 ms on the Laptop tier. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeWaterQuery`: no water anywhere, or a configurable flat lake (debug `water.lake y`).

## Notes

URP has no built-in water system ([ADR-0002](../adr/0002-render-pipeline-urp.md)); 3.2 builds a shader-based river surface with flow maps.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
