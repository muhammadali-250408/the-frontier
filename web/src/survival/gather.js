// World pickups: deadfall, tinder, stones, berry bushes, camas, cedar bark. One InstancedMesh per kind.
// Only pickups within REG_RADIUS of the player are registered with game.interact (rescanned once a second).
import { mergeParts, placed, jitter, makeMulti } from './util.js';

const REG_RADIUS = 150;

export function createGather(game, S) {
  const { THREE, scene, world } = game;
  const rng = game.rng.makeRng((game.params?.seed ?? 1851) * 31 + 7);
  const kinds = buildKinds(THREE);
  const pickups = [];
  const dummy = new THREE.Object3D(), zero = new THREE.Matrix4().makeScale(0, 0, 0);

  const trees = Array.isArray(world.trees) ? world.trees : null;
  const treeXZ = (t) => t.position ? [t.position.x, t.position.z] : [t.x, t.z];
  const isCedar = (t) => /cedar/i.test(t.species || t.type || t.kind || '');
  const cedars = trees ? trees.filter(isCedar) : [];

  const ground = (x, z) => world.heightAt(x, z);
  const dry = (x, z) => !(world.waterDepthAt?.(x, z) > 0.02) && world.waterSurfaceAt?.(x, z) == null;
  function landPoint(opts, biomes) {
    for (let i = 0; i < 10; i++) {
      let p = null;
      try { p = world.randomLandPoint?.(rng, opts); } catch (e) { p = null; }
      if (!p) { const h = world.size / 2 - 20; p = new THREE.Vector3((rng() - 0.5) * 2 * h, 0, (rng() - 0.5) * 2 * h); }
      if (!dry(p.x, p.z)) continue;
      const b = world.biomeAt?.(p.x, p.z);
      if (biomes && b && !biomes.includes(b) && i < 7) continue;
      return p;
    }
    return null;
  }
  function nearTree(list, minR, maxR) {
    if (!list || !list.length) return null;
    for (let i = 0; i < 4; i++) {
      const [tx, tz] = treeXZ(list[Math.floor(rng() * list.length)]);
      const a = rng() * Math.PI * 2, r = minR + rng() * (maxR - minR);
      const x = tx + Math.cos(a) * r, z = tz + Math.sin(a) * r;
      if (dry(x, z)) return new THREE.Vector3(x, 0, z);
    }
    return null;
  }

  // Spawn plan per kind
  const plan = {
    stick: () => (trees && rng() < 0.7 ? nearTree(trees, 1.2, 5) : null) || landPoint({ biome: 'forest', minDistFromWater: 6 }, ['forest', 'meadow']),
    tinder: () => (trees && rng() < 0.85 ? nearTree(trees, 0.8, 3) : null) || landPoint({ biome: 'forest', minDistFromWater: 8 }, ['forest']),
    stone: () => landPoint({ biome: 'riverbank', maxDistFromWater: 8 }, ['riverbank']),
    bush: () => (trees && rng() < 0.5 ? nearTree(trees, 3, 9) : null) || landPoint({ biome: 'forest', minDistFromWater: 5 }, ['forest', 'meadow', 'riverbank']),
    camas: () => landPoint({ biome: 'meadow', minDistFromWater: 10, maxSlopeDeg: 12 }, ['meadow']),
    bark: () => (cedars.length ? nearTree(cedars, 0.7, 1.6) : null) || landPoint({ biome: 'forest', minDistFromWater: 8 }, ['forest']),
  };
  const counts = { stick: 320, tinder: 200, stone: 150, bush: 110, camas: 110, bark: 130 };

  // A guaranteed handful near spawn so a first fire is reachable before dark.
  const sp = world.spawnPoint;
  function nearSpawn(minR, maxR, landward) {
    for (let i = 0; i < 30; i++) {
      const a = rng() * Math.PI * 2, r = minR + rng() * (maxR - minR);
      const x = sp.x + Math.cos(a) * r, z = sp.z + Math.sin(a) * r;
      if (!dry(x, z)) continue;
      if (landward && world.biomeAt?.(x, z) === 'riverbank' && i < 20) continue;
      return new THREE.Vector3(x, 0, z);
    }
    return null;
  }
  const near = { stick: [8, 6, 45], tinder: [5, 6, 45], stone: [4, 3, 25], bush: [3, 10, 50], bark: [4, 8, 50], camas: [3, 10, 60] };

  for (const key in kinds) {
    const k = kinds[key];
    const list = [];
    const [nn, r0, r1] = near[key] || [0];
    for (let i = 0; i < nn; i++) { const p = nearSpawn(r0, r1, key !== 'stone'); if (p) list.push(p); }
    for (let i = 0; i < counts[key]; i++) { const p = plan[key](); if (p) list.push(p); }
    k.mesh = new THREE.InstancedMesh(k.geom, k.mat, list.length);
    k.mesh.castShadow = false; k.mesh.receiveShadow = true; k.mesh.frustumCulled = false;
    if (k.extraGeom) { k.extra = new THREE.InstancedMesh(k.extraGeom, k.extraMat, list.length); k.extra.frustumCulled = false; scene.add(k.extra); }
    k.mesh.userData.survival = true; if (k.extra) k.extra.userData.survival = true;
    scene.add(k.mesh);
    list.forEach((p, i) => {
      p.y = ground(p.x, p.z);
      const s = k.scale[0] + rng() * (k.scale[1] - k.scale[0]);
      dummy.position.set(p.x, p.y + (k.yOff || 0), p.z); dummy.rotation.set(0, rng() * Math.PI * 2, 0); dummy.scale.setScalar(s);
      dummy.updateMatrix();
      const pu = { kind: k, key, index: i, base: dummy.matrix.clone(), available: true, respawnAt: 0, registered: false, obj: null };
      pu.obj = {
        position: new THREE.Vector3(p.x, p.y + 0.15 * s + (k.yOff || 0), p.z), radius: k.radius * s,
        label: k.labelFn, onUse: () => take(pu), enabled: () => pu.available,
      };
      k.mesh.setMatrixAt(i, pu.base); k.extra?.setMatrixAt(i, pu.base);
      pickups.push(pu);
    });
    k.mesh.instanceMatrix.needsUpdate = true; if (k.extra) k.extra.instanceMatrix.needsUpdate = true;
  }

  function setVisible(pu, vis) {
    const target = pu.kind.extra || pu.kind.mesh; // bushes keep the shrub, lose the berries
    target.setMatrixAt(pu.index, vis ? pu.base : zero);
    target.instanceMatrix.needsUpdate = true;
  }

  function take(pu) {
    if (!pu.available) return;
    const k = pu.kind;
    const n = 1 + (k.extraYield ? Math.floor(rng() * (k.extraYield + 1)) : 0);
    const got = game.inventory.add(k.item, n);
    if (got <= 0) { game.ui?.toast?.('You cannot carry any more.', 2); return; }
    pu.available = false; pu.respawnAt = (game.clock.totalHours ?? 0) + k.respawnH * (0.8 + rng() * 0.5);
    setVisible(pu, false);
    game.ui?.toast?.(`+${got} ${game.items.get(k.item).name.toLowerCase()}`, 1.6);
    game.audio?.burst?.({ duration: 0.12, gain: 0.22, freq: k.sound, type: 'bandpass', q: 1.2 });
    S.onGathered?.(k.item);
  }

  let scanT = 0;
  const gather = {
    pickups,
    update(dt) {
      scanT -= dt; if (scanT > 0) return; scanT = 1;
      const pp = game.player.position, now = game.clock.totalHours ?? 0, r2 = REG_RADIUS * REG_RADIUS;
      for (const pu of pickups) {
        if (!pu.available && now >= pu.respawnAt) { pu.available = true; setVisible(pu, true); }
        const dx = pu.obj.position.x - pp.x, dz = pu.obj.position.z - pp.z;
        const want = pu.available && dx * dx + dz * dz < r2;
        if (want && !pu.registered) { game.interact.register(pu.obj); pu.registered = true; }
        else if (!want && pu.registered) { game.interact.unregister(pu.obj); pu.registered = false; }
      }
    },
  };
  return gather;
}

function buildKinds(THREE) {
  const lam = (opts) => new THREE.MeshLambertMaterial({ vertexColors: true, ...opts });
  const cyl = (r0, r1, h, s = 5) => new THREE.CylinderGeometry(r0, r1, h, s, 1);

  // Deadfall branch: main limb lying on the ground with two side twigs.
  const stickG = mergeParts(THREE, [
    { geom: placed(cyl(0.03, 0.045, 1.5), 0, 0.04, 0, 0, 0, Math.PI / 2), color: 0x5a4632 },
    { geom: placed(cyl(0.012, 0.02, 0.45), 0.25, 0.07, 0.15, 0, 0.6, Math.PI / 2.6), color: 0x4e3c2a },
    { geom: placed(cyl(0.01, 0.017, 0.35), -0.35, 0.06, -0.1, 0, -0.8, Math.PI / 2.4), color: 0x4e3c2a },
  ]);
  // Tinder: a tuft of dry grass and shredded bark.
  const tParts = [];
  for (let i = 0; i < 9; i++) { const a = i / 9 * Math.PI * 2; tParts.push({ geom: placed(new THREE.ConeGeometry(0.03, 0.22, 3), Math.cos(a) * 0.05, 0.09, Math.sin(a) * 0.05, Math.sin(a) * 0.5, a, Math.cos(a) * 0.5), color: i % 3 ? 0xb59a5c : 0x8f7444 }); }
  tParts.push({ geom: placed(new THREE.IcosahedronGeometry(0.08, 0), 0, 0.04, 0, 0, 0, 0, 1.4, 0.5, 1.4), color: 0xa08550 });
  const tinderG = mergeParts(THREE, tParts);
  // Stone: rounded river cobble(s).
  const stoneG = mergeParts(THREE, [
    { geom: placed(jitter(new THREE.IcosahedronGeometry(0.13, 1), 1, 0.35), 0, 0.06, 0, 0, 0, 0, 1.2, 0.6, 1), color: 0x8a8780 },
    { geom: placed(jitter(new THREE.IcosahedronGeometry(0.08, 1), 2, 0.3), 0.2, 0.03, 0.08, 0, 0, 0, 1, 0.6, 1.1), color: 0x77736a },
  ]);
  // Berry bush (salal/huckleberry): clumps of foliage; berries are a second instanced mesh.
  const bParts = [];
  for (let i = 0; i < 5; i++) { const a = i * 2.4; bParts.push({ geom: placed(jitter(new THREE.IcosahedronGeometry(0.32, 1), 3 + i, 0.4), Math.cos(a) * 0.25, 0.3 + (i % 2) * 0.12, Math.sin(a) * 0.25, 0, a, 0, 1, 0.8, 1), color: i % 2 ? 0x2f4a24 : 0x3b5a2a }); }
  const bushG = mergeParts(THREE, bParts);
  const berryParts = [];
  for (let i = 0; i < 15; i++) { const a = i * 2.39996, r = 0.3 + (i % 4) * 0.06; berryParts.push({ geom: placed(new THREE.IcosahedronGeometry(0.03, 0), Math.cos(a) * r, 0.22 + ((i * 7) % 5) * 0.08, Math.sin(a) * r), color: i % 3 ? 0x2a1f4a : 0xb8542a }); }
  const berriesG = mergeParts(THREE, berryParts);
  // Camas: autumn tuft of strap leaves with a dry seed stalk.
  const cParts = [];
  for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI * 2; cParts.push({ geom: placed(new THREE.BoxGeometry(0.025, 0.3, 0.004), Math.cos(a) * 0.03, 0.14, Math.sin(a) * 0.03, Math.sin(a) * 0.45, a, Math.cos(a) * 0.45), color: 0x8a8f4a }); }
  cParts.push({ geom: placed(cyl(0.004, 0.006, 0.5, 3), 0, 0.25, 0), color: 0x9a7f52 });
  cParts.push({ geom: placed(new THREE.ConeGeometry(0.02, 0.1, 4), 0, 0.52, 0), color: 0x6e5a3a });
  const camasG = mergeParts(THREE, cParts);
  // Cedar bark strips: long reddish fibrous strips.
  const kParts = [];
  for (let i = 0; i < 4; i++) kParts.push({ geom: placed(new THREE.BoxGeometry(0.9, 0.015, 0.07), 0, 0.012 + i * 0.012, (i - 1.5) * 0.06, 0, (i - 1.5) * 0.25, 0), color: i % 2 ? 0x7a3f22 : 0x95532e });
  const barkG = mergeParts(THREE, kParts);

  const L = (t) => () => t;
  return {
    stick: { item: 'stick', geom: stickG, mat: lam(), scale: [0.8, 1.25], radius: 0.7, labelFn: L('Pick up deadfall branch'), respawnH: 40, sound: 300 },
    tinder: { item: 'tinder', geom: tinderG, mat: lam(), scale: [0.9, 1.3], radius: 0.45, labelFn: L('Gather dry tinder'), respawnH: 30, sound: 2500, extraYield: 1 },
    stone: { item: 'stone', geom: stoneG, mat: lam(), scale: [0.8, 1.4], radius: 0.45, labelFn: L('Pick up stone'), respawnH: 200, sound: 900 },
    bush: { item: 'berries', geom: bushG, mat: lam(), extraGeom: berriesG, extraMat: lam(), scale: [0.8, 1.3], radius: 0.8, labelFn: L('Pick berries'), respawnH: 24, sound: 1800, extraYield: 2, yOff: 0 },
    camas: { item: 'camas_bulb', geom: camasG, mat: lam(), scale: [0.9, 1.3], radius: 0.45, labelFn: L('Dig camas bulbs'), respawnH: 120, sound: 600, extraYield: 2 },
    bark: { item: 'cedar_bark', geom: barkG, mat: lam(), scale: [0.9, 1.2], radius: 0.6, labelFn: L('Strip cedar bark'), respawnH: 60, sound: 1200, extraYield: 1 },
  };
}
