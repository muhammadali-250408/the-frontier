# Contract pages

One page per provided area. Each page states the interfaces, units, events, rates, threading, performance budget and what the fake does. The C# in `Assets/Frontier/Contracts/` is the source of truth; these pages explain it. Change process: [ARCHITECTURE.md §6](../ARCHITECTURE.md#6-how-a-contract-changes).

| Page | Area | Provider workstreams |
|---|---|---|
| [core](core.md) | Core services | 1.2 (integrator), 1.5 (debug console) |
| [data](data.md) | Content definitions (ScriptableObject data) | 1.2 (integrator) |
| [player](player.md) | Player, camera and interaction | 1.3, 1.4 (Phase 0 seed: thread 0.D) |
| [world](world.md) | Terrain, cells and world queries | 2.1, 2.2, 2.3 |
| [water](water.md) | Rivers and water | 3.1, 3.2, 3.3 |
| [biomes](biomes.md) | Biomes, foliage and harvesting | 4.1, 4.2, 4.3, 4.4 |
| [weather](weather.md) | Time of day, sky and weather | 5.1, 5.2, 5.3 (Phase 0 contracts: integrator) |
| [survival](survival.md) | Survival stats, temperature and conditions | 6.1, 6.2, 6.3 |
| [items](items.md) | Items, inventory, crafting and spoilage (detailed page from 0.J) | 7.1, 7.2 |
| [inventory](inventory.md) | Items, crafting, camps and clothing | 7.1, 7.2, 7.3, 7.4 |
| [combat](combat.md) | Weapons, damage and harvest tools | 9.1, 9.2, 9.3 |
| [perception](perception.md) | Noise and scent | 8.1 (shared by player, weapons, wildlife, NPCs) |
| [wildlife](wildlife.md) | Animals, spawning and hunting | 8.1, 8.2, 8.3 |
| [horses](horses.md) | Horses | 10.1, 10.2 |
| [settlements](settlements.md) | NPCs, settlements, trade and reputation | 11.1, 11.2, 11.3, 11.4 |
| [audio](audio.md) | Audio | 12.1 |
| [ui](ui.md) | HUD and menus | 12.2 |
| [save](save.md) | Save and load | 12.3 |
