# Contract: Player, camera and interaction

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 1.3, 1.4 (Phase 0 seed: thread 0.D)
- **Assembly:** Frontier.Player

## Provides

```csharp
public interface IPlayer {
    Vector3 Position { get; }                 // world space, metres (feet position)
    Vector3 Velocity { get; }                 // m/s
    PlayerStance Stance { get; }              // Standing, Crouching, Swimming, Mounted
    void AddMovementModifier(IMovementModifier m);   // encumbrance, injury, exhaustion
    void RemoveMovementModifier(IMovementModifier m);
}
public interface IMovementModifier { float SpeedMultiplier { get; } }   // 0..n, multiplicative
public interface IInteractable { string Prompt { get; } bool CanInteract(IPlayer p); void Interact(IPlayer p); }
```
Also owns the single shared `InputActions` asset (1.4): `Assets/Frontier/Player/Data/Input/FrontierInput.inputactions`, map `Player`. The project uses the Input System package only (Active Input Handling = Input System Package (New)); never read `UnityEngine.Input`.

## Events

Published: `PlayerDamaged` (fall damage), `PlayerDied`. Consumed: `PlayerEnteredWater`/`PlayerExitedWater` (to switch to swimming).

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Movement in `Fixed`; camera in `EveryFrame`.
- Threading: Main thread.

## Performance budget

Controller + camera < 0.3 ms/frame on the Laptop tier. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakePlayer`: a static position settable from tests and the debug console (`player.tp x y z`).

## Notes

Other modules never read input directly: they ask for an action in the shared `InputActions` asset via a Requested entry here.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
