# Dependencies and build order

*Owner: integrator. Last updated: 2026-12-12. Source: `docs/research/workstream-coordination-plan.md` §9.*

"Depends on" lists the real implementations a sub-workstream needs before it can **finish**. Every sub-workstream can **start** as soon as its contracts exist in `Frontier.Contracts`, building against the fakes in `Frontier.Fakes`.

## Graph

```mermaid
graph LR
  P0[1.1 Skeleton + CI] --> K[1.2 Core + Contracts + fakes]
  K --> PL[1.3 Player] & CAM[1.4 Camera/Input] & DBG[1.5 Debug/Smoke]
  K --> BIO[4.1 Biomes] & SKY[5.1 Time/Sky] & ST[6.1 Stats] & INV[7.1 Items] & AUD[12.1 Audio] & REP[11.4 Reputation] & SAVE[12.3 Save]
  P0 --> TD[2.1 Terrain data]
  CAM --> WF[9.1 Weapon fw]
  TD --> STR[2.2 Streaming] & SURF[2.3 Surfaces]
  SURF --> RIV[3.1 Rivers]
  BIO --> PLACE[4.2 Placement]
  STR --> PLACE
  SKY --> WX[5.2 Weather sim]
  BIO --> WX
  ST --> TEMP[6.2 Temperature]
  WX --> TEMP
  INV --> CRAFT[7.2 Crafting] & EQ[7.4 Clothing]
  EQ --> TEMP
  SURF --> AI[8.1 Animal AI]
  WF --> GUNS[9.2 Firearms]
  ST & INV & CRAFT --> HUD[12.2 HUD]
  RIV --> WREN[3.2 Water render] & WPLAY[3.3 Water gameplay]
  PLACE --> HARV[4.3 Harvesting] & WIND[4.4 Wind]
  WX --> WIND & WVIS[5.3 Weather VFX]
  ST --> ILL[6.3 Injury/illness]
  CRAFT & TEMP --> CAMP[7.3 Camps/fire]
  AI --> SPAWN[8.2 Spawning] & HUNT[8.3 Hunting]
  WF --> HUNT
  WF & HARV --> MELEE[9.3 Melee/tools]
  SKY --> NPC[11.1 NPC fw]
  PL & RIV --> HORSE[10.1 Horse riding] --> CARE[10.2 Horse care]
  NPC --> TRADE[11.2 Settlements] & NAT[11.3 Nations]
  REP --> NAT
```

## Phases and exit gates

| Phase | Sub-workstreams | Concurrent agents | Exit gate (all automated unless noted) |
|---|---|---|---|
| **0 Foundation** | 1.1, 1.2 | 1 (integrator) + you | CI green on an empty project; every Phase 1–3 contract compiles with a fake; `Bootstrap` runs with all fakes; ADRs for Unity version, render pipeline, units; you can clone and open it |
| **1 Core systems** | 1.3, 1.4, 1.5, 2.1, 4.1, 5.1, 6.1, 7.1, 9.1, 12.1 | 6–8 (some agents take two small tasks) | Walk around a flat test terrain in first person with day/night, stats ticking, an inventory and a firing rifle; smoke test passes. **Your playtest.** |
| **2 World and simulation** | 2.2, 2.3, 3.1, 4.2, 5.2, 6.2, 7.2, 7.4, 8.1, 9.2, 12.2, 12.3 | 10–12 | Real terrain streams in; rivers carved; forest placed; weather changes and affects body temperature; one animal flees from noise; craft, save and reload. **Your playtest.** |
| **3 Gameplay depth → vertical slice** | 3.2, 3.3, 4.3, 4.4, 5.3, 6.3, 7.3, 8.2, 8.3, 9.3, 11.1, 11.4 | 10–12 | **Vertical slice:** 1 km² PNW river valley at target quality with day/night, weather, one hunted creature, fire, crafting and hunting, meeting the performance budget (matches `production-benchmarks.md` §5.4). **Your playtest and go/no-go.** |
| **4 Expansion** | 10.1, 10.2, 11.2, 11.3 | 4–8 plus a desert-region greybox | Horse riding through both regions; a trading post with working trade; nation content approved by consultant review |

## All 40 sub-workstreams

| ID | Sub-workstream | Phase | Depends on | Module | Contract it exposes |
|---|---|---|---|---|---|
| 1.1 | Project skeleton, folder layout, LFS, Force Text, CI, docs skeleton | 0 | none | Game | Repo conventions, CLAUDE.md, ownership.yml, CI gates ([page](contracts/core.md)) |
| 1.2 | Core kernel and all Phase 1-3 contracts with fakes, Bootstrap scene | 0 | 1.1 | Core | Frontier.Core, Frontier.Contracts, Frontier.Fakes ([page](contracts/core.md)) |
| 1.3 | Player controller (movement, stance, crouch, swim hook, fall damage, modifiers) | 1 | 1.2 | Player | IPlayer, IMovementModifier, PlayerDamaged ([page](contracts/player.md)) |
| 1.4 | First-person camera, Input System action maps, interaction raycast and prompts | 1 | 1.2 | Player | IInteractable, InputActions asset ([page](contracts/player.md)) |
| 1.5 | Debug console, cheat commands, play-mode smoke-test harness | 1 | 1.2 | Core | IDebugCommands, smoke-test script format ([page](contracts/core.md)) |
| 2.1 | Terrain data pipeline (USGS DEM to tiled heightmaps, import tooling) | 1 | 1.1 | Terrain | Tile format, cell grid spec ([page](contracts/world.md)) |
| 2.2 | World streaming (additive cell scenes, Addressables, floating origin, LOD rings) | 2 | 2.1, 1.2 | Terrain | IWorldQuery.IsCellLoaded, CellLoaded/CellUnloaded, ICellContentProvider ([page](contracts/world.md)) |
| 2.3 | Terrain materials and surface types | 2 | 2.1 | Terrain | IWorldQuery.HeightAt/SurfaceAt ([page](contracts/world.md)) |
| 3.1 | River and lake authoring (splines carved into terrain, flow data) | 2 | 2.1, 2.3 | Water | IWaterQuery, river spline data ([page](contracts/water.md)) |
| 3.2 | Water rendering (URP shader water, foam, flow maps) | 3 | 3.1, 5.1 | Water | Visual only ([page](contracts/water.md)) |
| 3.3 | Water gameplay (swimming, fording, drinking, wet clothing, potability) | 3 | 3.1, 1.3, 6.1 | Water | PlayerEnteredWater/PlayerExitedWater ([page](contracts/water.md)) |
| 4.1 | Biome definitions (desert Southwest, PNW sub-biomes; elevation/moisture rules) | 1 | 1.2 | Biomes | BiomeDefinition, IWorldQuery.BiomeAt ([page](contracts/biomes.md)) |
| 4.2 | Procedural placement of trees, grass and rocks per cell | 2 | 4.1, 2.2 | Biomes | ICellContentProvider implementation ([page](contracts/biomes.md)) |
| 4.3 | Harvestable resources (felling, branches, berries, medicinal plants) | 3 | 4.2, 7.1 | Biomes | IHarvestable, HarvestCompleted ([page](contracts/biomes.md)) |
| 4.4 | Wind and foliage interaction | 3 | 4.2, 5.2 | Biomes | Shader global names ([page](contracts/biomes.md)) |
| 5.1 | Time of day, sun/moon, sky and lighting | 1 | 1.2 | Weather | ISkyService, DayStarted, HourPassed ([page](contracts/weather.md)) |
| 5.2 | Weather simulation (regional climate, fronts, temperature, seasons) | 2 | 5.1, 4.1 | Weather | IWeatherService, WeatherState, WeatherFrontArrived ([page](contracts/weather.md)) |
| 5.3 | Weather visuals (rain, snow, fog, clouds, wet surfaces) | 3 | 5.2 | Weather | Visual only ([page](contracts/weather.md)) |
| 6.1 | Core stats (health, hunger, thirst, fatigue; tick rates; thresholds) | 1 | 1.2 | Survival | ISurvivalStats, StatId, StatThresholdCrossed ([page](contracts/survival.md)) |
| 6.2 | Temperature and exposure (weather, wetness, clothing, fire) | 2 | 6.1, 5.2, 7.4 | Survival | IHeatSource, IHeatSourceRegistry, insulation ([page](contracts/survival.md)) |
| 6.3 | Injury, illness and healing | 3 | 6.1, 7.1 | Survival | IConditionService, ConditionDefinition ([page](contracts/survival.md)) |
| 7.1 | Item data and inventory (definitions, stacks, weight, containers) | 1 | 1.2 | Inventory | ItemDefinition, IInventory, ItemAdded, ItemRemoved ([page](contracts/inventory.md)) |
| 7.2 | Crafting (recipes, tools required, time cost) | 2 | 7.1 | Inventory | RecipeDefinition, ICraftingService, ItemCrafted ([page](contracts/inventory.md)) |
| 7.3 | Camps, fire and shelter (placement, fuel, cooking, sleep/time skip) | 3 | 7.2, 6.2, 2.3 | Inventory | IHeatSource impls, CampPlaced, FireLit, FireExtinguished ([page](contracts/inventory.md)) |
| 7.4 | Equipment and clothing (slots, insulation, wetness, wear) | 2 | 7.1 | Inventory | IEquipment, EquipmentSlot ([page](contracts/inventory.md)) |
| 8.1 | Animal AI framework (perception, states, herds, flee/attack) | 2 | 1.2, 2.3 | Wildlife | IAnimalAgent, SpeciesDefinition, INoiseService, IScentService, AnimalSpooked ([page](contracts/wildlife.md)) |
| 8.2 | Species roster and population spawning by biome, time and season | 3 | 8.1, 4.1, 2.2 | Wildlife | ISpawnDirector, spawn tables ([page](contracts/wildlife.md)) |
| 8.3 | Hunting (tracks, blood trails, carcasses, skinning yields) | 3 | 8.1, 9.1, 7.1 | Wildlife | AnimalKilled, carcass IHarvestable ([page](contracts/wildlife.md)) |
| 9.1 | Weapon framework (ballistics, reload states, ammo as items, damage) | 1 | 1.2, 1.4 | Weapons | WeaponDefinition, DamageInfo, IDamageable, ShotFired ([page](contracts/combat.md)) |
| 9.2 | Period firearms content (rifles, revolvers, shotgun; viewmodels) | 2 | 9.1, 7.1 | Weapons | Content only ([page](contracts/combat.md)) |
| 9.3 | Knives, bows, axes and tools | 3 | 9.1, 4.3 | Weapons | Tool item tags for IHarvestable ([page](contracts/combat.md)) |
| 10.1 | Horse locomotion and riding | 4 | 1.3, 1.4, 2.3, 3.1 | Horses | IMount ([page](contracts/horses.md)) |
| 10.2 | Horse care and bonding | 4 | 10.1, 6.1, 7.1, 8.1 | Horses | IMount.Saddlebags, horse ISaveable ([page](contracts/horses.md)) |
| 11.1 | NPC framework (schedules, simple dialogue, interaction, perception) | 3 | 1.2, 1.4, 5.1 | Settlements | INpcAgent, DialogueDefinition ([page](contracts/settlements.md)) |
| 11.2 | Settlements and trading posts (layouts, shops, prices) | 4 | 11.1, 7.1, 2.2 | Settlements | ITradeService, PriceQuote, TradeCompleted ([page](contracts/settlements.md)) |
| 11.3 | Native nations content (with consultants; review gate) | 4 | 11.1, 11.4 | Settlements | Nation/community data assets ([page](contracts/settlements.md)) |
| 11.4 | Factions and reputation | 3 | 1.2 | Settlements | IReputationService, ReputationChanged ([page](contracts/settlements.md)) |
| 12.1 | Audio framework (mixer, ambience zones, footsteps by surface) | 1 | 1.2 | Audio | IAudioService, AudioEventDefinition ([page](contracts/audio.md)) |
| 12.2 | HUD and menus (UI Toolkit) | 2 | 6.1, 7.1, 7.2 | UI | UI only ([page](contracts/ui.md)) |
| 12.3 | Save/load (slots, autosave, schema versioning, migration) | 2 | 1.2 | Save | ISaveService ([page](contracts/save.md)) |

## Notes

- Phase 0 is split across five threads (see [STATUS.md](STATUS.md)); together they deliver 1.1 and 1.2 plus a seed of 1.3.
- Render-pipeline adjustments from [ADR-0002](adr/0002-render-pipeline-urp.md): 3.2 and 5.3 build URP equivalents of HDRP water and volumetric clouds.
- 6.2 depends on 5.2 and 7.4 but can finish against their fakes; the real integration is checked at the Phase 2 gate.
- 11.3 has an extra, non-automated gate: consultant review before merge (see GDD §6.9).
