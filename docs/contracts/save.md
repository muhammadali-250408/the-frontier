# Contract: Save and load

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 12.3
- **Assembly:** Frontier.Save

## Provides

```csharp
public interface ISaveService { /* save/load slots, autosave; walks ISaveRegistry */ }
```
Every module's persistent state implements `ISaveable` ([core page](core.md)).

## Events

Published: `GameSaved`, `GameLoaded`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: On demand and autosave.
- Threading: Serialization may run off the main thread after `CaptureState`.

## Performance budget

Save < 200 ms hitch. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

In-memory save for tests.

## Notes

Saves reference content by `Id` and carry each module's `SchemaVersion` for migration.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
