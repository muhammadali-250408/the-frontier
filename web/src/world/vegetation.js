// Forest, riparian trees, boulders, logs, landmarks and near-player undergrowth (all instanced).
import { HALF, smoothstep } from './heightfield.js';
import { mergeColored, addFoliageFx } from './geom.js';
import { makeGrassTexture } from './textures.js';

const TYPES = ['fir', 'cedar', 'hemlock'];

function conifer(THREE, { tiers, radial, baseR, start, droop, trunkR, col, flare = 1, top = 1 }) {
  const parts = [];
  const trunk = new THREE.CylinderGeometry(trunkR * 0.35, trunkR * flare, top * 0.97, Math.max(5, radial - 1), 1, true).translate(0, top * 0.485, 0);
  const bark = new THREE.Color(0x4f3426);
  parts.push({ geo: trunk, color: (x, y, z) => { const k = (0.7 + 0.3 * Math.min(1, y * 4)) * (0.8 + 0.2 * Math.sin(Math.atan2(z, x) * 5 + y * 9)); return [bark.r * k, bark.g * k, bark.b * k]; } });
  const c = new THREE.Color(col);
  for (let k = 0; k < tiers; k++) {
    const t = k / tiers;
    const yb = start + (top - start - 0.08) * t * 0.98;
    const yt = Math.min(top, yb + (top - start) / tiers * 2.1);
    const R = baseR * Math.pow(1 - t, 0.85) + 0.02;
    const pts = [new THREE.Vector2(0.001, yb + droop * 0.6), new THREE.Vector2(R, yb - droop), new THREE.Vector2(R * 0.55, yb + (yt - yb) * 0.3), new THREE.Vector2(0.001, yt)];
    const g = new THREE.LatheGeometry(pts, radial, (k * 1.7) % 6.28);
    const yb0 = yb - droop, span = yt - yb0;
    parts.push({ geo: g, color: (x, y, z) => {
      const r = Math.hypot(x, z) / R, h = (y - yb0) / span;
      const s = 0.45 + 0.55 * r * (0.6 + 0.4 * h) + 0.25 * h + 0.08 * t;
      return [c.r * s, c.g * s, c.b * s];
    } });
  }
  return mergeColored(THREE, parts);
}

function farConifer(THREE) {
  const c = new THREE.Color(0x34492b);
  const parts = [];
  const tiers = [[0.12, 0.62, 0.18], [0.4, 0.84, 0.13], [0.66, 1.0, 0.075]];
  tiers.forEach(([yb, yt, R]) => {
    const g = new THREE.LatheGeometry([new THREE.Vector2(R, yb), new THREE.Vector2(0.001, yt)], 5);
    parts.push({ geo: g, color: (x, y, z) => { const s = 0.55 + 0.6 * Math.hypot(x, z) / R; return [c.r * s, c.g * s, c.b * s]; } });
  });
  const trunk = new THREE.CylinderGeometry(0.006, 0.016, 0.2, 3, 1, true).translate(0, 0.1, 0);
  parts.push({ geo: trunk, color: new THREE.Color(0x4a2c1f) });
  return mergeColored(THREE, parts);
}

function broadleaf(THREE, rng) {
  const parts = [];
  parts.push({ geo: new THREE.CylinderGeometry(0.018, 0.035, 0.62, 6, 1, true).translate(0, 0.31, 0), color: new THREE.Color(0x7a7266) });
  // two limbs
  const m = new THREE.Matrix4();
  for (let k = 0; k < 2; k++) {
    m.makeRotationZ((k ? -1 : 1) * 0.6).setPosition(0, 0.45, 0);
    parts.push({ geo: new THREE.CylinderGeometry(0.008, 0.014, 0.25, 4, 1, true).translate(0, 0.12, 0), matrix: m.clone(), color: new THREE.Color(0x6d665c) });
  }
  const leafCols = [0xc89a2e, 0xd8a83c, 0xb8782a, 0xa89a3a, 0xe0b850].map((h) => new THREE.Color(h));
  const blobs = [[0, 0.78, 0, 0.26], [0.16, 0.66, 0.05, 0.2], [-0.15, 0.68, -0.06, 0.21], [0.05, 0.62, 0.17, 0.18], [-0.04, 0.95, 0.02, 0.18], [0.02, 0.6, -0.17, 0.17]];
  blobs.forEach(([x, y, z, r], k) => {
    const g = new THREE.IcosahedronGeometry(r, 0);
    const p = g.attributes.position;
    for (let i = 0; i < p.count; i++) { const s = 0.8 + rng() * 0.35; p.setXYZ(i, p.getX(i) * s, p.getY(i) * s * 0.85, p.getZ(i) * s); }
    g.translate(x, y, z); g.computeVertexNormals();
    const lc = leafCols[k % leafCols.length];
    parts.push({ geo: g, color: (vx, vy) => { const s = 0.6 + 0.6 * Math.min(1, Math.max(0, (vy - y + r) / (2 * r))); return [lc.r * s, lc.g * s, lc.b * s]; } });
  });
  return mergeColored(THREE, parts);
}

function boulderGeo(THREE, noise2) {
  const g = new THREE.IcosahedronGeometry(1, 1);
  const p = g.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const s = 1 + 0.22 * noise2(x * 1.7 + 3, z * 1.7 + y) + 0.1 * noise2(x * 4, y * 4 + z);
    p.setXYZ(i, x * s, y * s * 0.62, z * s);
  }
  g.computeVertexNormals();
  const rock = new THREE.Color(0x77736b), moss = new THREE.Color(0x4c5a2e), dark = new THREE.Color(0x3e3b37);
  const ng = g;
  return mergeColored(THREE, [{ geo: ng, color: (x, y, z) => {
    const t = Math.max(0, Math.min(1, (y - 0.15) * 2.5));
    const v = 0.85 + 0.3 * noise2(x * 3, z * 3 + y * 2);
    const b = y < -0.3 ? dark : rock;
    return [(b.r + (moss.r - b.r) * t) * v, (b.g + (moss.g - b.g) * t) * v, (b.b + (moss.b - b.b) * t) * v];
  } }]);
}

export function createVegetation(game, hf, colliders) {
  const { THREE, scene } = game;
  const rng = game.rng.makeRng((game.params.seed | 0) * 31 + 7);
  const { noise2, fbm2 } = game.rng;
  const shared = { uTime: { value: 0 }, uWind: { value: 0.3 } };
  const spawn = hf.spawn;
  const nrm = new THREE.Vector3();
  const slopeAt = (x, z) => {
    const e = 1.5, hx = hf.heightAt(x + e, z) - hf.heightAt(x - e, z), hz = hf.heightAt(x, z + e) - hf.heightAt(x, z - e);
    return Math.atan(Math.hypot(hx, hz) / (2 * e));
  };
  // Keep the spawn view toward the river open: a wedge in front of spawn.
  const viewDir = hf.spawnDir;
  const inSpawnView = (x, z) => {
    const dx = x - spawn.x, dz = z - spawn.z, d = Math.hypot(dx, dz);
    if (d < 14) return true;
    if (d > 90) return false;
    const vl = Math.hypot(viewDir.x, viewDir.z);
    return (dx * viewDir.x + dz * viewDir.z) / (d * vl) > 0.55;
  };

  // ---------------- Conifers ----------------
  const T = { x: [], z: [], y: [], h: [], w: [], rot: [], type: [] };
  const STEP = 7.6;
  for (let gz = -HALF + 3; gz < HALF - 3; gz += STEP) for (let gx = -HALF + 3; gx < HALF - 3; gx += STEP) {
    const x = gx + (rng() - 0.5) * STEP * 0.9, z = gz + (rng() - 0.5) * STEP * 0.9;
    const roll = rng(), roll2 = rng(), roll3 = rng(), roll4 = rng();
    const dw = hf.distToWater(x, z);
    if (dw < 5) continue;
    const f = hf.forest01(x, z);
    let p = f * 0.9 + (f < 0.3 ? 0.012 : 0);
    if (hf.gravel01(x, z)) p = 0;
    if (inSpawnView(x, z)) p = 0;
    if (roll > p) continue;
    const sl = slopeAt(x, z);
    if (sl > 0.72) continue;
    const y = hf.heightAt(x, z);
    const above = y - hf.rWy(x);
    let type = 0;
    if (dw < 140 && roll2 < 0.38) type = 1; else if (roll2 < 0.62 && above < 90) type = 2;
    const lone = f < 0.3;
    let h = (lone ? 30 : 20) + roll3 * 24 - Math.max(0, above - 80) * 0.12;
    if (type === 2) h *= 0.85;
    T.x.push(x); T.z.push(z); T.y.push(y - 0.3); T.h.push(Math.max(14, h)); T.w.push(0.85 + roll4 * 0.35); T.rot.push(rng() * 6.283); T.type.push(type);
    const rr = 0.016 * h * (0.85 + roll4 * 0.35) * (type === 1 ? 1.35 : 1);
    colliders.add(x, z, Math.max(0.2, rr));
  }
  const nTrees = T.x.length;
  const geos = [
    conifer(THREE, { tiers: 5, radial: 7, baseR: 0.2, start: 0.3, droop: 0.04, trunkR: 0.016, col: 0x31492a }),          // Douglas fir
    conifer(THREE, { tiers: 5, radial: 7, baseR: 0.24, start: 0.2, droop: 0.06, trunkR: 0.022, col: 0x405428, flare: 1.4 }), // red cedar
    conifer(THREE, { tiers: 6, radial: 6, baseR: 0.16, start: 0.24, droop: 0.05, trunkR: 0.014, col: 0x2d4630 }),         // hemlock
  ];
  const coniferMat = addFoliageFx(new THREE.MeshLambertMaterial({ vertexColors: true }), shared, { amp: 0.012, freq: 0.9 });
  const near = geos.map((g) => {
    const m = new THREE.InstancedMesh(g, coniferMat, nTrees);
    m.castShadow = true; m.receiveShadow = true; m.frustumCulled = false; m.count = 0; scene.add(m); return m;
  });
  const farMat = addFoliageFx(new THREE.MeshLambertMaterial({ vertexColors: true }), shared, { amp: 0.008, freq: 0.9 });
  const far = new THREE.InstancedMesh(farConifer(THREE), farMat, nTrees);
  far.frustumCulled = false; far.receiveShadow = false; far.count = 0; scene.add(far);
  const tint = new THREE.Color();
  const typeTint = [new THREE.Color(1, 1, 1), new THREE.Color(1.18, 1.12, 0.85), new THREE.Color(0.92, 0.98, 1.0)];
  const treeTint = new Float32Array(nTrees * 3);
  for (let i = 0; i < nTrees; i++) {
    const v = 0.82 + 0.3 * rng();
    tint.copy(typeTint[T.type[i]]).multiplyScalar(v);
    treeTint[i * 3] = tint.r; treeTint[i * 3 + 1] = tint.g; treeTint[i * 3 + 2] = tint.b;
  }
  near.forEach((m) => { m.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(nTrees * 3), 3); });
  far.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(nTrees * 3), 3);
  const FAR_SHAPE = [1.0, 1.15, 0.85];
  function writeInst(mesh, k, i, wMul = 1) {
    const a = mesh.instanceMatrix.array, o = k * 16, c = Math.cos(T.rot[i]), s = Math.sin(T.rot[i]);
    const h = T.h[i], w = T.w[i] * h * wMul;
    a[o] = c * w; a[o + 1] = 0; a[o + 2] = -s * w; a[o + 3] = 0;
    a[o + 4] = 0; a[o + 5] = h; a[o + 6] = 0; a[o + 7] = 0;
    a[o + 8] = s * w; a[o + 9] = 0; a[o + 10] = c * w; a[o + 11] = 0;
    a[o + 12] = T.x[i]; a[o + 13] = T.y[i]; a[o + 14] = T.z[i]; a[o + 15] = 1;
    const ic = mesh.instanceColor.array; ic[k * 3] = treeTint[i * 3]; ic[k * 3 + 1] = treeTint[i * 3 + 1]; ic[k * 3 + 2] = treeTint[i * 3 + 2];
  }
  const NEAR_R = 135;
  let lodX = 1e9, lodZ = 1e9;
  function rebuildTreeLod(px, pz) {
    lodX = px; lodZ = pz;
    const cnt = [0, 0, 0]; let fc = 0;
    const r2 = NEAR_R * NEAR_R;
    for (let i = 0; i < nTrees; i++) {
      const dx = T.x[i] - px, dz = T.z[i] - pz;
      if (dx * dx + dz * dz < r2) { const t = T.type[i]; writeInst(near[t], cnt[t]++, i); }
      else writeInst(far, fc++, i, FAR_SHAPE[T.type[i]]);
    }
    near.forEach((m, t) => { m.count = cnt[t]; m.instanceMatrix.needsUpdate = true; m.instanceColor.needsUpdate = true; });
    far.count = fc; far.instanceMatrix.needsUpdate = true; far.instanceColor.needsUpdate = true;
  }

  // ---------------- Riparian broadleaf (red alder, bigleaf maple) ----------------
  const bl = [];
  for (let gz = -HALF + 2; gz < HALF - 2; gz += 5) for (let gx = -HALF + 2; gx < HALF - 2; gx += 5) {
    const x = gx + (rng() - 0.5) * 4.5, z = gz + (rng() - 0.5) * 4.5, roll = rng();
    const dw = hf.distToWater(x, z);
    if (dw < 2.5 || dw > 40) continue;
    const p = 0.32 * smoothstep(40, 8, dw) * (0.4 + 0.6 * smoothstep(-0.3, 0.3, noise2(x * 0.02, z * 0.02 + 40)));
    if (roll > p || hf.gravel01(x, z) || inSpawnView(x, z) || slopeAt(x, z) > 0.6) continue;
    const h = 9 + rng() * 10;
    bl.push([x, hf.heightAt(x, z) - 0.2, z, h, rng() * 6.28, rng()]);
    colliders.add(x, z, 0.03 * h);
  }
  const blMesh = new THREE.InstancedMesh(broadleaf(THREE, rng), addFoliageFx(new THREE.MeshLambertMaterial({ vertexColors: true }), shared, { amp: 0.05, freq: 1.4 }), Math.max(1, bl.length));
  {
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), s = new THREE.Vector3(), p = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0), c = new THREE.Color();
    bl.forEach(([x, y, z, h, r, kind], i) => {
      q.setFromAxisAngle(up, r); s.set(h * (0.9 + kind * 0.3), h, h * (0.9 + kind * 0.3)); p.set(x, y, z);
      blMesh.setMatrixAt(i, m.compose(p, q, s));
      if (kind < 0.45) c.setRGB(0.72, 0.78, 0.55); else c.setRGB(1.05 + kind * 0.1, 0.95, 0.8); // alder (duller) vs maple (gold)
      blMesh.setColorAt(i, c);
    });
    blMesh.count = bl.length; blMesh.castShadow = true; blMesh.receiveShadow = true; blMesh.frustumCulled = false;
    scene.add(blMesh);
  }

  // ---------------- Boulders ----------------
  const boulders = [];
  for (let k = 0; k < 9000 && boulders.length < 420; k++) {
    const x = (rng() - 0.5) * (2 * HALF - 10), z = (rng() - 0.5) * (2 * HALF - 10), roll = rng();
    const dw = hf.distToWater(x, z);
    const sl = slopeAt(x, z);
    let p = 0.02;
    if (dw > -3 && dw < 14) p = 0.25;
    const rb = hf.river(x, z);
    if (rb.s * hf.bluffSide > 0 && Math.abs(x - hf.bluffX) < 150 && dw < 40) p = 0.6; // talus under the bluff
    if (sl > 0.5) p = Math.max(p, 0.3);
    if (dw < -3) p = 0.04; // a few in the channel
    if (inSpawnView(x, z) && dw > 2) p = 0;
    if (roll > p) continue;
    const big = rng();
    const sc = 0.35 + big * big * 2.4;
    boulders.push([x, hf.heightAt(x, z) - sc * 0.18, z, sc, rng() * 6.28, rng()]);
    colliders.add(x, z, sc * 0.85);
  }
  const bMesh = new THREE.InstancedMesh(boulderGeo(THREE, noise2), new THREE.MeshLambertMaterial({ vertexColors: true }), boulders.length);
  {
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), e = new THREE.Euler(), s = new THREE.Vector3(), p = new THREE.Vector3();
    boulders.forEach(([x, y, z, sc, r, f], i) => {
      e.set((f - 0.5) * 0.3, r, (f - 0.5) * 0.2); q.setFromEuler(e); s.set(sc * (0.9 + f * 0.4), sc, sc * (1.2 - f * 0.3)); p.set(x, y, z);
      bMesh.setMatrixAt(i, m.compose(p, q, s));
    });
    bMesh.castShadow = true; bMesh.receiveShadow = true; scene.add(bMesh);
  }

  // ---------------- Fallen logs ----------------
  const logs = [];
  for (let k = 0; k < 4000 && logs.length < 70; k++) {
    const x = (rng() - 0.5) * 960, z = (rng() - 0.5) * 960, roll = rng();
    const f = hf.forest01(x, z);
    if (roll > f * 0.5 || inSpawnView(x, z) || hf.distToWater(x, z) < 4) continue;
    const len = 6 + rng() * 12, rad = 0.25 + rng() * 0.35, yaw = rng() * 6.28;
    const dx = Math.cos(yaw) * len / 2, dz = -Math.sin(yaw) * len / 2;
    const h1 = hf.heightAt(x - dx, z - dz), h2 = hf.heightAt(x + dx, z + dz);
    if (Math.abs(h2 - h1) > len * 0.5) continue;
    logs.push([x, (h1 + h2) / 2 + rad * 0.6, z, len, rad, yaw, Math.atan2(h2 - h1, len)]);
    const n = Math.ceil(len / (rad * 2.2));
    for (let j = 0; j <= n; j++) { const t = j / n - 0.5; colliders.add(x + dx * 2 * t, z + dz * 2 * t, rad); }
  }
  const logGeo = mergeColored(THREE, [{ geo: new THREE.CylinderGeometry(1, 1, 1, 8, 1, false).rotateZ(Math.PI / 2), color: (x, y, z) => {
    const v = 0.8 + 0.25 * Math.sin(x * 40 + z * 3); const top = y > 0.3 ? 0.25 : 0;
    return [0.16 * v + top * -0.05, 0.1 * v + top * 0.06, 0.06 * v];
  } }]);
  const logMesh = new THREE.InstancedMesh(logGeo, new THREE.MeshLambertMaterial({ vertexColors: true }), Math.max(1, logs.length));
  {
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), e = new THREE.Euler(0, 0, 0, 'YZX'), s = new THREE.Vector3(), p = new THREE.Vector3();
    logs.forEach(([x, y, z, len, rad, yaw, pitch], i) => {
      e.set(0, yaw, pitch); q.setFromEuler(e); s.set(len, rad, rad); p.set(x, y, z); logMesh.setMatrixAt(i, m.compose(p, q, s));
    });
    logMesh.count = logs.length; logMesh.castShadow = true; logMesh.receiveShadow = true; scene.add(logMesh);
  }

  // ---------------- Landmarks: abandoned trapper's lean-to and a cairn on the ford bar ----------------
  {
    const parts = [];
    const pole = 0x6b5a45, bough = 0x2e3a22;
    const rS = hf.river(spawn.x, spawn.z);
    const inv = 1 / Math.sqrt(1 + rS.dir * rS.dir);
    const tx = inv, tz = rS.dir * inv;            // along river
    const ax = -rS.dir * inv, az = inv;            // away from river (+z bank)
    const lx = spawn.x - tx * 16 + ax * 9, lz = spawn.z - tz * 16 + az * 9;
    const ly = hf.heightAt(lx, lz);
    const yaw = Math.atan2(-ax, -az); // open side faces the river
    const M = new THREE.Matrix4().makeRotationY(yaw).setPosition(lx, ly, lz);
    const add = (geo, color, local) => { parts.push({ geo, color: new THREE.Color(color), matrix: M.clone().multiply(local) }); };
    const L = new THREE.Matrix4();
    for (const sx of [-1.6, 1.6]) { add(new THREE.CylinderGeometry(0.06, 0.08, 1.9, 5), pole, L.clone().makeTranslation(sx, 0.95, 0)); }
    add(new THREE.CylinderGeometry(0.06, 0.06, 3.8, 5).rotateZ(Math.PI / 2), pole, L.clone().makeTranslation(0, 1.85, 0));
    for (let k = -4; k <= 4; k++) {
      const r = new THREE.Matrix4().makeRotationX(-1.0).setPosition(k * 0.4, 0.95, 0.85);
      add(new THREE.CylinderGeometry(0.035, 0.045, 2.3, 4), pole, r);
    }
    add(new THREE.BoxGeometry(3.6, 0.12, 2.2), bough, new THREE.Matrix4().makeRotationX(-1.0).setPosition(0, 1.0, 0.95));
    // cold fire ring in front
    for (let k = 0; k < 9; k++) { const a = k / 9 * 6.283; add(new THREE.DodecahedronGeometry(0.16, 0), 0x6a665e, new THREE.Matrix4().makeTranslation(Math.cos(a) * 0.55, 0.06, -1.8 + Math.sin(a) * 0.55)); }
    add(new THREE.CylinderGeometry(0.45, 0.5, 0.04, 8), 0x2a2420, new THREE.Matrix4().makeTranslation(0, 0.02, -1.8));
    const c1 = new THREE.Vector3(-1.6, 0, 0).applyMatrix4(M), c2 = new THREE.Vector3(1.6, 0, 0).applyMatrix4(M);
    colliders.add(c1.x, c1.z, 0.15); colliders.add(c2.x, c2.z, 0.15);
    // Cairn on the ford gravel bar
    const fr = hf.river(hf.fordX, 0); const finv = 1 / Math.sqrt(1 + fr.dir * fr.dir);
    const side = hf.bluffSide < 0 ? 1 : -1;
    const cx = hf.fordX - fr.dir * finv * (fr.hw + 6) * side, cz = fr.cz + finv * (fr.hw + 6) * side;
    const cy = hf.heightAt(cx, cz);
    let yy = cy;
    [0.55, 0.45, 0.38, 0.3, 0.22].forEach((r, k) => {
      const g = new THREE.DodecahedronGeometry(r, 0).scale(1, 0.55, 1);
      parts.push({ geo: g, color: new THREE.Color(k % 2 ? 0x8a857c : 0x76716a), matrix: new THREE.Matrix4().makeRotationY(k * 1.3).setPosition(cx + (k % 2) * 0.05, yy + r * 0.45, cz) });
      yy += r * 0.85;
    });
    colliders.add(cx, cz, 0.55);
    const lm = new THREE.Mesh(mergeColored(THREE, parts), new THREE.MeshLambertMaterial({ vertexColors: true }));
    lm.castShadow = true; lm.receiveShadow = true; lm.name = 'landmarks'; scene.add(lm);
    game.debug.leanTo = new THREE.Vector3(lx, ly, lz); game.debug.cairn = new THREE.Vector3(cx, cy, cz);
  }

  // ---------------- Near-player undergrowth (deterministic per 16 m cell, rebuilt as the player moves) ----------------
  const CS = 16;
  const grassTex = makeGrassTexture(THREE, game.rng.makeRng((game.params.seed | 0) + 99));
  const tuft = new THREE.PlaneGeometry(1, 1).translate(0, 0.5, 0);
  const tuftGeo = mergeColored(THREE, [0, 1.047, 2.094].map((a) => ({ geo: tuft, matrix: new THREE.Matrix4().makeRotationY(a), color: (x, y) => [0.9 + y * 0.25, 0.9 + y * 0.25, 0.9 + y * 0.25] })), { uv: true, upNormals: true });
  const grassMat = addFoliageFx(new THREE.MeshLambertMaterial({ map: grassTex, alphaTest: 0.42, side: THREE.DoubleSide, vertexColors: true }), shared, { amp: 0.22, freq: 2.2, fadeR: 75 });
  const GRASS_MAX = 14000, FERN_MAX = 2600, SALAL_MAX = 1000;
  const grass = new THREE.InstancedMesh(tuftGeo, grassMat, GRASS_MAX);
  grass.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(GRASS_MAX * 3), 3);
  grass.frustumCulled = false; grass.count = 0; grass.receiveShadow = true; scene.add(grass);

  // sword fern: arching fronds
  const fernParts = [];
  const fcol = new THREE.Color(0x3f6a2a);
  for (let k = 0; k < 7; k++) {
    const a = k / 7 * 6.283 + (k % 2) * 0.3;
    const pts = [];
    const segs = 3, len = 0.85 + (k % 3) * 0.12;
    const g = new THREE.BufferGeometry(); const P = [];
    for (let s = 0; s <= segs; s++) {
      const t = s / segs, out = t * len, up = Math.sin(t * 2.2) * 0.55 * len, w = 0.14 * (1 - t * 0.8);
      pts.push([out, up, w]);
    }
    for (let s = 0; s < segs; s++) {
      const [o0, u0, w0] = pts[s], [o1, u1, w1] = pts[s + 1];
      P.push(o0, u0, -w0, o1, u1, -w1, o0, u0, w0, o0, u0, w0, o1, u1, -w1, o1, u1, w1);
    }
    g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3));
    fernParts.push({ geo: g, matrix: new THREE.Matrix4().makeRotationY(a), color: (x, y) => { const s = 0.8 + 0.7 * y; return [fcol.r * s, fcol.g * s, fcol.b * s]; } });
  }
  const fernGeo = mergeColored(THREE, fernParts, { upNormals: true });
  const fern = new THREE.InstancedMesh(fernGeo, addFoliageFx(new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide }), shared, { amp: 0.12, freq: 1.8, fadeR: 95 }), FERN_MAX);
  fern.frustumCulled = false; fern.count = 0; fern.receiveShadow = true; scene.add(fern);

  // salal: low clump of glossy leaf blobs
  const salalParts = [];
  const scol = new THREE.Color(0x2f4a28);
  [[0, 0.3, 0, 0.36], [0.3, 0.22, 0.12, 0.29], [-0.22, 0.2, -0.18, 0.3]].forEach(([x, y, z, r]) => {
    salalParts.push({ geo: new THREE.IcosahedronGeometry(r, 0).scale(1, 0.75, 1).translate(x, y, z), color: (vx, vy) => { const s = 0.6 + vy * 1.0; return [scol.r * s, scol.g * s, scol.b * s]; } });
  });
  const salal = new THREE.InstancedMesh(mergeColored(THREE, salalParts), addFoliageFx(new THREE.MeshLambertMaterial({ vertexColors: true }), shared, { amp: 0.08, freq: 1.6, fadeR: 95 }), SALAL_MAX);
  salal.frustumCulled = false; salal.count = 0; salal.receiveShadow = true; scene.add(salal);

  const cellCache = new Map();
  function cellItems(cx, cz) {
    const key = cx * 4096 + cz;
    let c = cellCache.get(key);
    if (c) return c;
    const r = game.rng.makeRng(((cx + 1000) * 73856093) ^ ((cz + 1000) * 19349663) ^ (game.params.seed | 0));
    const g = [], fe = [], sa = [];
    const x0 = cx * CS, z0 = cz * CS;
    for (let k = 0; k < 70; k++) {
      const x = x0 + r() * CS, z = z0 + r() * CS, roll = r(), s = r(), rot = r() * 6.283;
      if (Math.abs(x) > HALF - 2 || Math.abs(z) > HALF - 2) continue;
      const dw = hf.distToWater(x, z);
      if (dw < 1.2) continue;
      const f = hf.forest01(x, z), gv = hf.gravel01(x, z);
      if (gv) continue;
      const y = hf.heightAt(x, z);
      if (y < hf.rWy(x) + 0.05) continue;
      const sl = slopeAt(x, z);
      if (sl > 0.75) continue;
      const meadow = 1 - smoothstep(0.25, 0.6, f);
      const patch = 0.55 + 0.45 * noise2(x * 0.08, z * 0.08);
      if (roll < meadow * patch * 0.9) g.push(x, y - 0.05, z, rot, 0.6 + s * 0.6, noise2(x * 0.03 + 5, z * 0.03));
      else if (k < 26 && roll < 0.9 && f > 0.45) {
        if (r() < 0.68) fe.push(x, y - 0.05, z, rot, 0.7 + s * 0.7, 0); else sa.push(x, y - 0.1, z, rot, 0.6 + s * 0.9, 0);
      }
    }
    c = { g, fe, sa };
    if (cellCache.size > 4000) cellCache.clear();
    cellCache.set(key, c);
    return c;
  }
  const gcol = [new THREE.Color(0x9a8a52), new THREE.Color(0x7d8a45), new THREE.Color(0xa88c4c)];
  const tc = new THREE.Color();
  function fill(mesh, list, k, max, isGrass) {
    const a = mesh.instanceMatrix.array;
    for (let i = 0; i < list.length && k < max; i += 6, k++) {
      const c = Math.cos(list[i + 3]), s = Math.sin(list[i + 3]), sc = list[i + 4], o = k * 16;
      const sy = isGrass ? sc * 0.75 : sc;
      a[o] = c * sc; a[o + 1] = 0; a[o + 2] = -s * sc; a[o + 3] = 0;
      a[o + 4] = 0; a[o + 5] = sy; a[o + 6] = 0; a[o + 7] = 0;
      a[o + 8] = s * sc; a[o + 9] = 0; a[o + 10] = c * sc; a[o + 11] = 0;
      a[o + 12] = list[i]; a[o + 13] = list[i + 1]; a[o + 14] = list[i + 2]; a[o + 15] = 1;
      if (isGrass) {
        const t = list[i + 5] * 0.5 + 0.5;
        tc.copy(gcol[0]).lerp(t < 0.5 ? gcol[1] : gcol[2], Math.abs(t - 0.5) * 2);
        mesh.instanceColor.array[k * 3] = tc.r * 1.6; mesh.instanceColor.array[k * 3 + 1] = tc.g * 1.6; mesh.instanceColor.array[k * 3 + 2] = tc.b * 1.6;
      }
    }
    return k;
  }
  let detCx = 1e9, detCz = 1e9;
  function rebuildDetail(px, pz) {
    const cx = Math.floor(px / CS), cz = Math.floor(pz / CS);
    if (cx === detCx && cz === detCz) return;
    detCx = cx; detCz = cz;
    let gk = 0, fk = 0, sk = 0;
    const R = 6; // cells (~96 m)
    for (let dz = -R; dz <= R; dz++) for (let dx = -R; dx <= R; dx++) {
      const d2 = dx * dx + dz * dz;
      if (d2 > R * R) continue;
      const c = cellItems(cx + dx, cz + dz);
      if (d2 <= 25) gk = fill(grass, c.g, gk, GRASS_MAX, true);
      fk = fill(fern, c.fe, fk, FERN_MAX, false);
      sk = fill(salal, c.sa, sk, SALAL_MAX, false);
    }
    grass.count = gk; fern.count = fk; salal.count = sk;
    grass.instanceMatrix.needsUpdate = true; grass.instanceColor.needsUpdate = true;
    fern.instanceMatrix.needsUpdate = true; salal.instanceMatrix.needsUpdate = true;
  }

  const trees = [];
  for (let i = 0; i < nTrees; i++) trees.push({ x: T.x[i], z: T.z[i], height: T.h[i], type: TYPES[T.type[i]] });
  for (const b of bl) trees.push({ x: b[0], z: b[2], height: b[3], type: b[5] < 0.45 ? 'alder' : 'maple' });

  function update(dt, px, pz) {
    shared.uTime.value += dt;
    const w = game.weather?.windSpeedMs;
    const target = w == null ? 0.35 : Math.min(1.6, 0.12 + w / 9);
    shared.uWind.value += (target - shared.uWind.value) * Math.min(1, dt * 0.5);
    if ((px - lodX) ** 2 + (pz - lodZ) ** 2 > 20 * 20) rebuildTreeLod(px, pz);
    rebuildDetail(px, pz);
  }
  rebuildTreeLod(spawn.x, spawn.z);
  rebuildDetail(spawn.x, spawn.z);
  return { update, trees, windUniform: shared.uWind, timeUniform: shared.uTime, counts: { conifers: nTrees, broadleaf: bl.length, boulders: boulders.length, logs: logs.length } };
}
