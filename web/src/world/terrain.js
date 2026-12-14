// World: a 1 km Pacific Northwest river valley. See CONTRACT.md `world`.
// heightAt is a triangle-exact lookup into the cached grid that also builds the rendered mesh,
// so feet sit exactly on the visible ground.
import { makeHeightfield, SIZE, HALF, SEG, N, CELL, smoothstep } from './heightfield.js';
import { makeGroundDetail } from './textures.js';
import { createWater } from './water.js';
import { createVegetation } from './vegetation.js';

function makeColliderGrid() {
  const CS = 8, G = Math.ceil(SIZE / CS) + 2;
  const cells = new Array(G * G);
  let maxR = 0;
  const all = [];
  const out = [];
  const ci = (v) => Math.max(0, Math.min(G - 1, Math.floor((v + HALF) / CS) + 1));
  return {
    all,
    add(x, z, r) {
      const c = { x, z, r }; all.push(c); if (r > maxR) maxR = r;
      const k = ci(z) * G + ci(x); (cells[k] || (cells[k] = [])).push(c);
    },
    // Returns a shared array (valid until the next call).
    near(x, z, r) {
      out.length = 0;
      const R = r + maxR;
      const x0 = ci(x - R), x1 = ci(x + R), z0 = ci(z - R), z1 = ci(z + R);
      for (let gz = z0; gz <= z1; gz++) for (let gx = x0; gx <= x1; gx++) {
        const list = cells[gz * G + gx]; if (!list) continue;
        for (let i = 0; i < list.length; i++) {
          const c = list[i], dx = c.x - x, dz = c.z - z, m = r + c.r;
          if (dx * dx + dz * dz < m * m) out.push(c);
        }
      }
      return out;
    },
  };
}

export async function createWorld(game) {
  const { THREE, scene } = game;
  const seed = game.params.seed | 0;
  const hf = makeHeightfield(game.rng.noise2, game.rng.fbm2, game.rng.makeRng(seed * 7 + 3));
  const { noise2, fbm2 } = game.rng;

  // ---------------- Terrain mesh ----------------
  const pos = new Float32Array(N * N * 3), col = new Float32Array(N * N * 3);
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
    const k = j * N + i;
    pos[k * 3] = -HALF + i * CELL; pos[k * 3 + 1] = hf.H[k]; pos[k * 3 + 2] = -HALF + j * CELL;
  }
  const idx = new Uint32Array(SEG * SEG * 6);
  let o = 0;
  for (let j = 0; j < SEG; j++) for (let i = 0; i < SEG; i++) {
    const a = j * N + i, b = a + N, c = b + 1, d = a + 1;
    idx[o++] = a; idx[o++] = b; idx[o++] = d; idx[o++] = b; idx[o++] = c; idx[o++] = d;
  }
  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  geo.setIndex(new THREE.BufferAttribute(idx, 1));
  geo.computeVertexNormals();
  const nor = geo.attributes.normal.array;

  const C = (h) => new THREE.Color(h);
  const meadowGold = C(0xa08c4e), meadowGreen = C(0x6e7a3c), meadowDry = C(0xb29a5c);
  const needle = C(0x5a4630), moss = C(0x46502c), gravel = C(0x8d887d), gravelWet = C(0x5e5a52);
  const rock = C(0x6f6b64), rockDark = C(0x4b4844), mud = C(0x45392b), bedSand = C(0x6a5e48), bedDark = C(0x30302a);
  const c = new THREE.Color(), t1 = new THREE.Color();
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
    const k = j * N + i, x = pos[k * 3], h = pos[k * 3 + 1], z = pos[k * 3 + 2], ny = nor[k * 3 + 1];
    const r = hf.river(x, z); const hw = r.hw, d = r.d, wy = r.wy, side = r.s >= 0 ? 1 : -1;
    const n1 = fbm2(x * 0.05, z * 0.05, 2), n2 = noise2(x * 0.013 + 7, z * 0.013), n3 = noise2(x * 0.11, z * 0.11);
    const f = hf.forest01(x, z);
    // meadow tones
    c.copy(meadowGold).lerp(meadowGreen, 0.5 + 0.5 * n2);
    c.lerp(meadowDry, Math.max(0, n3) * 0.5);
    t1.copy(needle).lerp(moss, 0.5 + 0.5 * n1);
    c.lerp(t1, smoothstep(0.2, 0.62, f));
    // gravel bars
    const bar = Math.max(0, Math.min(1, r.bar * side)), gw = 10 + 14 * bar;
    const gr = d < hw ? 0 : bar * (1 - smoothstep(hw + gw * 0.5, hw + gw, d));
    const gW = smoothstep(0.15, 0.45, gr);
    // wet mud / damp bank
    const wet = d >= hw ? 1 - smoothstep(0, 4.5, d - hw) : 1;
    c.lerp(mud, wet * 0.85 * (1 - gW));
    t1.copy(gravel).lerp(gravelWet, wet * 0.8); c.lerp(t1, gW);
    // underwater bed
    if (h < wy - 0.02) {
      const dep = wy - h;
      t1.copy(bedSand).lerp(gravel, 0.4 * gW + 0.3 * (0.5 + 0.5 * n3)).lerp(bedDark, smoothstep(0.2, 2.4, dep));
      c.copy(t1);
    }
    // steep rock
    const rk = smoothstep(0.84, 0.66, ny);
    t1.copy(rock).lerp(rockDark, 0.5 + 0.5 * n3);
    c.lerp(t1, rk);
    // high ridges: thinner soil, greyer
    const above = h - wy;
    c.lerp(rockDark, smoothstep(110, 170, above) * 0.3);
    const v = 0.9 + 0.2 * n1;
    col[k * 3] = c.r * v; col[k * 3 + 1] = c.g * v; col[k * 3 + 2] = c.b * v;
  }
  geo.setAttribute('color', new THREE.BufferAttribute(col, 3));
  geo.computeBoundingSphere();

  const detail = makeGroundDetail(THREE, game.rng.makeRng(seed + 1234));
  const terrainMat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.94, metalness: 0 });
  terrainMat.onBeforeCompile = (sh) => {
    sh.uniforms.uDetail = { value: detail };
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', '#include <common>\nvarying vec3 vWPos;')
      .replace('#include <begin_vertex>', '#include <begin_vertex>\nvWPos = (modelMatrix * vec4(transformed, 1.0)).xyz;');
    sh.fragmentShader = sh.fragmentShader
      .replace('#include <common>', '#include <common>\nuniform sampler2D uDetail;\nvarying vec3 vWPos;')
      .replace('#include <color_fragment>', `#include <color_fragment>
  {
    float cd = length(vWPos - cameraPosition);
    vec3 dA = texture2D(uDetail, vWPos.xz * 0.5).rgb;
    vec3 dB = texture2D(uDetail, vWPos.xz * 0.11 + 0.37).rgb;
    vec3 dC = texture2D(uDetail, vWPos.xz * 0.017).rgb;
    float fine = mix(dA.r * (0.7 + 0.6 * dA.b) * (0.8 + 0.4 * dB.r), 0.92, smoothstep(25.0, 120.0, cd));
    float macro = 0.72 + 0.56 * dC.g;
    diffuseColor.rgb *= fine * macro * 1.12;
  }`);
  };
  const terrain = new THREE.Mesh(geo, terrainMat);
  terrain.receiveShadow = true; terrain.name = 'terrain';
  scene.add(terrain);

  // ---------------- Outer skirt (mountains beyond the playable square, hidden under the map inside it) ----------------
  {
    const OS = 96, EXT = 1536, step = (2 * EXT) / OS, on = OS + 1;
    const p = new Float32Array(on * on * 3), cc = new Float32Array(on * on * 3);
    const dark = C(0x26321f), rk = C(0x55524c);
    for (let j = 0; j < on; j++) for (let i = 0; i < on; i++) {
      const x = -EXT + i * step, z = -EXT + j * step, k = j * on + i;
      const inside = Math.abs(x) < HALF && Math.abs(z) < HALF;
      const onEdge = Math.abs(x) <= HALF && Math.abs(z) <= HALF && !inside;
      let h = onEdge ? hf.heightAt(x, z) : hf.heightRaw(x, z);
      if (inside) h -= 40;
      p[k * 3] = x; p[k * 3 + 1] = h; p[k * 3 + 2] = z;
      const t = Math.max(0, Math.min(1, (h - 120) / 180)) * (0.5 + 0.5 * noise2(x * 0.004, z * 0.004));
      c.copy(dark).lerp(rk, t); cc[k * 3] = c.r; cc[k * 3 + 1] = c.g; cc[k * 3 + 2] = c.b;
    }
    const ix = [];
    for (let j = 0; j < OS; j++) for (let i = 0; i < OS; i++) { const a = j * on + i, b = a + on; ix.push(a, b, a + 1, b, b + 1, a + 1); }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('color', new THREE.BufferAttribute(cc, 3));
    g.setIndex(ix); g.computeVertexNormals();
    const skirt = new THREE.Mesh(g, new THREE.MeshLambertMaterial({ vertexColors: true }));
    skirt.name = 'terrainSkirt'; scene.add(skirt);
  }

  // ---------------- Water, vegetation, colliders ----------------
  const water = createWater(game, hf);
  const colliders = makeColliderGrid();
  const veg = createVegetation(game, hf, colliders);

  const nrm = new THREE.Vector3();
  function normalAt(x, z) {
    const e = 1.0;
    nrm.set(hf.heightAt(x - e, z) - hf.heightAt(x + e, z), 2 * e, hf.heightAt(x, z - e) - hf.heightAt(x, z + e)).normalize();
    return nrm;
  }
  function biomeAt(x, z) {
    if (hf.waterDepthAt(x, z) > 0.02) return 'river';
    const r = hf.river(x, z);
    if (r.d < r.hw + 10 || hf.gravel01(x, z)) return 'riverbank';
    if (hf.heightAt(x, z) - r.wy > 75) return 'ridge';
    return hf.forest01(x, z) < 0.4 ? 'meadow' : 'forest';
  }
  function randomLandPoint(rng, opts = {}) {
    const { minSlopeDeg = 0, maxSlopeDeg = 32, minDistFromWater = 0, maxDistFromWater = Infinity, biome } = opts;
    for (let tries = 0; tries < 400; tries++) {
      const x = (rng() - 0.5) * (SIZE - 40), z = (rng() - 0.5) * (SIZE - 40);
      if (hf.waterDepthAt(x, z) > 0) continue;
      const dw = Math.max(0, hf.distToWater(x, z));
      if (dw < minDistFromWater || dw > maxDistFromWater) continue;
      const sl = Math.acos(Math.min(1, normalAt(x, z).y)) * 180 / Math.PI;
      if (sl < minSlopeDeg || sl > maxSlopeDeg) continue;
      if (biome && (Array.isArray(biome) ? !biome.includes(biomeAt(x, z)) : biomeAt(x, z) !== biome)) continue;
      if (colliders.near(x, z, 0.6).length) continue;
      return new THREE.Vector3(x, hf.heightAt(x, z), z);
    }
    return null;
  }

  const sp = hf.spawn;
  const spawnPoint = new THREE.Vector3(sp.x, hf.heightAt(sp.x, sp.z), sp.z);
  const spawnYaw = Math.atan2(-hf.spawnDir.x, -hf.spawnDir.z);

  const world = {
    size: SIZE,
    heightAt: hf.heightAt,
    normalAt,
    waterSurfaceAt: hf.waterSurfaceAt,
    waterDepthAt: hf.waterDepthAt,
    currentAt: hf.currentAt,
    distToWater: hf.distToWater,
    collidersNear: colliders.near,
    colliders: colliders.all,
    randomLandPoint, biomeAt,
    spawnPoint, spawnYaw,
    trees: veg.trees,
    windUniform: veg.windUniform,
    landmarks: { leanTo: game.debug.leanTo, cairn: game.debug.cairn, fordX: hf.fordX, bluffX: hf.bluffX },
    meshes: { terrain, water: water.mesh },
    stats: veg.counts,
    update(dt) {
      const p = game.player?.position;
      const px = p ? p.x : spawnPoint.x, pz = p ? p.z : spawnPoint.z;
      water.update(dt);
      veg.update(dt, px, pz);
    },
  };
  return world;
}
