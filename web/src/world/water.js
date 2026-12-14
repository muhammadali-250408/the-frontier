// River surface: a strip mesh that follows the river centreline, with a custom flowing-water shader.
import { makeWaterNormals } from './textures.js';
import { HALF } from './heightfield.js';

export function createWater(game, hf) {
  const { THREE } = game;
  const X0 = -1536, X1 = 1536, ACROSS = 14;
  const xs = [];
  for (let x = X0; x <= X1; x += (Math.abs(x) < HALF + 40 ? 2 : 6)) xs.push(x);
  const nA = ACROSS + 1, nV = xs.length * nA;
  const pos = new Float32Array(nV * 3), uv = new Float32Array(nV * 2), dep = new Float32Array(nV);
  let v = 0;
  for (const x of xs) {
    const r = hf.river(x, 0);
    const inv = 1 / Math.sqrt(1 + r.dir * r.dir);
    const px = -r.dir * inv, pz = inv; // perpendicular (toward +z bank)
    const hw = r.hw * 1.35, cz = r.cz, wy = r.wy;
    for (let a = 0; a < nA; a++, v++) {
      const u = (a / ACROSS) * 2 - 1, off = u * hw;
      const wx = x + px * off, wz = cz + pz * off;
      pos[v * 3] = wx; pos[v * 3 + 1] = wy; pos[v * 3 + 2] = wz;
      uv[v * 2] = x; uv[v * 2 + 1] = off;
      const inside = Math.abs(wx) <= HALF && Math.abs(wz) <= HALF;
      const g = inside ? hf.heightAt(wx, wz) : hf.heightRaw(wx, wz);
      dep[v] = wy - g;
    }
  }
  const idx = [];
  for (let s = 0; s < xs.length - 1; s++) for (let a = 0; a < ACROSS; a++) {
    const i0 = s * nA + a, i1 = i0 + 1, i2 = i0 + nA, i3 = i2 + 1;
    idx.push(i0, i1, i2, i1, i3, i2);
  }
  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  geo.setAttribute('aUv', new THREE.BufferAttribute(uv, 2));
  geo.setAttribute('aDepth', new THREE.BufferAttribute(dep, 1));
  geo.setIndex(idx);
  geo.computeBoundingSphere();

  const normals = makeWaterNormals(THREE, game.rng.makeRng((game.params.seed | 0) + 404));
  const uniforms = THREE.UniformsUtils.merge([THREE.UniformsLib.fog, {
    uTime: { value: 0 }, uNormals: { value: null },
    uSkyH: { value: new THREE.Color(0x9cc0e0) }, uSkyZ: { value: new THREE.Color(0x4a78b0) },
    uSunDir: { value: new THREE.Vector3(0.3, 0.8, 0.2) }, uSunCol: { value: new THREE.Color(1, 0.95, 0.85) },
    uDeep: { value: new THREE.Color(0x0d2420) }, uShallow: { value: new THREE.Color(0x4d6a50) },
    uLight: { value: 1 },
  }]);
  uniforms.uNormals.value = normals;
  const mat = new THREE.ShaderMaterial({
    uniforms, fog: true, transparent: true, depthWrite: false, side: THREE.DoubleSide,
    vertexShader: /* glsl */`
      attribute vec2 aUv; attribute float aDepth;
      varying vec3 vW; varying vec2 vUv; varying float vDepth;
      #include <fog_pars_vertex>
      void main() {
        vec4 wp = modelMatrix * vec4(position, 1.0);
        vW = wp.xyz; vUv = aUv; vDepth = aDepth;
        vec4 mvPosition = viewMatrix * wp;
        gl_Position = projectionMatrix * mvPosition;
        #include <fog_vertex>
      }`,
    fragmentShader: /* glsl */`
      uniform float uTime; uniform sampler2D uNormals;
      uniform vec3 uSkyH, uSkyZ, uSunDir, uSunCol, uDeep, uShallow; uniform float uLight;
      varying vec3 vW; varying vec2 vUv; varying float vDepth;
      #include <fog_pars_fragment>
      void main() {
        float depth = max(vDepth, 0.0);
        float speed = 0.6 + 0.9 * smoothstep(1.2, 0.3, depth);
        vec2 p = vUv;
        vec4 n1 = texture2D(uNormals, p * vec2(0.09, 0.13) - vec2(uTime * 0.075 * speed, 0.0));
        vec4 n2 = texture2D(uNormals, p * vec2(0.26, 0.3) + vec2(-uTime * 0.12 * speed, uTime * 0.02));
        vec4 n3 = texture2D(uNormals, p * 0.012 - vec2(uTime * 0.02, 0.0));
        vec2 dn = (n1.xy - 0.5) * 1.0 + (n2.xy - 0.5) * 0.7 + (n3.xy - 0.5) * 0.6;
        float rough = 0.35 + 0.65 * smoothstep(1.4, 0.2, depth);
        vec3 n = normalize(vec3(dn.x * rough, 1.0, dn.y * rough));
        vec3 V = normalize(cameraPosition - vW);
        if (V.y < 0.0) n.y = -n.y;
        float ndv = max(dot(n, V), 0.0);
        float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);
        vec3 R = reflect(-V, n);
        vec3 sky = mix(uSkyH, uSkyZ, clamp(R.y * 1.6, 0.0, 1.0)) * uLight;
        float df = 1.0 - exp(-depth * 1.3);
        vec3 body = mix(uShallow, uDeep, df) * (0.25 + 0.75 * uLight);
        vec3 col = mix(body, sky * 0.85, clamp(fres * 0.8 + 0.06, 0.0, 0.9));
        float sp = pow(max(dot(R, normalize(uSunDir)), 0.0), 180.0);
        col += uSunCol * sp * 4.0 * step(0.0, uSunDir.y);
        // foam on riffles and at the banks
        float fn = n2.a * 0.6 + n1.a * 0.6;
        float foam = smoothstep(0.55, 0.95, fn + smoothstep(0.35, 0.05, depth) * 0.55) * smoothstep(0.0, 0.06, depth);
        foam *= 0.55 + 0.45 * smoothstep(1.0, 0.3, depth);
        col = mix(col, vec3(0.85, 0.88, 0.86) * (0.2 + 0.8 * uLight), foam * 0.6);
        float alpha = clamp(mix(0.25, 0.9, df) + fres * 0.4 + foam * 0.5, 0.0, 0.97);
        alpha *= smoothstep(0.0, 0.05, depth);
        gl_FragColor = vec4(col, alpha);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
        #include <fog_fragment>
      }`,
  });
  const mesh = new THREE.Mesh(geo, mat);
  mesh.renderOrder = 2; mesh.name = 'river';
  mesh.frustumCulled = false;
  game.scene.add(mesh);

  const tmpC = new THREE.Color();
  function update(dt) {
    uniforms.uTime.value += dt;
    const sky = game.sky, scene = game.scene;
    if (scene.fog && scene.fog.color) uniforms.uSkyH.value.copy(scene.fog.color);
    if (scene.background && scene.background.isColor) uniforms.uSkyZ.value.copy(scene.background);
    else uniforms.uSkyZ.value.copy(uniforms.uSkyH.value).multiplyScalar(0.7).lerp(tmpC.setRGB(0.12, 0.25, 0.5), 0.4);
    const day = sky?.daylight01 ?? 1, moon = sky?.moonlight01 ?? 0;
    uniforms.uLight.value = Math.min(1, 0.04 + day + moon * 0.15);
    if (sky?.sunDir) uniforms.uSunDir.value.copy(sky.sunDir);
    if (sky?.sunLight) uniforms.uSunCol.value.copy(sky.sunLight.color).multiplyScalar(Math.min(1.5, sky.sunLight.intensity ?? 1) * day);
  }
  return { mesh, update };
}
