# Contract: Noise and scent

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 8.1 (shared by player, weapons, wildlife, NPCs)
- **Assembly:** Frontier.Wildlife (provider)

## Provides

```csharp
public interface INoiseService { void Emit(Vector3 pos, float loudnessDb, NoiseKind kind); }
public interface IScentService { float ScentStrengthAt(Vector3 pos); }   // uses IWeatherService wind
```

## Events

Published: none (listeners query). Consumed: `ShotFired`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Noise is instantaneous; scent field updated at `Sim` rate.
- Threading: Main thread.

## Performance budget

< 0.1 ms/frame. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeNoiseService` records emitted noises for tests; scent always 0.

## Notes

—

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
