// Headless test for wildlife + rifle. Usage: NODE_PATH=$(npm root -g) node web/tools/test-wildlife.cjs [baseUrl] [outDir]
const { chromium } = require('playwright');
const fs = require('fs');
(async () => {
  const base = process.argv[2] || 'http://localhost:8765/';
  const out = process.argv[3] || '/tmp/wildlife';
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: 720, height: 405 } });
  const errs = [];
  p.on('console', (m) => { if (m.type() === 'error') errs.push('console: ' + m.text()); });
  p.on('pageerror', (e) => errs.push('pageerror: ' + e.message));
  p.on('crash', () => console.log('PAGE CRASHED'));
  if (process.env.VERBOSE) p.on('console', (m) => console.log('  [console]', m.type(), m.text().slice(0, 200)));
  const on = (k) => !process.env.ONLY || process.env.ONLY.split(',').includes(k);
  const results = [];
  const check = (name, ok, info = '') => { results.push({ name, ok }); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name} ${info}`); };
  const shot = (name) => p.screenshot({ path: `${out}/${name}.png`, timeout: 180000 });
  const wait = (ms) => p.evaluate((sec) => { if (window.__t) window.__t.step(sec); }, ms / 1000).then(() => p.waitForTimeout(50));
  // Advance until a predicate holds (game time is slow under software rendering).
  // Steps the simulation (in-page) until the predicate holds; timeout is in game-ms of simulated time.
  const until = (fn, arg, timeout = 60000) => p.evaluate(([src, max]) => __t.stepUntil(new Function('return (' + src + ')()'), max), [fn.toString(), timeout / 1000]);

  await p.goto(base + '?debug=1&time=10&seed=1851&quality=low');
  await p.waitForFunction(() => window.game && !document.getElementById('start-btn').disabled, null, { timeout: 90000 });
  await p.evaluate(() => { game.start(); game.weather.windSpeedMs = 0; });
  await wait(1500);
  const counts = await p.evaluate(() => game.debug.wildlifeCounts());
  check('population spawned', counts.deer >= 4 && counts.wolf === 3 && counts.hare >= 4, JSON.stringify(counts));

  // Helper in page: find a dry direction and place things relative to the player
  await p.evaluate(() => {
    window.__t = {
      dryYaw(dist) {
        const pp = game.player.position;
        for (let k = 0; k < 32; k++) {
          const yaw = k / 32 * Math.PI * 2;
          let ok = true;
          const y0 = game.world.heightAt(pp.x, pp.z), y1 = game.world.heightAt(pp.x - Math.sin(yaw) * dist, pp.z - Math.cos(yaw) * dist);
          for (let d = 2; d <= dist + 4; d += 2) {
            const x = pp.x - Math.sin(yaw) * d, z = pp.z - Math.cos(yaw) * d;
            if (d <= dist && game.world.heightAt(x, z) > y0 + (y1 - y0) * d / dist + 0.6) { ok = false; break; }
            if (game.world.collidersNear && game.world.collidersNear(x, z, 1.2).length) { ok = false; break; }
            if ((game.world.waterDepthAt(x, z) || 0) > 0.05) { ok = false; break; }
            if (game.world.normalAt && game.world.normalAt(x, z).y < 0.85) { ok = false; break; }
          }
          if (ok) return yaw;
        }
        return 0;
      },
      ahead(yaw, d, side = 0) { const pp = game.player.position; return { x: pp.x - Math.sin(yaw) * d + Math.cos(yaw) * side, z: pp.z - Math.cos(yaw) * d - Math.sin(yaw) * side }; },
      aimAt(pos, dy) {
        const pl = game.player, e = game.camera.position.y;
        const dx = pos.x - pl.position.x, dz = pos.z - pl.position.z;
        pl.yaw = Math.atan2(-dx, -dz); pl.pitch = Math.atan2(pos.y + dy - e, Math.hypot(dx, dz));
      },
      // Run the simulation forward without waiting for (slow, software-rendered) frames.
      step(seconds, dt = 0.1) {
        for (let t = 0; t < seconds; t += dt) {
          game.clock.update(dt); game.player.update(dt); game.wildlife.update(dt); game.weapon.update(dt); game.interact?.update?.(dt);
          game.input.endFrame();
        }
      },
      stepUntil(fn, max) { for (let t = 0; t < max; t += 0.1) { this.step(0.1); if (fn()) return true; } return false; },
      clearAnimalsNear(r) { for (const a of [...game.wildlife.animals]) if (a.position.distanceTo(game.player.position) < r) game.wildlife._removeAnimal(a); },
    };
  });

  if (on('vm')) {
  // --- View model idle and aiming ---
  await p.evaluate(() => { const y = __t.dryYaw(60); game.player.yaw = y; game.player.pitch = -0.05; __t.clearAnimalsNear(120); });
  await wait(1200);
  await shot('vm_idle');
  await p.evaluate(() => { game.weapon.aimOverride = true; });
  await wait(1500);
  await shot('vm_aim');
  const fov = await p.evaluate(() => game.camera.fov);
  check('aiming zooms FOV', fov < 50, `fov=${fov.toFixed(1)}`);

  }
  if (on('hunt')) {
  // --- Shoot a deer at 40 m ---
  const shotRes = await p.evaluate(async () => {
    __t.clearAnimalsNear(150);
    game.player.isCrouching = true;
    const yaw = __t.dryYaw(45); game.player.yaw = yaw;
    const at = __t.ahead(yaw, 40);
    const deer = game.debug.spawnAnimal('deer', at.x, at.z, { heading: yaw + Math.PI / 2 });
    deer.stateT = 60;
    window.__deer = deer;
    let killed = false; game.events.on('animalKilled', (e) => { if (e.species === 'deer') killed = true; window.__killed = killed; });
    game.weapon.aimOverride = true; __t.step(1.0); __t.aimAt(deer.position, 1.0); __t.step(0.1); __t.aimAt(deer.position, 1.0); __t.step(0.1);
    game.weapon.misfireChanceOverride = 0;
    const dbg = { deer: deer.position.toArray().map((v) => +v.toFixed(1)), st: deer.state, cam: game.camera.position.toArray().map((v) => +v.toFixed(1)), dir: game.camera.getWorldDirection(new game.THREE.Vector3()).toArray().map((v) => +v.toFixed(3)) };
    const r = game.weapon.fire(); r.dbg = dbg;
    return { r, alive: deer.alive, state: game.weapon.state, deerState: deer.state };
  });
  check('rifle fires and kills deer at 40 m', shotRes.r.fired && shotRes.r.killed && !shotRes.alive, JSON.stringify(shotRes));
  check('weapon empty after shot', shotRes.state === 'empty');
  await wait(400);
  await shot('smoke');
  await wait(1500);
  await shot('smoke_later');
  check('animalKilled emitted', await p.evaluate(() => !!window.__killed));

  // --- Butcher ---
  const hasCarcass = await until(() => window.__deer && window.__deer.carcass, null, 20000);
  check('carcass registered', hasCarcass);
  if (hasCarcass) {
  await p.evaluate(() => {
    const c = window.__deer.carcass;
    game.player.isCrouching = false;
    const dx = c.position.x - game.player.position.x, dz = c.position.z - game.player.position.z, d = Math.hypot(dx, dz);
    game.player.teleport(c.position.x - dx / d * 1.6, c.position.z - dz / d * 1.6);
    game.weapon.aimOverride = null;
  });
  await wait(600);
  await p.evaluate(() => __t.aimAt(window.__deer.carcass.position, -1.2));
  await wait(600);
  await shot('carcass');
  const noKnife = await p.evaluate(() => { game.inventory.remove('knife', game.inventory.count('knife')); window.__deer.carcass.onUse(); return window.__deer.carcass.butchering; });
  check('butcher needs a knife', noKnife === false);
  await p.evaluate(() => { game.inventory.add('knife', 1); const v = game.inventory.count('raw_venison'), h = game.inventory.count('deer_hide'); window.__before = { v, h }; window.__deer.carcass.onUse(); });
  const butchered = await until(() => window.__deer.carcass.butchered, null, 60000);
  const inv = await p.evaluate(() => ({ v: game.inventory.count('raw_venison') - __before.v, h: game.inventory.count('deer_hide') - __before.h }));
  check('butchering gives 4 venison + 1 hide', butchered && inv.v === 4 && inv.h === 1, JSON.stringify(inv));
  await wait(500);
  await shot('remains');
  }

  // --- Reload consumes items ---
  const r0 = await p.evaluate(() => {
    for (const id of ['powder_shot', 'lead_ball', 'percussion_cap']) game.inventory.add(id, 3);
    const c = { p: game.inventory.count('powder_shot'), b: game.inventory.count('lead_ball'), c: game.inventory.count('percussion_cap') };
    window.__c0 = c; game.weapon.reload(); return { c, state: game.weapon.state };
  });
  check('reload starts', r0.state.startsWith('reloading'), r0.state);
  await until(() => game.weapon.state === 'reloading:ram', null, 30000);
  await wait(300);
  await shot('reload_ram');
  const loaded = await until(() => game.weapon.state === 'ready', null, 40000);
  const r1 = await p.evaluate(() => ({ p: __c0.p - game.inventory.count('powder_shot'), b: __c0.b - game.inventory.count('lead_ball'), c: __c0.c - game.inventory.count('percussion_cap'), loaded: game.weapon.loaded }));
  check('reload consumes powder, ball and cap', loaded && r1.p === 1 && r1.b === 1 && r1.c === 1 && r1.loaded, JSON.stringify(r1));
  // Reload interrupted by sprinting
  await p.evaluate(() => { game.weapon.fire({ noMisfire: true }); game.weapon.reload(); });
  await wait(300);
  await p.evaluate(() => { game.input.simulateKey('ShiftLeft', true); game.input.simulateKey('KeyW', true); });
  await wait(600);
  const intr = await p.evaluate(() => game.weapon.state);
  await p.evaluate(() => { game.input.simulateKey('ShiftLeft', false); game.input.simulateKey('KeyW', false); });
  check('sprinting interrupts reload', !intr.startsWith('reloading'), intr);

  }
  if (on('flee')) {
  // --- Deer flees when the player sprints toward it ---
  await wait(800);
  const fleeOk = await p.evaluate(async () => {
    __t.clearAnimalsNear(150);
    const yaw = __t.dryYaw(70); game.player.yaw = yaw; game.player.pitch = 0;
    const at = __t.ahead(yaw, 65);
    const d = game.debug.spawnAnimal('deer', at.x, at.z, { heading: yaw });
    d.stateT = 60; window.__d2 = d;
    game.input.simulateKey('ShiftLeft', true); game.input.simulateKey('KeyW', true);
    return d.state;
  });
  const fled = await until(() => window.__d2.state === 'flee', null, 15000);
  await p.evaluate(() => { game.input.simulateKey('ShiftLeft', false); game.input.simulateKey('KeyW', false); });
  check('deer flees from sprinting player', fled, `start=${fleeOk}`);
  // Wounded deer bleeds and leaves a blood trail
  const wound = await p.evaluate(() => {
    const yaw = game.player.yaw, at = __t.ahead(yaw, 30, 8);
    const d = game.debug.spawnAnimal('deer', at.x, at.z, { heading: yaw }); d.stateT = 60;
    const eye = game.camera.position.clone(), dir = new game.THREE.Vector3(d.position.x, d.position.y + 1.04, d.position.z).sub(eye).normalize();
    const hit = game.wildlife.hitTest(eye, dir, 250);
    const r = hit && hit.animal === d ? hit.applyHit(0.4, 'rifle') : null;
    const before = game.wildlife.blood.count();
    __t.step(8);
    return { r, state: d.state, bleed: d.bleed, health: d.health, alive: d.alive, blood: game.wildlife.blood.count() - before };
  });
  check('wounded deer flees and leaves blood trail', wound.r && (wound.state === 'flee' || !wound.alive) && wound.blood > 0, JSON.stringify(wound));

  }
  if (on('herd')) {
  // --- Deer herd screenshot ---
  await p.evaluate(() => {
    __t.clearAnimalsNear(200);
    game.player.isCrouching = true;
    const yaw = __t.dryYaw(40); game.player.yaw = yaw; game.player.pitch = -0.08;
    const offs = [[22, -3, 0.6], [25, 3, 2.5], [28, -6, 4], [31, 1, 1.2], [26, 7, 3.4]];
    window.__herd = offs.map(([d, s, h], i) => { const at = __t.ahead(yaw, d, s); const a = game.debug.spawnAnimal('deer', at.x, at.z, { heading: yaw + h, male: i === 1 }); a.stateT = 60; return a; });
    const hh = __t.ahead(yaw, 9, 2); window.__hare = game.debug.spawnAnimal('hare', hh.x, hh.z, { heading: yaw + 1.2 });
  });
  await wait(2500);
  await shot('deer_herd');
  const herdStates = await p.evaluate(() => window.__herd.map((a) => a.state).join(','));
  console.log('herd states:', herdStates);
  console.log('herd dbg:', await p.evaluate(() => JSON.stringify({ pl: game.player.position.toArray().map((v) => +v.toFixed(1)), yaw: game.player.yaw, herd: window.__herd.map((a) => [a.position.x.toFixed(1), a.position.y.toFixed(1), a.position.z.toFixed(1), a.slot, a.variant]), cnt: game.wildlife.meshes.deerDoe.mesh.count, m: Array.from(game.wildlife.meshes.deerDoe.mesh.instanceMatrix.array.slice(32, 48)).map((v) => +v.toFixed(2)), an: Array.from(game.wildlife.meshes.deerDoe.mesh.geometry.attributes.aAnim.array.slice(8, 12)), an2: Array.from(game.wildlife.meshes.deerDoe.mesh.geometry.attributes.aAnim2.array.slice(8, 12)), a0: (({ head, tail, fold, bound, amp, phase, pitch, yOff }) => ({ head, tail, fold, bound, amp, phase, pitch, yOff }))(window.__herd[0]), vis: game.wildlife.meshes.deerDoe.mesh.visible })));

  }
  if (on('wolves')) {
  // --- Wolves (day screenshot) ---
  await p.evaluate(() => {
    __t.clearAnimalsNear(200);
    const yaw = __t.dryYaw(30); game.player.yaw = yaw; game.player.pitch = -0.1;
    const pk = game.wildlife.pack;
    pk.members.forEach((w, i) => { const at = __t.ahead(yaw, 14 + i * 3, (i - 1) * 3); w.position.set(at.x, game.world.heightAt(at.x, at.z), at.z); w.heading = yaw + 1.3 + i * 0.4; });
    pk.mode = 'rest'; pk.modeT = 30;
  });
  await wait(300);
  await p.evaluate(() => { const pk = game.wildlife.pack; pk.mode = 'roam'; pk.target.set(game.player.position.x + 200, 0, game.player.position.z); });
  await wait(1500);
  await shot('wolves');

  }
  if (on('attack')) {
  // --- Wolf attack at night ---
  const atk = await p.evaluate(() => {
    game.clock.hours = 22.5;
    game.heatSources.length = 0;
    game.player.isCrouching = false;
    game.stats.health01 = 1; game.stats.bleeding01 = 0;
    window.__h0 = game.stats.health01;
    game.debug.forceWolfStalk();
    const pk = game.wildlife.pack;
    const pp = game.player.position;
    pk.members.forEach((w, i) => { const a = i * 2.1; const x = pp.x + Math.sin(a) * 40, z = pp.z + Math.cos(a) * 40; w.position.set(x, game.world.heightAt(x, z), z); });
    return pk.members.length;
  });
  await until(() => ['stalk', 'circle'].includes(game.wildlife.pack.mode), null, 15000);
  await p.evaluate(() => { const pk = game.wildlife.pack; pk.mode = 'circle'; pk.modeT = 0.5; });
  const bitten = await until(() => game.stats.health01 < window.__h0, null, 60000);
  const st = await p.evaluate(() => ({ h: game.stats.health01, b: game.stats.bleeding01, mode: game.wildlife.pack.mode }));
  check('wolf attacks at night (damage + bleeding)', bitten && st.b > 0.1, JSON.stringify(st));
  await shot('wolves_night');
  // Firing scares the pack off
  await p.evaluate(() => { game.weapon.misfireChanceOverride = 0; game.weapon.cancelReload(); game.weapon.loadStage = 4; window.__wf = game.weapon.fire(); });
  await wait(300);
  const fm = await p.evaluate(() => game.wildlife.pack.mode);
  check('shot makes wolves flee', fm === 'flee', fm + ' ' + JSON.stringify(await p.evaluate(() => window.__wf)));

  }
  const fps = await p.evaluate(() => ({ fps: game.fps, calls: game.renderer.info.render.calls }));
  console.log('perf', JSON.stringify(fps));
  check('no console errors', errs.length === 0, errs.slice(0, 10).join('\n'));
  await b.close();
  const failed = results.filter((r) => !r.ok).length;
  console.log(`${results.length - failed}/${results.length} passed`);
  process.exit(failed ? 1 : 0);
})();
