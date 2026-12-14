// Procedural canvas textures (tileable).
function periodicValueNoise(rng, size, period) {
  const lat = new Float32Array(period * period);
  for (let i = 0; i < lat.length; i++) lat[i] = rng();
  const out = new Float32Array(size * size);
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const fx = x / size * period, fy = y / size * period;
    const ix = Math.floor(fx), iy = Math.floor(fy), tx = fx - ix, ty = fy - iy;
    const sx = tx * tx * (3 - 2 * tx), sy = ty * ty * (3 - 2 * ty);
    const a = lat[(iy % period) * period + (ix % period)], b = lat[(iy % period) * period + ((ix + 1) % period)];
    const c = lat[((iy + 1) % period) * period + (ix % period)], d = lat[((iy + 1) % period) * period + ((ix + 1) % period)];
    out[y * size + x] = (a + (b - a) * sx) * (1 - sy) + (c + (d - c) * sx) * sy;
  }
  return out;
}
function fbmTile(rng, size, periods, gains) {
  const out = new Float32Array(size * size); let norm = 0;
  periods.forEach((p, k) => { const n = periodicValueNoise(rng, size, p); for (let i = 0; i < out.length; i++) out[i] += n[i] * gains[k]; norm += gains[k]; });
  for (let i = 0; i < out.length; i++) out[i] /= norm;
  return out;
}

// Ground detail: R = fine grain (pebbles/needles), G = mid blotches, B = streaky litter. Values ~0.55..1.
export function makeGroundDetail(THREE, rng) {
  const S = 256;
  const fine = fbmTile(rng, S, [64, 128], [1, 0.7]);
  const mid = fbmTile(rng, S, [4, 8, 16], [1, 0.6, 0.35]);
  const cv = document.createElement('canvas'); cv.width = cv.height = S;
  const ctx = cv.getContext('2d'); const img = ctx.createImageData(S, S);
  // streaks: short random strokes (needles / grass stems) drawn into a separate buffer
  const streak = new Float32Array(S * S).fill(0.5);
  for (let k = 0; k < 2600; k++) {
    let x = rng() * S, y = rng() * S; const a = rng() * Math.PI * 2, len = 3 + rng() * 7, v = rng() < 0.5 ? 0.15 : 0.9;
    for (let t = 0; t < len; t++) { const xi = ((x | 0) % S + S) % S, yi = ((y | 0) % S + S) % S; streak[yi * S + xi] = v; x += Math.cos(a); y += Math.sin(a); }
  }
  for (let i = 0; i < S * S; i++) {
    const f = fine[i], m = mid[i];
    img.data[i * 4] = Math.round(255 * Math.min(1, 0.45 + f * 0.75));
    img.data[i * 4 + 1] = Math.round(255 * Math.min(1, 0.35 + m * 0.9));
    img.data[i * 4 + 2] = Math.round(255 * Math.min(1, 0.5 + (streak[i] - 0.5) * 0.8 + (f - 0.5) * 0.3));
    img.data[i * 4 + 3] = 255;
  }
  ctx.putImageData(img, 0, 0);
  const tex = new THREE.CanvasTexture(cv);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.colorSpace = THREE.NoColorSpace;
  tex.anisotropy = 4; tex.generateMipmaps = true; tex.minFilter = THREE.LinearMipmapLinearFilter;
  return tex;
}

// Water normal map from tileable fbm.
export function makeWaterNormals(THREE, rng) {
  const S = 256;
  const h = fbmTile(rng, S, [8, 16, 32, 64], [1, 0.55, 0.3, 0.15]);
  const cv = document.createElement('canvas'); cv.width = cv.height = S;
  const ctx = cv.getContext('2d'); const img = ctx.createImageData(S, S);
  const at = (x, y) => h[((y + S) % S) * S + ((x + S) % S)];
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
    const dx = (at(x + 1, y) - at(x - 1, y)) * 9, dy = (at(x, y + 1) - at(x, y - 1)) * 9;
    const l = Math.hypot(dx, dy, 1); const i = (y * S + x) * 4;
    img.data[i] = Math.round((-dx / l * 0.5 + 0.5) * 255); img.data[i + 1] = Math.round((-dy / l * 0.5 + 0.5) * 255);
    img.data[i + 2] = Math.round((1 / l * 0.5 + 0.5) * 255); img.data[i + 3] = Math.round(at(x, y) * 255);
  }
  ctx.putImageData(img, 0, 0);
  const tex = new THREE.CanvasTexture(cv);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.colorSpace = THREE.NoColorSpace;
  return tex;
}

// Grass tuft card: many thin blades with alpha, light at tips.
export function makeGrassTexture(THREE, rng) {
  const W = 128, Hh = 128;
  const cv = document.createElement('canvas'); cv.width = W; cv.height = Hh;
  const ctx = cv.getContext('2d');
  ctx.clearRect(0, 0, W, Hh);
  for (let k = 0; k < 90; k++) {
    const x0 = W * (0.08 + 0.84 * rng()), h = Hh * (0.35 + 0.65 * rng()), lean = (rng() - 0.5) * 50, w = 0.8 + rng() * 1.6;
    const g = ctx.createLinearGradient(0, Hh, 0, Hh - h);
    const tone = rng();
    g.addColorStop(0, `rgb(${140 + tone * 20},${130 + tone * 20},${75})`);
    g.addColorStop(0.6, `rgb(${170 + tone * 40},${160 + tone * 30},${90 + tone * 20})`);
    g.addColorStop(1, `rgb(${225},${205 + tone * 20},${140})`);
    ctx.fillStyle = g;
    ctx.beginPath(); ctx.moveTo(x0 - w, Hh); ctx.quadraticCurveTo(x0 + lean * 0.3, Hh - h * 0.6, x0 + lean, Hh - h); ctx.lineTo(x0 + w, Hh); ctx.closePath(); ctx.fill();
  }
  const tex = new THREE.CanvasTexture(cv);
  tex.colorSpace = THREE.SRGBColorSpace; tex.generateMipmaps = true;
  return tex;
}
