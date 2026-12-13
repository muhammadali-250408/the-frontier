# Contract: Weapons, damage and harvest tools

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 9.1, 9.2, 9.3
- **Assembly:** Frontier.Weapons

## Provides

```csharp
public struct DamageInfo {
    public float Amount;                 // health points
    public DamageType Type;
    public Vector3 Point, Direction;     // world space
    public object Source;
    public string WeaponId;
}
public interface IDamageable { void TakeDamage(in DamageInfo d); bool IsDead { get; } }
public class WeaponDefinition : Definition { /* calibre, muzzle velocity m/s, reload steps, misfire chance, loudness dB */ }
```

## Events

Published: `ShotFired` (and a noise via `INoiseService`). Consumed: `ItemRemoved` (ammo, powder, caps).

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Ballistics in `Fixed`.
- Threading: Main thread.

## Performance budget

< 0.3 ms/frame while firing. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

Test dummy `IDamageable` that logs hits.

## Notes

Weapons must be on the allowed-tech list for the setting year ([ADR-0006](../adr/0006-setting-year.md)); default c. 1851 means muzzle-loaders, percussion revolvers, early Sharps.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
