// Small helpers shared by the survival files.

// Interactable with several actions; the mouse wheel cycles which one E performs.
// getActions() -> array of {label, run} (falsy entries ignored).
export function makeMulti(position, radius, getActions) {
  const m = {
    position, radius, idx: 0, actions: [], multi: true,
    refresh() { m.actions = getActions().filter(Boolean); if (m.idx >= m.actions.length) m.idx = 0; return m.actions; },
    enabled() { return m.refresh().length > 0; },
    label() {
      const a = m.refresh(); if (!a.length) return '';
      const cur = a[m.idx];
      return a.length > 1 ? `${cur.label}      [wheel: ${a.map((x, i) => i === m.idx ? '●' : '○').join('')}]` : cur.label;
    },
    onUse() { const a = m.refresh(); a[m.idx]?.run(); },
    cycle(d) { const n = m.refresh().length; if (n) m.idx = ((m.idx + d) % n + n) % n; },
  };
  return m;
}

// Merge simple geometries (position + normal) into one, painting a vertex colour per part.
export function mergeParts(THREE, parts) {
  let n = 0;
  const flat = parts.map(({ geom, color }) => { const g = geom.index ? geom.toNonIndexed() : geom; g.computeVertexNormals(); n += g.attributes.position.count; return { g, color: new THREE.Color(color) }; });
  const pos = new Float32Array(n * 3), nor = new Float32Array(n * 3), col = new Float32Array(n * 3);
  let o = 0;
  for (const { g, color } of flat) {
    const c = g.attributes.position.count;
    pos.set(g.attributes.position.array, o * 3); nor.set(g.attributes.normal.array, o * 3);
    for (let i = 0; i < c; i++) { col[(o + i) * 3] = color.r; col[(o + i) * 3 + 1] = color.g; col[(o + i) * 3 + 2] = color.b; }
    o += c;
  }
  const out = new THREE.BufferGeometry();
  out.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  out.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
  out.setAttribute('color', new THREE.BufferAttribute(col, 3));
  out.computeBoundingSphere();
  return out;
}

// Positioned/rotated copy of a geometry (for building merged parts).
export function placed(geom, x, y, z, rx = 0, ry = 0, rz = 0, sx = 1, sy = sx, sz = sx) {
  const g = geom.clone();
  g.scale(sx, sy, sz); g.rotateX(rx); g.rotateZ(rz); g.rotateY(ry); g.translate(x, y, z);
  return g;
}

// Deterministic per-position displacement (keeps shared corners of non-indexed polyhedra together).
export function jitter(geom, seed, amt) {
  const p = geom.attributes.position;
  const h = (x, y, z) => { const v = Math.sin(x * 127.1 + y * 311.7 + z * 74.7 + seed * 13.3) * 43758.5453; return v - Math.floor(v); };
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i), k = 1 + (h(+x.toFixed(4), +y.toFixed(4), +z.toFixed(4)) - 0.5) * amt;
    p.setXYZ(i, x * k, y * k, z * k);
  }
  return geom;
}
