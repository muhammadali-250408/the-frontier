// Rain streaks around the camera. One LineSegments draw; all motion happens in the vertex shader
// (drops are fixed in world space and wrap around the camera), so there is no per-frame CPU work.
const MAX = 3500;
const S = 34;   // horizontal box (m)
const H = 22;   // vertical box (m)

export function createRain(game) {
  const { THREE, scene, camera } = game;
  const seeds = new Float32Array(MAX * 2 * 4);
  const pos = new Float32Array(MAX * 2 * 3); // unused by the shader but required by three
  for (let i = 0; i < MAX; i++) {
    const x = Math.random(), y = Math.random(), z = Math.random();
    for (let e = 0; e < 2; e++) {
      const o = (i * 2 + e) * 4;
      seeds[o] = x; seeds[o + 1] = y; seeds[o + 2] = z; seeds[o + 3] = e;
    }
  }
  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  geo.setAttribute('aSeed', new THREE.BufferAttribute(seeds, 4));
  geo.setDrawRange(0, 0);

  const uniforms = {
    uCam: { value: new THREE.Vector3() }, uTime: { value: 0 }, uVel: { value: new THREE.Vector3(0, -9, 0) },
    uLen: { value: 0.05 }, uColor: { value: new THREE.Color(0.7, 0.72, 0.75) }, uOpacity: { value: 0.35 },
  };
  const mat = new THREE.ShaderMaterial({
    uniforms, transparent: true, depthWrite: false, fog: false,
    vertexShader: /* glsl */`
      attribute vec4 aSeed;
      uniform vec3 uCam, uVel; uniform float uTime, uLen;
      varying float vA;
      const float S = ${S.toFixed(1)}, H = ${H.toFixed(1)};
      void main() {
        float j = 0.85 + 0.3 * fract(aSeed.x * 71.13 + aSeed.z * 13.7);
        vec3 vel = uVel * j;
        vec3 b = aSeed.xyz * vec3(S, H, S) + vel * uTime;
        vec3 p;
        p.x = uCam.x + mod(b.x - uCam.x, S) - S * 0.5;
        p.y = uCam.y + mod(b.y - uCam.y, H) - H * 0.5;
        p.z = uCam.z + mod(b.z - uCam.z, S) - S * 0.5;
        p -= vel * uLen * aSeed.w;
        vec4 mv = viewMatrix * vec4(p, 1.0);
        float d = length(mv.xyz);
        vA = (1.0 - smoothstep(4.0, S * 0.5, d)) * smoothstep(1.0, 3.5, d) * mix(1.0, 0.15, aSeed.w);
        gl_Position = projectionMatrix * mv;
      }`,
    fragmentShader: /* glsl */`
      uniform vec3 uColor; uniform float uOpacity; varying float vA;
      void main() {
        gl_FragColor = vec4(uColor, vA * uOpacity);
        #include <tonemapping_fragment>
        #include <colorspace_fragment>
      }`,
  });
  const lines = new THREE.LineSegments(geo, mat);
  lines.frustumCulled = false; lines.renderOrder = 10; lines.name = 'rain';
  scene.add(lines);

  let t = 0;
  return {
    object: lines,
    update(dt, w, fogColor, daylight) {
      const p = w?.precipitation01 ?? 0;
      const n = p < 0.02 ? 0 : Math.floor(MAX * Math.min(1, 0.15 + p * 0.85));
      geo.setDrawRange(0, n * 2);
      lines.visible = n > 0;
      if (!n) return;
      t = (t + dt) % 600;
      uniforms.uTime.value = t;
      uniforms.uCam.value.copy(camera.position);
      const ws = Math.min(14, w.windSpeedMs ?? 0) * 0.8;
      uniforms.uVel.value.set(w.windVec.x * ws, -8.5 - p * 1.5, w.windVec.z * ws);
      // Streaks are a little brighter than the haze so they read against it; dim at night.
      uniforms.uColor.value.copy(fogColor).multiplyScalar(1.6).addScalar(0.04 + 0.08 * daylight);
      uniforms.uOpacity.value = (0.16 + 0.2 * p) * (0.5 + 0.5 * daylight);
    },
  };
}
