# Contract: Animals, spawning and hunting

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 8.1, 8.2, 8.3
- **Assembly:** Frontier.Wildlife

## Provides

```csharp
public interface IAnimalAgent { /* species, state, position, health; IDamageable */ }
public class SpeciesDefinition : Definition { /* senses, speeds, herd size, diet, biomes, yields */ }
public interface ISpawnDirector { /* populations per biome, time and season */ }
```
Carcasses implement `IHarvestable` (8.3). Also provides [perception](perception.md).

## Events

Published: `AnimalSpooked`, `AnimalKilled`. Consumed: `ShotFired`, `CellLoaded`/`CellUnloaded`, `HourPassed`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: AI LOD: full behaviour near the player, `Sim` rate mid-distance, population numbers far away.
- Threading: Main thread; jobs inside the module allowed.

## Performance budget

≤ 2 ms for all animals on the Laptop tier. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeSpawnDirector` spawns nothing; debug `spawn elk 3` once 8.2 lands.

## Notes

For c. 1851: grizzlies and wolves in both regions, no bison herds, beaver scarce in the interior (`wildlife-ai-audio.md` §1).

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
