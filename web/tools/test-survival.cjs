// Headless test of survival + HUD: stats tick, gather via interact, craft, place and light a fire, cook, boil, drink, sleep, damage, death.
// Usage: NODE_PATH=$(npm root -g) node web/tools/test-survival.cjs [url] [outDir]
//   --isolated  replace world/sky/weather/wildlife/rifle with tiny stubs (fast, low memory) to test survival+HUD alone.
// Software GL is slow, so the test steps the game systems synchronously in-page (__step) and only renders for screenshots.
const { chromium } = require('playwright');
const STUBS = {
  '**/src/world/terrain.js': "export async function createWorld(game) {\n  const { THREE, scene } = game;\n  const size = 1024;\n  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(size, size).rotateX(-Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0x4a6b35 }));\n  mesh.receiveShadow = true; scene.add(mesh);\n  const water = new THREE.Mesh(new THREE.PlaneGeometry(size, 12).rotateX(-Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0x2a4a5a }));\n  water.position.y = 0.5; scene.add(water);\n  const up = new THREE.Vector3(0, 1, 0);\n  return {\n    size, spawnPoint: new THREE.Vector3(0, 0, 20), spawnYaw: 0,\n    heightAt: () => 0, normalAt: () => up,\n    waterSurfaceAt: (x, z) => Math.abs(z) < 6 ? 0.5 : null,\n    waterDepthAt: (x, z) => Math.abs(z) < 6 ? 0.5 : 0,\n    collidersNear: () => [],\n    randomLandPoint: (rng) => new THREE.Vector3((rng() - 0.5) * 400, 0, 8 + rng() * 200),\n    biomeAt: (x, z) => Math.abs(z) < 6 ? 'river' : Math.abs(z) < 12 ? 'riverbank' : x > 0 ? 'forest' : 'meadow',\n    update() {},\n  };\n}\n",
  '**/src/sky/sky.js': "export async function createSky(game) {\n  const { THREE, scene } = game;\n  scene.background = new THREE.Color(0x9cc0e0);\n  scene.fog = new THREE.Fog(0x9cc0e0, 50, 900);\n  const sunLight = new THREE.DirectionalLight(0xffffff, 2.5); sunLight.position.set(100, 200, 50); scene.add(sunLight);\n  const ambient = new THREE.HemisphereLight(0xbfd8ff, 0x405030, 1); scene.add(ambient);\n  const sky = { sunDir: sunLight.position.clone().normalize(), daylight01: 1, moonlight01: 0, sunLight, ambient, setShadowCenter() {},\n    update() { const h = game.clock.hours; const d = Math.max(0, Math.min(1, (Math.sin((h - 6) / 12 * Math.PI)) * 2)); sky.daylight01 = d;\n      sunLight.intensity = 2.5 * d; ambient.intensity = 0.05 + 0.95 * d; scene.background.setRGB(0.61 * d + 0.02, 0.75 * d + 0.03, 0.88 * d + 0.06); scene.fog.color.copy(scene.background); } };\n  return sky;\n}\n",
  '**/src/sky/weather.js': "export async function createWeather(game) {\n  const { THREE } = game;\n  return { airTemperatureC: 9, windSpeedMs: 3, windDirRad: 0, windVec: new THREE.Vector3(1, 0, 0), cloudCover01: 0.3,\n    precipitation01: 0, fog01: 0.1, humidity01: 0.7, preset: 'clear', isRaining: false, update() {} };\n}\n",
  '**/src/wildlife/wildlife.js': 'export async function createWildlife() { return { animals: [], hitTest: () => null, update() {} }; }',
  '**/src/weapons/rifle.js': "export async function createRifle() { return { loaded: true, state: 'ready', ammo: { balls: 0, powderShots: 0, caps: 0 }, update() {} }; }",
};
(async () => {
  const args = process.argv.slice(2).filter((a) => !a.startsWith('--'));
  const isolated = process.argv.includes('--isolated');
  const url = args[0] || 'http://localhost:8765/?seed=1851';
  const out = args[1] || '/tmp/survival';
  require('fs').mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: 1024, height: 576 } });
  if (isolated) for (const k in STUBS) await p.route(k, (r) => r.fulfill({ contentType: 'text/javascript', body: STUBS[k] }));
  const errs = [];
  p.on('console', (m) => { if (m.type() === 'error') errs.push('console: ' + m.text()); });
  p.on('pageerror', (e) => errs.push('pageerror: ' + e.message));
  p.on('crash', () => console.log('RENDERER CRASHED (out of memory?)'));
  let fails = 0;
  const check = (name, ok, info = '') => { console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${info ? '  ' + info : ''}`); if (!ok) fails++; };
  const E = (fn, arg) => p.evaluate(fn, arg);
  const shot = async (name) => { await E(() => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)))); await p.screenshot({ path: `${out}/${name}.png`, timeout: 240000 }); };

  await p.goto(url);
  await p.waitForFunction(() => window.game && !document.getElementById('start-btn').disabled, null, { timeout: 120000 });
  await E(() => {
    game.start();
    window.__step = (n = 1, dt = 0.1) => {
      for (let i = 0; i < n; i++) {
        for (const s of [game.clock, game.weather, game.sky, game.player, game.world, game.wildlife, game.weapon, game.survival, game.interact, game.hud]) s?.update?.(dt);
        game.input.endFrame();
      }
    };
    window.__press = (code) => { game.input.simulateKey(code, true); __step(1); game.input.simulateKey(code, false); __step(1); };
    window.__label = () => document.getElementById('prompt').textContent;
    __step(5);
  });

  const kit = await E(() => ['knife', 'flint_steel', 'tin_cup', 'wool_blanket', 'canteen', 'hardtack', 'lead_ball', 'powder_shot', 'percussion_cap'].map((id) => game.inventory.count(id)));
  check('starting kit', kit.join() === '1,1,1,1,1,2,12,12,15', kit.join());

  // Stats tick over 3 game hours (timeScale 360 => 36 game s per 0.1 s step)
  const st = await E(() => {
    const s0 = { c: game.stats.calories, h: game.stats.hydration01, f: game.stats.fatigue01 };
    game.clock.timeScale = 360; __step(300); game.clock.timeScale = 60;
    const s = game.stats;
    return { s0, c: s.calories, h: s.hydration01, f: s.fatigue01, t: s.bodyTempC, feels: s.feelsLikeC, eff: s.effectiveC, hrs: game.clock.label() };
  });
  check('stats tick', st.c < st.s0.c && st.h < st.s0.h && st.f > st.s0.f, JSON.stringify(st));
  await shot('hud');

  // Gather one stick through the real interact path (look at it, press E)
  const g = await E(() => {
    const pp = game.player.position;
    const pu = game.survival.state.gather.pickups.filter((q) => q.key === 'stick' && q.available)
      .sort((a, b) => a.obj.position.distanceTo(pp) - b.obj.position.distanceTo(pp))[0];
    const t = pu.obj.position;
    game.player.teleport(t.x + 1.2, t.z); game.player.yaw = Math.PI / 2; game.player.pitch = -0.9; // face -x, look down
    __step(12);
    const label = __label();
    __press('KeyE');
    return { label, n: game.inventory.count('stick'), dist: Math.hypot(t.x, t.z) };
  });
  check('gather via interact', g.n === 1, JSON.stringify(g));
  await shot('gather');

  // Gather the rest directly
  const inv = await E(() => {
    const need = { stick: 12, tinder: 3, bark: 6, bush: 1, camas: 1 };
    for (const pu of game.survival.state.gather.pickups) if (need[pu.key] > 0 && pu.available) { pu.obj.onUse(); need[pu.key]--; }
    return { stick: game.inventory.count('stick'), tinder: game.inventory.count('tinder'), bark: game.inventory.count('cedar_bark'), berries: game.inventory.count('berries'), camas: game.inventory.count('camas_bulb') };
  });
  check('gathered materials', inv.stick >= 9 && inv.tinder >= 2 && inv.bark >= 4 && inv.berries >= 1 && inv.camas >= 1, JSON.stringify(inv));

  // Panel + crafting via real clicks
  check('panel opens', await E(() => { __press('KeyI'); game.inventory.add('raw_venison', 2); __step(2); return game.ui.menuOpen && !document.getElementById('panel').classList.contains('hidden'); }));
  await shot('panel');
  await p.click('#panel button[data-act="craft"][data-id="campfire_kit"]');
  await p.click('#panel button[data-act="craft"][data-id="bandage"]');
  check('crafted campfire + bandage', await E(() => game.inventory.has('campfire_kit') && game.inventory.has('bandage')));
  await shot('panel-crafted');
  check('panel closes', await E(() => { __press('KeyI'); return !game.ui.menuOpen; }));

  // Place and light the fire, evening
  check('fire placed', await E(() => { game.clock.hours = 18.6; game.player.pitch = -0.5; __step(2); __press('KeyF'); return game.heatSources.length === 1 && !game.inventory.has('campfire_kit'); }));
  const lit = await E(() => {
    const f = game.heatSources[0];
    for (let i = 0; i < 5 && !f.lit; i++) { f.interact.idx = 0; f.interact.onUse(); __step(30); }
    return f.lit;
  });
  check('fire lit', lit);
  const warm = await E(() => { __step(5); return { heat: game.survival.state.fireHeatC, feels: game.stats.feelsLikeC, actions: game.heatSources[0].interact.refresh().map((a) => a.label) }; });
  check('fire warms player', warm.heat > 5, JSON.stringify(warm));

  // Cook, boil, add wood; let game time pass
  const cooked = await E(() => {
    game.survival.state.canteenQuality = 'river';
    const f = game.heatSources[0];
    f.interact.refresh().find((a) => /^Cook venison/.test(a.label)).run();
    f.interact.refresh().find((a) => /^Cook camas/.test(a.label))?.run();
    f.interact.refresh().find((a) => /^Boil/.test(a.label)).run();
    f.interact.refresh().find((a) => /^Add wood/.test(a.label)).run();
    game.clock.timeScale = 120; __step(150); game.clock.timeScale = 60; // 30 game min
    return { venison: game.inventory.count('cooked_venison'), camas: game.inventory.count('baked_camas'), canteen: game.survival.canteenQuality, fuel: f.fuelH };
  });
  check('cooked + boiled', cooked.venison >= 1 && cooked.canteen === 'clean', JSON.stringify(cooked));
  check('eat', await E(() => { game.stats.calories = 1500; return game.stats.eat('cooked_venison') && game.stats.calories > 2000; }));
  check('drink canteen', await E(() => { game.stats.hydration01 = 0.5; return game.survival.drinkCanteen() && game.stats.hydration01 > 0.55; }));

  // Drink from water you look down at
  const drink = await E(() => {
    const w = game.world, pp = game.player.position;
    for (let r = 2; r < 400; r += 2) for (let a = 0; a < 6.28; a += 0.1) {
      const x = pp.x + Math.cos(a) * r, z = pp.z + Math.sin(a) * r;
      if (w.waterSurfaceAt(x, z) != null) continue;
      const x2 = x + Math.cos(a) * 1.4, z2 = z + Math.sin(a) * 1.4;
      if (w.waterSurfaceAt(x2, z2) == null) continue;
      game.player.teleport(x, z);
      game.player.yaw = Math.atan2(-Math.cos(a), -Math.sin(a)); game.player.pitch = -0.9;
      game.stats.hydration01 = 0.5;
      __step(4);
      const label = __label();
      __press('KeyE');
      return { label, h: game.stats.hydration01 };
    }
    return null;
  });
  check('drink from river', drink && /Drink/.test(drink.label) && drink.h > 0.55, JSON.stringify(drink));
  await shot('drink');

  // Back to the fire at night, sleep
  await E(() => {
    const f = game.heatSources[0];
    game.player.teleport(f.position.x + 1.7, f.position.z + 1.7); game.player.yaw = Math.atan2(1, 1); game.player.pitch = -0.3;
    game.clock.hours = 23.2; game.stats.fatigue01 = 0.7; f.fuelH = 4.5; __step(3);
  });
  await shot('night-fire');
  const sl = await E(() => {
    window.__slept = null; game.events.on('slept', (e) => { window.__slept = e; });
    game.survival.sleepState.fastSeconds = 1;
    __press('KeyZ');
    let i = 0; while (!window.__slept && i++ < 400) __step(1);
    const mid = { fade: game.survival.state.sleepFade01, sleeping: game.player.sleeping };
    __step(20);
    return { e: window.__slept, h: game.clock.hours, f: game.stats.fatigue01, alive: game.player.alive, mid, awake: !game.player.sleeping, fireFuel: game.heatSources[0].fuelH, t: game.stats.bodyTempC };
  });
  check('sleep until morning', sl.e && sl.h > 6.5 && sl.h < 7.6 && sl.f < 0.2 && sl.awake, JSON.stringify(sl));
  await E(() => { game.player.sleeping = true; game.survival.state.sleepFade01 = 1; game.hud.update(0.1); });
  await shot('sleeping');
  await E(() => { game.player.sleeping = false; game.survival.state.sleepFade01 = 0; __step(3); });
  await shot('morning');

  // Damage + bleeding + bandage
  await E(() => { game.stats.damage(0.25, 'wolf'); game.hud.update(0.02); });
  await shot('damage');
  check('bleeding + bandage', await E(() => game.stats.bleeding01 > 0 && game.stats.bandage() && game.stats.bleeding01 === 0));

  // Cold: wet at night away from the fire
  const cold = await E(() => {
    game.heatSources[0].fuelH = 0.001; game.player.teleport(game.player.position.x + 30, game.player.position.z);
    game.stats.wetness01 = 1; game.stats.bodyTempC = 35.6; game.clock.hours = 2; game.stats.fatigue01 = 0.9; game.stats.health01 = 0.3;
    __step(10);
    return { feels: game.stats.feelsLikeC, eff: game.stats.effectiveC, shiver: game.stats.shiver01, trend: game.stats.trends.bodyTempC, speed: game.player.speedMultiplier };
  });
  check('cold model', cold.feels < 5 && cold.shiver > 0 && cold.speed < 1, JSON.stringify(cold));
  await shot('cold');

  // Death by dehydration
  const cause = await E(() => {
    Object.assign(game.stats, { bodyTempC: 37, wetness01: 0, hydration01: 0, health01: 0.02, fatigue01: 0.2 });
    game.clock.timeScale = 3600; let i = 0; while (game.player.alive && i++ < 200) __step(1);
    game.clock.timeScale = 60; return game.player.deathCause;
  });
  check('death cause', cause === 'dehydration', cause);

  console.log(errs.length ? 'ERRORS:\n' + errs.slice(0, 20).join('\n') : 'no console errors');
  if (errs.length) fails++;
  console.log(fails ? `${fails} FAILED` : 'ALL PASS');
  await b.close();
  process.exit(fails ? 1 : 0);
})();
