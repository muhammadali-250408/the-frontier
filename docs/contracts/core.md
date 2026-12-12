# Contract: Core services

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 1.2 (integrator), 1.5 (debug console)
- **Assembly:** Frontier.Core / Frontier.Contracts

## Provides

```csharp
// Event bus (Frontier.Core) — built by Phase 0 thread 0.C
public interface IGameEvent { }                                   // marker; every event is a struct : IGameEvent
public interface IEventBus {
    IDisposable Subscribe<T>(Action<T> handler, int order = 0) where T : struct, IGameEvent; // dispose to unsubscribe
    void Publish<T>(T evt) where T : struct, IGameEvent;
}
// Service registry: static facade Services.Get<T>() / TryGet<T>(out T) / Register<T>(T) / Replace<T>(T)

// Time and ticking — live in Frontier.Core (Core/Runtime/Time), not Contracts
public interface IGameClock {
    DateTime Now { get; }              // in-game date/time, e.g. 1851-09-14 06:30
    float TimeScale { get; set; }      // game minutes per real second
    float DayFraction01 { get; }       // 0 = midnight, 0.5 = noon
    Season Season { get; }
    void SkipTo(DateTime target);      // sleep / wait; publishes TimeSkipped
}
public enum TickRate { EveryFrame, Fixed, Sim /* 4 Hz */, Hour /* game hour */ }
public interface ITickScheduler { /* register/unregister a callback at a TickRate */ }

// Save
public interface ISaveable {
    string SaveKey { get; }            // "module.thing", e.g. "survival.player"
    int SchemaVersion { get; }
    object CaptureState();             // plain serializable DTO
    void RestoreState(object state, int fromVersion);
}
public interface ISaveRegistry { /* register/unregister ISaveable */ }

// Debug and flags
public interface IDebugCommands { /* register "weather.set storm", "time.set 18:00", ... */ }
// FeatureFlags : ScriptableObject — unfinished features merge switched off
```

`GameKernel` (Core) creates the clock, tick scheduler, debug commands and save registry. Fakes register through `IFakeInstaller` and `FakeContext.Offer<T>()` (`Fakes/Runtime/Installers/`).

## Events

Published: `DayStarted`, `HourPassed`, `TimeSkipped` (clock; defined in Frontier.Core with `Season`). Consumed: none.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Clock advances every frame. `Sim` tick is 4 Hz real time. `Hour` fires once per game hour, and once per skipped hour is *not* guaranteed: listeners must handle `TimeSkipped`.
- Threading: Main thread only. The bus delivers synchronously, in ascending `order`.

## Performance budget

Bus publish with ≤10 subscribers: well under 0.01 ms. Clock and scheduler overhead: < 0.1 ms/frame total. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeGameClock` starts at 1851-06-01 08:00 with debug commands `time.set HH:MM` and `time.scale X`; manual scheduler for tests.

## Notes

Two contracts everyone consumes: `IGameClock` and `WeatherState`. They are frozen at the end of Phase 0; changes need an ADR.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
