// Boot, wiring and the frame loop. See ../CONTRACT.md for every field on `game`.
import * as THREE from 'three';
import { createEvents } from './core/events.js';
import { makeRng, makeNoise } from './core/noise.js';
import { createClock } from './core/clock.js';
import { createInput } from './core/input.js';
import { createAudio } from './core/audio.js';
import { createInteract } from './core/interact.js';
import { createWorld } from './world/terrain.js';
import { createWeather } from './sky/weather.js';
import { createSky } from './sky/sky.js';
import { createPlayer } from './player/controller.js';
import { createWildlife } from './wildlife/wildlife.js';
import { createRifle } from './weapons/rifle.js';
import { createSurvival } from './survival/index.js';
import { createHud } from './ui/hud.js';

const qs = new URLSearchParams(location.search);
const params = {
  seed: parseInt(qs.get('seed') ?? '1851', 10) || 1851,
  time: qs.has('time') ? parseFloat(qs.get('time')) : 8.5,
  debug: qs.get('debug') === '1',
  weather: qs.get('weather') || null,
  quality: qs.get('quality') || 'medium',
};

const container = document.getElementById('game');
const renderer = new THREE.WebGLRenderer({ antialias: params.quality !== 'low', powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(devicePixelRatio, params.quality === 'high' ? 2 : 1.25));
renderer.setSize(innerWidth, innerHeight);
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.0;
renderer.shadowMap.enabled = params.quality !== 'low';
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
container.appendChild(renderer.domElement);

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(70, innerWidth / innerHeight, 0.05, 1500);
camera.rotation.order = 'YXZ';
scene.add(camera); // so view-model children (rifle) render

const noise = makeNoise(params.seed);
const game = {
  THREE, scene, camera, renderer, params, started: false, time: 0,
  rng: Object.assign(makeRng(params.seed), { makeRng, noise2: noise.noise2, fbm2: noise.fbm2 }),
  debug: {},
};
window.game = game;

// --- Minimal UI services (hud.js may replace these with richer versions) ---
const promptEl = document.getElementById('prompt');
const toastsEl = document.getElementById('toasts');
game.ui = {
  menuOpen: false,
  setPrompt(text) { if (promptEl.textContent !== text) promptEl.textContent = text; },
  toast(text, seconds = 3) {
    const el = document.createElement('div'); el.className = 'toast'; el.textContent = text;
    toastsEl.appendChild(el);
    while (toastsEl.children.length > 4) toastsEl.firstChild.remove();
    setTimeout(() => { el.style.opacity = '0'; setTimeout(() => el.remove(), 700); }, seconds * 1000);
  },
};

const systems = [];
async function boot() {
  game.events = createEvents();
  game.events.on('toast', ({ text, seconds }) => game.ui.toast(text, seconds));
  game.clock = createClock(game, params.time);
  game.input = createInput(game, renderer.domElement);
  game.audio = createAudio();
  game.interact = createInteract(game);
  game.heatSources = [];

  game.world = await createWorld(game);
  game.weather = await createWeather(game);
  game.sky = await createSky(game);
  game.player = createPlayer(game);
  await createSurvival(game);            // sets items, inventory, stats, crafting, heatSources
  game.wildlife = await createWildlife(game);
  game.weapon = await createRifle(game);
  game.hud = await createHud(game);

  // Update order (CONTRACT.md)
  systems.push(game.clock, game.weather, game.sky, game.player, game.world, game.wildlife, game.weapon,
    game.survival, game.interact, game.hud);

  game.events.on('playerDied', ({ cause }) => {
    game.input.unlock();
    setTimeout(() => {
      document.getElementById('death-cause').textContent = `Cause: ${cause}.`;
      document.getElementById('death-days').textContent = `You lasted until ${game.clock.label()}.`;
      document.getElementById('death').classList.remove('hidden');
    }, 1800);
  });

  document.getElementById('loading').textContent = 'Ready.';
  const btn = document.getElementById('start-btn');
  btn.disabled = false;
  btn.addEventListener('click', () => game.start());
  document.getElementById('restart-btn').addEventListener('click', () => location.reload());
  requestAnimationFrame(frame);
}

game.start = () => {
  if (game.started) return;
  game.started = true;
  document.getElementById('title').classList.add('hidden');
  game.audio.resume?.();
  game.input.lock();
  game.events.emit('gameStarted', {});
};

let debugEl = null;
if (params.debug) { debugEl = document.createElement('div'); debugEl.id = 'debug'; document.body.appendChild(debugEl); }
let last = performance.now(), fpsAcc = 0, fpsN = 0, fps = 0;
function frame(now) {
  requestAnimationFrame(frame);
  const rawDt = (now - last) / 1000; last = now;
  const dt = Math.min(0.1, Math.max(0, rawDt));
  game.time += dt;
  if (game.started) {
    for (const s of systems) { if (s && s.update) { try { s.update(dt); } catch (e) { reportError(s, e); } } }
  } else {
    // Title screen: slow orbit-free idle view, sky still animates.
    game.sky?.update?.(dt); game.world?.update?.(dt);
    if (game.player) game.player.update(0);
  }
  renderer.render(scene, camera);
  game.input?.endFrame();
  fpsAcc += rawDt; fpsN++;
  if (fpsAcc > 0.5) { fps = fpsN / fpsAcc; fpsAcc = 0; fpsN = 0; }
  if (debugEl && game.player) {
    const p = game.player.position, w = game.weather;
    debugEl.textContent = `${fps.toFixed(0)} fps  ${renderer.info.render.calls} draws  ${(renderer.info.render.triangles / 1000).toFixed(0)}k tris\n` +
      `pos ${p.x.toFixed(1)} ${p.y.toFixed(1)} ${p.z.toFixed(1)}  biome ${game.world.biomeAt(p.x, p.z)}  water ${game.player.waterDepthM.toFixed(2)}m\n` +
      `${game.clock.label()}  ${w?.preset} ${w?.airTemperatureC?.toFixed(1)}°C wind ${w?.windSpeedMs?.toFixed(1)}m/s`;
  }
  game.fps = fps;
}
const errorsSeen = new Set();
function reportError(s, e) {
  const key = String(e && e.stack || e).slice(0, 200);
  if (!errorsSeen.has(key)) { errorsSeen.add(key); console.error('[frame] system update failed', e); }
}

addEventListener('resize', () => {
  camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix();
  renderer.setSize(innerWidth, innerHeight);
});

boot().catch((e) => {
  console.error(e);
  document.getElementById('loading').textContent = 'Failed to load: ' + e.message;
});
