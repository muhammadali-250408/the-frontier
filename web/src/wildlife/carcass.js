// Blood trails (instanced ground decals) and carcasses (butchering via game.interact, remains that rot away).

export const YIELDS = {
  deer: { name: 'deer', seconds: 6, items: [['raw_venison', 4], ['deer_hide', 1]] },
  elk: { name: 'elk', seconds: 10, items: [['raw_venison', 8], ['elk_hide', 1]] },
  hare: { name: 'hare', seconds: 2.5, items: [['raw_hare', 1], ['hare_pelt', 1]] },
  wolf: { name: 'wolf', seconds: 5, items: [['wolf_pelt', 1]] },
};

const ITEM_DEFS = {
  raw_venison: { name: 'Raw venison', weightKg: 0.5, food: { kcal: 550, cooked: false, spoilsHours: 48 } },
  deer_hide: { name: 'Deer hide', weightKg: 2.5 },
  elk_hide: { name: 'Elk hide', weightKg: 6 },
  raw_hare: { name: 'Raw hare', weightKg: 0.7, food: { kcal: 450, cooked: false, spoilsHours: 36 } },
  hare_pelt: { name: 'Hare pelt', weightKg: 0.15 },
  wolf_pelt: { name: 'Wolf pelt', weightKg: 3 },
};

export function ensureItems(game) {
  const items = game.items;
  if (!items?.define) return;
  for (const [id, def] of Object.entries(ITEM_DEFS)) {
    let have = null;
    try { have = items.get?.(id); } catch (e) { have = null; }
    if (!have) { try { items.define({ id, ...def }); } catch (e) { /* registry may reject duplicates */ } }
  }
}

export function createBlood(game) {
  const { THREE, scene, world } = game;
  const MAX = 300;
  const geo = new THREE.CircleGeometry(1, 7).rotateX(-Math.PI / 2);
  const mat = new THREE.MeshLambertMaterial({ color: 0x4a0606, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 });
  const mesh = new THREE.InstancedMesh(geo, mat, MAX);
  mesh.frustumCulled = false; mesh.receiveShadow = true;
  const zero = new THREE.Matrix4().makeScale(0, 0, 0);
  for (let i = 0; i < MAX; i++) mesh.setMatrixAt(i, zero);
  mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
  scene.add(mesh);
  const drops = []; // {x,y,z,size,rot,age,life}
  let next = 0;
  const m = new THREE.Matrix4(), q = new THREE.Quaternion(), p = new THREE.Vector3(), s = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0);
  const LIFE = 360; // real seconds before a drop has faded away
  function write(i) {
    const d = drops[i];
    const k = d.age < LIFE - 60 ? 1 : Math.max(0, (LIFE - d.age) / 60);
    q.setFromAxisAngle(up, d.rot); p.set(d.x, d.y, d.z); s.set(d.size * k * d.sx, 1, d.size * k);
    m.compose(p, q, s); mesh.setMatrixAt(i, m);
  }
  return {
    mesh,
    drop(x, z, size = 0.12) {
      const y = world.heightAt(x, z) + 0.025;
      if ((world.waterDepthAt?.(x, z) ?? 0) > 0.02) return;
      const i = next; next = (next + 1) % MAX;
      drops[i] = { x, y, z, size: size * (0.7 + Math.random() * 0.6), sx: 0.6 + Math.random() * 0.8, rot: Math.random() * 6.28, age: 0 };
      write(i); mesh.instanceMatrix.needsUpdate = true;
    },
    splash(x, z, n = 5, spread = 0.5) { for (let k = 0; k < n; k++) this.drop(x + (Math.random() - 0.5) * spread * 2, z + (Math.random() - 0.5) * spread * 2, 0.08 + Math.random() * 0.12); },
    count: () => drops.filter((d) => d && d.age < LIFE).length,
    update(dt) {
      let dirty = false;
      for (let i = 0; i < drops.length; i++) {
        const d = drops[i]; if (!d || d.age >= LIFE) continue;
        d.age += dt;
        if (d.age > LIFE - 60) { write(i); dirty = true; }
      }
      if (dirty) mesh.instanceMatrix.needsUpdate = true;
    },
  };
}

export function createCarcasses(game, wildlife) {
  const { THREE, scene } = game;
  const list = [];
  // Remains: a dark gut pile and a few rib arcs, shared geometry and material.
  const remainsGeo = (() => {
    const parts = [];
    const lump = new THREE.SphereGeometry(1, 7, 5);
    const add = (g, x, y, z, sx, sy, sz, rx = 0, ry = 0) => {
      const gg = g.clone(); gg.scale(sx, sy, sz); gg.rotateX(rx); gg.rotateY(ry); gg.translate(x, y, z); parts.push(gg.index ? gg.toNonIndexed() : gg);
    };
    add(lump, 0, 0.05, 0, 0.35, 0.12, 0.45); add(lump, 0.25, 0.04, 0.3, 0.18, 0.08, 0.2); add(lump, -0.2, 0.04, -0.35, 0.2, 0.07, 0.15);
    const rib = new THREE.TorusGeometry(0.22, 0.02, 4, 8, Math.PI);
    for (let k = 0; k < 5; k++) add(rib, 0.0, 0.02, -0.25 + k * 0.12, 1, 1, 1, 0, Math.PI / 2);
    let n = 0; for (const g of parts) n += g.attributes.position.count;
    const pos = new Float32Array(n * 3), nor = new Float32Array(n * 3); let o = 0;
    for (const g of parts) { pos.set(g.attributes.position.array, o * 3); nor.set(g.attributes.normal.array, o * 3); o += g.attributes.position.count; }
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(pos, 3)); geo.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
    return geo;
  })();
  const remainsMat = new THREE.MeshStandardMaterial({ color: 0x5a1c16, roughness: 0.6 });
  const tmp = new THREE.Vector3();

  function nowH() { return game.clock?.totalHours ?? (game.time / 3600); }

  function create(animal) {
    const y = YIELDS[animal.species] || YIELDS.deer;
    const c = {
      animal, species: animal.species, position: animal.carcassPos.clone(), radius: animal.species === 'hare' ? 0.6 : 1.2,
      butchering: false, progress: 0, butchered: false, scavenged01: 0, remains: null, expiresH: nowH() + 48,
    };
    c.label = () => {
      if (c.butchering) return `Butchering ${y.name}... ${Math.floor(c.progress / y.seconds * 100)}%`;
      const hasKnife = game.inventory?.has ? game.inventory.has('knife') : true;
      return hasKnife ? `Butcher ${y.name}` : `Butcher ${y.name} (needs a knife)`;
    };
    c.onUse = () => {
      if (c.butchered || c.butchering) return;
      const hasKnife = game.inventory?.has ? game.inventory.has('knife') : true;
      if (!hasKnife) { game.ui?.toast?.(`You need a knife to butcher the ${y.name}.`, 3); return; }
      c.butchering = true; c.progress = 0;
    };
    c.enabled = () => !c.butchered;
    game.interact?.register?.(c);
    list.push(c);
    return c;
  }

  function finish(c) {
    const y = YIELDS[c.species] || YIELDS.deer;
    c.butchering = false; c.butchered = true;
    game.interact?.unregister?.(c);
    const got = [];
    const meatFactor = 1 - c.scavenged01;
    let short = false;
    for (const [id, n0] of y.items) {
      const isMeat = id.startsWith('raw_');
      const n = isMeat ? Math.max(0, Math.round(n0 * meatFactor)) : n0;
      if (n <= 0) continue;
      const added = game.inventory?.add ? game.inventory.add(id, n) : n;
      if (added < n) short = true;
      if (added > 0) got.push(`${added} ${game.items?.get?.(id)?.name?.toLowerCase?.() || id.replace(/_/g, ' ')}`);
    }
    game.ui?.toast?.(`You butcher the ${y.name}: ${got.join(', ') || 'nothing worth taking'}.${short ? " You can't carry the rest." : ''}${c.scavenged01 > 0.2 ? ' Wolves had been at it.' : ''}`, 4);
    game.events?.emit?.('animalButchered', { species: c.species, position: c.position.clone() });
    toRemains(c, 12);
  }

  function toRemains(c, hours) {
    wildlife._removeAnimal(c.animal);
    const r = new THREE.Mesh(remainsGeo, remainsMat);
    const s = c.species === 'hare' ? 0.35 : c.species === 'elk' ? 1.4 : 1;
    r.scale.setScalar(s); r.position.copy(c.position); r.position.y = game.world.heightAt(c.position.x, c.position.z);
    r.rotation.y = c.animal.heading; r.receiveShadow = true;
    scene.add(r); c.remains = r; c.expiresH = nowH() + hours;
  }

  return {
    list,
    create,
    update(dt) {
      const p = game.player?.position;
      for (let i = list.length - 1; i >= 0; i--) {
        const c = list[i];
        if (c.butchering) {
          tmp.copy(c.position).sub(p); tmp.y = 0;
          if (!game.player.alive || tmp.length() > 4) { c.butchering = false; c.progress = 0; game.ui?.toast?.('Butchering interrupted.', 2); }
          else { c.progress += dt; if (c.progress >= (YIELDS[c.species] || YIELDS.deer).seconds) finish(c); }
        }
        if (nowH() > c.expiresH) {
          if (!c.butchered) { game.interact?.unregister?.(c); c.butchered = true; toRemains(c, 12); continue; }
          if (c.remains) { scene.remove(c.remains); c.remains = null; }
          list.splice(i, 1);
        }
      }
    },
    // Wolves feeding on an unbutchered carcass.
    scavenge(c, amount) { c.scavenged01 = Math.min(1, c.scavenged01 + amount); if (c.scavenged01 >= 1 && !c.butchered) { game.interact?.unregister?.(c); c.butchered = true; toRemains(c, 12); } },
  };
}
