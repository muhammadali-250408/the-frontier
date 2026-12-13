# Contract: Save and load

- **Last updated:** 2026-12-13
- **Status:** Phase 0 contracts landed. The C# in `Assets/Frontier/Contracts/Runtime/Save/` is the source of truth; this page summarises it.
- **Provider workstreams:** 12.3
- **Assembly:** Frontier.Save (real), Frontier.Fakes (fake)

## Provides

```csharp
// Core (integrator): every module's persistent state
public interface ISaveable { string SaveKey; int SchemaVersion; object CaptureState(); void RestoreState(object state, int fromVersion); }
public interface ISaveRegistry { /* Register, Unregister, TryGet, All (sorted by key) */ }

// Contracts/Save
public interface ISaveService {
    bool IsBusy { get; }
    SaveResult Save(SaveSlotId slot, string displayName = null);
    SaveResult Load(SaveSlotId slot);
    SaveResult Delete(SaveSlotId slot);
    bool Exists(SaveSlotId slot);
    bool TryGetInfo(SaveSlotId slot, out SaveSlotInfo info);
    IReadOnlyList<SaveSlotInfo> ListSlots();   // newest first
}
public interface ISaveStorage { /* Exists, TryRead, Write (atomic), Delete, List */ }
public interface ISaveStateTypeProvider { Type GetStateType(int schemaVersion); }   // optional on an ISaveable
public interface IWorldObjectStateStore { /* SetState, TryGetState, MarkRemoved, IsRemoved, Forget, Ids */ }
public interface IPersistentWorldObject { WorldObjectId PersistentId { get; } }
```

Data: `SaveSlotId` (`auto`, `quick`, `slot01`..`slot99`, or any 1–32 chars of `a-z0-9-_`), `SaveSlotInfo`,
`SaveResult` + `SaveStatus`, `WorldObjectId`, and the file envelope `SaveFileData` / `SaveHeader` / `SaveEntryData`
with `SaveFormat.CurrentVersion = 1`.

## File format

One UTF-8 JSON file per slot (`JsonUtility`):

```json
{ "FormatVersion": 1,
  "Header": { "SlotId": "quick", "DisplayName": "Day 3, September 16, 1851", "SavedAtUtcTicks": 0,
              "GameTimeTicks": 0, "DayIndex": 2, "PlaytimeSeconds": 512.0, "GameVersion": "0.1" },
  "Entries": [ { "Key": "core.clock", "SchemaVersion": 1,
                 "StateType": "Frontier.Core.GameClock+State, Frontier.Core", "Json": "{...}" } ] }
```

- Entries are sorted by key, so the same game state writes the same file.
- `FormatVersion` versions the envelope only. Each entry carries its module's `SchemaVersion`, passed back to
  `RestoreState` as `fromVersion`; the module migrates its own old DTOs.
- If a DTO class is renamed between versions, implement `ISaveStateTypeProvider`; otherwise the stored
  `StateType` name is used.
- DTO rules: `[Serializable]` class or struct with public fields JsonUtility can write. No `UnityEngine.Object`
  references, dictionaries, top-level arrays or primitives. Reference content by definition id and world objects
  by `WorldObjectId`. Capturing `null` is allowed.

## Load rules

- Higher `FormatVersion` than the build: refused (`NewerFormat`). Unparseable: `Corrupt`. Neither touches game state.
- Entries with no registered saveable are ignored and listed in `SaveResult.UnknownKeys` (removed modules don't break old saves).
- Registered saveables with no entry keep their current state (`MissingKeys`).
- A saveable that throws in `RestoreState` is skipped and listed in `FailedKeys`; the rest still restore.
- A saveable that throws in `CaptureState` aborts the save (`CaptureFailed`) and nothing is written.

## World objects

`WorldObjectId` is 32 hex digits. `WorldObjectId.NewRandom()` for objects the player creates; `WorldObjectId.Derive("tree:cell(12,-4):17")`
for objects the generator recreates each session (same key, same id, on every machine). The FNV-1a hash is pinned by a test:
changing it orphans every saved world object.

Streamed-out object state goes in `IWorldObjectStateStore` (one saveable, `save.world_objects`): small JSON per id, or a
removed mark so a felled tree stays felled. Terrain/streaming reads it when a cell loads.

## Events

`GameSaving` → `GameSaved` on save; `GameLoading` → `GameLoaded` on load; `SaveFailed` (with `WasLoad`) instead of
the final event on failure. `GameLoading` fires after the file is validated and before any restore.

## Units, rates and threading

- Times: `SavedAtUtc` is real UTC; `GameTime` is `IGameClock.Now`; `PlaytimeSeconds` is real seconds.
- Update rate: on demand and autosave.
- Threading: main thread. Phase 0 calls are synchronous. A real implementation may write off the main thread after
  capture, keeping event order.

## Performance budget

Save < 200 ms hitch. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeSaveService` (JSON via JsonUtility) over `InMemorySaveStorage` by default or `DirectorySaveStorage(folder)`
(atomic temp-file replace). `FakeWorldObjectStateStore` is registered as a saveable. `SaveFakeInstaller` (order 100)
offers both and registers debug commands: `save [slot] [name]`, `load [slot]`, `save.list`, `save.delete <slot>`
(slot defaults to `quick`).

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
| 2026-12-13 | Save contracts, file format, world object ids and store, JSON fake | — |
