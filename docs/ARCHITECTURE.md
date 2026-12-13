# Architecture

*Owner: integrator. Last updated: 2026-12-12 (Phase 0 draft; reconcile names with the skeleton and Contracts PRs).*

How the code is split so ~40 parallel workstreams can build one game without stepping on each other. Decisions behind this page: [ADR-0003](adr/0003-assembly-layering.md), [ADR-0004](adr/0004-communication-mechanisms.md), [ADR-0005](adr/0005-units-and-conventions.md), [ADR-0007](adr/0007-repo-workflow.md).

---

## 1. Engine and project

- Unity 6.3 LTS, editor **6000.3.28f1**, URP 17.3, Input System 1.14, Test Framework 1.6 ([ADR-0001](adr/0001-unity-version.md), [ADR-0002](adr/0002-render-pipeline-urp.md)).
- Asset serialization: Force Text. Version control: Visible Meta Files. Scenes, prefabs and assets merge with UnityYAMLMerge; binary art and audio go through Git LFS. Setup scripts: `tools/setup/`.
- `.meta` files are generated deterministically by `tools/gen_metas.py`; run it before each commit that adds files under `Assets/`.

## 2. Assemblies and folders

```
Frontier.Core          Assets/Frontier/Core/        (Runtime/, Events/) service registry, event bus, clock/tick plumbing, save registry, debug console, feature flags
   ▲
Frontier.Contracts     Assets/Frontier/Contracts/   interfaces, structs, enums, event structs, abstract SO definitions. No behaviour.
   ▲
Frontier.Fakes         Assets/Frontier/Fakes/       simple stand-ins for every Contracts service (used by sandboxes and tests)
   ▲
Frontier.<Module>      Assets/Frontier/<Module>/    one per module (table below), + .Editor and .Tests assemblies
   ▲
Frontier.Game          Assets/Frontier/Game/        composition root: Bootstrap scene, registers concrete services. References everything.
```

**Rules**

1. A module's runtime assembly references only `Frontier.Core`, `Frontier.Contracts`, Unity packages and third-party plugins it owns. Never another module. (Fakes are for tests and sandboxes; runtime code does not depend on them.)
2. `Frontier.Contracts` references only `Frontier.Core` and Unity.
3. `Frontier.Game` is the only assembly that references every module.
4. Namespaces are flat per assembly and match the assembly name (`Frontier.Weather`, `Frontier.Weather.Editor`).
5. Tests: each module has `Frontier.<Module>.Tests` (EditMode) in `Tests/`. PlayMode tests, when a module needs them, go in their own assembly and folder as described in [`ci.md`](ci.md).
6. CI enforces rules 1–3 with `tools/ci/check_asmdefs.py`.

**Folder layout per module**

```
Assets/Frontier/<Module>/
  Runtime/      code (thin MonoBehaviours over plain C# classes)
  Editor/       editor tools, prefab builders (menu: Frontier/Build/...)
  Tests/        EditMode tests (PlayMode in its own assembly, see ci.md)
  Data/         ScriptableObject assets owned by this module
  Prefabs/
  Sandbox/      the module's own test scene, using fakes for everything else
  CLAUDE.md     local conventions, exact test command, gotchas, failed approaches
```

Inside a module that several sub-workstreams share (for example Weather: 5.1 sky, 5.2 simulation, 5.3 visuals), each sub-workstream owns a subfolder of `Runtime/`, `Data/` and `Prefabs/`, as listed in [`ownership.yml`](ownership.yml).

## 3. Codebase map

| Path | What lives there | Workstreams |
|---|---|---|
| `Assets/Frontier/Core/` | Service registry, event bus, game clock, tick scheduler, save registry, debug console, feature flags | 1.2, 1.5 |
| `Assets/Frontier/Contracts/` | Every cross-module interface, struct, enum and event, one folder per domain under `Runtime/<Domain>/` (Weather, World, Water, Survival, Items, Combat, Wildlife, Audio, Save, Player); definition base types under `Runtime/Data/`; overview in `CONTRACTS.md` | 1.2 (all changes reviewed by integrator) |
| `Assets/Frontier/Fakes/` | Fake implementations of every service | 1.2 |
| `Assets/Frontier/Game/` | Bootstrap scene, composition root, integration scene | 1.1, 1.2 (Phase 0: controller thread owns `Runtime/` and `Scenes/`) |
| `Assets/Frontier/Player/` | Player controller, first-person camera, input actions, interaction | 1.3, 1.4 |
| `Assets/Frontier/Terrain/` | Terrain import, cell grid, streaming, surfaces | 2.1, 2.2, 2.3 |
| `Assets/Frontier/Water/` | Rivers, lakes, water rendering, water gameplay | 3.1, 3.2, 3.3 |
| `Assets/Frontier/Biomes/` | Biome definitions, foliage placement, harvestables, wind on foliage | 4.1–4.4 |
| `Assets/Frontier/Weather/` | Time of day, sky, weather simulation, weather visuals | 5.1–5.3 |
| `Assets/Frontier/Survival/` | Stats, temperature and exposure, injury and illness | 6.1–6.3 |
| `Assets/Frontier/Inventory/` | Items, inventory, crafting, camps and fire, clothing | 7.1–7.4 |
| `Assets/Frontier/Wildlife/` | Animal AI, spawning, hunting and carcasses | 8.1–8.3 |
| `Assets/Frontier/Weapons/` | Weapon framework, firearms, melee and tools | 9.1–9.3 |
| `Assets/Frontier/Horses/` | Riding, horse care | 10.1, 10.2 |
| `Assets/Frontier/Settlements/` | NPCs, settlements and trade, nations content, reputation | 11.1–11.4 |
| `Assets/Frontier/Audio/` | Mixer, ambience, footsteps, audio events | 12.1 |
| `Assets/Frontier/UI/` | HUD and menus (UI Toolkit) | 12.2 |
| `Assets/Frontier/Save/` | Save slots, autosave, schema migration | 12.3 |
| `tools/ci/` | CI scripts (asmdef check, ownership report) | Phase 0 CI thread |
| `tools/setup/`, `tools/gen_metas.py` | Developer setup, deterministic meta generation | 1.1 |
| `.github/` | Workflows | Phase 0 CI thread |
| `docs/` | This documentation | docs thread / integrator |

## 4. How modules talk

| Need | Use | Example |
|---|---|---|
| Continuous state you read | A **service** from Contracts, resolved once from the service registry and cached | `IWeatherService.Current.AirTemperatureC` |
| Something happened | A **struct event** from Contracts on the Core event bus | `AnimalKilled`, `ItemCrafted`, `DayStarted` |
| Content | A **ScriptableObject definition** with a stable `Id` | `ItemDefinition`, `SpeciesDefinition`, `BiomeDefinition` |

Not allowed between modules: `FindObjectOfType`/`FindFirstObjectByType`, concrete singletons, `GetComponent<OtherModuleType>()`, `SendMessage`, reflection on another module's types. Inside a module, anything goes.

Subscribers dispose their subscription in `OnDisable`/`OnDestroy`. Services are registered only by `Frontier.Game` (or by a module's sandbox for its own testing).

### Update order and tick rates

Systems register with `ITickScheduler` instead of using their own `Update` where the rate can be lower:

| Rate | Use for |
|---|---|
| `EveryFrame` | Camera, input, visuals that must be smooth |
| `Fixed` | Physics-driven movement |
| `Sim` (4 Hz) | Survival stats, weather simulation, animal needs, AI decisions far from the player |
| `Hour` (game hour) | Spoilage, slow conditions, population changes |

### Shared Core services

`GameKernel` (Core) creates the clock, tick scheduler, debug commands and save registry. Fakes register through `IFakeInstaller` and `FakeContext.Offer<T>()`.


`IGameClock` (one clock for everyone; with `Season`, `DayStarted`, `HourPassed`, `TimeSkipped` it lives in `Frontier.Core`, `Core/Runtime/Time`), `ITickScheduler`, `ISaveRegistry` + `ISaveable` (each module saves its own state under its own key), `IDebugCommands` (every module registers console commands such as `weather.set storm`, `time.set 18:00`, `spawn elk 3`), `FeatureFlags`.

## 5. Glossary and units

One name and one unit per concept. Add new shared concepts here in the same PR that adds them to Contracts. Units follow [ADR-0005](adr/0005-units-and-conventions.md).

| Concept | Name in code | Unit / range | Defined in |
|---|---|---|---|
| In-game date and time | `IGameClock.Now` | `System.DateTime` | Core (`Core/Runtime/Time`) |
| Time of day | `DayFraction01` | 0 = midnight, 0.5 = noon | Core |
| Time scale | `TimeScale` | game minutes per real second | Core |
| Season | `Season` | enum | Core |
| Air temperature | `AirTemperatureC` | °C | Weather |
| Body temperature | `StatId.BodyTemperatureC` | °C | Survival |
| Weather headline | `WeatherState.Kind` | enum | Weather |
| Snow depth | `SnowDepthMetres` | m | Weather |
| Lightning | `LightningPerMinute` | strikes per real minute | Weather |
| Humidity, cloud cover, precipitation, visibility, wetness | `Humidity01`, `CloudCover01`, `Precipitation01`, `Visibility01`, `SurfaceWetness01` | 0–1 | Weather |
| Wind | `WindMetresPerSecond` | world-space vector, m/s, direction air moves towards | Weather |
| Terrain height | `IWorldQuery.HeightAt` | metres, world Y | Terrain |
| Surface type | `SurfaceType` | enum (Dirt, Sand, Rock, Snow, Mud, Grass, Water, …) | Terrain |
| Biome | `BiomeId` | id of a `BiomeDefinition` | Biomes |
| World cell | `CellCoord` | integer grid coordinate | Terrain |
| Water sample | `WaterSample` | depth m, surface height m, flow m/s, potable bool, temperature °C | Water |
| Weight | `WeightKg` | kg | Inventory |
| Heat source | `IHeatSource.HeatWatts`, `RadiusMetres` | W, m | Survival |
| Loudness | `loudnessDb` | dB | Perception |
| Damage | `DamageInfo.Amount` | health points | Combat |
| Content id | `Id` | `category.name`, lowercase | Contracts/Data |
| Save key | `ISaveable.SaveKey` | `module.thing` | Core |

## 6. How a contract changes

1. **Additive** (new member with a default, new event, new optional field): owner opens a PR touching `Contracts/` and its `docs/contracts/` page. Integrator reviews. Consumers unaffected.
2. **Breaking** (rename, changed meaning or unit, removal): write an ADR first. The integrator either changes all consumers in one PR, or marks the old member `[Obsolete("Use X; removal in Phase N")]`, keeps both until the end of the phase, and adds a STATUS row for each consumer.
3. **New cross-module need:** the consumer adds a "Requested" entry to the provider's contract page and a row on `STATUS.md`. The provider (or the integrator if the provider is idle) implements it. Consumers never reach around the contract.
4. Every contract change bumps the "Last updated" date on the contract page.
