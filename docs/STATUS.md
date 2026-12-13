# Status board

*Each owner updates **their own row** at the end of every session (state, blocked by, notes, date). The docs thread / integrator keeps the Phase 0 table and the summary current. States: `todo`, `in progress`, `blocked`, `review` (PR open), `done`.*

**Last updated:** 2026-12-13 · **Current phase:** 0 Foundation

## Summary

| Phase | Sub-workstreams | Todo | In progress | Blocked | Review | Done |
|---|---|---|---|---|---|---|
| 0 Foundation | 15 Phase 0 threads | 0 | 1 | 0 | 0 | 14 |
| 1 | 10 | 10 | 0 | 0 | 0 | 0 |
| 2 | 12 | 12 | 0 | 0 | 0 | 0 |
| 3 | 12 | 12 | 0 | 0 | 0 | 0 |
| 4 | 4 | 4 | 0 | 0 | 0 | 0 |

## Phase 0 threads

Phase 0 is split across parallel threads; the integrator (0.A) merges them, and 0.E keeps this board current. Contracts threads (0.G–0.N) own `Contracts/Runtime/<Domain>/`, `Contracts/Tests/<Domain>/`, `Fakes/Runtime/<Domain>/` and `Fakes/Tests/<Domain>/` for their domain, and update the matching page in `docs/contracts/`. No PR merges until the product owner OKs it. Exit gate: CI green; every Phase 1–3 contract compiles with a fake; `Bootstrap` runs with all fakes; ADRs written; product owner can clone and open the project.

| ID | Part | Thread | Owns | State | Blocked by | PR | Notes | Updated |
|---|---|---|---|---|---|---|---|---|
| 0.A | Project skeleton, contracts and stubs; lead integrator | Build Phase 0 project foundation | Core/**, Contracts/Runtime/Data/, Contracts/Runtime/Weather/, Fakes/Runtime/Installers/, rest of Contracts/ and Fakes/, tools/gen_metas.py, tools/setup/ | in progress |  | [#1](https://github.com/muhammadali-250408/the-frontier/pull/1) | Kernel, event bus, services, clock, ticks, saves, debug commands, weather contracts, fakes merged 2026-12-13. All Phase 0 PRs merged (through #19); main CI green. Every contract domain is on main. Remaining gate: product owner opens the project in Unity, and Unity licence secrets are added for CI. | 2026-12-13 |
| 0.B | CI and Unity tests | Set up CI and Unity tests | .github/, tools/ci/, docs/ci.md | done |  | [#2](https://github.com/muhammadali-250408/the-frontier/pull/2) | GameCI EditMode/PlayMode, Windows build, asmdef check. EditMode check required once Unity licence secrets exist (docs/ci.md). | 2026-12-13 |
| 0.C | Event bus, service registry and data conventions | Build event bus and data conventions | (folded into 0.A) | done |  | [#1](https://github.com/muhammadali-250408/the-frontier/pull/1) | Folded into PR #1. | 2026-12-13 |
| 0.D | First-person controller and bootable test scene | Build first-person controller and test scene | Player/, Game/Runtime/, Game/Scenes/, Contracts/ and Fakes/ Runtime+Tests/Player/ | done |  | [#4](https://github.com/muhammadali-250408/the-frontier/pull/4) | First-person controller and bootable test scene. | 2026-12-13 |
| 0.E | Shared docs, ADRs, status board, agent rules | Write shared docs and status board | docs/, CLAUDE.md, AGENTS.md | done |  | [#3](https://github.com/muhammadali-250408/the-frontier/pull/3) | Docs merged. Keeping this board current. | 2026-12-13 |
| 0.F | Time and weather contracts | Define time and weather contracts | (folded into 0.A) | done |  | [#1](https://github.com/muhammadali-250408/the-frontier/pull/1) | Folded into PR #1. | 2026-12-13 |
| 0.G | Terrain and world streaming contracts | Define terrain and world streaming contracts | Contracts/ and Fakes/ Runtime+Tests/World/ | done |  | [#7](https://github.com/muhammadali-250408/the-frontier/pull/7) |  | 2026-12-13 |
| 0.H | Water and river contracts | Define water and river contracts | Contracts/ and Fakes/ Runtime+Tests/Water/ | done |  | [#8](https://github.com/muhammadali-250408/the-frontier/pull/8) |  | 2026-12-13 |
| 0.I | Survival stats contracts | Define survival stats contracts | Contracts/ and Fakes/ Runtime+Tests/Survival/ | done |  | [#5](https://github.com/muhammadali-250408/the-frontier/pull/5) | Survival contracts, fakes and tests merged. | 2026-12-13 |
| 0.J | Items, inventory and crafting contracts | Define items, inventory and crafting contracts | Contracts/ and Fakes/ Runtime+Tests/Items/ | done |  | [#10](https://github.com/muhammadali-250408/the-frontier/pull/10) | Merged; also adds docs/contracts/items.md. | 2026-12-13 |
| 0.K | Damage and health contracts | Define damage and health contracts | Contracts/ and Fakes/ Runtime+Tests/Combat/ | done |  | [#11](https://github.com/muhammadali-250408/the-frontier/pull/11), [#16](https://github.com/muhammadali-250408/the-frontier/pull/16) | #16 adds the combat installer, WeaponDefinition, IHarvestable. | 2026-12-13 |
| 0.L | Wildlife and AI contracts | Define wildlife and AI contracts | Contracts/ and Fakes/ Runtime+Tests/Wildlife/ | done |  | [#9](https://github.com/muhammadali-250408/the-frontier/pull/9) |  | 2026-12-13 |
| 0.M | Audio contracts | Define audio contracts | Contracts/ and Fakes/ Runtime+Tests/Audio/ | done |  | [#18](https://github.com/muhammadali-250408/the-frontier/pull/18) | Audio contracts merged. | 2026-12-13 |
| 0.N | Save and load contracts | Define save and load contracts | Contracts/ and Fakes/ Runtime+Tests/Save/ | done |  | [#15](https://github.com/muhammadali-250408/the-frontier/pull/15) | Save/load contracts merged. | 2026-12-13 |
| 0.O | URP settings for a laptop without a dedicated GPU | Tune URP settings for low-end laptop | URP assets and quality tiers (ProjectSettings/, Settings/) | done |  | [#6](https://github.com/muhammadali-250408/the-frontier/pull/6) | Low/Medium/High URP quality tiers; see docs/rendering/quality-tiers.md. | 2026-12-13 |

Product owner tasks for the Phase 0 gate (not tracked as threads): install Unity Hub and 6000.3.28f1; activate a Unity licence for CI secrets (GameCI); clone and open the project; decide the setting year ([ADR-0006](adr/0006-setting-year.md)).

## Phase 1: Core systems

| ID | Sub-workstream | Module | Depends on | Contract page | State | Owner thread | Blocked by | Notes | Updated |
|---|---|---|---|---|---|---|---|---|---|
| 1.3 | Player controller (movement, stance, crouch, swim hook, fall damage, modifiers) | Player | 1.2 | [player](contracts/player.md) | todo | | | | |
| 1.4 | First-person camera, Input System action maps, interaction raycast and prompts | Player | 1.2 | [player](contracts/player.md) | todo | | | | |
| 1.5 | Debug console, cheat commands, play-mode smoke-test harness | Core | 1.2 | [core](contracts/core.md) | todo | | | | |
| 2.1 | Terrain data pipeline (USGS DEM to tiled heightmaps, import tooling) | Terrain | 1.1 | [world](contracts/world.md) | todo | | | | |
| 4.1 | Biome definitions (desert Southwest, PNW sub-biomes; elevation/moisture rules) | Biomes | 1.2 | [biomes](contracts/biomes.md) | todo | | | | |
| 5.1 | Time of day, sun/moon, sky and lighting | Weather | 1.2 | [weather](contracts/weather.md) | todo | | | | |
| 6.1 | Core stats (health, hunger, thirst, fatigue; tick rates; thresholds) | Survival | 1.2 | [survival](contracts/survival.md) | todo | | | | |
| 7.1 | Item data and inventory (definitions, stacks, weight, containers) | Inventory | 1.2 | [inventory](contracts/inventory.md) | todo | | | | |
| 9.1 | Weapon framework (ballistics, reload states, ammo as items, damage) | Weapons | 1.2, 1.4 | [combat](contracts/combat.md) | todo | | | | |
| 12.1 | Audio framework (mixer, ambience zones, footsteps by surface) | Audio | 1.2 | [audio](contracts/audio.md) | todo | | | | |

## Phase 2: World and simulation

| ID | Sub-workstream | Module | Depends on | Contract page | State | Owner thread | Blocked by | Notes | Updated |
|---|---|---|---|---|---|---|---|---|---|
| 2.2 | World streaming (additive cell scenes, Addressables, floating origin, LOD rings) | Terrain | 2.1, 1.2 | [world](contracts/world.md) | todo | | | | |
| 2.3 | Terrain materials and surface types | Terrain | 2.1 | [world](contracts/world.md) | todo | | | | |
| 3.1 | River and lake authoring (splines carved into terrain, flow data) | Water | 2.1, 2.3 | [water](contracts/water.md) | todo | | | | |
| 4.2 | Procedural placement of trees, grass and rocks per cell | Biomes | 4.1, 2.2 | [biomes](contracts/biomes.md) | todo | | | | |
| 5.2 | Weather simulation (regional climate, fronts, temperature, seasons) | Weather | 5.1, 4.1 | [weather](contracts/weather.md) | todo | | | | |
| 6.2 | Temperature and exposure (weather, wetness, clothing, fire) | Survival | 6.1, 5.2, 7.4 | [survival](contracts/survival.md) | todo | | | | |
| 7.2 | Crafting (recipes, tools required, time cost) | Inventory | 7.1 | [inventory](contracts/inventory.md) | todo | | | | |
| 7.4 | Equipment and clothing (slots, insulation, wetness, wear) | Inventory | 7.1 | [inventory](contracts/inventory.md) | todo | | | | |
| 8.1 | Animal AI framework (perception, states, herds, flee/attack) | Wildlife | 1.2, 2.3 | [wildlife](contracts/wildlife.md) | todo | | | | |
| 9.2 | Period firearms content (rifles, revolvers, shotgun; viewmodels) | Weapons | 9.1, 7.1 | [combat](contracts/combat.md) | todo | | | | |
| 12.2 | HUD and menus (UI Toolkit) | UI | 6.1, 7.1, 7.2 | [ui](contracts/ui.md) | todo | | | | |
| 12.3 | Save/load (slots, autosave, schema versioning, migration) | Save | 1.2 | [save](contracts/save.md) | todo | | | | |

## Phase 3: Gameplay depth → vertical slice

| ID | Sub-workstream | Module | Depends on | Contract page | State | Owner thread | Blocked by | Notes | Updated |
|---|---|---|---|---|---|---|---|---|---|
| 3.2 | Water rendering (URP shader water, foam, flow maps) | Water | 3.1, 5.1 | [water](contracts/water.md) | todo | | | | |
| 3.3 | Water gameplay (swimming, fording, drinking, wet clothing, potability) | Water | 3.1, 1.3, 6.1 | [water](contracts/water.md) | todo | | | | |
| 4.3 | Harvestable resources (felling, branches, berries, medicinal plants) | Biomes | 4.2, 7.1 | [biomes](contracts/biomes.md) | todo | | | | |
| 4.4 | Wind and foliage interaction | Biomes | 4.2, 5.2 | [biomes](contracts/biomes.md) | todo | | | | |
| 5.3 | Weather visuals (rain, snow, fog, clouds, wet surfaces) | Weather | 5.2 | [weather](contracts/weather.md) | todo | | | | |
| 6.3 | Injury, illness and healing | Survival | 6.1, 7.1 | [survival](contracts/survival.md) | todo | | | | |
| 7.3 | Camps, fire and shelter (placement, fuel, cooking, sleep/time skip) | Inventory | 7.2, 6.2, 2.3 | [inventory](contracts/inventory.md) | todo | | | | |
| 8.2 | Species roster and population spawning by biome, time and season | Wildlife | 8.1, 4.1, 2.2 | [wildlife](contracts/wildlife.md) | todo | | | | |
| 8.3 | Hunting (tracks, blood trails, carcasses, skinning yields) | Wildlife | 8.1, 9.1, 7.1 | [wildlife](contracts/wildlife.md) | todo | | | | |
| 9.3 | Knives, bows, axes and tools | Weapons | 9.1, 4.3 | [combat](contracts/combat.md) | todo | | | | |
| 11.1 | NPC framework (schedules, simple dialogue, interaction, perception) | Settlements | 1.2, 1.4, 5.1 | [settlements](contracts/settlements.md) | todo | | | | |
| 11.4 | Factions and reputation | Settlements | 1.2 | [settlements](contracts/settlements.md) | todo | | | | |

## Phase 4: Expansion

| ID | Sub-workstream | Module | Depends on | Contract page | State | Owner thread | Blocked by | Notes | Updated |
|---|---|---|---|---|---|---|---|---|---|
| 10.1 | Horse locomotion and riding | Horses | 1.3, 1.4, 2.3, 3.1 | [horses](contracts/horses.md) | todo | | | | |
| 10.2 | Horse care and bonding | Horses | 10.1, 6.1, 7.1, 8.1 | [horses](contracts/horses.md) | todo | | | | |
| 11.2 | Settlements and trading posts (layouts, shops, prices) | Settlements | 11.1, 7.1, 2.2 | [settlements](contracts/settlements.md) | todo | | | | |
| 11.3 | Native nations content (with consultants; review gate) | Settlements | 11.1, 11.4 | [settlements](contracts/settlements.md) | todo | | | | |

Phase 0 core work items 1.1 and 1.2 are covered by the Phase 0 threads above.

## Requested contract changes

Consumers add a row here and a Requested entry on the provider's contract page ([ARCHITECTURE.md §6](ARCHITECTURE.md#6-how-a-contract-changes)).

| Date | Requested by | Provider | Request | State |
|---|---|---|---|---|
| | | | | |
