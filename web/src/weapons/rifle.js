// .50 calibre percussion half-stock plains rifle (Hawken pattern, c. 1851). Muzzle-loading, single shot.
// First-person view model (procedural geometry, drawn after the world with a depth clear so it never clips into
// trees), aiming, black-powder smoke that drifts on the wind, flash, recoil, procedural boom with valley echoes,
// misfires in the wet, and a four-step reload (powder, patch and ball, ram, cap) that consumes inventory items.

const STEPS = [
  { id: 'powder', secs: 2.0, item: 'powder_shot', missing: 'You have no powder.' },
  { id: 'ball', secs: 1.7, item: 'lead_ball', missing: 'You have no lead balls.' },
  { id: 'ram', secs: 2.2, item: null },
  { id: 'cap', secs: 1.1, item: 'percussion_cap', missing: 'You have no percussion caps.' },
];
const TOTAL = STEPS.reduce((s, x) => s + x.secs, 0);
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const lerp = (a, b, t) => a + (b - a) * t;
const smooth = (t) => t * t * (3 - 2 * t);

export async function createRifle(game) {
  const { THREE, camera, scene, renderer } = game;

  // ---------- Materials and procedural textures ----------
  function walnutTexture() {
    const c = document.createElement('canvas'); c.width = 512; c.height = 64;
    const g = c.getContext('2d');
    g.fillStyle = '#5b3920'; g.fillRect(0, 0, 512, 64);
    for (let i = 0; i < 140; i++) {
      const y = Math.random() * 64, a = 0.05 + Math.random() * 0.12;
      g.strokeStyle = Math.random() < 0.5 ? `rgba(30,15,6,${a})` : `rgba(140,90,50,${a * 0.7})`;
      g.lineWidth = 0.5 + Math.random() * 1.5; g.beginPath();
      for (let x = 0; x <= 512; x += 16) g.lineTo(x, y + Math.sin(x * 0.02 + i) * (2 + Math.random() * 2));
      g.stroke();
    }
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = 4; t.repeat.set(1.2, 5);
    return t;
  }
  function brownedTexture() {
    const c = document.createElement('canvas'); c.width = 64; c.height = 256;
    const g = c.getContext('2d'); g.fillStyle = '#2b2520'; g.fillRect(0, 0, 64, 256);
    for (let i = 0; i < 400; i++) { g.fillStyle = `rgba(${70 + Math.random() * 40},${50 + Math.random() * 20},30,${Math.random() * 0.15})`; g.fillRect(Math.random() * 64, Math.random() * 256, 2 + Math.random() * 6, 1 + Math.random() * 3); }
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
  }
  const VM_ORDER = 1000;
  const vmMat = (p) => { const m = new THREE.MeshStandardMaterial({ ...p, transparent: true, opacity: 1 }); return m; };
  const mats = {
    walnut: vmMat({ map: walnutTexture(), roughness: 0.5, metalness: 0 }),
    steel: vmMat({ map: brownedTexture(), color: 0xc8c0b8, roughness: 0.5, metalness: 0.3 }),
    brass: vmMat({ color: 0xc29a48, roughness: 0.35, metalness: 0.55 }),
    hickory: vmMat({ color: 0x8b6a44, roughness: 0.6 }),
    copper: vmMat({ color: 0xb86b3c, roughness: 0.4, metalness: 0.5 }),
    sleeve: vmMat({ color: 0x6b5236, roughness: 0.95 }), // buckskin
    skin: vmMat({ color: 0xa8765a, roughness: 0.75 }),
    horn: vmMat({ color: 0xd8c9a2, roughness: 0.5 }),
    lead: vmMat({ color: 0x77787a, roughness: 0.4, metalness: 0.7 }),
    linen: vmMat({ color: 0xd9ccb0, roughness: 0.9 }),
  };

  // ---------- Geometry helpers (merge by material) ----------
  const tmpM = new THREE.Matrix4(), tmpQ = new THREE.Quaternion(), tmpE = new THREE.Euler(), tmpV = new THREE.Vector3(), tmpS = new THREE.Vector3();
  function part(geo, pos = [0, 0, 0], rot = [0, 0, 0], scale = [1, 1, 1]) {
    const g = geo.index ? geo.toNonIndexed() : geo;
    tmpE.set(rot[0], rot[1], rot[2]); tmpQ.setFromEuler(tmpE);
    tmpM.compose(tmpV.set(...pos), tmpQ, tmpS.set(...scale)); g.applyMatrix4(tmpM);
    return g;
  }
  function merge(geos) {
    let n = 0; for (const g of geos) n += g.attributes.position.count;
    const pos = new Float32Array(n * 3), nor = new Float32Array(n * 3), uv = new Float32Array(n * 2);
    let o = 0;
    for (const g of geos) {
      pos.set(g.attributes.position.array, o * 3); nor.set(g.attributes.normal.array, o * 3);
      if (g.attributes.uv) uv.set(g.attributes.uv.array, o * 2);
      o += g.attributes.position.count;
    }
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(pos, 3)); geo.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); geo.setAttribute('uv', new THREE.BufferAttribute(uv, 2));
    geo.computeBoundingSphere();
    return geo;
  }
  const box = (w, h, d) => new THREE.BoxGeometry(w, h, d);
  const cyl = (r1, r2, h, s = 8) => new THREE.CylinderGeometry(r1, r2, h, s);
  const ZX = Math.PI / 2;

  // Rifle local space: barrel points along -Z, origin at the wrist (just behind the lock). Metres.
  const BARREL_Y = 0.03, BARREL_R = 0.0145, MUZZLE_Z = -0.94;
  const rifle = new THREE.Group();
  const meshes = [];
  function addMesh(geo, mat, parent = rifle) { const m = new THREE.Mesh(geo, mat); m.renderOrder = VM_ORDER + 1; m.frustumCulled = false; parent.add(m); meshes.push(m); return m; }

  // Wood: one extruded side profile (half-stock forend, lock panel, wrist, comb, drop to a crescent butt)
  {
    const pts = [[-0.64, 0.004], [-0.62, 0.0], [-0.1, 0.0], [-0.04, -0.014], [0.06, -0.022], [0.14, -0.048], [0.45, -0.135],
      [0.428, -0.07], [0.432, 0.0], [0.16, 0.014], [0.05, 0.03], [0.0, 0.03], [-0.06, 0.026], [-0.64, 0.026]];
    const shape = new THREE.Shape(); shape.moveTo(pts[0][0], pts[0][1]); for (let i = 1; i < pts.length; i++) shape.lineTo(pts[i][0], pts[i][1]);
    const W = 0.03;
    const g = new THREE.ExtrudeGeometry(shape, { depth: W, bevelEnabled: true, bevelThickness: 0.005, bevelSize: 0.004, bevelSegments: 2, curveSegments: 4 });
    g.translate(0, 0, -W / 2); g.rotateY(-Math.PI / 2);
    const stock = g.index ? g.toNonIndexed() : g; stock.computeVertexNormals();
    addMesh(stock, mats.walnut);
  }
  // Browned iron: octagonal barrel, breech, lock plate, sights, tang, wedge pin
  addMesh(merge([
    part(cyl(BARREL_R, BARREL_R, 0.88, 8), [0, BARREL_Y, -0.5], [ZX, Math.PI / 8, 0]),
    part(box(0.028, 0.026, 0.05), [0, BARREL_Y - 0.002, -0.045]),
    part(box(0.004, 0.032, 0.11), [0.02, 0.018, -0.03]),
    part(box(0.003, 0.009, 0.004), [0, BARREL_Y + BARREL_R + 0.004, MUZZLE_Z + 0.025]),
    part(box(0.016, 0.004, 0.006), [0, BARREL_Y + BARREL_R + 0.002, -0.32]),
    part(box(0.005, 0.012, 0.004), [0.0055, BARREL_Y + BARREL_R + 0.006, -0.32]),
    part(box(0.005, 0.012, 0.004), [-0.0055, BARREL_Y + BARREL_R + 0.006, -0.32]),
    part(box(0.012, 0.004, 0.08), [0, 0.038, 0.03]),
    part(cyl(0.004, 0.004, 0.012, 6), [0.006, BARREL_Y + 0.012, -0.06], [0, 0, -0.5]),
  ]), mats.steel);
  // Brass furniture: crescent butt plate, trigger guard, nose cap, thimbles, wedge escutcheons
  const guard = new THREE.TorusGeometry(0.03, 0.0035, 5, 10, Math.PI);
  addMesh(merge([
    part(box(0.04, 0.14, 0.008), [0, -0.068, 0.437], [0.1, 0, 0]),
    part(guard, [0, -0.012, 0.035], [0, ZX, Math.PI]),
    part(box(0.005, 0.004, 0.09), [0, -0.012, 0.035]),
    part(box(0.04, 0.03, 0.012), [0, 0.013, -0.645]),
    part(cyl(0.006, 0.006, 0.02, 6), [0, BARREL_Y - 0.028, -0.72], [ZX, 0, 0]),
    part(cyl(0.006, 0.006, 0.02, 6), [0, BARREL_Y - 0.028, -0.84], [ZX, 0, 0]),
    part(box(0.041, 0.006, 0.012), [0, 0.016, -0.42]),
  ]), mats.brass);
  // Double set triggers
  addMesh(merge([
    part(box(0.003, 0.022, 0.004), [0, -0.012, 0.02], [0.3, 0, 0]),
    part(box(0.003, 0.02, 0.004), [0, -0.012, 0.045], [0.3, 0, 0]),
  ]), mats.steel);
  // Hammer (pivots at the back of the lock)
  const hammer = new THREE.Group(); hammer.position.set(0.022, 0.016, -0.012); rifle.add(hammer);
  addMesh(merge([
    part(box(0.006, 0.026, 0.011), [0, 0.011, -0.006]),
    part(box(0.006, 0.009, 0.022), [-0.007, 0.023, -0.022]),
    part(box(0.006, 0.007, 0.014), [0, 0.025, 0.007], [-0.5, 0, 0]),
  ]), mats.steel, hammer);
  // Percussion cap on the nipple
  const cap = addMesh(part(cyl(0.0035, 0.0035, 0.006, 8), [0.009, BARREL_Y + 0.019, -0.06], [0, 0, -0.5]), mats.copper);
  // Ramrod (hickory with brass tip); origin at its handle end, rod extends toward -Z
  const ramrod = new THREE.Group(); rifle.add(ramrod);
  const RAM_LEN = 0.84, RAM_HOME = new THREE.Vector3(0, -0.002, -0.08);
  addMesh(part(cyl(0.0045, 0.0045, RAM_LEN, 6), [0, 0, -RAM_LEN / 2], [ZX, 0, 0]), mats.hickory, ramrod);
  addMesh(part(cyl(0.005, 0.005, 0.02, 6), [0, 0, -RAM_LEN + 0.01], [ZX, 0, 0]), mats.brass, ramrod);
  ramrod.position.copy(RAM_HOME);
  // Arms: buckskin sleeves and hands
  const leftArm = new THREE.Group(); rifle.add(leftArm);
  addMesh(merge([part(new THREE.SphereGeometry(1, 8, 6), [0, BARREL_Y - 0.045, -0.4], [0, 0, 0], [0.04, 0.032, 0.07])]), mats.skin, leftArm);
  addMesh(part(cyl(0.04, 0.05, 0.4, 8), [-0.05, -0.19, -0.33], [1.35, 0, 0.4]), mats.sleeve, leftArm);
  const rightArm = new THREE.Group(); rifle.add(rightArm);
  addMesh(merge([part(new THREE.SphereGeometry(1, 8, 6), [0.006, -0.022, 0.07], [0, 0, 0], [0.034, 0.036, 0.05])]), mats.skin, rightArm);
  // Reload props: powder horn, patched ball
  const horn = new THREE.Group(); rifle.add(horn); horn.visible = false;
  addMesh(merge([part(cyl(0.006, 0.028, 0.2, 8), [0, 0.1, 0], [0, 0, 0])]), mats.horn, horn);
  const ball = new THREE.Group(); rifle.add(ball); ball.visible = false;
  addMesh(new THREE.SphereGeometry(0.0065, 8, 6), mats.lead, ball);
  addMesh(part(box(0.03, 0.002, 0.03), [0, -0.007, 0]), mats.linen, ball);
  // Muzzle marker and flash
  const muzzle = new THREE.Object3D(); muzzle.position.set(0, BARREL_Y, MUZZLE_Z); rifle.add(muzzle);
  const flashTex = (() => {
    const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d');
    const gr = g.createRadialGradient(64, 64, 0, 64, 64, 64);
    gr.addColorStop(0, 'rgba(255,250,220,1)'); gr.addColorStop(0.25, 'rgba(255,190,90,0.9)'); gr.addColorStop(0.6, 'rgba(255,110,30,0.35)'); gr.addColorStop(1, 'rgba(255,80,0,0)');
    g.fillStyle = gr; g.fillRect(0, 0, 128, 128);
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
  })();
  const flash = new THREE.Sprite(new THREE.SpriteMaterial({ map: flashTex, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true }));
  flash.renderOrder = VM_ORDER + 5; flash.scale.setScalar(0.5); flash.visible = false; flash.position.z = -0.12; muzzle.add(flash);

  // The view-model pivot: child of the camera. A tiny first mesh clears the depth buffer so the gun never clips into
  // the world; every view-model material is in the transparent queue so it draws after water and foliage too.
  const vm = new THREE.Group(); vm.add(rifle); camera.add(vm);
  const clearer = new THREE.Mesh(new THREE.PlaneGeometry(0.001, 0.001), new THREE.MeshBasicMaterial({ colorWrite: false, depthWrite: false, transparent: true }));
  clearer.renderOrder = VM_ORDER; clearer.frustumCulled = false; clearer.position.z = -0.2;
  clearer.onBeforeRender = (r) => r.clearDepth();
  vm.add(clearer);
  for (const m of meshes) { m.castShadow = false; m.receiveShadow = false; }

  // Muzzle-flash light lives in the world, always present (intensity 0) so shaders never recompile.
  const flashLight = new THREE.PointLight(0xffb060, 0, 30, 2);
  scene.add(flashLight);

  // ---------- Smoke ----------
  const smokeTex = (() => {
    const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d');
    for (let i = 0; i < 26; i++) {
      const x = 64 + (Math.random() - 0.5) * 50, y = 64 + (Math.random() - 0.5) * 50, r = 18 + Math.random() * 26;
      const gr = g.createRadialGradient(x, y, 0, x, y, r);
      gr.addColorStop(0, 'rgba(255,255,255,0.22)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
      g.fillStyle = gr; g.fillRect(0, 0, 128, 128);
    }
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
  })();
  const SMOKE_N = 64;
  const puffs = [];
  for (let i = 0; i < SMOKE_N; i++) {
    const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: smokeTex, transparent: true, depthWrite: false, opacity: 0, color: 0xeeeeee }));
    s.visible = false; s.renderOrder = 5; scene.add(s);
    puffs.push({ s, vel: new THREE.Vector3(), age: 0, life: 1, size0: 0.3, size1: 3, peak: 0.8, rot: 0, spin: 0 });
  }
  let nextPuff = 0;
  function spawnPuff(pos, vel, size0, size1, life, peak, tint = null) {
    const p = puffs[nextPuff]; nextPuff = (nextPuff + 1) % SMOKE_N;
    p.s.position.copy(pos); p.vel.copy(vel); p.age = 0; p.life = life; p.size0 = size0; p.size1 = size1; p.peak = peak;
    p.s.material.rotation = Math.random() * 6.28; p.spin = (Math.random() - 0.5) * 0.3; p.tint = tint; p.s.visible = true;
    return p;
  }
  const smokeColor = new THREE.Color();
  function updateSmoke(dt) {
    const w = game.weather, ws = w?.windSpeedMs ?? 1, wv = w?.windVec;
    const day = game.sky?.daylight01 ?? 1;
    const lum = lerp(0.12, 0.92, clamp(day, 0, 1));
    for (const p of puffs) {
      if (!p.s.visible) continue;
      p.age += dt;
      if (p.age >= p.life) { p.s.visible = false; continue; }
      const k = Math.exp(-2.2 * dt);
      p.vel.multiplyScalar(k);
      const drift = 1 - k;
      if (wv) { p.vel.x += wv.x * ws * 0.8 * drift; p.vel.z += wv.z * ws * 0.8 * drift; }
      p.vel.y += 0.35 * dt;
      p.s.position.addScaledVector(p.vel, dt);
      const t = p.age / p.life;
      p.s.scale.setScalar(lerp(p.size0, p.size1, 1 - Math.pow(1 - t, 4)));
      p.s.material.rotation += p.spin * dt;
      p.s.material.opacity = p.peak * Math.min(1, p.age * 12) * Math.pow(1 - t, 1.6);
      if (p.tint) smokeColor.copy(p.tint).multiplyScalar(lum + 0.1); else smokeColor.setScalar(lum);
      p.s.material.color.copy(smokeColor);
    }
  }

  // ---------- Audio ----------
  const A = () => (game.audio && game.audio.ctx && game.audio.ready ? game.audio : null);
  function boom() {
    const a = A(); if (!a) return;
    const { ctx, master } = a, t = ctx.currentTime;
    a.burst({ duration: 0.1, gain: 0.9, freq: 2500, type: 'highpass', attack: 0.001 });
    a.burst({ duration: 0.9, gain: 1.1, freq: 1400, type: 'lowpass', attack: 0.002 });
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.frequency.setValueAtTime(95, t); o.frequency.exponentialRampToValueAtTime(30, t + 0.4);
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(1.1, t + 0.005); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.6);
    o.connect(g).connect(master); o.start(t); o.stop(t + 0.7);
    // Echoes off the valley walls: later, softer, duller
    const echoes = [[0.38, 0.32, 700], [0.95, 0.22, 520], [1.7, 0.13, 420], [2.6, 0.08, 320], [3.7, 0.045, 260]];
    for (const [d, gn, f] of echoes) a.burst({ duration: 1.1, gain: gn, freq: f, type: 'lowpass', attack: 0.03, at: t + d });
    a.burst({ duration: 3.2, gain: 0.18, freq: 160, type: 'lowpass', attack: 0.25, at: t + 0.2 });
  }
  const snap = () => A()?.burst({ duration: 0.05, gain: 0.45, freq: 2600, type: 'highpass', attack: 0.001 });
  const click = () => A()?.burst({ duration: 0.03, gain: 0.25, freq: 1800, type: 'bandpass', q: 4, attack: 0.001 });
  const pour = () => A()?.burst({ duration: 0.9, gain: 0.06, freq: 5000, type: 'bandpass', q: 1.5, attack: 0.15 });
  const scrape = () => A()?.burst({ duration: 0.22, gain: 0.12, freq: 2200, type: 'bandpass', q: 6, attack: 0.03 });
  const thunk = () => A()?.burst({ duration: 0.08, gain: 0.25, freq: 500, type: 'lowpass', attack: 0.002 });

  // ---------- State ----------
  const weapon = {
    loaded: true, state: 'ready', loadStage: 4, reloadProgress01: 0, aim01: 0, ammo: { balls: 0, powderShots: 0, caps: 0 },
    misfireChanceOverride: null, aimOverride: null, lastShot: null, object3d: vm, shotsFired: 0,
  };
  let reloading = false, stepIdx = 0, stepT = 0, kick = 0, flashT = 0, swayX = 0, swayY = 0;
  const camPos = new THREE.Vector3(), dir = new THREE.Vector3(), mPos = new THREE.Vector3(), tmp = new THREE.Vector3(), up = new THREE.Vector3(0, 1, 0);

  const inv = () => game.inventory;
  const infinite = () => !inv() || typeof inv().remove !== 'function';
  const count = (id) => (infinite() ? 99 : (inv().count?.(id) ?? 0));
  function refreshAmmo() {
    weapon.ammo.balls = count('lead_ball'); weapon.ammo.powderShots = count('powder_shot'); weapon.ammo.caps = count('percussion_cap');
  }
  function setState() {
    weapon.loaded = weapon.loadStage >= 4;
    weapon.state = reloading ? `reloading:${STEPS[stepIdx].id}` : weapon.loaded ? 'ready' : 'empty';
    let done = 0; for (let i = 0; i < weapon.loadStage && i < STEPS.length; i++) done += STEPS[i].secs;
    weapon.reloadProgress01 = clamp((done + (reloading ? stepT : 0)) / TOTAL, 0, 1);
  }

  function startReload() {
    if (reloading) return false;
    if (weapon.loadStage >= 4) { game.ui?.toast?.('The rifle is already loaded.', 2); return false; }
    if (game.player?.isSwimming) { game.ui?.toast?.("You can't load a rifle while swimming.", 2); return false; }
    for (let i = weapon.loadStage; i < STEPS.length; i++) {
      const s = STEPS[i];
      if (s.item && !infinite() && !(inv().has ? inv().has(s.item, 1) : count(s.item) > 0)) { game.ui?.toast?.(s.missing, 2.5); return false; }
    }
    reloading = true; stepIdx = weapon.loadStage; stepT = 0; stepStarted(stepIdx);
    setState(); return true;
  }
  function stepStarted(i) {
    const id = STEPS[i].id;
    if (id === 'powder') pour();
    if (id === 'ball') setTimeout(thunk, 900);
    if (id === 'ram') { scrape(); setTimeout(scrape, 700); setTimeout(thunk, 1200); setTimeout(scrape, 1500); }
    if (id === 'cap') setTimeout(click, 700);
  }
  function interruptReload(msg = 'Reload interrupted.') {
    if (!reloading) return;
    reloading = false; stepT = 0; setState();
    if (msg) game.ui?.toast?.(msg, 2);
  }
  weapon.reload = startReload;
  weapon.cancelReload = () => interruptReload(null);

  function misfireChance() {
    if (weapon.misfireChanceOverride != null) return weapon.misfireChanceOverride;
    const wet = game.weather?.isRaining || (game.stats?.wetness01 ?? 0) > 0.7 || (game.player?.waterDepthM ?? 0) > 1.1;
    return wet ? 0.3 : 0.03;
  }

  // Fire the rifle. Returns a result object (for tests and HUD).
  weapon.fire = (opts = {}) => {
    if (reloading) { interruptReload(); return { fired: false, reason: 'reloading' }; }
    if (weapon.loadStage < 3) { click(); game.ui?.toast?.('The rifle is not loaded.', 1.5); return { fired: false, reason: 'empty' }; }
    if (weapon.loadStage === 3) { click(); game.ui?.toast?.('No cap on the nipple. Press R to cap it.', 2); return { fired: false, reason: 'uncapped' }; }
    weapon.loadStage = 3; hammerTarget = 0; cap.visible = false;
    if (!opts.noMisfire && Math.random() < misfireChance()) {
      snap(); kick = Math.max(kick, 0.15);
      game.ui?.toast?.("Misfire! The cap snapped but the charge didn't take.", 3);
      setState();
      return { fired: false, misfire: true };
    }
    weapon.loadStage = 0; weapon.shotsFired++;
    vm.updateMatrixWorld(true);
    camera.getWorldPosition(camPos); camera.getWorldDirection(dir);
    // Aimed shots go where the sights point; hip shots wander a little
    const spread = lerp(0.022, 0.0015, weapon.aim01);
    tmp.set((Math.random() - 0.5) * 2, (Math.random() - 0.5) * 2, (Math.random() - 0.5) * 2).multiplyScalar(spread);
    dir.add(tmp).normalize();
    muzzle.getWorldPosition(mPos);
    // Effects
    boom();
    kick = 1; flashT = 0.06; flash.visible = true; flash.material.rotation = Math.random() * 6.28; flash.scale.setScalar(0.45 + Math.random() * 0.25);
    flashLight.position.copy(mPos); flashLight.intensity = 400;
    const pl = game.player;
    if (pl) { pl.pitch = Math.min(1.5, pl.pitch + lerp(0.075, 0.05, weapon.aim01)); pl.yaw += (Math.random() - 0.5) * 0.02; }
    for (let i = 0; i < 20; i++) {
      const sp = 2 + Math.random() * Math.random() * 22;
      tmp.copy(dir).multiplyScalar(sp); tmp.x += (Math.random() - 0.5) * 1.5; tmp.y += (Math.random() - 0.3) * 1.2; tmp.z += (Math.random() - 0.5) * 1.5;
      spawnPuff(mPos, tmp, 0.3 + Math.random() * 0.3, 3.5 + Math.random() * 3.5, 6 + Math.random() * 5, 0.6 + Math.random() * 0.3);
    }
    for (let i = 0; i < 4; i++) { tmp.set((Math.random() - 0.5) * 0.6, 0.2 + Math.random() * 0.4, (Math.random() - 0.5) * 0.6); spawnPuff(mPos, tmp, 0.2, 1.6, 4 + Math.random() * 3, 0.5); }
    game.events?.emit?.('shot', { position: mPos.clone(), dir: dir.clone(), loudnessM: 900 });
    // Ballistics: straight line to 250 m; terrain and tree trunks stop the ball.
    const world = game.world;
    let hit = null;
    try { hit = game.wildlife?.hitTest?.(camPos, dir, 250) ?? null; } catch (e) { hit = null; }
    const limit = hit ? hit.distance : 250;
    let blockedAt = Infinity;
    if (world?.heightAt) {
      for (let t = 1; t < limit; t += 1.25) {
        tmp.copy(camPos).addScaledVector(dir, t);
        const gy = world.heightAt(tmp.x, tmp.z);
        if (tmp.y < gy) { blockedAt = t; break; }
        if (tmp.y < gy + 14) {
          const cols = world.collidersNear?.(tmp.x, tmp.z, 0.6);
          if (cols && cols.length) {
            let blocked = false;
            for (const c of cols) if ((tmp.x - c.x) ** 2 + (tmp.z - c.z) ** 2 < c.r * c.r) { blocked = true; break; }
            if (blocked) { blockedAt = t; break; }
          }
        }
      }
    }
    const result = { fired: true, misfire: false, hit: false, killed: false, distance: null, species: null };
    if (hit && hit.distance < blockedAt) {
      const d = hit.distance;
      const dmg = 1.25 * (d <= 50 ? 1 : lerp(1, 0.6, clamp((d - 50) / 200, 0, 1)));
      const r = hit.applyHit(dmg, 'rifle') || {};
      Object.assign(result, { hit: true, killed: !!r.killed, distance: d, species: hit.animal?.species, zone: hit.zone ?? r.zone });
      game.events?.emit?.('shotHit', { species: hit.animal?.species, distance: d, killed: !!r.killed });
    } else if (blockedAt < 250) {
      // Dust kicked up where the ball strikes
      tmp.copy(camPos).addScaledVector(dir, blockedAt);
      const dust = new THREE.Color(0.75, 0.66, 0.52);
      for (let i = 0; i < 4; i++) spawnPuff(tmp, mPos.set((Math.random() - 0.5), 0.6 + Math.random(), (Math.random() - 0.5)), 0.15, 0.9 + Math.random(), 1.5 + Math.random(), 0.6, dust);
      result.impact = tmp.clone();
    }
    weapon.lastShot = result;
    setState();
    return result;
  };

  // ---------- Poses ----------
  const POSE = {
    hip: { p: [0.17, -0.22, -0.28], r: [0.03, 0.1, 0.06] },
    aim: { p: [0, -(BARREL_Y + BARREL_R + 0.0085), -0.24], r: [0, 0, 0] },
    low: { p: [0.2, -0.3, -0.26], r: [-0.35, 0.55, 0.35] },
    load: { p: [0.02, -0.55, -0.42], r: [1.05, 0.15, 0.1] },
    cap: { p: [0.05, -0.17, -0.26], r: [0.25, 0.55, 0.7] },
  };
  const cur = { p: new THREE.Vector3(0.17, -0.5, -0.3), r: new THREE.Vector3() };
  let hammerTarget = -0.6, hammerAngle = -0.6;

  weapon.update = (dt) => {
    refreshAmmo();
    const pl = game.player, input = game.input;
    const hidden = game.ui?.menuOpen || !pl || pl.alive === false || pl.sleeping;
    vm.visible = !hidden;
    const canAct = !hidden && game.started !== false;
    // Input
    if (canAct) {
      if (input?.pressed?.('KeyR')) startReload();
      if (input?.mousePressed?.(0)) weapon.fire();
    }
    if (reloading && (!canAct || pl?.isSprinting || pl?.isSwimming)) interruptReload(canAct ? 'Reload interrupted.' : null);
    // Reload progress
    if (reloading) {
      stepT += dt;
      const s = STEPS[stepIdx];
      if (stepT >= s.secs) {
        if (s.item && !infinite() && !inv().remove(s.item, 1)) { interruptReload(s.missing); }
        else {
          weapon.loadStage = stepIdx + 1; stepT = 0;
          if (s.id === 'cap') { cap.visible = true; hammerTarget = -0.6; }
          if (weapon.loadStage >= 4) { reloading = false; game.events?.emit?.('rifleLoaded', {}); }
          else { stepIdx++; stepStarted(stepIdx); }
        }
      }
    }
    setState();
    // Aim
    const wantAim = canAct && !reloading && (weapon.aimOverride ?? input?.mouseDown?.(2)) && !pl?.isSprinting && !pl?.isSwimming;
    weapon.aim01 = clamp(weapon.aim01 + (wantAim ? dt * 5 : -dt * 6), 0, 1);
    const ea = smooth(weapon.aim01);
    const fov = lerp(70, 45, ea);
    if (Math.abs(camera.fov - fov) > 0.01) { camera.fov = fov; camera.updateProjectionMatrix(); }
    // Target pose
    let tp = POSE.hip.p, tr = POSE.hip.r;
    const lowered = pl?.isSprinting || pl?.isSwimming;
    let ramAnim = false, hornAnim = false, ballAnim = false;
    if (reloading) {
      const id = STEPS[stepIdx].id;
      if (id === 'cap') { tp = POSE.cap.p; tr = POSE.cap.r; } else { tp = POSE.load.p; tr = POSE.load.r; }
      ramAnim = id === 'ram'; hornAnim = id === 'powder'; ballAnim = id === 'ball';
    } else if (lowered) { tp = POSE.low.p; tr = POSE.low.r; }
    const k = Math.min(1, dt * (reloading ? 5 : 10));
    const blend = reloading || lowered ? 0 : ea;
    for (let i = 0; i < 3; i++) {
      const p = lerp(tp[i], POSE.aim.p[i], blend), r = lerp(tr[i], POSE.aim.r[i], blend);
      cur.p.setComponent(i, cur.p.getComponent(i) + (p - cur.p.getComponent(i)) * k);
      cur.r.setComponent(i, cur.r.getComponent(i) + (r - cur.r.getComponent(i)) * k);
    }
    // Movement sway, breathing, mouse lag, recoil
    const speed = pl ? Math.hypot(pl.velocity?.x ?? 0, pl.velocity?.z ?? 0) : 0;
    const mv = clamp(speed / 2.5, 0, 1.6) * (1 - ea * 0.8);
    const hb = pl?.headBob ?? 0, tt = game.time ?? 0;
    swayX += ((input?.mouseDX ?? 0) * -0.0004 - swayX) * Math.min(1, dt * 8);
    swayY += ((input?.mouseDY ?? 0) * 0.0004 - swayY) * Math.min(1, dt * 8);
    swayX = clamp(swayX, -0.03, 0.03); swayY = clamp(swayY, -0.03, 0.03);
    const breathe = (1 - ea * 0.7) * 0.004;
    kick = Math.max(0, kick - dt * 4);
    const kc = kick * kick;
    rifle.position.set(
      cur.p.x + Math.sin(hb) * 0.014 * mv + swayX + Math.sin(tt * 0.9) * breathe * 0.5,
      cur.p.y - Math.abs(Math.cos(hb)) * 0.012 * mv + swayY + Math.sin(tt * 1.7) * breathe - (lowered ? 0 : 0),
      cur.p.z + kc * 0.11);
    rifle.rotation.set(cur.r.x + kc * 0.22 + Math.sin(tt * 1.7) * breathe * 0.6, cur.r.y + swayX * 2, cur.r.z + Math.sin(hb) * 0.02 * mv);
    // Hammer
    if (reloading) hammerTarget = STEPS[stepIdx].id === 'cap' ? -0.4 : 0;
    hammerAngle += (hammerTarget - hammerAngle) * Math.min(1, dt * (hammerTarget > hammerAngle ? 40 : 8));
    hammer.rotation.x = hammerAngle;
    // Ramrod: pull out, flip, ram twice, return
    if (ramAnim) {
      const t = stepT / STEPS[2].secs;
      if (t < 0.2) { ramrod.rotation.y = 0; ramrod.position.set(RAM_HOME.x, RAM_HOME.y, RAM_HOME.z - smooth(t / 0.2) * 0.9); }
      else {
        // Above the muzzle along the bore, handle end outward (rod reversed)
        ramrod.rotation.y = Math.PI;
        const u = (t - 0.2) / 0.8;
        const depth = u < 0.85 ? 0.45 + 0.3 * Math.abs(Math.sin(u / 0.85 * Math.PI * 2)) : lerp(0.45, 0, (u - 0.85) / 0.15);
        ramrod.position.set(0, BARREL_Y, MUZZLE_Z - RAM_LEN + depth);
      }
    } else { ramrod.rotation.y = 0; ramrod.position.lerp(RAM_HOME, Math.min(1, dt * 12)); }
    // Horn and ball props at the muzzle
    horn.visible = hornAnim;
    if (hornAnim) { const t = stepT / STEPS[0].secs; horn.position.set(0.0, BARREL_Y + 0.02, MUZZLE_Z - 0.05); horn.rotation.set(-ZX - 0.4 + Math.sin(t * Math.PI) * 0.6, 0, 0.3); }
    ball.visible = ballAnim;
    if (ballAnim) { const t = stepT / STEPS[1].secs; ball.position.set(0, BARREL_Y, MUZZLE_Z - 0.06 * (1 - smooth(clamp(t * 1.4, 0, 1))) + 0.01); ball.rotation.set(ZX, 0, 0); }
    // Flash
    if (flashT > 0) { flashT -= dt; if (flashT <= 0) flash.visible = false; }
    flashLight.intensity = flashLight.intensity > 1 ? flashLight.intensity * Math.exp(-dt * 40) : 0;
    updateSmoke(dt);
  };

  refreshAmmo(); setState();
  game.debug = game.debug || {};
  game.debug.weapon = weapon;
  weapon._smoke = puffs;
  void renderer; void up;
  return weapon;
}
