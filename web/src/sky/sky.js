// Sky, sun/moon lighting, fog, rain and ambience. Owns game.sky (CONTRACT.md).
// Sun position: ~45°N in late October (sunrise ~07:20, sunset ~18:10, solar noon ~12:45).
import { createRain } from './rain.js';
import { createAmbience } from './ambience.js';

const DEG = Math.PI / 180;
const LAT = 45 * DEG;
const SUN_DEC = -10.5 * DEG;
const SOLAR_NOON = 12.75;
const MOON_DEC = 4 * DEG;
const SHADOW_HALF = 60;           // 120 m shadow box
const SHADOW_MAP = 2048;
const DOME_R = 1000;

// Keyframes by sun elevation (degrees). Colours are linear RGB.
const ZENITH = [
  [-18, [0.0012, 0.0018, 0.0045]], [-10, [0.006, 0.010, 0.028]], [-4, [0.025, 0.042, 0.11]],
  [2, [0.05, 0.09, 0.24]], [6, [0.06, 0.15, 0.42]], [10, [0.06, 0.19, 0.56]], [30, [0.04, 0.16, 0.60]], [90, [0.035, 0.145, 0.58]],
];
const HORIZON = [
  [-18, [0.0025, 0.0032, 0.006]], [-10, [0.014, 0.018, 0.034]], [-4, [0.11, 0.08, 0.13]], [-1, [0.40, 0.18, 0.10]],
  [1, [0.45, 0.20, 0.07]], [4, [0.56, 0.32, 0.14]], [8, [0.64, 0.52, 0.38]], [14, [0.68, 0.67, 0.62]], [30, [0.50, 0.64, 0.82]], [90, [0.46, 0.61, 0.82]],
];
const GLOW = [
  [-12, [0, 0, 0]], [-5, [0.20, 0.05, 0.02]], [0, [0.75, 0.22, 0.04]], [5, [0.75, 0.38, 0.10]], [15, [0.45, 0.36, 0.24]], [90, [0.25, 0.23, 0.2]],
];
const SUNCOL = [
  [-2, [1.0, 0.30, 0.10]], [2, [1.0, 0.45, 0.18]], [8, [1.0, 0.68, 0.42]], [20, [1.0, 0.86, 0.70]], [45, [1.0, 0.95, 0.88]], [90, [1.0, 0.97, 0.92]],
];

function sampleKeys(keys, e, out) {
  if (e <= keys[0][0]) return out.setRGB(...keys[0][1]);
  for (let i = 1; i < keys.length; i++) {
    if (e <= keys[i][0]) {
      const [e0, a] = keys[i - 1], [e1, b] = keys[i];
      const t = (e - e0) / (e1 - e0);
      return out.setRGB(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t);
    }
  }
  return out.setRGB(...keys[keys.length - 1][1]);
}
const smooth = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
const lum = (c) => c.r * 0.2126 + c.g * 0.7152 + c.b * 0.0722;

// Direction to a body at hour angle H (radians) and declination dec. x = east, y = up, z = south (north = -z).
function bodyDir(H, dec, out) {
  const east = -Math.cos(dec) * Math.sin(H);
  const north = Math.sin(dec) * Math.cos(LAT) - Math.cos(dec) * Math.cos(H) * Math.sin(LAT);
  const up = Math.sin(dec) * Math.sin(LAT) + Math.cos(dec) * Math.cos(H) * Math.cos(LAT);
  return out.set(east, up, -north).normalize();
}

const VERT = /* glsl */`
varying vec3 vDir;
void main() {
  vDir = position;
  gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
}`;

const FRAG = /* glsl */`
uniform vec3 uSunDir, uMoonDir, uZenith, uHorizon, uGlow, uFogColor, uCloudLit, uCloudShade, uSunColor;
uniform float uTime, uCloudCover, uRain, uStars, uMoonBright, uSunDisc, uFlash, uHaze, uHazeFalloff;
uniform vec2 uCloudOffset;
uniform mat3 uStarRot;
varying vec3 vDir;

float hash12(vec2 p) { vec3 p3 = fract(vec3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
float hash13(vec3 p3) { p3 = fract(p3 * 0.1031); p3 += dot(p3, p3.zyx + 31.32); return fract((p3.x + p3.y) * p3.z); }
float vnoise(vec2 p) {
  vec2 i = floor(p), f = fract(p); vec2 u = f * f * (3.0 - 2.0 * f);
  return mix(mix(hash12(i), hash12(i + vec2(1, 0)), u.x), mix(hash12(i + vec2(0, 1)), hash12(i + vec2(1, 1)), u.x), u.y);
}
float fbm(vec2 p) {
  float s = 0.0, a = 0.5;
  mat2 r = mat2(0.8, -0.6, 0.6, 0.8);
  for (int i = 0; i < 5; i++) { s += a * vnoise(p); p = r * p * 2.03 + 17.1; a *= 0.5; }
  return s / 0.97;
}
float fbm3(vec2 p) {
  float s = 0.0, a = 0.5;
  mat2 r = mat2(0.8, -0.6, 0.6, 0.8);
  for (int i = 0; i < 3; i++) { s += a * vnoise(p); p = r * p * 2.03 + 17.1; a *= 0.5; }
  return s / 0.875;
}

void main() {
  vec3 d = normalize(vDir);
  float y = d.y;
  float h = max(y, 0.0);

  // Sky gradient (Rayleigh-ish: deep at zenith, pale/warm at horizon).
  // Horizon is warm on the sun side, cooler and paler opposite it (Belt of Venus at dusk).
  vec2 sh = normalize(uSunDir.xz + 1e-5), dh = normalize(d.xz + 1e-5);
  float side = dot(sh, dh) * 0.5 + 0.5;
  vec3 horAnti = mix(vec3(dot(uHorizon, vec3(0.3, 0.5, 0.2))), uZenith * 2.2, 0.45);
  vec3 hor = mix(horAnti, uHorizon, smoothstep(0.0, 1.0, side) * 0.7 + 0.3);
  vec3 col = mix(hor, uZenith, pow(h, 0.34));
  if (y < 0.0) col = mix(hor, hor * 0.55, clamp(-y * 4.0, 0.0, 1.0));

  // Mie forward-scatter around the sun and a sunset band along the horizon on the sun side.
  float cs = dot(d, uSunDir);
  float mie = pow(max(cs, 0.0), 6.0) * 0.18 + pow(max(cs, 0.0), 48.0) * 1.0 + pow(max(cs, 0.0), 600.0) * 2.0;
  float band = pow(side, 5.0) * exp(-h * 7.0);
  col += uGlow * (mie + band * 1.1);

  // Stars and Milky Way (in a frame that turns with the night).
  if (uStars > 0.001 && y > -0.05) {
    vec3 sd = uStarRot * d;
    vec3 p = sd * 210.0;
    vec3 cell = floor(p);
    float hs = hash13(cell);
    vec3 nMW = normalize(vec3(0.35, 0.55, 0.76));
    float mw = dot(sd, nMW);
    float mwBand = exp(-mw * mw * 28.0);
    float thresh = 0.975 - mwBand * 0.02;
    float star = 0.0;
    if (hs > thresh) {
      vec3 c = cell + 0.5 + (vec3(hash13(cell + 7.1), hash13(cell + 3.7), hash13(cell + 1.3)) - 0.5) * 0.6;
      float dist = length(p - c);
      float mag = pow((hs - thresh) / (1.0 - thresh), 3.0);
      float tw = 0.65 + 0.35 * sin(uTime * (2.0 + hs * 9.0) + hs * 91.0);
      tw = mix(1.0, tw, smoothstep(0.5, 0.0, y)); // twinkle more near the horizon
      star = smoothstep(0.17, 0.0, dist) * (0.25 + 2.6 * mag) * tw;
      vec3 sc = mix(vec3(1.0, 0.82, 0.66), vec3(0.72, 0.82, 1.0), hash13(cell + 9.9));
      col += sc * star * uStars * 0.45 * smoothstep(-0.02, 0.12, y);
    }
    // Faint galactic glow with dust lanes.
    float mwN = fbm3(vec2(atan(sd.z, sd.x) * 6.0, mw * 14.0));
    float mwN2 = fbm3(vec2(atan(sd.z, sd.x) * 14.0 + 3.0, mw * 30.0));
    col += vec3(0.55, 0.6, 0.75) * mwBand * (0.4 + mwN) * (0.4 + 0.8 * smoothstep(0.45, 0.6, mwN2)) * uStars * 0.004 * smoothstep(0.0, 0.25, y);
  }

  // Moon disc with phase (lit by the real sun direction) and a soft halo.
  float cm = dot(d, uMoonDir);
  float moonR = 0.0135; // radians (slightly larger than life for readability)
  if (cm > cos(moonR * 1.2)) {
    vec3 right = normalize(cross(uMoonDir, vec3(0.0, 1.0, 0.0)));
    vec3 up = cross(right, uMoonDir);
    float sr = sin(moonR);
    vec2 uv = vec2(dot(d, right), dot(d, up)) / sr;
    float r2 = dot(uv, uv);
    float mask = smoothstep(1.0, 0.92, sqrt(r2));
    vec3 n = right * uv.x + up * uv.y - uMoonDir * sqrt(max(0.0, 1.0 - r2));
    float lit = clamp(dot(n, uSunDir) * 1.4, 0.0, 1.0);
    float maria = 0.72 + 0.28 * smoothstep(0.35, 0.65, vnoise(uv * 2.2 + 4.0) * 0.6 + vnoise(uv * 5.0) * 0.4);
    vec3 moonCol = vec3(0.95, 0.93, 0.86) * maria * lit * uMoonBright + vec3(0.02, 0.025, 0.035) * uStars * 0.2;
    col = mix(col, col * (1.0 - 0.95 * uStars) + moonCol, mask);
  }
  col += vec3(0.5, 0.6, 0.8) * (pow(max(cm, 0.0), 900.0) * 0.05 + pow(max(cm, 0.0), 60.0) * 0.008) * uMoonBright * uStars;

  // Sun disc.
  float disc = smoothstep(0.99993, 0.99997, cs);
  col += disc * uSunColor * uSunDisc;

  // Cloud layer: a plane ~1.5 km up, coordinates in km, drifting with the wind.
  if (y > 0.0 && uCloudCover > 0.01) {
    vec2 uv = d.xz / (y + 0.07) * 1.4 + uCloudOffset;
    float n = fbm(uv * 0.9);
    float t = 0.86 - uCloudCover * 1.06;
    float c = smoothstep(t, t + 0.28, n);
    // Self-shadowing: denser toward the sun -> darker.
    float n2 = fbm3(uv * 0.9 + uSunDir.xz * 0.12);
    float dens = smoothstep(t, t + 0.55, n);
    float shade = clamp(0.55 + (n - n2) * 3.5, 0.0, 1.0);
    vec3 cc = mix(uCloudShade, uCloudLit, shade * (1.0 - dens * 0.55));
    cc += uGlow * pow(max(cs, 0.0), 10.0) * (1.0 - dens) * 1.6; // silver lining
    cc *= 1.0 - uRain * 0.35 * dens;
    cc += vec3(0.55, 0.6, 0.75) * uFlash * (0.4 + dens);
    c *= smoothstep(0.0, 0.12, y + uCloudCover * 0.08);
    col = mix(col, cc, c);
  }

  // Aerial perspective: horizon melts into the fog colour.
  float hz = exp(-h * uHazeFalloff);
  col = mix(col, uFogColor, clamp(hz * uHaze, 0.0, 1.0));
  col += vec3(0.25, 0.28, 0.35) * uFlash * 0.4;

  gl_FragColor = vec4(col, 1.0);
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;

export async function createSky(game) {
  const { THREE, scene, camera, renderer, clock } = game;
  const weather = () => game.weather;

  // ---- Dome ----
  const uniforms = {
    uSunDir: { value: new THREE.Vector3(0, 1, 0) }, uMoonDir: { value: new THREE.Vector3(0, -1, 0) },
    uZenith: { value: new THREE.Color() }, uHorizon: { value: new THREE.Color() }, uGlow: { value: new THREE.Color() },
    uFogColor: { value: new THREE.Color() }, uCloudLit: { value: new THREE.Color() }, uCloudShade: { value: new THREE.Color() },
    uSunColor: { value: new THREE.Color() },
    uTime: { value: 0 }, uCloudCover: { value: 0.2 }, uRain: { value: 0 }, uStars: { value: 0 }, uMoonBright: { value: 0 },
    uSunDisc: { value: 0 }, uFlash: { value: 0 }, uHaze: { value: 0.3 }, uHazeFalloff: { value: 8 },
    uCloudOffset: { value: new THREE.Vector2(0, 0) }, uStarRot: { value: new THREE.Matrix3() },
  };
  const domeMat = new THREE.ShaderMaterial({
    uniforms, vertexShader: VERT, fragmentShader: FRAG, side: THREE.BackSide, depthWrite: false, depthTest: false, fog: false,
  });
  const dome = new THREE.Mesh(new THREE.SphereGeometry(DOME_R, 48, 24), domeMat);
  dome.frustumCulled = false; dome.renderOrder = -1000; dome.name = 'skyDome';
  scene.add(dome);
  scene.background = null;

  // ---- Lights ----
  const sunLight = new THREE.DirectionalLight(0xffffff, 3);
  sunLight.castShadow = true;
  const sc = sunLight.shadow;
  sc.mapSize.set(SHADOW_MAP, SHADOW_MAP);
  Object.assign(sc.camera, { left: -SHADOW_HALF, right: SHADOW_HALF, top: SHADOW_HALF, bottom: -SHADOW_HALF, near: 1, far: 700 });
  sc.camera.updateProjectionMatrix();
  sc.bias = -0.0003; sc.normalBias = 0.045;
  scene.add(sunLight); scene.add(sunLight.target);
  const ambient = new THREE.HemisphereLight(0xbfd8ff, 0x3a3428, 1);
  scene.add(ambient);

  scene.fog = new THREE.FogExp2(0x9cb0c0, 0.0008);

  const rain = createRain(game);
  const ambience = createAmbience(game);

  // ---- State ----
  const sky = {
    sunDir: new THREE.Vector3(0, 1, 0), moonDir: new THREE.Vector3(0, -1, 0), daylight01: 1, moonlight01: 0,
    moonPhase01: 0, moonIllum01: 0, sunLight, ambient, horizonColor: new THREE.Color(), fogColor: uniforms.uFogColor.value,
    lightningFlash01: 0, rain, ambience, setShadowCenter, update,
  };

  const center = new THREE.Vector3(), lightDir = new THREE.Vector3(), right = new THREE.Vector3(), upv = new THREE.Vector3();
  const fwd = new THREE.Vector3(), Y = new THREE.Vector3(0, 1, 0);
  const tmpC = new THREE.Color(), tmpC2 = new THREE.Color(), grey = new THREE.Color(), sunCol = new THREE.Color();
  const starAxis = new THREE.Vector3(0, Math.sin(LAT), -Math.cos(LAT)).normalize();
  const m4 = new THREE.Matrix4();
  const texel = (SHADOW_HALF * 2) / SHADOW_MAP;
  let flash = 0, nextStrike = 10, strikeSeq = [];

  function setShadowCenter(v) { center.copy(v); }

  function placeLight() {
    // Snap the centre to shadow-map texels in light space to stop shimmering as the player moves.
    fwd.copy(lightDir).negate();
    right.crossVectors(fwd, Y); if (right.lengthSq() < 1e-6) right.set(1, 0, 0); right.normalize();
    upv.crossVectors(right, fwd);
    const a = center.dot(right), b = center.dot(upv);
    const da = Math.round(a / texel) * texel - a, db = Math.round(b / texel) * texel - b;
    sunLight.target.position.copy(center).addScaledVector(right, da).addScaledVector(upv, db);
    sunLight.position.copy(sunLight.target.position).addScaledVector(lightDir, 300);
    sunLight.target.updateMatrixWorld();
  }

  function update(dt) {
    const w = weather() || {};
    const cloud = w.cloudCover01 ?? 0.2, precip = w.precipitation01 ?? 0, fog01 = w.fog01 ?? 0.05;
    const hours = clock.hours, day = clock.day || 1;
    uniforms.uTime.value = game.time % 10000;

    // Sun & moon.
    const Hs = (hours - SOLAR_NOON) * 15 * DEG;
    bodyDir(Hs, SUN_DEC, sky.sunDir);
    const phase = ((day - 1 + hours / 24) / 29.53 + 0.3) % 1; // day 1: waxing gibbous-ish (0.5 = full)
    sky.moonPhase01 = phase;
    bodyDir(Hs - phase * 2 * Math.PI, MOON_DEC, sky.moonDir);
    sky.moonIllum01 = (1 - Math.cos(phase * 2 * Math.PI)) / 2;
    const sunY = sky.sunDir.y, elev = Math.asin(Math.max(-1, Math.min(1, sunY))) / DEG;

    const daylight = smooth(-0.1, 0.22, sunY);
    sky.daylight01 = daylight;
    const night = 1 - smooth(-0.2, -0.02, sunY);
    const moonUp = smooth(-0.02, 0.12, sky.moonDir.y);
    sky.moonlight01 = moonUp * sky.moonIllum01 * (1 - 0.85 * cloud) * night;

    // Sky colours, desaturated toward grey by cloud cover.
    sampleKeys(ZENITH, elev, uniforms.uZenith.value);
    sampleKeys(HORIZON, elev, uniforms.uHorizon.value);
    sampleKeys(GLOW, elev, uniforms.uGlow.value);
    sampleKeys(SUNCOL, elev, sunCol);
    const moonSky = sky.moonlight01;
    uniforms.uZenith.value.r += 0.004 * moonSky; uniforms.uZenith.value.g += 0.007 * moonSky; uniforms.uZenith.value.b += 0.016 * moonSky;
    uniforms.uHorizon.value.r += 0.006 * moonSky; uniforms.uHorizon.value.g += 0.009 * moonSky; uniforms.uHorizon.value.b += 0.016 * moonSky;
    const ov = smooth(0.35, 1.0, cloud);
    for (const c of [uniforms.uZenith.value, uniforms.uHorizon.value]) {
      const l = lum(c); grey.setRGB(l, l, l * 1.04);
      c.lerp(grey, ov * 0.7).multiplyScalar(1 - ov * 0.25 - precip * 0.38);
    }
    uniforms.uGlow.value.multiplyScalar(1 - ov * 0.75);

    // Clouds: lit by the sun's colour by day, by the moon at night; darker in rain.
    const sunVis = smooth(-0.04, 0.1, sunY);
    const skyL = lum(uniforms.uHorizon.value) * 0.6 + lum(uniforms.uZenith.value) * 0.4;
    const shadeL = Math.max(skyL * 0.85, 0.0035 + 0.01 * sky.moonlight01);
    uniforms.uCloudShade.value.setRGB(shadeL * 0.95, shadeL, shadeL * 1.06).multiplyScalar(1 - precip * 0.6);
    tmpC.copy(sunCol).multiplyScalar(sunVis * (0.95 - ov * 0.55));
    uniforms.uCloudLit.value.copy(uniforms.uCloudShade.value).multiplyScalar(1.2).add(tmpC);
    if (night > 0.5) uniforms.uCloudLit.value.add(tmpC2.setRGB(0.008, 0.01, 0.014).multiplyScalar(sky.moonlight01 * 2));
    uniforms.uCloudCover.value = cloud;
    uniforms.uRain.value = precip;

    // Fog colour = horizon (overcast-weighted), whitened by fog in daylight.
    const fc = uniforms.uFogColor.value;
    fc.copy(uniforms.uHorizon.value).lerp(uniforms.uCloudShade.value, ov * 0.6);
    // Sun-side warmth bleeds into the average haze at golden hour.
    tmpC.copy(uniforms.uGlow.value).multiplyScalar(0.18 * (1 - fog01)); fc.add(tmpC);
    const fl = lum(fc);
    fc.lerp(grey.setRGB(fl * 1.0, fl * 1.04, fl * 1.08), Math.min(1, fog01 * 0.95 + precip * 0.4));
    sky.horizonColor.copy(fc);
    const density = 0.00065 + fog01 * fog01 * 0.03 + precip * 0.0045 + w.humidity01 * 0.0002;
    scene.fog.color.copy(fc);
    scene.fog.density = density;
    uniforms.uHaze.value = Math.min(1, 0.22 + density * 400);
    uniforms.uHazeFalloff.value = 9 - Math.min(8.9, fog01 * fog01 * 11 + precip * 2.5);

    uniforms.uStars.value = smooth(-0.05, -0.2, sunY);
    uniforms.uMoonBright.value = 0.35 + 1.3 * night;
    uniforms.uSunDisc.value = 25 * sunVis * (0.25 + 0.75 * smooth(0.02, 0.3, sunY));
    uniforms.uSunColor.value.copy(sunCol);
    uniforms.uSunDir.value.copy(sky.sunDir);
    uniforms.uMoonDir.value.copy(sky.moonDir);
    m4.makeRotationAxis(starAxis, -(hours / 24) * 2 * Math.PI * 1.0027 - day * 0.0172);
    uniforms.uStarRot.value.setFromMatrix4(m4);

    // Cloud drift (real time; upper winds faster than surface).
    const wv = w.windVec, ws = w.windSpeedMs ?? 2;
    if (wv) { uniforms.uCloudOffset.value.x += wv.x * (ws * 1.5 + 3) * dt * 0.001; uniforms.uCloudOffset.value.y += wv.z * (ws * 1.5 + 3) * dt * 0.001; }

    // Directional light: sun by day, moon by night (only one shadow-casting light).
    const sunInt = 3.4 * sunVis * (1 - 0.78 * Math.pow(cloud, 1.5)) * (1 - 0.65 * fog01) * (1 - 0.3 * precip);
    const moonInt = 0.32 * sky.moonlight01;
    if (sunY > -0.03) {
      lightDir.copy(sky.sunDir); sunLight.color.copy(sunCol); sunLight.intensity = sunInt;
    } else {
      lightDir.copy(sky.moonDir); sunLight.color.setRGB(0.62, 0.72, 1.0); sunLight.intensity = moonInt * (moonUp > 0 ? 1 : 0);
    }
    if (lightDir.y < 0.03) { lightDir.y = 0.03; lightDir.normalize(); }
    sunLight.shadow.intensity = Math.max(0.15, 1 - 0.8 * cloud * cloud - 0.5 * fog01);
    // castShadow stays on: toggling it would recompile every material.
    if (game.player?.position) setShadowCenter(game.player.position);
    placeLight();

    // Hemisphere: sky dome average, with a floor so nights stay readable.
    tmpC.copy(uniforms.uZenith.value).lerp(uniforms.uHorizon.value, 0.5);
    const hl = lum(tmpC);
    const mx = Math.max(tmpC.r, tmpC.g, tmpC.b, 1e-5);
    ambient.color.copy(tmpC).multiplyScalar(1 / mx);
    if (night > 0.5) ambient.color.lerp(tmpC2.setRGB(0.55, 0.65, 1.0), 0.6);
    ambient.groundColor.copy(ambient.color).multiplyScalar(0.32);
    ambient.groundColor.r *= 1.1; ambient.groundColor.b *= 0.75;
    ambient.intensity = Math.min(1.35, 0.06 + 0.08 * night + hl * 3.3 + sky.moonlight01 * 0.15) * (1 + 0.15 * ov);

    // Lightning in storms.
    updateLightning(dt, w);
    if (flash > 0) {
      ambient.intensity += flash * 2.5;
      flash = Math.max(0, flash - dt * 6);
    }
    uniforms.uFlash.value = flash;
    sky.lightningFlash01 = flash;

    // Exposure: night dark but readable.
    renderer.toneMappingExposure = 0.92 + 0.5 * (1 - smooth(0.0, 0.4, daylight)) + 0.12 * ov * daylight * (1 - precip);

    dome.position.copy(camera.position);
    rain.update(dt, w, fc, daylight);
    ambience.update(dt, w, sky);
  }

  function updateLightning(dt, w) {
    if (strikeSeq.length) {
      for (let i = strikeSeq.length - 1; i >= 0; i--) {
        strikeSeq[i] -= dt;
        if (strikeSeq[i] <= 0) { flash = 0.7 + Math.random() * 0.3; strikeSeq.splice(i, 1); }
      }
    }
    if (w.preset !== 'storm' || (w.precipitation01 ?? 0) < 0.6) { nextStrike = 6 + Math.random() * 10; return; }
    nextStrike -= dt;
    if (nextStrike <= 0) {
      nextStrike = 8 + Math.random() * 28;
      const distM = 600 + Math.random() * 5000;
      const bright = distM < 2500 ? 1 : 0.5;
      strikeSeq.push(0, 0.09 + Math.random() * 0.05);
      if (Math.random() < 0.5) strikeSeq.push(0.25 + Math.random() * 0.1);
      flash = 0.4 * bright;
      ambience.thunder(distM);
    }
  }

  game.debug = game.debug || {};
  game.debug.setTime = (h) => { clock.hours = ((h % 24) + 24) % 24; update(0); };
  game.debug.lightning = () => { flash = 1; ambience.thunder(900); };

  if (game.player?.position) center.copy(game.player.position);
  else if (game.world?.spawnPoint) center.copy(game.world.spawnPoint);
  update(0);
  return sky;
}
