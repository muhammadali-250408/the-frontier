// Wildlife: black-tailed deer herds, a Roosevelt elk herd, snowshoe hares and a grey wolf pack.
// Each animal senses the player (hearing, sight, scent on the wind) and runs a small state machine; herds and the
// pack coordinate. Rendering is one animated InstancedMesh per species variant (see models.js).
import { createModelKit } from './models.js';
import { createAnimalSounds } from './sounds.js';
import { createBlood, createCarcasses, ensureItems } from './carcass.js';

const TAU = Math.PI * 2;
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const lerp = (a, b, t) => a + (b - a) * t;
const angDiff = (a, b) => { let d = (b - a) % TAU; if (d > Math.PI) d -= TAU; if (d < -Math.PI) d += TAU; return d; };

// Per-species tuning. Lengths are scaled by `s` where it applies to the model.
const SPEC = {
  deer: { s: 1, health: 1, walk: 1.1, run: 11, turn: 3.0, strideWalk: 1.3, strideRun: 4.2, torsoHalfW: 0.27, flee: 220,
    sight: 150, hearMul: 1, scent: 85, legSwing: 0.42, runSwing: 0.95,
    hits: [{ y: 1.02, z: 0.28, r: 0.33, zone: 'vital' }, { y: 1.04, z: -0.38, r: 0.3, zone: 'body' }, { y: 1.5, z: 0.86, r: 0.14, zone: 'head' }] },
  elk: { s: 1.45, health: 1.6, walk: 1.3, run: 12, turn: 2.2, strideWalk: 1.9, strideRun: 5.5, torsoHalfW: 0.27, flee: 320,
    sight: 140, hearMul: 0.9, scent: 100, legSwing: 0.4, runSwing: 0.8,
    hits: [{ y: 1.02, z: 0.28, r: 0.33, zone: 'vital' }, { y: 1.04, z: -0.38, r: 0.3, zone: 'body' }, { y: 1.5, z: 0.86, r: 0.14, zone: 'head' }] },
  hare: { s: 1, health: 0.3, walk: 1.6, run: 12.5, turn: 8, strideWalk: 0.6, strideRun: 1.8, torsoHalfW: 0.11, flee: 50,
    sight: 22, hearMul: 0.7, scent: 0, legSwing: 0.7, runSwing: 1.0,
    hits: [{ y: 0.17, z: 0, r: 0.2, zone: 'vital' }] },
  wolf: { s: 1, health: 0.9, walk: 1.6, run: 11, turn: 4, strideWalk: 1.2, strideRun: 3.6, torsoHalfW: 0.2, flee: 260,
    sight: 120, hearMul: 1.2, scent: 120, legSwing: 0.5, runSwing: 0.95,
    hits: [{ y: 0.72, z: 0.22, r: 0.27, zone: 'vital' }, { y: 0.68, z: -0.32, r: 0.22, zone: 'body' }, { y: 0.9, z: 0.78, r: 0.14, zone: 'head' }] },
};
const HEAD_PIVOT = { deer: [1.12, 0.5], elk: [1.12, 0.5], hare: [0.22, 0.1], wolf: [0.78, 0.48] }; // [y, z] before scale
const ZONE_MUL = { vital: 1, head: 1.6, body: 0.55 };

export async function createWildlife(game) {
  const { THREE, scene, world } = game;
  const kit = createModelKit(THREE);
  const sfx = createAnimalSounds(game);
  const rng = (game.rng?.makeRng ?? ((s) => () => Math.random()))((game.params?.seed ?? 1851) * 31 + 7);
  const R = (a, b) => a + (b - a) * rng();
  ensureItems(game);

  // ---- Meshes (one per variant) ----
  const meshes = {
    deerDoe: kit.speciesMesh(scene, kit.cervid({ body: 0x76654f, belly: 0xb9a888, neck: 0x6e5f4b, head: 0x6a5a47, leg: 0x5e4f3e, rump: 0xd8cfbf, tailTop: 0x1e1812, tailUnder: 0xefeae2 }), 40),
    deerBuck: kit.speciesMesh(scene, kit.cervid({ body: 0x6c5b46, belly: 0xb09e80, neck: 0x5d4e3c, head: 0x62523f, leg: 0x56473a, rump: 0xd8cfbf, tailTop: 0x1e1812, tailUnder: 0xefeae2, antlers: 1 }), 12),
    elkCow: kit.speciesMesh(scene, kit.cervid({ s: 1.45, body: 0xa48a64, belly: 0x5a4632, neck: 0x4e3a28, head: 0x5a4532, leg: 0x3e2e21, rump: 0xdccaa5, tailTop: 0xcdb790, tailUnder: 0xdccaa5, rumpPatch: true }), 12),
    elkBull: kit.speciesMesh(scene, kit.cervid({ s: 1.45, body: 0xb29770, belly: 0x4e3c2b, neck: 0x3f2e20, head: 0x4b392a, leg: 0x34271c, rump: 0xe0cfa8, tailTop: 0xcdb790, tailUnder: 0xe0cfa8, rumpPatch: true, antlers: 2 }), 4),
    hare: kit.speciesMesh(scene, kit.hare(), 24, { castShadow: false }),
    wolf: kit.speciesMesh(scene, kit.wolf(), 10),
  };

  const blood = createBlood(game);
  const animals = [];
  const herds = [];
  let nextId = 1;

  const wildlife = { animals, herds, pack: null, blood, meshes, sfx };
  const carcasses = createCarcasses(game, wildlife);
  wildlife.carcasses = carcasses;

  // ---- World helpers (feature-detected; the world module may still be a stub) ----
  const half = (world.size ?? 1024) / 2 - 12;
  const depthAt = (x, z) => world.waterDepthAt?.(x, z) ?? 0;
  const biomeAt = (x, z) => world.biomeAt?.(x, z) ?? 'meadow';
  const slopeOk = (x, z, minY = 0.82) => { const n = world.normalAt?.(x, z); return !n || n.y >= minY; };
  function pointOk(x, z, biomes) {
    if (Math.abs(x) > half || Math.abs(z) > half) return false;
    if (depthAt(x, z) > 0.05) return false;
    if (!slopeOk(x, z)) return false;
    if (biomes && !biomes.includes(biomeAt(x, z))) return false;
    return true;
  }
  function findPoint(biomes, near = null, rMin = 0, rMax = 100, tries = 60, avoid = null, avoidR = 0) {
    for (let i = 0; i < tries; i++) {
      let x, z;
      if (near) { const a = rng() * TAU, r = R(rMin, rMax); x = near.x + Math.sin(a) * r; z = near.z + Math.cos(a) * r; }
      else {
        let p = null;
        try { p = world.randomLandPoint?.(rng, { biome: biomes || undefined, maxSlopeDeg: 28, minDistFromWater: 4 }); } catch (e) { p = null; }
        if (p && rng() < 0.7) { x = p.x; z = p.z; } else { x = R(-half, half); z = R(-half, half); }
      }
      if (avoid && Math.hypot(x - avoid.x, z - avoid.z) < avoidR) continue;
      if (pointOk(x, z, i < tries * 0.75 ? biomes : null)) return new THREE.Vector3(x, world.heightAt(x, z), z);
    }
    return null;
  }

  // ---- Animal creation ----
  function variantFor(species, male) {
    if (species === 'deer') return male ? 'deerBuck' : 'deerDoe';
    if (species === 'elk') return male ? 'elkBull' : 'elkCow';
    return species;
  }
  function makeAnimal(species, x, z, { male = false, herd = null } = {}) {
    const variant = variantFor(species, male);
    const sm = meshes[variant];
    const slot = sm.alloc();
    if (slot < 0) return null;
    const sp = SPEC[species];
    const a = {
      id: nextId++, species, variant, male, sm, slot, spec: sp,
      position: new THREE.Vector3(x, world.heightAt(x, z), z), object3d: new THREE.Object3D(),
      alive: true, health: sp.health, heading: rng() * TAU, speed: 0, targetSpeed: 0, targetHeading: 0,
      state: 'idle', stateT: R(2, 10), awareness: 0, threat: new THREE.Vector3(), herd, home: new THREE.Vector3(x, 0, z), bed: null,
      target: new THREE.Vector3(x, 0, z), phase: rng() * TAU, head: 0, headTarget: 0, tail: 0, tailTarget: 0, bound: 0, boundTarget: 0,
      fold: 0, foldTarget: 0, bleed: 0, bloodAcc: 0, roll: 0, deadT: 0, lodAcc: 0, senseT: rng() * 0.25, steerT: 0, steerOff: 0,
      pitch: 0, soundT: 0, lookUpT: 0, zigT: 0, attackT: 0, carcass: null, carcassPos: new THREE.Vector3(), lastHitT: -99,
      tint: 0.9 + rng() * 0.2,
    };
    a.object3d.rotation.order = 'YXZ';
    a.targetHeading = a.heading;
    const c = new THREE.Color().setScalar(a.tint); c.r *= 0.97 + rng() * 0.06;
    sm.setTint(slot, c);
    animals.push(a);
    writeInstance(a);
    return a;
  }

  wildlife._removeAnimal = (a) => {
    const i = animals.indexOf(a); if (i >= 0) animals.splice(i, 1);
    if (a.slot >= 0) { a.sm.release(a.slot); a.slot = -1; }
    if (a.herd) { const j = a.herd.members.indexOf(a); if (j >= 0) a.herd.members.splice(j, 1); }
    if (wildlife.pack) { const j = wildlife.pack.members.indexOf(a); if (j >= 0) wildlife.pack.members.splice(j, 1); }
  };

  function makeHerd(species, home, n, withMale) {
    const herd = { species, members: [], home: home.clone(), bed: null, fleeHeading: 0, fleeT: 0 };
    herd.bed = findPoint(['forest'], home, 25, 140, 40) || findPoint(null, home, 20, 80, 20) || home.clone();
    for (let i = 0; i < n; i++) {
      const p = findPoint(null, home, 0, 12, 20) || home;
      const a = makeAnimal(species, p.x, p.z, { male: withMale && i === 0, herd });
      if (a) { herd.members.push(a); a.state = 'graze'; a.home.copy(home); a.bed = herd.bed; }
    }
    herds.push(herd);
    return herd;
  }

  // ---- Initial population ----
  const spawn = world.spawnPoint ?? new THREE.Vector3();
  {
    const h1 = findPoint(['meadow', 'riverbank'], spawn, 110, 220, 80) || findPoint(['meadow'], null, 0, 0, 60, spawn, 100);
    if (h1) makeHerd('deer', h1, 4, true);
    for (let k = 0; k < 2; k++) { const h = findPoint(['meadow'], null, 0, 0, 80, spawn, 200); if (h) makeHerd('deer', h, 2 + Math.floor(rng() * 3), rng() < 0.6); }
    const he = findPoint(['meadow', 'riverbank'], null, 0, 0, 80, spawn, 260); if (he) makeHerd('elk', he, 4, true);
    for (let k = 0; k < 8; k++) {
      // Hares like brushy edges: a meadow/riverbank point with forest close by.
      let p = null;
      for (let t = 0; t < 30 && !p; t++) {
        const q = findPoint(['meadow', 'riverbank', 'forest'], k < 3 ? spawn : null, 30, 160, 4);
        if (!q) continue;
        let edge = false;
        for (let d = 0; d < 6; d++) { const ang = d / 6 * TAU; if (biomeAt(q.x + Math.sin(ang) * 15, q.z + Math.cos(ang) * 15) !== biomeAt(q.x, q.z)) edge = true; }
        if (edge || t > 20) p = q;
      }
      if (p) { const a = makeAnimal('hare', p.x, p.z); if (a) a.state = 'idle'; }
    }
    const wp = findPoint(['forest', 'ridge'], null, 0, 0, 80, spawn, 380) || findPoint(null, null, 0, 0, 40, spawn, 300);
    wildlife.pack = createPack(wp || new THREE.Vector3(300, 0, 300));
  }

  function createPack(at) {
    const pack = { members: [], mode: 'roam', modeT: 0, target: at.clone(), nightKey: -1, stalkTonight: false, forced: false,
      attacker: null, attacksDone: 0, circleA: 0, howlT: R(20, 60), growlT: 0, carcass: null, threat: new THREE.Vector3() };
    for (let i = 0; i < 3; i++) {
      const p = findPoint(null, at, 0, 6, 20) || at;
      const a = makeAnimal('wolf', p.x, p.z); if (a) { a.pack = pack; a.state = 'pack'; pack.members.push(a); }
    }
    return pack;
  }

  // ---- Per-frame player context (no allocations) ----
  const P = { x: 0, z: 0, y: 0, noise: 0, crouch: false, moving: false, sprint: false, alive: true, daylight: 1, night: false,
    windX: 1, windZ: 0, windS: 0, nearFire: false, fireX: 0, fireZ: 0 };
  const eye = new THREE.Vector3();
  function updateContext() {
    const pl = game.player;
    P.x = pl.position.x; P.z = pl.position.z; P.y = pl.position.y;
    P.noise = pl.noiseRadiusM ?? 10; P.crouch = !!pl.isCrouching; P.sprint = !!pl.isSprinting;
    P.moving = Math.hypot(pl.velocity?.x ?? 0, pl.velocity?.z ?? 0) > 0.4; P.alive = pl.alive !== false;
    P.night = !!game.clock?.isNight;
    P.daylight = game.sky?.daylight01 ?? (P.night ? 0.05 : 1);
    const w = game.weather; P.windS = w?.windSpeedMs ?? 0;
    if (w?.windVec) { P.windX = w.windVec.x; P.windZ = w.windVec.z; } else if (w?.windDirRad != null) { P.windX = Math.cos(w.windDirRad); P.windZ = Math.sin(w.windDirRad); }
    P.nearFire = false;
    for (const h of game.heatSources || []) {
      if (!h.lit || !h.position) continue;
      const r = Math.max(15, h.radiusM ?? 0);
      if (Math.hypot(h.position.x - P.x, h.position.z - P.z) < r) { P.nearFire = true; P.fireX = h.position.x; P.fireZ = h.position.z; }
    }
  }

  // ---- Senses: returns awareness gain per second ----
  function senseGain(a, d) {
    if (!P.alive) return 0;
    const sp = a.spec;
    let g = 0;
    // Hearing
    const hear = P.noise * sp.hearMul;
    if (d < hear) g += 0.6 + (1 - d / hear) * 3;
    // Sight: wide field of view, worse at night, movement matters most
    const moveF = P.crouch ? (P.moving ? 0.35 : 0.1) : P.moving ? (P.sprint ? 1 : 0.75) : 0.35;
    let range = sp.sight * lerp(0.22, 1, P.daylight) * moveF;
    if (a.head > 0.8) range *= 0.55; // head down grazing
    if (biomeAt(a.position.x, a.position.z) === 'forest') range *= 0.6;
    if (d < range) {
      const toP = Math.atan2(P.x - a.position.x, P.z - a.position.z);
      if (Math.abs(angDiff(a.heading, toP)) < 2.4) g += (1 - d / range) * 2.6;
    }
    // Scent: the player is upwind (the wind blows from the player toward the animal)
    if (sp.scent > 0 && P.windS > 0.3 && d < sp.scent && d > 0.1) {
      const dx = (a.position.x - P.x) / d, dz = (a.position.z - P.z) / d;
      if (dx * P.windX + dz * P.windZ > 0.72) g += 3.5 * (1 - d / sp.scent) + 1.2;
    }
    return g;
  }
  wildlife.senseGain = senseGain;

  // ---- Locomotion ----
  function blocked(x, z, allowDeep) {
    if (Math.abs(x) > half || Math.abs(z) > half) return true;
    const dep = depthAt(x, z);
    if (dep > (allowDeep ? 1.15 : 0.6)) return true;
    return !slopeOk(x, z, 0.7);
  }
  const STEER_OFFS = [0, 0.5, -0.5, 1.0, -1.0, 1.6, -1.6, 2.3, -2.3, Math.PI];
  function locomote(a, dt, near) {
    const sp = a.spec;
    // Re-probe the path ahead a few times per second
    a.steerT -= dt;
    if (a.steerT <= 0) {
      a.steerT = 0.25;
      const look = 2.5 + a.speed * 0.5, allowDeep = a.state === 'flee';
      a.steerOff = 0;
      if (a.targetSpeed > 0.05) {
        for (const off of STEER_OFFS) {
          const h = a.targetHeading + off;
          if (!blocked(a.position.x + Math.sin(h) * look, a.position.z + Math.cos(h) * look, allowDeep)) { a.steerOff = off; break; }
          if (off === Math.PI) a.steerOff = off;
        }
      }
    }
    const want = a.targetHeading + a.steerOff;
    const dh = angDiff(a.heading, want), maxTurn = sp.turn * dt * (a.speed > 6 ? 0.8 : 1.4);
    a.heading += clamp(dh, -maxTurn, maxTurn);
    const ts = Math.abs(dh) > 1.6 ? a.targetSpeed * 0.3 : a.targetSpeed;
    a.speed += (ts - a.speed) * Math.min(1, dt * (ts > a.speed ? 2.5 : 4));
    if (a.speed < 0.01) a.speed = 0;
    const p = a.position;
    let nx = p.x + Math.sin(a.heading) * a.speed * dt, nz = p.z + Math.cos(a.heading) * a.speed * dt;
    if (a.speed > 0 && blocked(nx, nz, a.state === 'flee')) { nx = p.x; nz = p.z; a.steerT = 0; }
    if (near) {
      const rr = sp.torsoHalfW * sp.s + 0.1;
      const cols = world.collidersNear?.(nx, nz, 1.5);
      if (cols) for (const c of cols) {
        const dx = nx - c.x, dz = nz - c.z, min = c.r + rr, d2 = dx * dx + dz * dz;
        if (d2 < min * min && d2 > 1e-8) { const d = Math.sqrt(d2), push = (min - d) / d; nx += dx * push; nz += dz * push; }
      }
    }
    p.x = clamp(nx, -half, half); p.z = clamp(nz, -half, half);
    p.y = world.heightAt(p.x, p.z);
    // Gait
    const runF = clamp((a.speed - sp.walk * 1.5) / (sp.run * 0.5), 0, 1);
    a.boundTarget = a.species === 'wolf' ? (a.speed > 7 ? 1 : 0) : a.species === 'hare' ? 1 : runF > 0.2 ? 1 : 0;
    a.bound += (a.boundTarget - a.bound) * Math.min(1, dt * 4);
    const stride = lerp(sp.strideWalk, sp.strideRun, a.bound) * sp.s;
    const prevPhase = a.phase;
    a.phase += (a.speed / stride) * TAU * dt;
    a.amp = a.speed < 0.05 ? 0 : lerp(sp.legSwing * clamp(a.speed / sp.walk, 0, 1.2), sp.runSwing, a.bound);
    // Hoof falls when running close by
    if (near && a.speed > 5 && a.species !== 'hare' && Math.floor(prevPhase / Math.PI) !== Math.floor(a.phase / Math.PI) && a.dist < 140) sfx.hoof(p, a.species === 'elk' ? 1.4 : 0.8);
  }

  function steerTo(a, x, z, speed, arrive = 1.5) {
    const dx = x - a.position.x, dz = z - a.position.z, d = Math.hypot(dx, dz);
    if (d < arrive) { a.targetSpeed = 0; return true; }
    a.targetHeading = Math.atan2(dx, dz); a.targetSpeed = speed * (d < 4 ? Math.max(0.35, d / 4) : 1);
    return false;
  }
  function headingAway(a, tx, tz) { return Math.atan2(a.position.x - tx, a.position.z - tz); }

  // ---- Alarm / flee ----
  function startFlee(a, tx, tz, wholeHerd = true) {
    if (!a.alive) return;
    const group = wholeHerd && a.herd ? a.herd.members : [a];
    const h = Math.atan2(a.position.x - tx, a.position.z - tz);
    if (a.herd) { a.herd.fleeHeading = h; }
    for (const m of group) {
      if (!m.alive) continue;
      const wasFleeing = m.state === 'flee';
      m.state = 'flee'; m.stateT = R(14, 22); m.threat.set(tx, 0, tz); m.awareness = 1; m.fleeJit = (rng() - 0.5) * 0.5;
      if (!wasFleeing && m.dist < 200) {
        if (m.species === 'deer' || m.species === 'elk') { if (m === a || rng() < 0.4) sfx.snort(m.position); }
        else if (m.species === 'hare' && rng() < 0.4) sfx.squeak(m.position);
      }
    }
  }
  function alertHerd(a) {
    if (!a.herd) return;
    for (const m of a.herd.members) if (m !== a && m.alive && m.awareness < 0.45) m.awareness = 0.45;
  }

  // ---- Species brains ----
  function thinkCervid(a, dt) {
    const sp = a.spec, d = a.dist;
    a.senseT -= dt;
    if (a.senseT <= 0 && a.state !== 'flee' && a.state !== 'dying') {
      const st = 0.2 + (d > 200 ? 0.3 : 0); a.senseT = st;
      const g = senseGain(a, d);
      if (g > 0) a.awareness = Math.min(1.2, a.awareness + g * st); else a.awareness = Math.max(0, a.awareness - 0.06 * st);
      if (P.alive && (d < 9 * sp.s || a.awareness >= 1)) { startFlee(a, P.x, P.z); return; }
      if (a.awareness > 0.35 && a.state !== 'alert') {
        a.prevState = a.state === 'bedded' ? 'bedded' : 'graze'; a.state = 'alert'; a.stateT = R(4, 8);
        a.threat.set(P.x, 0, P.z); sfx.stomp(a.position); a.soundT = R(1.5, 3); alertHerd(a);
        if (rng() < 0.6) sfx.snort(a.position);
      }
    }
    const night = P.night;
    switch (a.state) {
      case 'flee': {
        const herdH = a.herd ? a.herd.fleeHeading : headingAway(a, a.threat.x, a.threat.z);
        // Keep running away from the threat; blend the herd heading with the direct escape line
        const own = headingAway(a, a.threat.x, a.threat.z);
        a.targetHeading = own + angDiff(own, herdH) * 0.5 + (a.fleeJit || 0);
        let spd = sp.run * (0.9 + 0.1 * Math.sin(a.id));
        if (a.health < sp.health * 0.35) spd *= 0.45;
        a.targetSpeed = spd; a.headTarget = -0.15; a.tailTarget = 1.3; a.foldTarget = 0;
        a.stateT -= dt;
        const far = Math.hypot(a.position.x - a.threat.x, a.position.z - a.threat.z) > sp.flee;
        if ((a.stateT <= 0 && far) || a.stateT < -15) { a.state = 'return'; a.stateT = R(20, 40); a.awareness = 0.3; }
        if (a.bleed > 0 && a.health < sp.health * 0.15) { a.state = 'dying'; }
        break;
      }
      case 'dying': // badly wounded: lie down and bleed out
        a.targetSpeed = 0; a.foldTarget = 1; a.headTarget = 0.4; a.tailTarget = 0; break;
      case 'alert': {
        a.targetSpeed = 0; a.headTarget = -0.3; a.tailTarget = 0.5; a.foldTarget = 0;
        a.targetHeading = Math.atan2(a.threat.x - a.position.x, a.threat.z - a.position.z);
        a.soundT -= dt; if (a.soundT <= 0) { a.soundT = R(2, 4); sfx.stomp(a.position); a.stomp = 0.5; }
        a.stateT -= dt;
        if (a.awareness < 0.2 || a.stateT < -20) { a.state = a.prevState || 'graze'; a.stateT = R(4, 10); }
        break;
      }
      case 'return':
        a.headTarget = 0.1; a.tailTarget = 0.1; a.foldTarget = 0;
        a.stateT -= dt;
        if (a.stateT <= 0 && steerTo(a, a.home.x + Math.sin(a.id) * 6, a.home.z + Math.cos(a.id) * 6, sp.walk * 1.2, 4)) { a.state = 'graze'; a.stateT = R(5, 15); }
        else if (a.stateT > 0) a.targetSpeed = 0;
        break;
      case 'tobed':
        a.headTarget = 0.1; a.tailTarget = 0; a.foldTarget = 0;
        if (steerTo(a, a.bed.x + Math.sin(a.id * 2.3) * 4, a.bed.z + Math.cos(a.id * 2.3) * 4, sp.walk, 2)) { a.state = 'bedded'; }
        break;
      case 'bedded':
        a.targetSpeed = 0; a.foldTarget = 1; a.headTarget = -0.1 + 0.15 * Math.sin(game.time * 0.2 + a.id); a.tailTarget = 0;
        if (!night) { a.state = 'walk'; a.target.set(a.home.x + R(-15, 15), 0, a.home.z + R(-15, 15)); }
        break;
      case 'walk':
        a.headTarget = 0.25; a.tailTarget = 0.05; a.foldTarget = 0;
        if (steerTo(a, a.target.x, a.target.z, sp.walk, 1.5)) { a.state = 'graze'; a.stateT = R(8, 25); }
        if (night && a.bed) a.state = 'tobed';
        break;
      case 'graze':
      default: {
        a.state = 'graze';
        a.targetSpeed = 0; a.foldTarget = 0;
        a.lookUpT -= dt;
        if (a.lookUpT <= -R(2, 4)) a.lookUpT = R(5, 14);
        a.headTarget = a.lookUpT > 0 ? 1.3 : -0.1; a.tailTarget = Math.max(0, Math.sin(game.time * 3 + a.id) - 0.8) * 2;
        a.stateT -= dt;
        if (night && a.bed) { a.state = 'tobed'; break; }
        if (a.stateT <= 0) {
          const hp = a.herd ? a.herd.home : a.home;
          a.target.set(hp.x + R(-30, 30), 0, hp.z + R(-30, 30));
          if (!pointOk(a.target.x, a.target.z, null)) a.target.set(hp.x + R(-6, 6), 0, hp.z + R(-6, 6));
          a.state = 'walk';
        }
        if (a.species === 'elk' && a.male && a.dist < 900 && rng() < dt / 90) sfx.bugle(a.position);
      }
    }
  }

  function thinkHare(a, dt) {
    const sp = a.spec, d = a.dist;
    a.senseT -= dt;
    if (a.senseT <= 0 && a.state !== 'flee') {
      a.senseT = 0.2;
      const g = senseGain(a, d);
      if (P.alive && (d < 5.5 || (P.sprint && d < 25) || (a.state === 'freeze' && d < 9 && P.moving && !P.crouch))) { startFlee(a, P.x, P.z, false); a.zigT = 0; return; }
      if (g > 0.4 && a.state !== 'freeze') { a.state = 'freeze'; a.stateT = R(2, 4); }
    }
    switch (a.state) {
      case 'flee':
        a.zigT -= dt;
        if (a.zigT <= 0) { a.zigT = R(0.35, 0.8); a.targetHeading = headingAway(a, a.threat.x, a.threat.z) + R(-1, 1); }
        a.targetSpeed = sp.run; a.headTarget = -0.2; a.tailTarget = 0.5;
        a.stateT -= dt * 2.5;
        if (a.stateT <= 0) { a.state = 'freeze'; a.stateT = R(4, 8); a.home.copy(a.position); }
        break;
      case 'freeze':
        a.targetSpeed = 0; a.headTarget = -0.35; a.tailTarget = 0;
        a.stateT -= dt; if (a.stateT <= 0) { a.state = 'idle'; a.stateT = R(2, 6); }
        break;
      case 'hop':
        a.headTarget = 0; a.tailTarget = 0;
        if (steerTo(a, a.target.x, a.target.z, sp.walk, 0.4)) { a.state = 'idle'; a.stateT = R(2, 7); }
        a.stateT -= dt; if (a.stateT < -3) { a.state = 'idle'; a.stateT = R(2, 7); }
        break;
      default:
        a.state = 'idle'; a.targetSpeed = 0; a.headTarget = 0.5 + 0.2 * Math.sin(game.time * 4 + a.id); a.tailTarget = 0;
        a.stateT -= dt;
        if (a.stateT <= 0) {
          a.target.set(a.position.x + R(-3, 3), 0, a.position.z + R(-3, 3));
          if (Math.hypot(a.target.x - a.home.x, a.target.z - a.home.z) > 15) a.target.set(a.home.x, 0, a.home.z);
          a.state = 'hop'; a.stateT = 0;
        }
    }
  }

  // ---- Wolf pack ----
  function packUpdate(dt) {
    const pack = wildlife.pack; if (!pack) return;
    const live = pack.members.filter((m) => m.alive);
    if (!live.length) return;
    const leader = live[0];
    const h = game.clock?.hours ?? 12;
    // A new night: roll for a stalk (about one night in three)
    if (P.night) {
      const key = (game.clock?.day ?? 1) - (h < 12 ? 1 : 0);
      if (key !== pack.nightKey) { pack.nightKey = key; pack.stalkTonight = pack.forced || rng() < 1 / 3; pack.forced = false; pack.attacksDone = 0; }
    }
    const dP = Math.hypot(leader.position.x - P.x, leader.position.z - P.z);
    // Howls at dusk and through the night
    if (h >= 18.5 || h < 5.5) {
      pack.howlT -= dt;
      if (pack.howlT <= 0 && pack.mode !== 'attack') {
        pack.howlT = R(50, 160);
        sfx.howl(leader.position, R(0.95, 1.05));
        for (let i = 1; i < live.length; i++) if (rng() < 0.7) sfx.howl(live[i].position, R(1.05, 1.25), R(0.8, 2.5));
      }
    }
    pack.modeT -= dt;
    const canStalk = P.night && pack.stalkTonight && P.alive && !game.player.sleeping;
    switch (pack.mode) {
      case 'rest':
        if (pack.modeT <= 0) pack.mode = 'roam';
        // fallthrough to the checks below via roam logic
      case 'roam': {
        if (pack.mode === 'roam' && steerFollow(live, pack.target, 2.6, dt)) { pack.mode = 'rest'; pack.modeT = R(20, 60); newRoamTarget(pack, leader); }
        if (P.alive && !P.night && dP < 110) { pack.mode = 'avoid'; pack.threat.set(P.x, 0, P.z); }
        else if (canStalk && !P.nearFire && dP < 650) { pack.mode = 'stalk'; sfx.growl(leader.position); }
        else if (P.night && !pack.carcass) {
          const c = carcasses.list.find((c) => !c.butchered && Math.hypot(c.position.x - leader.position.x, c.position.z - leader.position.z) < 500
            && Math.hypot(c.position.x - P.x, c.position.z - P.z) > 40);
          if (c) { pack.carcass = c; pack.mode = 'scavenge'; pack.modeT = R(60, 120); }
        }
        break;
      }
      case 'avoid': {
        const away = Math.atan2(leader.position.x - pack.threat.x, leader.position.z - pack.threat.z);
        pack.target.set(leader.position.x + Math.sin(away) * 30, 0, leader.position.z + Math.cos(away) * 30);
        steerFollow(live, pack.target, 6.5, dt);
        if (dP > 200) { pack.mode = 'roam'; newRoamTarget(pack, leader); }
        break;
      }
      case 'stalk':
        if (!canStalk) { pack.mode = 'roam'; break; }
        if (P.nearFire) { retreat(pack, leader); break; }
        pack.target.set(P.x, 0, P.z);
        steerFollow(live, pack.target, 4.2, dt, 40);
        if (dP < 48) { pack.mode = 'circle'; pack.modeT = R(20, 35); pack.circleA = Math.atan2(leader.position.x - P.x, leader.position.z - P.z); pack.growlT = R(3, 6); }
        break;
      case 'circle':
      case 'attack': {
        if (!canStalk || !P.alive) { pack.mode = 'roam'; newRoamTarget(pack, leader); break; }
        if (P.nearFire) { retreat(pack, leader); break; }
        pack.circleA += dt * 0.16;
        pack.growlT -= dt;
        if (pack.growlT <= 0) { pack.growlT = R(5, 10); sfx.growl(live[Math.floor(rng() * live.length)].position); }
        for (let i = 0; i < live.length; i++) {
          const m = live[i];
          if (pack.mode === 'attack' && m === pack.attacker) continue;
          const ang = pack.circleA + i * TAU / live.length, rad = (pack.mode === 'attack' ? 18 : 26) + i * 3;
          steerTo(m, P.x + Math.sin(ang) * rad, P.z + Math.cos(ang) * rad, 4, 1);
          m.headTarget = 0.35; m.tailTarget = -0.2; m.foldTarget = 0;
        }
        if (pack.mode === 'circle' && pack.modeT <= 0) {
          pack.mode = 'attack'; pack.attacker = live[Math.floor(rng() * live.length)]; pack.modeT = 9;
          sfx.growl(pack.attacker.position);
        }
        if (pack.mode === 'attack') {
          const at = pack.attacker;
          if (!at || !at.alive) { pack.mode = 'circle'; pack.modeT = R(8, 15); break; }
          at.headTarget = 0.2; at.tailTarget = 0.2;
          const dd = Math.hypot(at.position.x - P.x, at.position.z - P.z);
          steerTo(at, P.x, P.z, 10.5, 0.2);
          if (dd < 1.7) bite(pack, at);
          else if (pack.modeT <= 0) { pack.mode = 'circle'; pack.modeT = R(10, 20); }
        }
        break;
      }
      case 'scavenge': {
        const c = pack.carcass;
        if (!c || c.butchered || !P.night) { pack.carcass = null; pack.mode = 'roam'; newRoamTarget(pack, leader); break; }
        if (canStalk && !P.nearFire && dP < 120) { pack.carcass = null; pack.mode = 'stalk'; break; }
        if (dP < 35 && P.alive) { pack.carcass = null; pack.mode = 'avoid'; pack.threat.set(P.x, 0, P.z); break; }
        let feeding = 0;
        for (let i = 0; i < live.length; i++) {
          const m = live[i], ang = i * TAU / live.length + 0.3;
          if (steerTo(m, c.position.x + Math.sin(ang) * 1.3, c.position.z + Math.cos(ang) * 1.3, 3, 0.6)) {
            m.targetHeading = Math.atan2(c.position.x - m.position.x, c.position.z - m.position.z); m.headTarget = 1.0; feeding++;
          } else m.headTarget = 0.3;
        }
        if (feeding) carcasses.scavenge(c, dt * feeding / 240);
        if (pack.modeT <= 0) { pack.carcass = null; pack.mode = 'roam'; newRoamTarget(pack, leader); }
        break;
      }
      case 'retreat':
      case 'flee': {
        const away = Math.atan2(leader.position.x - pack.threat.x, leader.position.z - pack.threat.z);
        pack.target.set(leader.position.x + Math.sin(away) * 40, 0, leader.position.z + Math.cos(away) * 40);
        steerFollow(live, pack.target, pack.mode === 'flee' ? 10 : 6, dt);
        const dT = Math.hypot(leader.position.x - pack.threat.x, leader.position.z - pack.threat.z);
        if (dT > (pack.mode === 'flee' ? 260 : 130) || pack.modeT < -30) { pack.mode = 'roam'; pack.modeT = 0; newRoamTarget(pack, leader); }
        break;
      }
    }
    // Resting wolves lie down
    for (const m of live) {
      if (pack.mode === 'rest') { m.targetSpeed = 0; m.foldTarget = 1; m.headTarget = 0.1; m.tailTarget = 0; }
      else if (pack.mode !== 'scavenge') m.foldTarget = 0;
    }
  }
  function retreat(pack, leader) {
    pack.mode = 'retreat'; pack.modeT = 0; pack.threat.set(P.fireX || P.x, 0, P.fireZ || P.z); void leader;
  }
  function newRoamTarget(pack, leader) {
    pack.target.copy(findPoint(['forest', 'ridge', 'meadow'], leader.position, 150, 450, 30) || leader.position);
  }
  // Move the pack: leader steers to target, followers trail behind in a loose file. Returns true when the leader arrives.
  function steerFollow(live, target, speed, dt, arrive = 3) {
    const L = live[0];
    const arrived = steerTo(L, target.x, target.z, speed, arrive);
    L.headTarget = 0.25; L.tailTarget = -0.1;
    for (let i = 1; i < live.length; i++) {
      const m = live[i], back = 2.5 * i, side = (i % 2 ? 1.6 : -1.6);
      const fx = L.position.x - Math.sin(L.heading) * back + Math.cos(L.heading) * side;
      const fz = L.position.z - Math.cos(L.heading) * back - Math.sin(L.heading) * side;
      const d = Math.hypot(fx - m.position.x, fz - m.position.z);
      if (d < 1.2) { m.targetSpeed = L.speed * 0.9; m.targetHeading = L.heading; }
      else steerTo(m, fx, fz, Math.min(speed * 1.35, speed + d * 0.3), 0.5);
      m.headTarget = 0.3; m.tailTarget = -0.1;
    }
    return arrived;
  }
  function bite(pack, w) {
    const dmg = R(0.12, 0.2);
    game.stats?.damage?.(dmg, 'a wolf attack');
    if (game.stats && typeof game.stats.bleeding01 === 'number') game.stats.bleeding01 = Math.min(1, game.stats.bleeding01 + 0.2);
    sfx.growl(w.position);
    game.ui?.toast?.('A wolf lunges out of the dark and bites you!', 3);
    game.events?.emit?.('wolfAttack', { position: w.position.clone(), amount01: dmg });
    // Knock the camera a little
    if (game.player) { game.player.pitch += R(-0.08, 0.08); game.player.yaw += R(-0.15, 0.15); }
    pack.attacksDone++;
    w.targetHeading = headingAway(w, P.x, P.z); w.speed = 6;
    if (pack.attacksDone >= 3) { pack.mode = 'flee'; pack.threat.set(P.x, 0, P.z); pack.stalkTonight = false; }
    else { pack.mode = 'circle'; pack.modeT = R(10, 20); }
    pack.attacker = null;
  }
  function packFlee(tx, tz) {
    const pack = wildlife.pack; if (!pack) return;
    pack.mode = 'flee'; pack.modeT = 0; pack.threat.set(tx, 0, tz); pack.stalkTonight = false; pack.attacker = null; pack.carcass = null;
  }

  // ---- Damage and death ----
  function kill(a) {
    if (!a.alive) return;
    a.alive = false; a.state = 'dead'; a.deadT = 0; a.speed = 0; a.targetSpeed = 0; a.bleed = 0;
    a.rollDir = rng() < 0.5 ? 1 : -1;
    game.events?.emit?.('animalKilled', { species: a.species, position: a.position.clone() });
    if (a.herd) startFlee(a.herd.members.find((m) => m.alive) || a, P.x, P.z);
    if (a.species === 'wolf') packFlee(P.x, P.z);
  }
  function applyHit(a, damage01, kind, point, zone) {
    if (!a.alive) return { killed: false };
    const dmg = damage01 * (ZONE_MUL[zone] ?? 1);
    a.health -= dmg; a.lastHitT = game.time;
    if (point) blood.splash(point.x, point.z, 6, 0.6);
    if (a.species === 'wolf') sfx.yelp(a.position);
    if (a.species === 'hare') sfx.squeak(a.position);
    if (a.health <= 0) { kill(a); return { killed: true, zone }; }
    a.bleed = Math.max(a.bleed, 0.015 + dmg * 0.03);
    if (a.species === 'wolf') { packFlee(P.x, P.z); a.state = 'pack'; }
    else startFlee(a, P.x, P.z);
    return { killed: false, zone };
  }
  wildlife.kill = kill;

  // ---- Hit test (sphere tests against each living animal's body parts) ----
  const oc = new THREE.Vector3(), cen = new THREE.Vector3();
  function hitTest(origin, dir, maxDist = 250) {
    let best = null, bestT = maxDist;
    for (const a of animals) {
      if (!a.alive) continue;
      const sp = a.spec, s = sp.s;
      // Broad phase
      cen.set(a.position.x, a.position.y + 0.8 * s, a.position.z);
      oc.copy(cen).sub(origin); const along = oc.dot(dir);
      if (along < -2 || along > maxDist + 3) continue;
      if (oc.lengthSq() - along * along > (1.6 * s) * (1.6 * s)) continue;
      const sh = Math.sin(a.heading), ch = Math.cos(a.heading);
      const [hpy, hpz] = HEAD_PIVOT[a.species];
      for (const hs of sp.hits) {
        let ly = hs.y * s, lz = hs.z * s;
        if (hs.zone === 'head') { // follow the lowered head when grazing
          const dy = ly - hpy * s, dz = lz - hpz * s, c = Math.cos(a.head), si = Math.sin(a.head);
          ly = hpy * s + c * dy - si * dz; lz = hpz * s + si * dy + c * dz;
        }
        if (a.fold > 0.5) ly -= 0.55 * s * a.fold * (a.species === 'hare' ? 0.2 : 1);
        cen.set(a.position.x + sh * lz, a.position.y + ly + (a.yOff || 0), a.position.z + ch * lz);
        oc.copy(origin).sub(cen);
        const r = hs.r * s, b = oc.dot(dir), c2 = oc.lengthSq() - r * r, disc = b * b - c2;
        if (disc < 0) continue;
        const t = -b - Math.sqrt(disc);
        if (t > 0 && t < bestT) { bestT = t; best = { a, zone: hs.zone }; }
      }
    }
    if (!best) return null;
    const point = origin.clone().addScaledVector(dir, bestT);
    const a = best.a, zone = best.zone;
    return { distance: bestT, point, animal: a, zone, applyHit: (damage01, kind = 'rifle') => applyHit(a, damage01, kind, point, zone) };
  }

  // ---- Events ----
  game.events?.on?.('shot', ({ position, loudnessM = 900 }) => {
    if (!position) return;
    for (const a of animals) {
      if (!a.alive) continue;
      const d = Math.hypot(a.position.x - position.x, a.position.z - position.z);
      if (d > loudnessM) continue;
      if (a.species === 'wolf') continue;
      if (d < loudnessM * 0.33 || (a.species === 'hare' && d < 120)) startFlee(a, position.x, position.z, true);
      else { a.awareness = Math.max(a.awareness, 0.6); a.threat.set(position.x, 0, position.z); if (a.state !== 'flee' && a.species !== 'hare') { a.prevState = 'graze'; a.state = 'alert'; a.stateT = R(6, 12); } }
    }
    const pack = wildlife.pack;
    if (pack) {
      const L = pack.members.find((m) => m.alive);
      if (L && Math.hypot(L.position.x - position.x, L.position.z - position.z) < loudnessM * 0.6) packFlee(position.x, position.z);
    }
  });

  // ---- Instance writing ----
  function writeInstance(a) {
    if (a.slot < 0) return;
    const o = a.object3d, sp = a.spec, s = sp.s;
    let yOff = 0;
    if (a.alive) {
      yOff = Math.abs(Math.sin(a.phase)) * 0.22 * s * a.bound * clamp(a.speed / sp.run, 0, 1) * (a.species === 'hare' ? 0.5 : 1);
      yOff -= a.fold * (a.species === 'hare' ? 0.03 : a.species === 'wolf' ? 0.45 : 0.62 * s);
      o.rotation.set(a.pitch + Math.sin(a.phase) * 0.12 * a.bound * clamp(a.speed / sp.run, 0, 1), a.heading, 0);
    } else {
      yOff = sp.torsoHalfW * s * Math.sin(a.roll) * 0.95 - 0.06 * s;
      o.rotation.set(0, a.heading, a.roll * a.rollDir);
    }
    a.yOff = yOff;
    o.position.set(a.position.x, a.position.y + yOff, a.position.z);
    o.updateMatrix();
    a.sm.write(a.slot, o.matrix, a.phase, a.alive ? a.amp || 0 : 0, a.head, a.tail, a.bound, a.alive ? a.fold : 0);
  }

  const bodyLocal = new THREE.Vector3();
  function updateDead(a, dt) {
    a.deadT += dt;
    if (a.roll < Math.PI / 2) {
      a.roll = Math.min(Math.PI / 2, a.roll + dt * (1.2 + a.deadT * 6));
      if (a.roll >= Math.PI / 2 && !a.carcass) {
        writeInstance(a);
        bodyLocal.set(0, SPEC[a.species].hits[0].y * a.spec.s, 0);
        a.carcassPos.copy(bodyLocal.applyMatrix4(a.object3d.matrix));
        a.carcass = carcasses.create(a);
      }
    }
    a.head += (0.5 - a.head) * Math.min(1, dt * 3);
  }

  // ---- Main update ----
  function update(dt) {
    if (!game.player) return;
    updateContext();
    if (!wildlife.freezeAI) packUpdate(dt);
    for (let i = animals.length - 1; i >= 0; i--) {
      const a = animals[i];
      a.dist = Math.hypot(a.position.x - P.x, a.position.z - P.z);
      let adt = dt;
      if (a.dist > 300) { a.lodAcc += dt; if (a.lodAcc < 0.5) continue; adt = a.lodAcc; }
      a.lodAcc = 0;
      if (!a.alive) { updateDead(a, adt); writeInstance(a); continue; }
      if (a.bleed > 0) {
        a.health -= a.bleed * adt;
        a.bloodAcc += a.speed * adt + adt * 0.3;
        if (a.bloodAcc > 2.5 + rng() * 2) { a.bloodAcc = 0; blood.drop(a.position.x + R(-0.3, 0.3), a.position.z + R(-0.3, 0.3), 0.07 + a.bleed * 3); }
        if (a.health <= 0) { kill(a); writeInstance(a); continue; }
      }
      if (wildlife.freezeAI) { writeInstance(a); continue; }
      if (a.species === 'hare') thinkHare(a, adt);
      else if (a.species === 'wolf') { /* driven by packUpdate */ if (a.state !== 'pack') a.state = 'pack'; }
      else thinkCervid(a, adt);
      locomote(a, adt, a.dist < 150);
      // Smooth pose
      const k = Math.min(1, adt * 4);
      a.head += (a.headTarget - a.head) * k; a.tail += (a.tailTarget - a.tail) * Math.min(1, adt * 6);
      a.fold += (a.foldTarget - a.fold) * Math.min(1, adt * 1.5);
      if (a.stomp > 0) { a.stomp -= adt; a.phase = Math.sin(a.stomp * 12) * 0.8; a.amp = 0.5; }
      if (a.dist < 200) {
        const s = a.spec.s, L = 0.6 * s, fx = Math.sin(a.heading) * L, fz = Math.cos(a.heading) * L;
        const hf = world.heightAt(a.position.x + fx, a.position.z + fz), hb = world.heightAt(a.position.x - fx, a.position.z - fz);
        a.pitch += (-Math.atan2(hf - hb, 2 * L) * 0.8 - a.pitch) * k;
      }
      writeInstance(a);
    }
    for (const m of Object.values(meshes)) m.commit();
    blood.update(dt);
    carcasses.update(dt);
  }

  // ---- Debug and test helpers ----
  game.debug = game.debug || {};
  game.debug.spawnAnimal = (species, x, z, opts = {}) => {
    if (!SPEC[species]) return null;
    if (species === 'wolf') {
      const pack = wildlife.pack;
      const a = makeAnimal('wolf', x, z); if (!a) return null;
      a.pack = pack; a.state = 'pack'; pack.members.unshift(a); return a;
    }
    const herd = (species === 'deer' || species === 'elk') ? { species, members: [], home: new THREE.Vector3(x, 0, z), bed: null, fleeHeading: 0 } : null;
    const a = makeAnimal(species, x, z, { male: !!opts.male, herd });
    if (!a) return null;
    if (herd) { herd.members.push(a); herd.bed = findPoint(['forest'], herd.home, 25, 120, 20) || herd.home.clone(); a.bed = herd.bed; herds.push(herd); a.state = 'graze'; a.stateT = 30; }
    if (opts.heading != null) { a.heading = a.targetHeading = opts.heading; }
    return a;
  };
  game.debug.nearestAnimal = (species = null) => {
    let best = null, bd = Infinity;
    const p = game.player.position;
    for (const a of animals) {
      if (species && a.species !== species) continue;
      const d = Math.hypot(a.position.x - p.x, a.position.z - p.z);
      if (d < bd) { bd = d; best = a; }
    }
    return best ? { animal: best, distance: bd } : null;
  };
  game.debug.forceWolfStalk = () => { const pk = wildlife.pack; if (pk) { pk.stalkTonight = true; pk.forced = true; pk.nightKey = -1; } };
  game.debug.wildlifeCounts = () => animals.reduce((m, a) => { m[a.species] = (m[a.species] || 0) + 1; return m; }, {});

  Object.assign(wildlife, { hitTest, update, startFlee, packFlee });
  return wildlife;
}
