# Contract: Survival stats, temperature and conditions

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 6.1, 6.2, 6.3
- **Assembly:** Frontier.Survival

## Provides

```csharp
public enum StatId { Health, Hunger, Thirst, Fatigue, BodyTemperatureC, Bleeding, Wetness01 /* ... */ }
public struct StatDelta { /* StatId, amount, source */ }
public interface ISurvivalStats {
    float Get(StatId stat);
    void Apply(StatDelta delta);              // eating, drinking, damage, rest
    void AddModifier(IStatModifier m);        // clothing insulation, illness, fire nearby
}
public interface IStatModifier { /* rate multipliers / offsets per StatId */ }
public interface IHeatSource { Vector3 Position { get; } float HeatWatts { get; } float RadiusMetres { get; } }
public interface IHeatSourceRegistry { /* register/unregister IHeatSource; query nearby */ }
public interface IConditionService { /* apply/cure ConditionDefinition; query active conditions */ }
public class ConditionDefinition : Definition { /* dysentery, fracture, hypothermia, scurvy ... */ }
```

## Events

Published: `StatThresholdCrossed`, `PlayerDied` (via health). Consumed: `ItemAdded` (food), `PlayerDamaged`, `PlayerEnteredWater`, `FireLit`, `TimeSkipped`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Stats at `Sim` rate; slow conditions at `Hour`.
- Threading: Main thread.

## Performance budget

< 0.2 ms/frame average. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeSurvivalStats`: values stay where set; debug `stats.set thirst 10`.

## Notes

Design intent in [GDD §6.2](../GDD.md): hold-at-full hunger, thirst faster than hunger, trend arrows, no meters as busywork.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
