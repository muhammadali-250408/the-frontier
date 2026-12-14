// Procedural low-poly animal models, one merged geometry per species variant, drawn with one InstancedMesh each.
// Legs, head/neck and tail are animated in the vertex shader around per-vertex pivots, driven by per-instance
// attributes, so a whole herd is one draw call (plus its shadow pass).
//
// Local space: animal faces +Z, feet at y = 0. Part ids: 0 body, 1 front-left leg, 2 front-right, 3 hind-left,
// 4 hind-right, 5 head+neck, 6 tail.
//   aAnim  (instanced vec4): gaitPhase (radians), legSwingAmp (radians), headPitch (+ = lower head), tailLift (+ = raise)
//   aAnim2 (instanced vec4): bound01 (0 walk/trot, 1 bounding gait), fold01 (legs tucked, bedded), unused, unused

const TAU = Math.PI * 2;

export function createModelKit(THREE) {
  const tmpM = new THREE.Matrix4(), tmpQ = new THREE.Quaternion(), tmpE = new THREE.Euler(), tmpS = new THREE.Vector3(), tmpP = new THREE.Vector3();
  const col = new THREE.Color();

  // A builder collects primitive parts and merges them into one non-indexed BufferGeometry.
  function builder() {
    const parts = [];
    const b = {
      add(geo, { pos = [0, 0, 0], rot = [0, 0, 0], scale = [1, 1, 1], color = 0x777777, part = 0, pivot = [0, 0, 0] } = {}) {
        let g = geo.index ? geo.toNonIndexed() : geo.clone();
        tmpE.set(rot[0], rot[1], rot[2]); tmpQ.setFromEuler(tmpE);
        tmpM.compose(tmpP.set(pos[0], pos[1], pos[2]), tmpQ, tmpS.set(scale[0], scale[1], scale[2]));
        g.applyMatrix4(tmpM);
        g.deleteAttribute('uv');
        parts.push({ g, color, part, pivot });
        return b;
      },
      // Tapered limb between two points (a, b), radii ra (at a) and rb (at b).
      limb(a, bb, ra, rb, opts) {
        const dx = bb[0] - a[0], dy = bb[1] - a[1], dz = bb[2] - a[2];
        const len = Math.hypot(dx, dy, dz);
        const geo = new THREE.CylinderGeometry(rb, ra, len, 6, 1);
        // Cylinder runs along +Y; rotate +Y onto (dx,dy,dz).
        const dir = new THREE.Vector3(dx, dy, dz).normalize();
        const q = new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir);
        let g = geo.toNonIndexed();
        tmpM.compose(tmpP.set((a[0] + bb[0]) / 2, (a[1] + bb[1]) / 2, (a[2] + bb[2]) / 2), q, tmpS.set(1, 1, 1));
        g.applyMatrix4(tmpM); g.deleteAttribute('uv');
        parts.push({ g, color: opts.color ?? 0x777777, part: opts.part ?? 0, pivot: opts.pivot ?? [0, 0, 0] });
        return b;
      },
      build() {
        let n = 0; for (const p of parts) n += p.g.attributes.position.count;
        const pos = new Float32Array(n * 3), nor = new Float32Array(n * 3), clr = new Float32Array(n * 3);
        const part = new Float32Array(n), piv = new Float32Array(n * 3);
        let o = 0;
        for (const p of parts) {
          const pa = p.g.attributes.position, na = p.g.attributes.normal;
          col.set(p.color);
          for (let i = 0; i < pa.count; i++, o++) {
            pos[o * 3] = pa.getX(i); pos[o * 3 + 1] = pa.getY(i); pos[o * 3 + 2] = pa.getZ(i);
            nor[o * 3] = na.getX(i); nor[o * 3 + 1] = na.getY(i); nor[o * 3 + 2] = na.getZ(i);
            // Slight per-vertex shading variation so flat colours don't look like plastic.
            const v = 0.92 + 0.08 * Math.sin(pa.getX(i) * 31.7 + pa.getY(i) * 17.3 + pa.getZ(i) * 23.1);
            clr[o * 3] = col.r * v; clr[o * 3 + 1] = col.g * v; clr[o * 3 + 2] = col.b * v;
            part[o] = p.part; piv[o * 3] = p.pivot[0]; piv[o * 3 + 1] = p.pivot[1]; piv[o * 3 + 2] = p.pivot[2];
          }
          p.g.dispose();
        }
        const geo = new THREE.BufferGeometry();
        geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
        geo.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
        geo.setAttribute('color', new THREE.BufferAttribute(clr, 3));
        geo.setAttribute('aPart', new THREE.BufferAttribute(part, 1));
        geo.setAttribute('aPivot', new THREE.BufferAttribute(piv, 3));
        geo.computeBoundingSphere();
        return geo;
      },
    };
    return b;
  }

  const sph = (w = 10, h = 7) => new THREE.SphereGeometry(1, w, h);
  const cone = (r, h, s = 6) => new THREE.ConeGeometry(r, h, s);

  // ---------- Cervids (black-tailed deer and Roosevelt elk share a skeleton) ----------
  function cervid({ s = 1, body, belly, neck, head, leg, rump, tailTop, tailUnder, antlers = 0, rumpPatch = false }) {
    const b = builder();
    const S = (v) => v.map((x) => x * s);
    const hipY = 0.95 * s;
    // Torso, belly, shoulders and haunches
    b.add(sph(), { pos: S([0, 1.02, 0]), scale: S([0.27, 0.3, 0.66]), color: body });
    b.add(sph(), { pos: S([0, 0.9, 0.02]), scale: S([0.23, 0.2, 0.55]), color: belly });
    b.add(sph(), { pos: S([0, 1.06, 0.38]), scale: S([0.25, 0.3, 0.3]), color: body });
    b.add(sph(), { pos: S([0, 1.06, -0.4]), scale: S([0.26, 0.29, 0.3]), color: body });
    if (rumpPatch) b.add(sph(), { pos: S([0, 1.08, -0.6]), scale: S([0.22, 0.22, 0.1]), color: rump });
    // Legs: upper (thick) + lower (thin) + hoof, swinging from the hip pivot
    const legs = [[1, 0.13, 0.44], [2, -0.13, 0.44], [3, 0.12, -0.44], [4, -0.12, -0.44]];
    for (const [id, x, z] of legs) {
      const hind = id >= 3;
      const piv = S([x, 0.95, z]);
      const knee = S([x, 0.5, z + (hind ? -0.07 : 0.02)]);
      b.limb(S([x, 1.0, z]), knee, (hind ? 0.085 : 0.065) * s, 0.04 * s, { color: hind ? body : leg, part: id, pivot: piv });
      b.limb(knee, S([x, 0.06, z]), 0.034 * s, 0.026 * s, { color: leg, part: id, pivot: piv });
      b.add(cone(0.035 * s, 0.07 * s, 5), { pos: S([x, 0.035, z + 0.01]), color: 0x1c1712, part: id, pivot: piv });
    }
    void hipY;
    // Neck and head (one part, pivot at the base of the neck)
    const np = S([0, 1.12, 0.5]);
    b.limb(S([0, 1.08, 0.48]), S([0, 1.5, 0.78]), 0.13 * s, 0.085 * s, { color: neck, part: 5, pivot: np });
    b.add(sph(8, 6), { pos: S([0, 1.53, 0.84]), scale: S([0.085, 0.09, 0.12]), color: head, part: 5, pivot: np });
    b.add(cone(0.07 * s, 0.24 * s, 6), { pos: S([0, 1.5, 1.0]), rot: [Math.PI / 2 + 0.25, 0, 0], color: head, part: 5, pivot: np });
    b.add(sph(6, 4), { pos: S([0, 1.46, 1.11]), scale: S([0.035, 0.03, 0.03]), color: 0x14110e, part: 5, pivot: np });
    // Big mule-deer-like ears, set wide
    for (const sx of [1, -1]) {
      b.add(cone(0.055 * s, 0.2 * s, 5), { pos: S([0.1 * sx, 1.65, 0.8]), rot: [-0.2, 0, -1.0 * sx], scale: [1, 1, 0.45], color: head, part: 5, pivot: np });
      b.add(sph(5, 4), { pos: S([0.035 * sx, 1.58, 0.93]), scale: S([0.018, 0.018, 0.018]), color: 0x0a0806, part: 5, pivot: np }); // eye
    }
    if (antlers) {
      const a = antlers; // 1 deer (forked), 2 elk (long sweeping beams)
      for (const sx of [1, -1]) {
        const base = S([0.05 * sx, 1.62, 0.8]);
        const tip1 = a === 2 ? S([0.32 * sx, 2.35, 0.45]) : S([0.2 * sx, 1.95, 0.85]);
        b.limb(base, tip1, 0.025 * s, 0.012 * s, { color: 0xcbb89a, part: 5, pivot: np });
        const mid = [(base[0] + tip1[0]) / 2, (base[1] + tip1[1]) / 2, (base[2] + tip1[2]) / 2];
        b.limb(mid, [mid[0] + 0.03 * sx * s, mid[1] + 0.2 * s, mid[2] + 0.14 * s], 0.014 * s, 0.008 * s, { color: 0xcbb89a, part: 5, pivot: np });
        if (a === 2) {
          b.limb(S([0.1 * sx, 1.75, 0.78]), S([0.18 * sx, 1.85, 1.02]), 0.016 * s, 0.008 * s, { color: 0xcbb89a, part: 5, pivot: np });
          const m2 = S([0.26 * sx, 2.15, 0.55]);
          b.limb(m2, [m2[0], m2[1] + 0.2 * s, m2[2] + 0.12 * s], 0.012 * s, 0.006 * s, { color: 0xcbb89a, part: 5, pivot: np });
        }
      }
    }
    // Tail: dark top, white underside (flagged when alarmed)
    const tp = S([0, 1.15, -0.68]);
    b.add(cone(0.06 * s, 0.22 * s, 5), { pos: S([0, 1.05, -0.74]), rot: [-2.8, 0, 0], scale: [1, 1, 0.5], color: tailTop, part: 6, pivot: tp });
    b.add(cone(0.045 * s, 0.19 * s, 5), { pos: S([0, 1.07, -0.685]), rot: [-2.8, 0, 0], scale: [0.85, 0.95, 0.4], color: tailUnder, part: 6, pivot: tp });
    return b.build();
  }

  function wolf() {
    const b = builder();
    const grey = 0x77736a, dark = 0x4a4741, light = 0xb3aca0;
    b.add(sph(), { pos: [0, 0.68, -0.05], scale: [0.2, 0.22, 0.58], color: grey });
    b.add(sph(), { pos: [0, 0.73, 0.3], scale: [0.23, 0.27, 0.3], color: grey }); // chest / ruff
    b.add(sph(), { pos: [0, 0.82, 0.12], scale: [0.17, 0.12, 0.42], color: dark }); // saddle
    b.add(sph(), { pos: [0, 0.6, 0.25], scale: [0.16, 0.16, 0.25], color: light }); // chest underside
    const legs = [[1, 0.1, 0.36], [2, -0.1, 0.36], [3, 0.1, -0.42], [4, -0.1, -0.42]];
    for (const [id, x, z] of legs) {
      const hind = id >= 3, piv = [x, 0.66, z];
      const knee = [x, 0.33, z + (hind ? -0.08 : 0.02)];
      b.limb([x, 0.7, z], knee, hind ? 0.08 : 0.065, 0.042, { color: grey, part: id, pivot: piv });
      b.limb(knee, [x, 0.04, z + (hind ? 0.0 : 0.02)], 0.038, 0.032, { color: light, part: id, pivot: piv });
      b.add(sph(5, 4), { pos: [x, 0.03, z + 0.04], scale: [0.045, 0.03, 0.07], color: dark, part: id, pivot: piv });
    }
    const np = [0, 0.78, 0.48];
    b.limb([0, 0.76, 0.45], [0, 0.9, 0.68], 0.16, 0.11, { color: grey, part: 5, pivot: np });
    b.add(sph(8, 6), { pos: [0, 0.92, 0.74], scale: [0.12, 0.11, 0.13], color: grey, part: 5, pivot: np });
    b.add(new THREE.BoxGeometry(0.1, 0.08, 0.2), { pos: [0, 0.88, 0.9], rot: [0.12, 0, 0], color: light, part: 5, pivot: np });
    b.add(sph(5, 4), { pos: [0, 0.89, 1.0], scale: [0.03, 0.03, 0.03], color: 0x0c0b0a, part: 5, pivot: np });
    for (const sx of [1, -1]) {
      b.add(cone(0.045, 0.12, 4), { pos: [0.065 * sx, 1.04, 0.7], rot: [-0.15, 0, -0.25 * sx], scale: [1, 1, 0.5], color: dark, part: 5, pivot: np });
      b.add(sph(5, 4), { pos: [0.05 * sx, 0.95, 0.84], scale: [0.016, 0.014, 0.014], color: 0x2a2005, part: 5, pivot: np });
    }
    const tp = [0, 0.76, -0.58];
    b.add(cone(0.085, 0.5, 6), { pos: [0, 0.6, -0.74], rot: [-2.55, 0, 0], color: grey, part: 6, pivot: tp });
    b.add(cone(0.04, 0.12, 5), { pos: [0, 0.42, -0.86], rot: [-2.55, 0, 0], color: 0x2a2826, part: 6, pivot: tp });
    return b.build();
  }

  function hare() {
    const b = builder();
    const brown = 0x7d6a52, white = 0xe8e4dc, mid = 0xa99a84;
    b.add(sph(), { pos: [0, 0.17, -0.02], scale: [0.11, 0.12, 0.18], color: brown });
    b.add(sph(), { pos: [0, 0.15, -0.1], scale: [0.115, 0.115, 0.12], color: brown }); // haunch
    b.add(sph(), { pos: [0, 0.11, 0.02], scale: [0.08, 0.07, 0.13], color: white }); // belly
    // Long hind feet (white), short front legs
    for (const [id, x, z] of [[1, 0.04, 0.1], [2, -0.04, 0.1]]) {
      const piv = [x, 0.14, z];
      b.limb([x, 0.14, z], [x, 0.01, z + 0.02], 0.02, 0.016, { color: white, part: id, pivot: piv });
    }
    for (const [id, x] of [[3, 0.07], [4, -0.07]]) {
      const piv = [x, 0.13, -0.08];
      b.add(sph(6, 4), { pos: [x, 0.1, -0.09], scale: [0.04, 0.06, 0.07], color: brown, part: id, pivot: piv });
      b.add(new THREE.BoxGeometry(0.04, 0.025, 0.15), { pos: [x, 0.012, -0.05], color: white, part: id, pivot: piv });
    }
    const np = [0, 0.22, 0.1];
    b.add(sph(8, 6), { pos: [0, 0.27, 0.15], scale: [0.065, 0.065, 0.08], color: mid, part: 5, pivot: np });
    b.add(sph(5, 4), { pos: [0, 0.255, 0.225], scale: [0.03, 0.03, 0.03], color: white, part: 5, pivot: np });
    for (const sx of [1, -1]) {
      b.add(sph(5, 4), { pos: [0.033 * sx, 0.39, 0.1], rot: [-0.35, 0, -0.18 * sx], scale: [0.022, 0.1, 0.01], color: brown, part: 5, pivot: np });
      b.add(sph(4, 3), { pos: [0.036 * sx, 0.475, 0.072], rot: [-0.35, 0, -0.18 * sx], scale: [0.016, 0.02, 0.008], color: 0x1e1a14, part: 5, pivot: np });
      b.add(sph(4, 3), { pos: [0.042 * sx, 0.285, 0.19], scale: [0.012, 0.012, 0.012], color: 0x0a0806, part: 5, pivot: np });
    }
    b.add(sph(5, 4), { pos: [0, 0.18, -0.2], scale: [0.035, 0.035, 0.03], color: white, part: 6, pivot: [0, 0.18, -0.18] });
    return b.build();
  }

  // Shader patch shared by the colour and the shadow-depth materials.
  const HEADER = /* glsl */`
    attribute float aPart; attribute vec3 aPivot; attribute vec4 aAnim; attribute vec4 aAnim2;
    mat3 fRotX(float a) { float c = cos(a), s = sin(a); return mat3(1.0, 0.0, 0.0, 0.0, c, s, 0.0, -s, c); }
    float fPartAngle() {
      float p = aPart;
      if (p < 0.5) return 0.0;
      if (p > 4.5 && p < 5.5) return aAnim.z;
      if (p > 5.5) return aAnim.w;
      // Leg phase offsets: walk (lateral sequence) blended toward bound (fronts together, hinds together).
      float walkOff = p < 1.5 ? 0.0 : p < 2.5 ? 3.14159 : p < 3.5 ? 4.712 : 1.5708;
      float bndOff  = p < 1.5 ? 0.0 : p < 2.5 ? 0.35 : p < 3.5 ? 3.14159 : 3.5;
      float off = mix(walkOff, bndOff, aAnim2.x);
      float swing = aAnim.y * sin(aAnim.x + off);
      float fold = p < 2.5 ? 1.45 : -1.5;
      return mix(swing, fold, aAnim2.y);
    }
  `;
  function patch(shader) {
    shader.vertexShader = HEADER + shader.vertexShader
      .replace('#include <beginnormal_vertex>', 'vec3 objectNormal = fRotX(fPartAngle()) * vec3(normal);\n#ifdef USE_TANGENT\nvec3 objectTangent = vec3(tangent.xyz);\n#endif')
      .replace('#include <begin_vertex>', 'vec3 transformed = aPivot + fRotX(fPartAngle()) * (vec3(position) - aPivot);');
  }

  // Species mesh: InstancedMesh with animation attributes and slot management.
  function speciesMesh(scene, geometry, max, { roughness = 0.92, castShadow = true } = {}) {
    geometry.setAttribute('aAnim', new THREE.InstancedBufferAttribute(new Float32Array(max * 4), 4));
    geometry.setAttribute('aAnim2', new THREE.InstancedBufferAttribute(new Float32Array(max * 4), 4));
    const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness, metalness: 0 });
    mat.onBeforeCompile = patch;
    mat.customProgramCacheKey = () => 'animalAnim';
    const mesh = new THREE.InstancedMesh(geometry, mat, max);
    const depth = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking });
    depth.onBeforeCompile = patch; depth.customProgramCacheKey = () => 'animalAnimDepth';
    mesh.customDepthMaterial = depth;
    mesh.castShadow = castShadow; mesh.receiveShadow = false;
    mesh.frustumCulled = false;
    const zero = new THREE.Matrix4().makeScale(0, 0, 0);
    for (let i = 0; i < max; i++) mesh.setMatrixAt(i, zero);
    mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    const anim = geometry.attributes.aAnim, anim2 = geometry.attributes.aAnim2;
    anim.setUsage(THREE.DynamicDrawUsage); anim2.setUsage(THREE.DynamicDrawUsage);
    scene.add(mesh);
    const free = []; for (let i = max - 1; i >= 0; i--) free.push(i);
    mesh.count = 0; // grows to the highest slot in use (unused slots are zero-scaled)
    return {
      mesh, max,
      alloc() { if (!free.length) return -1; const i = free.pop(); if (i + 1 > mesh.count) mesh.count = i + 1; return i; },
      release(i) { mesh.setMatrixAt(i, zero); free.push(i); mesh.instanceMatrix.needsUpdate = true; },
      write(i, matrix, phase, amp, head, tail, bound, fold) {
        mesh.setMatrixAt(i, matrix);
        const a = anim.array, b2 = anim2.array, o = i * 4;
        a[o] = phase % TAU; a[o + 1] = amp; a[o + 2] = head; a[o + 3] = tail;
        b2[o] = bound; b2[o + 1] = fold;
      },
      setTint(i, c) { mesh.setColorAt(i, c); mesh.instanceColor.needsUpdate = true; },
      commit() { mesh.instanceMatrix.needsUpdate = true; anim.needsUpdate = true; anim2.needsUpdate = true; },
    };
  }

  return { cervid, wolf, hare, speciesMesh };
}
