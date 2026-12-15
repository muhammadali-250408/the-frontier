// Survival: items, inventory, body stats, gathering, crafting, fire, shelter, sleep, drinking.
// Sets game.items, game.inventory, game.stats, game.crafting, game.survival; pushes fires into game.heatSources.
import { createItems } from './items.js';
import { createInventory } from './inventory.js';
import { createStats } from './stats.js';
import { createCrafting } from './crafting.js';
import { createGather } from './gather.js';
import { createFires } from './fire.js';
import { createSleep } from './sleep.js';
import { makeMulti } from './util.js';

export async function createSurvival(game) {
  const { THREE } = game;
  game.heatSources ??= [];
  // Shared state between the survival files.
  const S = { shelter01: 0, fireHeatC: 0, canteenL: 0.6, canteenMaxL: 1, canteenQuality: 'clean', lighting: null, sleepFade01: 0 };
  game.items = createItems(game);
  game.inventory = createInventory(game);
  game.stats = S.stats = createStats(game, S);
  game.crafting = createCrafting(game);
  S.fires = createFires(game, S);
  S.sleep = createSleep(game, S);
  S.gather = createGather(game, S);

  // Starting kit
  const kit = { knife: 1, flint_steel: 1, tin_cup: 1, wool_blanket: 1, canteen: 1, hardtack: 2, lead_ball: 12, powder_shot: 12, percussion_cap: 15 };
  for (const id in kit) game.inventory.add(id, kit[id]);

  // ---- Drinking from water you are looking down at ----
  const eye = new THREE.Vector3(), dir = new THREE.Vector3(), pt = new THREE.Vector3();
  let waterQuality = 'river';
  const waterTarget = makeMulti(new THREE.Vector3(), 0.5, () => [
    game.stats.hydration01 < 0.985 ? { label: waterQuality === 'river' ? 'Drink from the river' : 'Drink the standing water', run: () => drinkHere() } : null,
    game.inventory.has('canteen') && S.canteenL < S.canteenMaxL - 0.01 ? { label: `Fill canteen (${S.canteenL.toFixed(1)} / 1 L)`, run: () => fillCanteen() } : null,
  ]);
  function drinkHere() {
    game.stats.drink(0.5, waterQuality);
    game.ui?.toast?.(waterQuality === 'river' ? 'You drink the cold river water.' : 'You drink. It tastes of mud.', 1.8);
  }
  function fillCanteen() {
    S.canteenL = S.canteenMaxL; S.canteenQuality = waterQuality;
    game.ui?.toast?.('You fill the canteen. Boil it at a fire to be safe.', 2.5);
    game.audio?.burst?.({ duration: 0.9, gain: 0.2, freq: 700, type: 'bandpass' });
  }
  game.interact.addProvider(() => {
    const p = game.player, w = game.world;
    if (!p?.alive || p.sleeping || !w?.waterSurfaceAt || p.isSwimming) return null;
    game.camera.getWorldPosition(eye); game.camera.getWorldDirection(dir);
    if (dir.y > -0.25) return null;
    for (let t = 0.4; t <= 3.2; t += 0.2) {
      pt.copy(dir).multiplyScalar(t).add(eye);
      const s = w.waterSurfaceAt(pt.x, pt.z);
      if (s != null && pt.y <= s + 0.05) {
        if (Math.hypot(pt.x - p.position.x, pt.z - p.position.z) > 2.5) return null;
        waterQuality = w.biomeAt?.(pt.x, pt.z) === 'river' || (w.waterDepthAt?.(pt.x, pt.z) ?? 1) > 0.4 ? 'river' : 'standing';
        if (!waterTarget.enabled()) return null;
        waterTarget.position.copy(pt); waterTarget.distance = t;
        return waterTarget;
      }
      if (pt.y < w.heightAt(pt.x, pt.z)) return null;
    }
    return null;
  });

  // ---- Hints (first minutes, then on situations) ----
  const hintsShown = new Set();
  const survival = {
    state: S, fires: S.fires.fires, shelters: S.fires.shelters, sleepState: S.sleep,
    hint: null, // {text, until} read by the HUD
    get canteenL() { return S.canteenL; }, get canteenQuality() { return S.canteenQuality; },
    showHint(key, text, seconds = 9) {
      if (hintsShown.has(key)) return; hintsShown.add(key);
      survival.hint = { text, until: game.time + seconds };
      if (!game.hud) game.ui?.toast?.(text, seconds);
    },
    drinkCanteen() {
      if (S.canteenL < 0.01) { game.ui?.toast?.('The canteen is empty.'); return false; }
      if (game.stats.hydration01 > 0.985) { game.ui?.toast?.('You are not thirsty.'); return false; }
      const l = Math.min(0.25, S.canteenL); S.canteenL -= l;
      game.stats.drink(l, S.canteenQuality);
      game.ui?.toast?.(`You drink from the canteen. (${S.canteenL.toFixed(2)} L left)`, 2);
      game.events.emit('inventoryChanged', {});
      return true;
    },
    use(id) { // panel actions
      if (id === 'canteen') return survival.drinkCanteen();
      if (id === 'bandage') return game.stats.bandage();
      if (id === 'campfire_kit') { const ok = S.fires.placeFire(); if (ok) game.ui?.closePanel?.(); return ok; }
      if (id === 'lean_to_kit') { const ok = S.fires.placeShelter(); if (ok) game.ui?.closePanel?.(); return ok; }
      if (game.items.get(id).food) return game.stats.eat(id);
      return false;
    },
    sleep: () => S.sleep.start(),
    placeFire: () => S.fires.placeFire(),
    placeShelter: () => S.fires.placeShelter(),
    update,
  };
  game.survival = survival;
  S.onGathered = (id) => {
    if (id === 'stick' && game.inventory.count('stick') >= 5 && game.inventory.count('tinder') >= 2) survival.showHint('canCraftFire', 'You have enough for a fire. Press I (or Tab) to open your pack and make a campfire.');
  };
  game.events.on('crafted', ({ id }) => {
    if (id === 'campfire_kit') survival.showHint('placeFire', 'Press F to lay the campfire on open ground, then look at it and press E to light it.');
    if (id === 'lean_to_kit') survival.showHint('placeShelter', 'Press F to pitch the lean-to. Build your fire in front of the open side.');
  });
  game.events.on('fireLit', () => survival.showHint('fireLit', 'Fire: warmth, drying, cooking, boiling water. Scroll the mouse wheel while looking at it for more actions. Z sleeps beside it.', 11));

  // ---- Per-frame ----
  const MAX_STEP = 600;
  let shiverT = 0;
  function update(dt) {
    const p = game.player; if (!p) return;
    const clock = game.clock;
    const dtg = clock.dtGame || 0;
    S.shelter01 = S.fires.shelter01At(p.position);
    // Integrate the body in bounded steps (clock skips may jump hours).
    if (p.alive) { let left = dtg; while (left > 0) { const s = Math.min(MAX_STEP, left); game.stats.tick(s); left -= s; } }
    S.fires.update(dt, dtg);
    S.gather.update(dt);
    S.sleep.update(dt);

    // Mouse wheel cycles actions on the targeted multi-action thing.
    const cur = game.interact.current;
    if (cur?.multi && game.input.wheel && !game.ui.menuOpen) cur.cycle(Math.sign(game.input.wheel));

    if (p.alive && !game.ui.menuOpen && !p.sleeping) {
      if (game.input.pressed('KeyF')) {
        if (game.inventory.has('campfire_kit')) S.fires.placeFire();
        else if (game.inventory.has('lean_to_kit')) S.fires.placeShelter();
        else game.ui?.toast?.('You have no campfire to lay. Make one from 5 branches and 2 tinder (I).', 3);
      }
      if (game.input.pressed('KeyZ')) S.sleep.start();
    }

    // Movement penalties
    const st = game.stats;
    let m = 1;
    if (st.fatigue01 > 0.7) m *= 1 - (st.fatigue01 - 0.7) * 1.1;
    if (st.health01 < 0.35) m *= 0.75 + st.health01 * 0.7;
    if (st.bodyTempC < 34.5) m *= 0.8;
    const wkg = game.inventory.totalWeightKg();
    if (wkg > 24) m *= Math.max(0.55, 1 - (wkg - 24) / 18);
    if (S.lighting) m *= 0.3;
    p.speedMultiplier = Math.max(0.3, m);

    // Shivering: tiny camera tremor (applied after the player set the camera this frame).
    if (st.shiver01 > 0 && p.alive && !p.sleeping) {
      shiverT += dt;
      const a = st.shiver01 * 0.006;
      game.camera.rotation.x += Math.sin(shiverT * 41) * a + Math.sin(shiverT * 23) * a * 0.6;
      game.camera.rotation.z += Math.sin(shiverT * 37 + 1) * a * 0.7;
    }

    // Situational hints
    const t = game.time;
    if (t > 4) survival.showHint('start', 'Find water. Gather deadfall and tinder for a fire before dark. (E to gather, I to craft)', 12);
    if (st.hydration01 < 0.45) survival.showHint('thirst', 'You are thirsty. Look down at the river from the bank and press E to drink.');
    if (st.bodyTempC < 36.3) survival.showHint('cold', 'You are getting cold. Get dry and get to a fire.');
    if (st.wetness01 > 0.5) survival.showHint('wet', 'You are soaked. Wet clothes steal heat. Dry off by a fire.');
    if (st.calories < 1200) survival.showHint('hungry', 'You are hungry. Eat from your pack (I), pick berries, or hunt.');
    if (st.fatigue01 > 0.75) survival.showHint('tired', 'You are exhausted. Sleep beside a lit fire or in a shelter (Z).');
    if (st.bleeding01 > 0.05) survival.showHint('bleed', 'You are bleeding. Make a bandage from cedar bark (I) and use it.');
    if (clock.hours > 17.5 && clock.hours < 19 && !S.fires.fires.some((f) => f.lit)) survival.showHint('dusk', 'Night is coming. The cold will kill you without a fire.');
    if (survival.hint && t > survival.hint.until) survival.hint = null;
  }

  return survival;
}
