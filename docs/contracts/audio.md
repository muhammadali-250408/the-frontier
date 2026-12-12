# Contract: Audio

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 12.1
- **Assembly:** Frontier.Audio

## Provides

```csharp
public interface IAudioService {
    void Play(AudioEventDefinition e, Vector3 pos);
    void SetAmbienceZone(string zoneId);
}
public class AudioEventDefinition : Definition { }
```

## Events

Consumed: most events (footsteps from `SurfaceType`, `ShotFired`, `WeatherFrontArrived`, `AnimalSpooked`, ...).

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Every frame for listeners; ambience at `Sim`.
- Threading: Main thread.

## Performance budget

< 0.5 ms/frame CPU. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeAudioService` logs calls.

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
