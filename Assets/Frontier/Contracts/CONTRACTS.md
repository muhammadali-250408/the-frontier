# Contracts conventions (read before adding anything to Frontier.Contracts or Frontier.Fakes)

Owner: integrator. Last changed: 2026-12-12.

`Frontier.Contracts` holds every cross-module type: service interfaces, event structs, plain data structs,
enums and abstract/plain ScriptableObject definition types. **No behaviour** beyond trivial helpers
(validation, equality, clamping). Modules depend on Contracts, never on each other.

## Folders and namespaces

- One folder per domain under `Assets/Frontier/Contracts/Runtime/<Domain>/`. All files use the flat
  namespace `Frontier.Contracts` (no `Frontier.Contracts.Weather`), so a consumer needs one `using`.
- Domains and their Phase 0 owners:

| Folder | Contents | Phase 0 owner thread |
|---|---|---|
| `Data/` | `Definition` base SO, ids, `ItemDefinition`, `ItemStack`, `RecipeDefinition`, catalog | event bus and data conventions |
| `Weather/` | `WeatherState`, `IWeatherService`, `ISkyService`, `WeatherPreset`, weather events | time and weather |
| `World/` | `IWorldQuery`, `SurfaceType`, `BiomeId`, `CellCoord`, `ICellContentProvider`, `BiomeDefinition`, cell events | terrain and world streaming |
| `Water/` | `IWaterQuery`, `WaterSample`, water events | water |
| `Survival/` | `StatId`, `StatDelta`, `ISurvivalStats`, `IStatModifier`, `IHeatSource`, conditions, stat events | survival stats |
| `Items/` | `IInventory`, `ICraftingService`, `IEquipment`, camp and fire events (uses `Data/` types) | items, inventory and crafting |
| `Combat/` | `DamageInfo`, `DamageType`, `IDamageable`, `IHealth`, `IHarvestable`, `WeaponDefinition`, combat events | damage and health |
| `Wildlife/` | `IAnimalAgent`, `SpeciesDefinition`, `ISpawnDirector`, `INoiseService`, `IScentService`, wildlife events | wildlife and AI |
| `Audio/` | `IAudioService`, `AudioEventDefinition` | audio |
| `Save/` | `ISaveService`, save events (`ISaveable` itself is in Core) | save and load |
| `Player/` | `IPlayer`, `PlayerStance`, `IMovementModifier`, `IInteractable`, player events | first-person controller |
| `Npc/`, `Mount/` | `INpcAgent`, `ITradeService`, `IReputationService`, `IMount` (Phase 4, sketches only) | integrator |

Already in `Frontier.Core` (namespace `Frontier.Core`), do not redefine: `IGameEvent`, `IEventBus`,
`Services`/`IServiceRegistry`, `IGameClock` + `Season` + `HourPassed`/`DayStarted`/`TimeSkipped`,
`ITickScheduler` + `TickRate`, `ISaveable`, `ISaveRegistry`, `IDebugCommands`, `FeatureFlags`, `Log`.

## Rules for contract code

1. **Units are part of the name or documented on the member**: metres, seconds, kilograms, °C (`TemperatureC`),
   metres per second (`WindMetresPerSecond`), 0–1 ranges end in `01` (`Wetness01`). World positions are
   Unity world space `Vector3` (Y up, 1 unit = 1 m).
2. **Events** are `public struct XxxHappened : IGameEvent` with public fields, past-tense names, defined in the
   domain folder that publishes them, in a file called `<Domain>Events.cs`.
3. **Services** are interfaces named `I<Thing>Service` or `I<Thing>Query`. Document threading (main thread only
   unless stated), update rate, and what the fake does, in XML doc comments.
4. **Content definitions** derive from `Definition` (in `Data/`), ids are lowercase and kind-prefixed
   (`species.elk`, `weather.storm`). One ScriptableObject class per file, file name = class name
   (Unity requires this).
5. Unity C# limits: C# 9, no `record`, no `init`, no file-scoped namespaces, no default interface members that
   need runtime support beyond what Unity's Mono/IL2CPP has (keep interfaces plain).
6. Contracts may reference only `Frontier.Core` and UnityEngine. No Unity packages.
7. A breaking change after Phase 0 needs an ADR (`docs/adr/`), see `docs/ARCHITECTURE.md`.

## Fakes

Every service interface ships with a fake in `Frontier.Fakes`, so consumers can build and test before the real
module exists.

- Location: `Assets/Frontier/Fakes/Runtime/<Domain>/Fake<Interface-without-I>.cs`, namespace `Frontier.Fakes`.
  Example: `IWeatherService` → `Fakes/Runtime/Weather/FakeWeatherService.cs`, class `FakeWeatherService`.
- Fakes are simple and deterministic (no randomness unless seeded), have public setters or methods so tests can put
  them in any state, and register debug commands where useful (`weather.set storm`).
- Each domain adds **one installer** `Fakes/Runtime/<Domain>/<Domain>FakeInstaller.cs`:

  ```csharp
  public sealed class WeatherFakeInstaller : IFakeInstaller
  {
      public int Order => 0; // lower installs first
      public void Install(FakeContext ctx)
      {
          ctx.Registry.Register<IWeatherService>(new FakeWeatherService(ctx.Clock));
      }
  }
  ```

  `FakeServices.InstallAll()` finds every `IFakeInstaller` in the Fakes assembly by reflection, so no two threads
  edit a shared registration file. `IFakeInstaller` and `FakeContext` (registry, events, clock, ticks, debug
  commands) are owned by the integrator.
- Tests for fakes: `Assets/Frontier/Fakes/Tests/<Domain>/`. Tests for contract helpers:
  `Assets/Frontier/Contracts/Tests/<Domain>/`. Both are EditMode.

## Before you commit

`python3 tools/gen_metas.py` (writes deterministic .meta files). Only touch your own domain folders; if you need
something in another domain, ask its owner or the integrator.
