// Pure terrain maths for the river valley (no Three.js). Deterministic from the seeded noise.
// The river runs roughly along +x (flows toward +x); the valley floor follows it; ridges rise on both sides.
export const SIZE = 1024, HALF = 512, SEG = 384, N = SEG + 1, CELL = SIZE / SEG;
const RX0 = -1600, RX1 = 1600; // river samples extend past the map so the outer skirt can use them

export const smoothstep = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
const clamp01 = (v) => v < 0 ? 0 : v > 1 ? 1 : v;

export function makeHeightfield(noise2, fbm2, rng) {
  const ph1 = rng() * 6.28, ph2 = rng() * 6.28;
  // Fixed layout so spawn, bluff and ford compose well; jittered slightly by seed.
  const spawnX = -70 + (rng() - 0.5) * 20;
  const bluffX = spawnX + 120, bluffSide = -1;          // bluff on the -z bank, across from spawn
  const fordX = spawnX + 170 + (rng() - 0.5) * 30;      // shallow gravel ford downstream (+x)

  // --- River samples every 1 m along x ---
  const RN = RX1 - RX0 + 1;
  const rCz = new Float32Array(RN), rCos = new Float32Array(RN), rHw = new Float32Array(RN),
    rDepth = new Float32Array(RN), rWy = new Float32Array(RN), rBar = new Float32Array(RN), rDir = new Float32Array(RN);
  const cz = (x) => 52 * Math.sin(x * 0.0043 + ph1) + 20 * Math.sin(x * 0.0115 + ph2) + 7 * noise2(x * 0.01, 3.7);
  for (let i = 0; i < RN; i++) {
    const x = RX0 + i;
    const z = cz(x), dz = (cz(x + 0.5) - cz(x - 0.5));
    const ddz = cz(x + 6) - 2 * z + cz(x - 6); // curvature proxy
    rCz[i] = z; rCos[i] = 1 / Math.sqrt(1 + dz * dz); rDir[i] = dz;
    const ford = Math.exp(-(((x - fordX) / 22) ** 2));
    rHw[i] = (9.5 + 4.5 * (0.5 + 0.5 * noise2(x * 0.006, 9.1))) * (1 + 0.35 * ford); // 15..30 m wide
    rDepth[i] = (1.55 + 0.95 * noise2(x * 0.008, 4.4)) * (1 - 0.78 * ford);
    rWy[i] = 2.5 - x * 0.005; // water surface drops ~5 m across the map
    // inside-of-bend gravel bar strength, signed by side (+1 = +z bank)
    rBar[i] = Math.max(-1, Math.min(1, ddz * 0.9)) + (ford > 0.3 ? ford * (bluffSide < 0 ? 1 : -1) : 0);
  }
  const ri = (x) => { const f = x - RX0; const i = f < 0 ? 0 : f >= RN - 1 ? RN - 2 : Math.floor(f); return [i, Math.min(1, Math.max(0, f - i))]; };
  const lerpS = (arr, i, t) => arr[i] + (arr[i + 1] - arr[i]) * t;

  // Scratch river info for the last query.
  const R = { cz: 0, cos: 1, hw: 10, depth: 1.5, wy: 0, bar: 0, dir: 0, s: 0, d: 0 };
  function river(x, z) {
    const [i, t] = ri(x);
    R.cz = lerpS(rCz, i, t); R.cos = lerpS(rCos, i, t); R.hw = lerpS(rHw, i, t);
    R.depth = lerpS(rDepth, i, t); R.wy = lerpS(rWy, i, t); R.bar = lerpS(rBar, i, t); R.dir = lerpS(rDir, i, t);
    R.s = (z - R.cz) * R.cos; R.d = Math.abs(R.s);
    return R;
  }

  function valleyWidth(x, side) { return 135 + 45 * noise2(x * 0.004, side * 7.3); }

  // Raw analytic height (used to build the cached grid and the outer skirt).
  function heightRaw(x, z) {
    const r = river(x, z);
    const { hw, wy, d } = r; const side = r.s >= 0 ? 1 : -1;
    const V = valleyWidth(x, side);
    const H = 85 + 45 * noise2(x * 0.003 + 11, side * 3.1);
    const slopeT = smoothstep(V, V + 240, d);
    let land = wy + 1.1 + Math.max(0, d - hw) * 0.018 + 1.3 * fbm2(x * 0.02, z * 0.02, 3) * smoothstep(hw + 6, hw + 40, d);
    land += H * Math.pow(slopeT, 1.25);
    const ridgeN = fbm2(x * 0.0055 + 3, z * 0.0055 - 7, 5);
    const rav = 1 - Math.abs(noise2(x * 0.004 - 21, z * 0.004 + 5));
    land += (ridgeN * 22 + (rav * rav) * 14) * smoothstep(V - 30, V + 120, d);
    // Enclosing high ridges at the map edge (except where the river gorge passes)
    const e = Math.max(Math.abs(x), Math.abs(z));
    land += (55 * smoothstep(360, 540, e) + 0.12 * Math.max(0, e - 540)) * smoothstep(hw + 25, hw + 140, d);
    // Rocky bluff on one bank
    if (side === bluffSide) {
      const taper = smoothstep(110, 45, Math.abs(x - bluffX));
      if (taper > 0) {
        const bh = (19 + 7 * noise2(x * 0.03, 2.2)) * taper;
        const b0 = hw + 9 + 4 * noise2(x * 0.05, 1.1);
        land += bh * smoothstep(b0, b0 + 9, d) + (3.5 * noise2(x * 0.09, z * 0.02) + 1.5 * noise2(x * 0.3, z * 0.05)) * taper * smoothstep(b0 - 2, b0 + 6, d);
      }
    }
    // Gravel bars on the inside of bends (and at the ford)
    const bar = clamp01(r.bar * side);
    const gw = 10 + 14 * bar;
    const gT = bar * (1 - smoothstep(hw + gw * 0.5, hw + gw, d));
    land += (wy + 0.22 + 0.035 * Math.max(0, d - hw) - land) * gT;
    // Banks and riverbed
    if (d >= hw) {
      const bankT = smoothstep(hw, hw + 5, d);
      return wy + 0.02 + (land - wy - 0.02) * bankT;
    }
    const u = r.s / hw; // -1..1 across the channel
    const asym = 1 - 0.45 * r.bar * u; // deeper toward the outside of bends
    const bed = wy + 0.02 - r.depth * Math.max(0, (1 - u * u)) * Math.max(0.4, asym) - 0.15 * noise2(x * 0.15, z * 0.15) * (1 - u * u);
    return bed;
  }

  // Cached grid (matches the rendered mesh triangulation exactly).
  const H = new Float32Array(N * N);
  for (let j = 0; j < N; j++) {
    const z = -HALF + j * CELL;
    for (let i = 0; i < N; i++) H[j * N + i] = heightRaw(-HALF + i * CELL, z);
  }

  function heightAt(x, z) {
    let gx = (x + HALF) / CELL, gz = (z + HALF) / CELL;
    if (gx < 0) gx = 0; else if (gx > SEG - 1e-4) gx = SEG - 1e-4;
    if (gz < 0) gz = 0; else if (gz > SEG - 1e-4) gz = SEG - 1e-4;
    const ix = gx | 0, iz = gz | 0, fx = gx - ix, fz = gz - iz;
    const k = iz * N + ix;
    const h00 = H[k], h10 = H[k + 1], h01 = H[k + N], h11 = H[k + N + 1];
    if (fx + fz <= 1) return h00 + fx * (h10 - h00) + fz * (h01 - h00);
    return h11 + (1 - fx) * (h01 - h11) + (1 - fz) * (h10 - h11);
  }

  function waterSurfaceAt(x, z) {
    const r = river(x, z);
    if (r.d > r.hw * 1.35) return null;
    const wy = r.wy;
    return heightAt(x, z) < wy ? wy : null;
  }
  function waterDepthAt(x, z) {
    const s = waterSurfaceAt(x, z);
    return s == null ? 0 : Math.max(0, s - heightAt(x, z));
  }
  // Signed distance (m) from the water's edge: negative in the river.
  function distToWater(x, z) { const r = river(x, z); return r.d - r.hw; }

  const cur = { x: 0, z: 0 };
  function currentAt(x, z) {
    const depth = waterDepthAt(x, z);
    if (depth <= 0.02) return null;
    const r = river(x, z);
    const u = Math.min(1, r.d / r.hw);
    const shallowFast = 1 + 0.8 * smoothstep(1.0, 0.3, r.depth); // riffles at the ford run faster
    const sp = (0.25 + 0.85 * (1 - u * u)) * shallowFast * Math.min(1, depth / 0.3);
    const inv = 1 / Math.sqrt(1 + r.dir * r.dir);
    cur.x = sp * inv; cur.z = sp * r.dir * inv;
    return cur;
  }

  // 0 = open meadow, 1 = closed forest.
  let spawn = null;
  function forest01(x, z) {
    const r = river(x, z); const side = r.s >= 0 ? 1 : -1;
    const V = valleyWidth(x, side);
    let f = smoothstep(V - 60, V + 20, r.d);
    const m = fbm2(x * 0.007 + 31, z * 0.007 - 17, 3);
    f = Math.max(f, smoothstep(0.02, 0.28, -m) * smoothstep(r.hw + 18, r.hw + 50, r.d));
    if (spawn) {
      const dx = x - spawn.x, dz = z - spawn.z;
      f *= 1 - Math.exp(-(dx * dx + dz * dz) / (75 * 75)) * 0.95;
    }
    return f;
  }
  function gravel01(x, z) {
    const r = river(x, z); const side = r.s >= 0 ? 1 : -1;
    const bar = clamp01(r.bar * side); const gw = 10 + 14 * bar;
    return r.d < r.hw ? 0 : bar * (1 - smoothstep(r.hw + gw * 0.5, r.hw + gw, r.d)) > 0.35 ? 1 : 0;
  }

  // Spawn: on the +z meadow bank, ~22 m from the water.
  {
    const r = river(spawnX, 0);
    const off = r.hw + 24; // perpendicular offset
    const inv = 1 / Math.sqrt(1 + r.dir * r.dir);
    // perpendicular toward +z side: (-dir, 1)/len
    spawn = { x: spawnX - r.dir * inv * off, z: r.cz + inv * off };
    // look toward the river and a little downstream (toward the ford)
    const vx = r.dir * inv + 0.5 * inv, vz = -inv + 0.5 * r.dir * inv, vl = Math.hypot(vx, vz);
    spawn.dir = { x: vx / vl, z: vz / vl };
  }

  return { heightRaw, heightAt, waterSurfaceAt, waterDepthAt, distToWater, currentAt, forest01, gravel01, river, H,
    spawn, spawnDir: spawn.dir, spawnX, bluffX, bluffSide, fordX, valleyWidth, rWy: (x) => { const [i, t] = ri(x); return lerpS(rWy, i, t); } };
}
