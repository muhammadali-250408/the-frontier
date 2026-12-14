# Browser MVP: shared contract

Plain HTML/CSS/JS with ES modules and Three.js r187 (vendored in `vendor/`). No build step.
Run: `python3 -m http.server -d web 8000` then open http://localhost:8000.

Every system is a module `src/<area>/<file>.js` that exports `create<Name>(game)` and returns an object with an
optional `update(dt)` (dt = real seconds, clamped to 0.1). `src/main.js` creates them in order and calls `update` in this order:

`input → clock → weather → sky → player → world → wildlife → weapon → survival → interact → hud → render`

Units follow the main project (ADR-0005): metres, seconds, kg, °C, `...01` for 0..1 values. Y is up. One world unit = 1 m.

## The `game` object (all fields owned by the module named)

| Field | Owner file | Shape |
|---|---|---|
| `THREE`, `scene`, `camera`, `renderer` | main.js | Three.js objects. Camera is the player's eye. `camera.far` = 1500. |
| `params` | main.js | URL params: `seed` (int), `time` (start hour), `debug` (bool), `weather` (preset name) |
| `rng` | core/noise.js | `rng()` seeded 0..1; also `makeRng(seed)`, `noise2(x,y)` simplex -1..1, `fbm2(x,y,oct)` |
| `events` | core/events.js | `on(name, fn)`, `off(name, fn)`, `emit(name, payload)` |
| `clock` | core/clock.js | `hours` (0..24 float), `day` (int, from 1), `timeScale` (game s per real s, default 60 => 24 min day), `dtGame` (game seconds this frame), `skipHours(h)`, `isNight` |
| `input` | core/input.js | `down(code)`, `pressed(code)` (this frame), `mouseDown(btn)`, `mousePressed(btn)`, `mouseDX/DY`, `locked`, `wheel` |
| `audio` | core/audio.js | `ctx` (AudioContext, may be suspended until first click), `master` (GainNode), `noiseBuffer` (2 s white noise), `ready` |
| `world` | world/terrain.js | see below |
| `weather` | sky/weather.js | `WeatherState`, see below |
| `sky` | sky/sky.js | `sunDir` (Vector3, normalized), `daylight01`, `moonlight01`, `sunLight` (DirectionalLight), `ambient`, `setShadowCenter(v3)` |
| `player` | player/controller.js | see below |
| `wildlife` | wildlife/wildlife.js | `animals[]`, `hitTest(origin, dir, maxDist)` |
| `weapon` | weapons/rifle.js | `loaded`, `state`, `ammo` summary for HUD |
| `items`, `inventory`, `stats`, `crafting`, `heatSources` | survival/*.js | see below |
| `interact` | core/interact.js | `register(obj)`, `unregister(obj)`, `addProvider(fn)`, `current` |
| `ui` | main.js + ui/hud.js | `menuOpen` (bool: when true, player input and mouse look are ignored), `toast(text, seconds)`, `setPrompt(text)` |

### `world` (world/terrain.js)
- `size` = 1024 (square, centred on origin, x/z in -512..512). `heightAt(x, z)` → ground y. `normalAt(x, z)` → Vector3.
- `waterSurfaceAt(x, z)` → y of water surface or `null` if no water there; `waterDepthAt(x, z)` → metres (0 if dry).
- `collidersNear(x, z, r)` → array of `{x, z, r}` circles (tree trunks, boulders). Player and animals collide with these.
- `randomLandPoint(rng, {minSlopeDeg?, maxSlopeDeg?, minDistFromWater?, maxDistFromWater?, biome?})` → Vector3 on the ground or null.
- `biomeAt(x, z)` → `'forest' | 'meadow' | 'riverbank' | 'river' | 'ridge'`.
- `spawnPoint` → Vector3 where the player starts (on a riverbank meadow, facing the river).
- `update(dt)` animates water.

### `weather` (sky/weather.js): one shared WeatherState
`airTemperatureC`, `windSpeedMs`, `windDirRad` (direction wind blows TOWARD, radians, 0 = +x, measured toward +z), `windVec` (Vector3 unit, y=0),
`cloudCover01`, `precipitation01` (rain intensity), `fog01`, `humidity01`, `preset` (string name), `isRaining` (bool).

### `player` (player/controller.js)
`position` (Vector3 at the FEET), `eyeHeight`, `yaw`, `pitch`, `velocity`, `onGround`, `waterDepthM` (depth of water at feet),
`isSwimming`, `isSprinting`, `isCrouching`, `exertion01` (0 idle, ~0.3 walk, 1 sprint/swim), `noiseRadiusM` (how far animals hear you now),
`speedMultiplier` (survival sets it; default 1), `alive`, `lookDir()` → Vector3, `teleport(x, z)`, `kill(cause)`, `sleeping` (bool; survival sets).
Controls: WASD move, Shift sprint, C crouch, Space jump/swim up, mouse look (pointer lock; click canvas to lock).

### Survival (survival/*.js)
- `items` registry: `items.define({id, name, weightKg, icon?, food?: {kcal, cooked:bool, spoilsHours?}, ...})`, `items.get(id)`.
- `inventory`: `add(id, n=1)` → amount actually added, `remove(id, n=1)` → bool, `count(id)`, `has(id, n)`, `list()`, `totalWeightKg()`.
  Emits `'inventoryChanged'`.
- `stats`: `calories` (kcal reserve, max 3000), `hydration01`, `bodyTempC` (core, 37 normal), `feelsLikeC`, `wetness01`, `fatigue01`,
  `health01`, `bleeding01`; `eat(itemId)`, `drink(liters, quality: 'clean'|'river'|'standing')`, `damage(amount01, cause)`, `heal(amount01)`.
  Each stat has a trend (`trends.hydration01` etc., -1/0/+1) for the HUD arrows. When health hits 0: `player.kill(cause)`.
- `heatSources`: array of `{position: Vector3, radiusM, heatC, lit: bool}` (fires). Anyone may read; fire module writes.
- `crafting`: `recipes[]`, `canCraft(id)`, `craft(id)`.

### Wildlife (wildlife/wildlife.js)
- `animals[]`: each `{species, position, alive, object3d}`.
- `hitTest(origin, dir, maxDist)` → `{distance, point, animal, applyHit(damage01, kind)}` or `null` (sphere tests against each living animal's body).
- Reads `player.noiseRadiusM`, `weather.windVec` (scent downwind), `clock.isNight`, `heatSources` (wolves keep away from lit fires).
- Wolves damage the player with `stats.damage(x, 'wolf')`. Kills leave a carcass registered with `interact` (butcher needs `knife`).

### Interaction (core/interact.js)
- `register({position: Vector3, radius=1, label: () => string, onUse: () => void, enabled?: () => bool})`. The player targets the closest
  registered thing within 3 m in front of the camera (dot > 0.85 from the eye). Key **E** uses it; label is shown as `E  <label>`.
- `addProvider(fn)`: `fn()` returns a candidate `{label, onUse, distance}` or null; used for "Drink from river" when looking at water.

### Events (names and payloads)
| Event | Payload | Emitted by |
|---|---|---|
| `shot` | `{position, dir, loudnessM: 900}` | weapon |
| `animalKilled` | `{species, position}` | wildlife |
| `inventoryChanged` | `{}` | inventory |
| `fireLit` / `fireOut` | `{position}` | survival/fire |
| `playerDamaged` | `{amount01, cause}` | stats |
| `playerDied` | `{cause}` | player |
| `slept` | `{hours}` | survival |
| `toast` | `{text, seconds}` | anyone (ui.toast does this) |

### DOM (index.html; HUD owner fills)
`#game` canvas container, `#hud` overlay (`pointer-events:none`), `#title` start screen, `#death` screen, `#crosshair`, `#prompt`, `#toasts`, `#panel` (inventory/crafting, `I` or Tab toggles).

### Keys
WASD, Shift, C, Space, mouse look; **LMB** fire, **RMB** aim (hold), **R** reload; **E** interact; **I / Tab** inventory and crafting;
**F** build/place campfire (when crafted); **Z** sleep (only near a lit fire or in shelter); **M** map/compass; **Esc** release mouse.

### Testing hooks
`window.game` is set after start. `?debug=1` shows an FPS/position line and lets `game.debug` helpers be used.
`game.start()` starts without the title screen click (for headless tests).

### Period rules (c. 1851)
Muzzle-loading percussion rifle only (no cartridges, no lever action). No tumbleweed, barbed wire, railroads.
PNW species: Douglas fir, western red cedar, western hemlock, red alder, bigleaf maple, sword fern, salal, salmonberry, camas meadows;
black-tailed deer, snowshoe hare, grey wolf, Roosevelt elk, black bear. No Native characters in this MVP (that content is consultant-gated).
