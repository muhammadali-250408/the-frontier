# The Frontier: Game Design Document

*Owner: muhammadali (product owner). Maintained with the integrator. Last updated: 2026-12-12.*

This is the tie-breaker for design questions. If code, a contract page or an agent's idea disagrees with this file, this file wins until it is changed. Propose changes in a PR that touches only this file and explains why; the product owner approves.

The full research behind every section is in [`docs/research/`](research/README.md). This document summarises it and turns it into decisions.

---

## 1. One-line pitch

A realistic, first-person, open-world survival game set on the American frontier around the mid-1800s, across two hand-shaped regions: the **desert Southwest** and the **Pacific Northwest**. The land itself is the antagonist. Settlement is thin: Native nations, Hispano villages, a few trading posts and transient settler and wagon-train camps.

## 2. Open decisions (product owner)

| Decision | Status | Default the team builds against | Notes |
|---|---|---|---|
| **Setting year** | **Open** ([ADR-0006](adr/0006-setting-year.md)) | **c. 1851** | Research recommends 1849–1853: peak trail traffic, no railroad, telegraph or barbed wire, full predator set, muzzle-loading weapons. Alternative 1866–1868 adds lever-action rifles and a more crowded world. The year changes weapons, wildlife, Native nations' situation and props, so it should be locked before Phase 2 content. |
| Render pipeline | Decided: URP ([ADR-0002](adr/0002-render-pipeline-urp.md)) | URP | Development laptop has no dedicated GPU. |
| Engine version | Decided: Unity 6.3 LTS, 6000.3.28f1 ([ADR-0001](adr/0001-unity-version.md)) | Pinned in `ProjectSettings/ProjectVersion.txt` | |
| First region | Decided by plan | Pacific Northwest river valley | Vertical slice is ~1 km² of PNW valley. Desert region is greyboxed in Phase 4. |
| Difficulty model | Proposed | Sliders for need rates, wear and death penalty | See §6.7. |

## 3. Pillars

1. **The land is the antagonist.** Cold, wet, heat, thirst, rivers, altitude, predators and disease are the threats. Gunfights are rare and costly. (Research: survival §1, history §0.)
2. **Survival creates decisions, not chores.** Needs exist to force trade-offs about time, route and risk. Meters that just drain and need topping up are a bug. (Survival §1–2.)
3. **Grounded in the real 1850s.** One locked year, one allowed-tech list, period-correct plants, animals, tools and weapons. Disease, accidents, water and weather kill people; this is the threat model. (History §0–1, forests §2, wildlife §1.)
4. **A living, reactive land.** One shared weather state and one game clock drive sky, light, wind, foliage, audio, animals and the body. Wind, light, weather and wildlife reactions are the main "content". (Weather §1, production §3.2.)
5. **Respect for the people who lived there.** No generic "the tribe", no "hostile Indians" loop, no sacred material as content, Native collaborators paid and involved from concept. (Nations TL;DR.)
6. **Information in the body and the world first, HUD second.** Breath, shivering, limping, visible wounds, animal behaviour. Minimal HUD with trend arrows. (Survival §1.4.)

## 4. Scope

### In scope

- First-person, single-player, PC (Windows) first.
- Two compact, hand-directed regions built from real USGS elevation data, re-eroded and art-directed: Pacific Northwest first, desert Southwest second. Target 4–16 km² each for the first release (production §1), larger later only if density holds.
- Survival: hunger/nutrition, thirst and water quality, body temperature and wetness, fatigue, injury and illness.
- Crafting, camps, fire, shelter, cooking, food preservation.
- Hunting with an ecosystem-style wildlife simulation (needs, senses, herds).
- Period weapons appropriate to the locked year (for c. 1851: muzzle-loading rifles and shotguns, percussion revolvers, early Sharps; knives, bows, axes).
- Horses (Phase 4): riding, care, bonding, saddlebags.
- Thin settlement layer: trading posts, Hispano placitas, mission sites, wagon-train camps, a few mill or mining camps. Trade and reputation.
- Native nations as specific, named peoples, written with consultants (Phase 4, gated by review).

### Out of scope (for now)

- Multiplayer.
- Consoles and mobile.
- Dense towns, railroads, large-scale combat, a "shoot the bandits" loop.
- A continuous continent-sized map. RDR2-scale breadth is not a target (production §2).
- Sacred ceremonies, burial sites or katsinam as gameplay, loot or photo-mode subjects.

## 5. Core loop

**Moment to moment:** read the land and the sky → move with care (terrain, water, weather, noise) → gather, hunt or trade → manage body and kit.

**Day to day:** find water and food → reach shelter or make camp before dark or weather → fire, cook, dry out, sleep → plan tomorrow's route.

**Season to season:** shift from *finding* food to *preserving and supplying* it (smoking, salting, jerky, pemmican), prepare for winter in the Northwest or summer heat and monsoon in the desert, build relationships with traders and communities. This keeps survival relevant past 50 hours instead of being solved by a stockpile (survival §1.6).

## 6. Systems summary

Each system's details belong in its contract page under [`docs/contracts/`](contracts/) and its module `CLAUDE.md`. This section only fixes the design intent.

### 6.1 Time, sky and weather
- One game clock (`IGameClock`) is the only source of time. One weather state (`WeatherState`) drives every system that cares about weather.
- Desert: heat, light, dust, sudden violence (monsoon storms, haboobs, flash floods, 15 °C+ day-night swings). Northwest: wet, grey, cold, slow danger (marine fog, weeks of rain, deep mountain snow, atmospheric-river floods). (Weather §1.3.)
- Nights are genuinely dark: pristine skies, moon and fire as the only light.

### 6.2 Survival stats
- **Hunger:** slow calorie reserve that holds at full after a good meal, plus benefit slots for varied, well-cooked food. Starvation is slow and telegraphed over days. Simple macros (lean meat, fat, starch/berries); "rabbit starvation" and scurvy as slow, diagnosable conditions.
- **Thirst:** drains faster than hunger and scales with heat and exertion. Water quality matters: standing and alkali water cause illness, boiling fixes it.
- **Temperature:** feels-like temperature from air temperature, wind chill, wetness, sun, shelter, fire and clothing.
- **Fatigue, injury, illness:** visible, inspectable wounds; bleeding, fractures, infection; dysentery and cholera-like illness from bad water and food.
- Always show trend direction, never just a number.

### 6.3 Water
- Rivers are gameplay: fording and drowning risk, wetness, cold, potability, navigation. River crossings were a major killer on the trails (rivers §1).
- In the desert, finding water (springs, seeps, tinajas, washes) is the core loop.

### 6.4 Wildlife and hunting
- An ecosystem, not a spawn table: needs, senses (sight, hearing, scent on the wind), home ranges, herd roles, animal level of detail.
- For c. 1851: grizzlies and wolves present in both regions; no bison herds in either region; beaver scarce in the interior; condors over the Columbia (wildlife §1).
- Tracks, blood trails, carcasses and skinning yields. Repeated actions get fast after the first few times.

### 6.5 Weapons
- Slow reloads, misfires, powder that must stay dry, lead to cast. These are survival mechanics, not friction to remove.
- Every weapon is checked against the allowed-tech list for the locked year.

### 6.6 Crafting, camps and fire
- Building is tactile and in the world, not menu-only. Short animations over progress bars.
- Fire is the centre of the night: heat, light, cooking, drying, safety.

### 6.7 Difficulty
- Ship sliders for need rates, wear and death penalty (survival §1.7).

### 6.8 Horses (Phase 4)
- The second protagonist: procedural gaits, terrain awareness, fear, bonding through use, needs water and grazing.

### 6.9 People and settlements
- Southwest: Hispano/Mexican, adobe, irrigation ditches, Spanish as the shared language. Northwest: HBC fur-trade territory turning into American farm country, logs and split planks (history §0.4).
- Native nations are specific peoples (for example Diné, the Apache (Ndé) peoples, the Pueblo nations and the O'odham in the Southwest; Coast Salish peoples, Chinookan peoples, Nez Perce (Nimiipuu) and the Columbia Plateau peoples in the Northwest), each with its own settlements, economy and 1850s situation. Content in this area merges only after consultant review (see [`docs/research/README.md`](research/README.md) and the nations research).

## 7. Look and feel

- Realism through **lighting, atmosphere and ground contact** (mud, snow, footprints), not polygon counts (production §3.1).
- Art reference: Albert Bierstadt (golden haze for the PNW), Frank Tenney Johnson and Charles M. Russell; ochre and blue hour for the desert. Enforce a unified palette rather than dropping in raw scans (production §3.2).
- Period-correct vegetation: no tumbleweed, cheatgrass, tamarisk or Himalayan blackberry. Grassier, more open, fire-shaped landscapes (forests §2).
- On URP and a laptop-class GPU, favour strong art direction, fog, light and wind over expensive rendering features (see [ADR-0002](adr/0002-render-pipeline-urp.md)).

## 8. Milestones

| Phase | Goal | Exit gate |
|---|---|---|
| 0 Foundation | Project skeleton, contracts with fakes, CI, docs | CI green; every Phase 1–3 contract compiles with a fake; `Bootstrap` runs with all fakes; ADRs written; product owner can clone and open it |
| 1 Core systems | Walk a flat test terrain in first person with day/night, stats ticking, inventory and a firing rifle | Smoke test passes; **product owner playtest** |
| 2 World and simulation | Real terrain streams in; rivers carved; forest placed; weather affects body temperature; one animal flees from noise; craft, save and reload | **Product owner playtest** |
| 3 Vertical slice | 1 km² PNW river valley at target quality with day/night, weather, one hunted creature, fire, crafting and hunting, within the performance budget | **Product owner playtest and go/no-go** |
| 4 Expansion | Horses, a trading post, nation content (consultant-approved), desert greybox | Product owner playtest; consultant sign-off |

The full breakdown into ~40 sub-workstreams is in [`DEPENDENCIES.md`](DEPENDENCIES.md) and [`STATUS.md`](STATUS.md).

## 9. Allowed-tech list

To be written once the setting year is locked ([ADR-0006](adr/0006-setting-year.md)). Every prop, weapon and dialogue line is checked against it. Until then, build against c. 1851 using `historical-accuracy-frontier.md` §1 as the reference.
