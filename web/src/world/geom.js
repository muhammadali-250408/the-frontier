// Small geometry helpers: merge non-indexed geometries with per-vertex colours, and shader injection for instanced foliage.

// parts: [{geo, color: THREE.Color | (x,y,z)=>[r,g,b], matrix?: Matrix4}]
export function mergeColored(THREE, parts, { uv = false, upNormals = false } = {}) {
  let total = 0;
  const geos = parts.map((p) => {
    let g = p.geo.index ? p.geo.toNonIndexed() : p.geo.clone();
    if (p.matrix) g.applyMatrix4(p.matrix);
    if (!g.attributes.normal) g.computeVertexNormals();
    total += g.attributes.position.count;
    return g;
  });
  const pos = new Float32Array(total * 3), nor = new Float32Array(total * 3), col = new Float32Array(total * 3);
  const uvs = uv ? new Float32Array(total * 2) : null;
  let o = 0;
  geos.forEach((g, k) => {
    const P = g.attributes.position, Nn = g.attributes.normal, U = g.attributes.uv, c = parts[k].color;
    for (let i = 0; i < P.count; i++, o++) {
      const x = P.getX(i), y = P.getY(i), z = P.getZ(i);
      pos[o * 3] = x; pos[o * 3 + 1] = y; pos[o * 3 + 2] = z;
      if (upNormals) { nor[o * 3 + 1] = 1; } else { nor[o * 3] = Nn.getX(i); nor[o * 3 + 1] = Nn.getY(i); nor[o * 3 + 2] = Nn.getZ(i); }
      if (typeof c === 'function') { const v = c(x, y, z, i); col[o * 3] = v[0]; col[o * 3 + 1] = v[1]; col[o * 3 + 2] = v[2]; }
      else { col[o * 3] = c.r; col[o * 3 + 1] = c.g; col[o * 3 + 2] = c.b; }
      if (uvs && U) { uvs[o * 2] = U.getX(i); uvs[o * 2 + 1] = U.getY(i); }
    }
    g.dispose();
  });
  const out = new THREE.BufferGeometry();
  out.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  out.setAttribute('normal', new THREE.BufferAttribute(nor, 3));
  out.setAttribute('color', new THREE.BufferAttribute(col, 3));
  if (uvs) out.setAttribute('uv', new THREE.BufferAttribute(uvs, 2));
  out.computeBoundingSphere();
  return out;
}

// Wind sway (+ optional distance fade) for instanced foliage. `shared` = {uTime, uWind} uniform objects.
export function addFoliageFx(material, shared, { amp = 0.01, freq = 1.2, fadeR = 0 } = {}) {
  material.onBeforeCompile = (sh) => {
    sh.uniforms.uTime = shared.uTime; sh.uniforms.uWind = shared.uWind;
    sh.vertexShader = sh.vertexShader
      .replace('#include <common>', `#include <common>\nuniform float uTime;\nuniform float uWind;`)
      .replace('#include <begin_vertex>', `#include <begin_vertex>
#ifdef USE_INSTANCING
  vec3 iPos = vec3(instanceMatrix[3][0], instanceMatrix[3][1], instanceMatrix[3][2]);
#else
  vec3 iPos = vec3(0.0);
#endif
  float hgt = max(transformed.y, 0.0);
  float ph = iPos.x * 0.21 + iPos.z * 0.17;
  float gust = 0.55 + 0.45 * sin(uTime * 0.6 + iPos.x * 0.015 + iPos.z * 0.01);
  float sw = uWind * gust * hgt * hgt * ${amp.toFixed(4)};
  transformed.x += sin(uTime * ${freq.toFixed(3)} + ph) * sw;
  transformed.z += cos(uTime * ${(freq * 0.83).toFixed(3)} + ph * 1.3) * sw * 0.6;
  ${fadeR > 0 ? `transformed *= smoothstep(${fadeR.toFixed(1)}, ${(fadeR * 0.72).toFixed(1)}, distance(iPos.xz, cameraPosition.xz));` : ''}
`);
  };
  material.customProgramCacheKey = () => `foliage_${amp}_${freq}_${fadeR}`;
  return material;
}
