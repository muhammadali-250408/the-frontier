// Campfires and lean-to shelters: placing, lighting, fuel, cooking, boiling, light/flame/smoke/sound.
import { mergeParts, placed, jitter, makeMulti } from './util.js';

const COOK = { raw_venison: ['cooked_venison', 0.2], raw_hare: ['cooked_hare', 0.2], camas_bulb: ['baked_camas', 0.4] }; // [result, game hours]
const STICK_FUEL_H = 0.6, MAX_FUEL_H = 5, KIT_FUEL_H = 1.6;

export function createFires(game, S) {
  const { THREE, scene, world } = game;
  const fires = [], shelters = [];
  const fireGeom = buildFireGeom(THREE), fireMat = new THREE.MeshLambertMaterial({ vertexColors: true });
  const charMat = new THREE.MeshLambertMaterial({ vertexColors: true, color: 0x555555 });
  const flameTex = makeFlameTex(THREE), smokeTex = makeSmokeTex(THREE);
  const flameMat = new THREE.SpriteMaterial({ map: flameTex, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true, fog: true });
  const smokeMat = new THREE.SpriteMaterial({ map: smokeTex, depthWrite: false, transparent: true, opacity: 0.32, color: 0x9a948a, fog: true });
  const emberMat = new THREE.MeshBasicMaterial({ color: 0xff5a10 });
  const emberGeom = new THREE.IcosahedronGeometry(0.16, 0).scale(1.4, 0.3, 1.4);
  const shelterGeom = buildShelterGeom(THREE), shelterMat = new THREE.MeshLambertMaterial({ vertexColors: true });

  // Two pooled point lights (no shadows), always in the scene so shader light counts never change.
  const lights = [0, 1].map(() => { const l = new THREE.PointLight(0xff9a4a, 0, 26, 2); l.castShadow = false; scene.add(l); return l; });

  const tmp = new THREE.Vector3(), fwd = new THREE.Vector3();
  const totalH = () => game.clock.totalHours ?? 0;

  function groundPointAhead(dist) {
    const p = game.player;
    fwd.set(-Math.sin(p.yaw), 0, -Math.cos(p.yaw));
    const x = p.position.x + fwd.x * dist, z = p.position.z + fwd.z * dist;
    if (world.waterDepthAt?.(x, z) > 0.02 || world.waterSurfaceAt?.(x, z) != null) return null;
    return new THREE.Vector3(x, world.heightAt(x, z), z);
  }

  function placeFire() {
    if (!game.inventory.has('campfire_kit')) return false;
    const pos = groundPointAhead(1.8);
    if (!pos) { game.ui?.toast?.('You cannot build a fire in the water.'); return false; }
    game.inventory.remove('campfire_kit', 1);
    const f = addFire(pos);
    game.ui?.toast?.('You lay the fire. Look at it and press E to strike a light.', 4);
    S.onFirePlaced?.(f);
    return true;
  }

  function addFire(pos) {
    const group = new THREE.Group(); group.position.copy(pos); group.rotation.y = Math.random() * 6.28;
    const base = new THREE.Mesh(fireGeom, fireMat); base.receiveShadow = true; group.add(base);
    const ember = new THREE.Mesh(emberGeom, emberMat); ember.position.y = 0.05; ember.visible = false; group.add(ember);
    const flames = [];
    for (let i = 0; i < 4; i++) { const s = new THREE.Sprite(flameMat); s.visible = false; s.position.set((i % 2 - 0.5) * 0.18, 0.3, ((i >> 1) - 0.5) * 0.18); group.add(s); flames.push(s); }
    const smoke = [];
    for (let i = 0; i < 5; i++) { const s = new THREE.Sprite(smokeMat); s.visible = false; group.add(s); smoke.push({ s, t: i / 5 }); }
    group.userData.survival = true; scene.add(group);
    const f = {
      position: pos.clone().setY(pos.y + 0.3), radiusM: 4, heatC: 25, lit: false,
      fuelH: KIT_FUEL_H, tinderReady: true, cooking: [], ready: [], boilingUntil: 0,
      group, base, ember, flames, smoke, flick: Math.random() * 10,
    };
    f.interact = makeMulti(f.position, 0.8, () => fireActions(f));
    game.interact.register(f.interact);
    game.heatSources.push(f);
    fires.push(f);
    return f;
  }

  function fireActions(f) {
    const inv = game.inventory, a = [];
    if (S.lighting && S.lighting.fire === f) return [{ label: `Striking sparks into the tinder ${'▮'.repeat(Math.ceil(S.lighting.t / S.lighting.dur * 5))}${'▯'.repeat(5 - Math.ceil(S.lighting.t / S.lighting.dur * 5))}`, run() {} }];
    if (!f.lit) {
      if (!inv.has('flint_steel')) a.push({ label: 'You need flint and steel to light it', run() {} });
      else if (f.fuelH <= 0.05) a.push({ label: 'Fire needs wood before relighting', run() {} });
      else if (!f.tinderReady) a.push(inv.has('tinder') ? { label: 'Add tinder and strike a light', run: () => startLighting(f, true) } : { label: 'Needs dry tinder to relight', run() {} });
      else a.push({ label: 'Strike a light (flint and steel)', run: () => startLighting(f, false) });
    }
    if (f.lit) {
      for (const id in COOK) if (inv.has(id)) a.push({ label: `Cook ${game.items.get(id).name.replace(/^Raw /i, '').replace(/ \(raw\)/, '').toLowerCase()} (${inv.count(id)})`, run: () => cook(f, id) });
      if (f.ready.length) a.push({ label: `Take cooked food (${f.ready.length})`, run: () => collect(f, true) });
      if (inv.has('tin_cup') && S.canteenL > 0.01 && S.canteenQuality !== 'clean' && !(f.boilingUntil > totalH())) a.push({ label: 'Boil canteen water in the tin cup', run: () => boil(f) });
      if (S.stats.fatigue01 > 0.15) a.push({ label: 'Sleep by the fire  (Z)', run: () => S.sleep?.start() });
    }
    const fuelLabel = f.fuelH > 0.05 ? ` (fuel ${fmtH(f.fuelH)})` : ' (burnt out)';
    a.push(inv.has('stick') ? { label: `Add wood${fuelLabel}`, run: () => addWood(f) } : { label: `No wood to add${fuelLabel}`, run() { game.ui?.toast?.('Gather deadfall branches to feed the fire.'); } });
    return a;
  }

  function fmtH(h) { return h >= 1 ? `${h.toFixed(1)} h` : `${Math.round(h * 60)} min`; }

  function addWood(f) {
    if (f.fuelH >= MAX_FUEL_H - 0.1) { game.ui?.toast?.('The fire has all the wood it can take.'); return; }
    if (!game.inventory.remove('stick', 1)) return;
    f.fuelH = Math.min(MAX_FUEL_H, f.fuelH + STICK_FUEL_H);
    game.audio?.burst?.({ duration: 0.25, gain: 0.3, freq: 400 });
    game.ui?.toast?.(`You add a branch. (fuel ${fmtH(f.fuelH)})`, 1.8);
  }

  function startLighting(f, useTinder) {
    if (S.lighting) return;
    if (useTinder && !game.inventory.remove('tinder', 1)) return;
    if (useTinder) f.tinderReady = true;
    S.lighting = { fire: f, t: 0, dur: S.lightingDur ?? 2.6, nextSpark: 0 };
  }

  function finishLighting() {
    const { fire: f } = S.lighting; S.lighting = null;
    const w = game.weather || {};
    const shelter = S.shelter01;
    const chance = 0.93 - (w.precipitation01 ?? 0) * 0.5 * (1 - shelter * 0.8) - S.stats.wetness01 * 0.35 - Math.max(0, (w.windSpeedMs ?? 0) - 7) * 0.04;
    if (Math.random() < chance) {
      f.lit = true; f.litAt = totalH();
      game.events.emit('fireLit', { position: f.position.clone() });
      game.ui?.toast?.('The tinder catches. You have a fire.', 3);
    } else {
      game.ui?.toast?.(w.isRaining ? 'The sparks die in the damp tinder. Shelter it and try again.' : 'The sparks fail to catch. Try again.', 3);
    }
  }

  function cook(f, id) {
    if (!game.inventory.remove(id, 1)) return;
    const [to, h] = COOK[id];
    f.cooking.push({ to, doneAt: totalH() + h });
    game.ui?.toast?.(`You set the ${game.items.get(id).name.toLowerCase()} over the coals. (${Math.round(h * 60)} min)`, 2.5);
    game.audio?.burst?.({ duration: 0.8, gain: 0.15, freq: 3000, type: 'highpass' });
  }
  function collect(f, manual) {
    const names = [];
    while (f.ready.length) { const id = f.ready[0]; if (game.inventory.add(id, 1) < 1) break; f.ready.shift(); names.push(game.items.get(id).name.toLowerCase()); }
    if (names.length) game.ui?.toast?.(`The ${names.join(', ')} is done. You take it from the fire.`, 2.5);
    else if (manual) game.ui?.toast?.('You cannot carry any more.');
  }
  function boil(f) {
    f.boilingUntil = totalH() + 1 / 6;
    game.ui?.toast?.('You boil the canteen water in the tin cup. (10 min)', 2.5);
  }

  function placeShelter() {
    if (!game.inventory.has('lean_to_kit')) return false;
    const pos = groundPointAhead(2.6);
    if (!pos) { game.ui?.toast?.('Not in the water.'); return false; }
    game.inventory.remove('lean_to_kit', 1);
    const m = new THREE.Mesh(shelterGeom, shelterMat);
    m.position.copy(pos); m.rotation.y = game.player.yaw; // open side faces the player
    m.castShadow = true; m.receiveShadow = true; m.userData.survival = true; scene.add(m);
    const s = { position: pos, mesh: m };
    s.interact = makeMulti(pos.clone().setY(pos.y + 0.8), 1.2, () => [S.stats.fatigue01 > 0.15 ? { label: 'Sleep in the lean-to  (Z)', run: () => S.sleep?.start() } : null]);
    game.interact.register(s.interact);
    shelters.push(s);
    game.ui?.toast?.('You pitch the lean-to. It keeps off rain and wind. Build a fire in front of it.', 4);
    return true;
  }

  function shelter01At(p) {
    let best = 0;
    for (const s of shelters) {
      const d = Math.hypot(s.position.x - p.x, s.position.z - p.z);
      best = Math.max(best, d < 2.2 ? 1 : d < 3.2 ? 1 - (d - 2.2) : 0);
    }
    return best;
  }

  let crackleT = 0;
  function update(dt, dtg) {
    const hours = dtg / 3600, now = totalH(), w = game.weather || {}, pp = game.player.position;
    // Lighting progress (real time)
    if (S.lighting) {
      const L = S.lighting; L.t += dt; L.nextSpark -= dt;
      if (L.nextSpark <= 0) { L.nextSpark = 0.35 + Math.random() * 0.2; game.audio?.burst?.({ duration: 0.05, gain: 0.5, freq: 4500, type: 'highpass' }); }
      if (tmp.copy(L.fire.position).sub(pp).setY(0).length() > 3.5) { S.lighting = null; game.ui?.toast?.('You walked away from the fire.'); }
      else if (L.t >= L.dur) finishLighting();
    }
    let nearest = null, nd = Infinity, second = null, sd = Infinity;
    for (const f of fires) {
      if (f.lit) {
        f.fuelH -= hours * (1 + (w.precipitation01 ?? 0) * 1.5 * (1 - shelter01At(f.position)));
        if (f.fuelH <= 0) {
          f.fuelH = 0; f.lit = false; f.tinderReady = false; f.base.material = charMat;
          game.events.emit('fireOut', { position: f.position.clone() });
          if (tmp.copy(f.position).sub(pp).length() < 40) game.ui?.toast?.('The fire has burnt down to ashes.', 3);
        }
        for (let i = f.cooking.length - 1; i >= 0; i--) if (now >= f.cooking[i].doneAt) { f.ready.push(f.cooking[i].to); f.cooking.splice(i, 1); }
        if (f.boilingUntil && now >= f.boilingUntil) { f.boilingUntil = 0; S.canteenQuality = 'clean'; if (tmp.copy(f.position).sub(pp).length() < 10) game.ui?.toast?.('The water has boiled. Your canteen water is safe.', 3); }
      } else if (f.fuelH > 0) f.base.material = fireMat;
      const d = tmp.copy(f.position).sub(pp).length();
      if (f.ready.length && d < 8) collect(f, false);
      // Visuals
      const vis = f.lit;
      const strength = Math.min(1, 0.45 + f.fuelH / 2.5);
      f.ember.visible = f.lit || (f.fuelH > 0 && f.litAt && now - f.litAt < 0.1);
      f.flick += dt * (8 + Math.random() * 4);
      for (let i = 0; i < f.flames.length; i++) {
        const s = f.flames[i]; s.visible = vis;
        if (!vis || d > 120) continue;
        const k = 0.75 + 0.25 * Math.sin(f.flick * (1 + i * 0.37) + i * 2) + Math.random() * 0.08;
        s.scale.set(0.5 * strength * k, 0.95 * strength * k * (1 + (i & 1) * 0.3), 1);
        s.position.y = 0.12 + s.scale.y * 0.42;
      }
      for (const sm of f.smoke) {
        sm.s.visible = vis && d < 200;
        if (!sm.s.visible) continue;
        sm.t = (sm.t + dt * 0.18) % 1;
        const wv = w.windVec, ws = Math.min(6, w.windSpeedMs ?? 1) * 0.25;
        sm.s.position.set((wv?.x ?? 0) * ws * sm.t * 3, 0.8 + sm.t * 5, (wv?.z ?? 0) * ws * sm.t * 3);
        const sc = 0.4 + sm.t * 2.6; sm.s.scale.set(sc, sc, 1);
      }
      if (f.lit) { if (d < nd) { second = nearest; sd = nd; nearest = f; nd = d; } else if (d < sd) { second = f; sd = d; } }
    }
    // Lights
    const pair = [nearest, second];
    for (let i = 0; i < 2; i++) {
      const f = pair[i], l = lights[i];
      if (!f) { l.intensity = 0; continue; }
      l.position.set(f.position.x, f.position.y + 0.5, f.position.z);
      const strength = Math.min(1, 0.5 + f.fuelH / 2.5);
      l.intensity = (7 + 2 * Math.sin(f.flick * 1.7) + 1.2 * Math.sin(f.flick * 3.1) + Math.random() * 0.8) * strength;
    }
    // Crackle
    if (nearest && nd < 22) {
      crackleT -= dt;
      if (crackleT <= 0) {
        crackleT = 0.06 + Math.random() * 0.35;
        const g = 0.35 * (1 - nd / 22) * (0.4 + Math.random());
        game.audio?.burst?.({ duration: 0.02 + Math.random() * 0.06, gain: g, freq: 1500 + Math.random() * 4000, type: 'highpass', q: 0.5 });
        if (Math.random() < 0.15) game.audio?.burst?.({ duration: 0.4, gain: g * 0.4, freq: 300, type: 'lowpass' });
      }
    }
  }

  return { fires, shelters, placeFire, placeShelter, addFire, shelter01At, update, nearestLitFire(p, r = 4.5) {
    for (const f of fires) if (f.lit && Math.hypot(f.position.x - p.x, f.position.z - p.z) < r) return f; return null;
  } };
}

function buildFireGeom(THREE) {
  const parts = [];
  // Stone ring
  for (let i = 0; i < 9; i++) {
    const a = i / 9 * Math.PI * 2;
    parts.push({ geom: placed(jitter(new THREE.IcosahedronGeometry(0.13, 0), i, 0.35), Math.cos(a) * 0.55, 0.05, Math.sin(a) * 0.55, 0, a, 0, 1.2, 0.75, 1), color: i % 2 ? 0x7d7a72 : 0x6a675f });
  }
  // Teepee of sticks
  for (let i = 0; i < 6; i++) {
    const a = i / 6 * Math.PI * 2;
    parts.push({ geom: placed(new THREE.CylinderGeometry(0.025, 0.035, 0.75, 5), Math.cos(a) * 0.14, 0.28, Math.sin(a) * 0.14, 0.45, Math.atan2(-Math.cos(a), -Math.sin(a)), 0)
      , color: i % 2 ? 0x5a4430 : 0x4a3726 });
  }
  // Ash bed
  parts.push({ geom: placed(new THREE.CylinderGeometry(0.42, 0.45, 0.03, 10), 0, 0.012, 0), color: 0x3a3632 });
  return mergeParts(THREE, parts);
}

function buildShelterGeom(THREE) {
  const parts = [];
  const pole = (r, h) => new THREE.CylinderGeometry(r, r * 1.2, h, 5);
  // Two forked uprights and a ridge pole across the open front (open side toward local -z).
  parts.push({ geom: placed(pole(0.05, 1.5), -1.2, 0.72, -0.7), color: 0x5a4532 });
  parts.push({ geom: placed(pole(0.05, 1.5), 1.2, 0.72, -0.7), color: 0x5a4532 });
  parts.push({ geom: placed(pole(0.045, 2.8), 0, 1.42, -0.7, 0, 0, Math.PI / 2), color: 0x4e3c2b });
  // Slanted roof poles down to the ground at the back
  const slope = Math.atan2(1.4, 1.6), len = Math.hypot(1.4, 1.6);
  for (let i = 0; i < 7; i++) {
    const x = -1.15 + i * (2.3 / 6);
    parts.push({ geom: placed(pole(0.03, len), x, 0.7, 0.1, -(Math.PI / 2 - slope), 0, 0), color: i % 2 ? 0x4e3c2b : 0x5d4834 });
  }
  // Bough / bark thatch layer
  const thatch = new THREE.BoxGeometry(2.7, 0.12, len * 0.98, 6, 1, 4);
  jitter(thatch, 9, 0.08);
  parts.push({ geom: placed(thatch, 0, 0.78, 0.12, slope, 0, 0), color: 0x34482a });
  // Bough bed inside
  parts.push({ geom: placed(new THREE.BoxGeometry(2, 0.1, 1.1), 0, 0.05, 0.1), color: 0x3d5230 });
  return mergeParts(THREE, parts);
}

function makeFlameTex(THREE) {
  const c = document.createElement('canvas'); c.width = 64; c.height = 128;
  const g = c.getContext('2d');
  const grd = g.createRadialGradient(32, 92, 2, 32, 80, 60);
  grd.addColorStop(0, 'rgba(255,240,190,1)'); grd.addColorStop(0.25, 'rgba(255,170,60,0.9)');
  grd.addColorStop(0.6, 'rgba(220,70,10,0.35)'); grd.addColorStop(1, 'rgba(120,20,0,0)');
  g.fillStyle = grd;
  g.beginPath(); g.moveTo(32, 2); g.bezierCurveTo(52, 50, 62, 90, 32, 126); g.bezierCurveTo(2, 90, 12, 50, 32, 2); g.fill();
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
function makeSmokeTex(THREE) {
  const c = document.createElement('canvas'); c.width = c.height = 64;
  const g = c.getContext('2d');
  const grd = g.createRadialGradient(32, 32, 2, 32, 32, 31);
  grd.addColorStop(0, 'rgba(255,255,255,0.6)'); grd.addColorStop(0.5, 'rgba(255,255,255,0.25)'); grd.addColorStop(1, 'rgba(255,255,255,0)');
  g.fillStyle = grd; g.fillRect(0, 0, 64, 64);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
