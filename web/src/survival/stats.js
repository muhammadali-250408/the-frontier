// Body model: calories, hydration, core temperature, wetness, fatigue, health, bleeding, illness.
// Rates are per GAME second (clock.dtGame). Logic is plain JS; no Three.js objects created per frame.
const H = 3600;
const CAUSES = { wolf: 'a wolf attack', bear: 'a bear attack', fall: 'a fall', drowning: 'drowning' };

export function createStats(game, S) {
  const stats = {
    calories: 2200, maxCalories: 3000, hydration01: 0.85, bodyTempC: 37, feelsLikeC: 12, effectiveC: 20,
    wetness01: 0, fatigue01: 0.12, health01: 1, bleeding01: 0, shiver01: 0,
    illness: null, // { id: 'dysentery', name, hoursLeft }
    trends: { calories: 0, hydration01: 0, bodyTempC: 0, wetness01: 0, fatigue01: 0, health01: 0, bleeding01: 0 },
    rates: { calories: 0, hydration01: 0, bodyTempC: 0, wetness01: 0, fatigue01: 0, health01: 0 }, // per game hour, smoothed
    lastDamageCause: '',

    eat(itemId) {
      const def = game.items.get(itemId);
      if (!def.food || !game.inventory.has(itemId)) return false;
      if (stats.calories >= stats.maxCalories - 30) { game.ui?.toast?.('You are too full to eat.'); return false; }
      game.inventory.remove(itemId, 1);
      stats.calories = Math.min(stats.maxCalories, stats.calories + def.food.kcal);
      if (def.food.water01) stats.hydration01 = Math.min(1, stats.hydration01 + def.food.water01);
      let msg = `You eat the ${def.name.toLowerCase()}. (+${def.food.kcal} kcal)`;
      if (def.food.sickChance && Math.random() < def.food.sickChance) {
        stats.setIllness('food poisoning', 10); msg += ' Your stomach turns.';
      }
      game.ui?.toast?.(msg, 3);
      game.audio?.burst?.({ duration: 0.18, gain: 0.25, freq: 700, type: 'bandpass', q: 2 });
      return true;
    },
    drink(liters, quality = 'clean') {
      stats.hydration01 = Math.min(1, stats.hydration01 + liters / 2.8);
      const risk = quality === 'standing' ? 0.18 : quality === 'river' ? 0.04 : 0;
      if (risk && Math.random() < risk) stats.setIllness('dysentery', 24);
      game.audio?.burst?.({ duration: 0.4, gain: 0.18, freq: 500, type: 'bandpass', q: 1.5 });
      return true;
    },
    setIllness(name, hours) {
      const already = stats.illness;
      stats.illness = { id: name, name, hoursLeft: Math.max(hours, already?.hoursLeft || 0) };
      if (!already) game.ui?.toast?.(name === 'dysentery' ? 'Your gut cramps. The water was bad. (Dysentery)' : `You feel ill (${name}).`, 5);
    },
    damage(amount01, cause = 'injury') {
      if (!game.player?.alive || amount01 <= 0) return;
      const human = CAUSES[cause] || cause;
      stats.health01 = Math.max(0, stats.health01 - amount01);
      stats.lastDamageCause = human;
      if (cause === 'wolf' || cause === 'bear') stats.bleeding01 = Math.min(1, stats.bleeding01 + amount01 * 1.6);
      game.events.emit('playerDamaged', { amount01, cause: human });
      if (stats.health01 <= 0) game.player.kill(human);
    },
    heal(amount01) { stats.health01 = Math.min(1, stats.health01 + amount01); },
    bandage() {
      if (!game.inventory.has('bandage')) return false;
      if (stats.bleeding01 < 0.02) { game.ui?.toast?.('You are not bleeding.'); return false; }
      game.inventory.remove('bandage', 1); stats.bleeding01 = 0;
      game.ui?.toast?.('You bind the wound. The bleeding stops.', 3); return true;
    },
  };

  const prev = {};
  const tmpV = new game.THREE.Vector3();

  // Feels-like temperature at the player's position (°C) and the "effective" value after clothing and exertion.
  function computeTemps() {
    const w = game.weather || {}, p = game.player, sky = game.sky || {};
    const air = w.airTemperatureC ?? 12;
    const shelter = S.shelter01;
    const wind = (w.windSpeedMs ?? 2) * (1 - 0.75 * shelter);
    let f = air;
    f -= Math.min(10, wind * 0.75) * (1 + stats.wetness01 * 0.6);           // wind chill, worse when wet
    f -= stats.wetness01 * 7;                                                 // evaporative loss
    f += (sky.daylight01 ?? 0.5) * (1 - (w.cloudCover01 ?? 0.5)) * 4 * (1 - shelter * 0.5); // sun
    // Fires
    let heat = 0;
    for (const h of game.heatSources) {
      if (!h.lit) continue;
      const d = tmpV.copy(h.position).sub(p.position).setY(0).length();
      if (d < h.radiusM) { const k = 1 - (d / h.radiusM) ** 2; heat = Math.max(heat, h.heatC * k); }
    }
    S.fireHeatC = heat;
    f += heat;
    if (shelter > 0) f += 2 + (heat > 0 ? 3 : 0); // lean-to reflects fire heat
    if (p.waterDepthM > 0.4) f = Math.min(f, 7 - p.waterDepthM * 2); // immersion in an autumn river
    stats.feelsLikeC = f;
    const insulation = 9 + (p.sleeping && game.inventory.has('wool_blanket') ? 6 : 0) - stats.wetness01 * 4;
    stats.effectiveC = f + insulation + (p.sleeping ? -2 : p.exertion01 * 7);
    return heat;
  }

  stats.tick = (dtg) => {
    const p = game.player, w = game.weather || {}, sky = game.sky || {};
    if (!p?.alive || dtg <= 0) return;
    const hours = dtg / H;
    const exert = p.sleeping ? 0 : p.exertion01 ?? 0.1;
    for (const k in stats.rates) prev[k] = stats[k];

    const heat = computeTemps();

    // Wetness
    let wet = stats.wetness01;
    if (p.isSwimming || p.waterDepthM > 1.1) wet = 1;
    else if (p.waterDepthM > 0.05) { const t = Math.min(1, 0.15 + p.waterDepthM / 1.1); if (wet < t) wet = Math.min(t, wet + hours * 6); }
    if (w.isRaining || (w.precipitation01 ?? 0) > 0.05) wet += (w.precipitation01 ?? 0.5) * 0.35 * hours * (1 - S.shelter01 * 0.95);
    const dry = (heat > 0 ? 0.25 + heat * 0.04 : 0) + (sky.daylight01 ?? 0.5) * (1 - (w.cloudCover01 ?? 0.5)) * 0.08
      + (w.windSpeedMs ?? 2) * 0.01 * (1 - (w.humidity01 ?? 0.7) * 0.5);
    if (!(p.waterDepthM > 0.05) && !(w.isRaining && S.shelter01 < 0.5)) wet -= dry * hours;
    stats.wetness01 = Math.max(0, Math.min(1, wet));

    // Core temperature
    const COMFORT = 17;
    const e = stats.effectiveC;
    if (e >= COMFORT) {
      const target = 37;
      const rate = 0.6 + Math.min(2.5, (e - COMFORT) * 0.08); // °C/h back toward 37
      stats.bodyTempC += Math.sign(target - stats.bodyTempC) * Math.min(Math.abs(target - stats.bodyTempC), rate * hours);
    } else {
      const immersion = p.waterDepthM > 0.4 ? 3 : 1;
      stats.bodyTempC -= (COMFORT - e) * 0.045 * immersion * hours;
    }
    stats.bodyTempC = Math.max(28, Math.min(37.6, stats.bodyTempC));
    stats.shiver01 = Math.max(0, Math.min(1, (36.4 - stats.bodyTempC) / 1.6));

    // Calories: ~2400 kcal/day at rest-ish, more with exertion and cold (shivering burns).
    const burn = 2400 / 24 * (0.75 + exert * 1.6 + stats.shiver01 * 0.5) * (p.sleeping ? 0.7 : 1);
    stats.calories = Math.max(0, stats.calories - burn * hours);

    // Hydration: ~1 day to empty, faster when exerting, warm or ill.
    let thirst = 1 / 26 * (0.75 + exert * 1.2 + (stats.effectiveC > 28 ? 0.4 : 0)) * (p.sleeping ? 0.6 : 1);
    if (stats.illness?.id === 'dysentery') thirst *= 2.2;
    stats.hydration01 = Math.max(0, stats.hydration01 - thirst * hours);

    // Fatigue: ~17 h awake to exhaustion at a walk; sleep restores ~8 h.
    if (p.sleeping) stats.fatigue01 = Math.max(0, stats.fatigue01 - hours / 7);
    else stats.fatigue01 = Math.min(1, stats.fatigue01 + hours / 18 * (0.8 + exert * 0.8));

    // Bleeding
    if (stats.bleeding01 > 0) stats.bleeding01 = Math.max(0, stats.bleeding01 - hours * 0.12);

    // Illness timer
    if (stats.illness) { stats.illness.hoursLeft -= hours; if (stats.illness.hoursLeft <= 0) { game.ui?.toast?.('You feel well again.'); stats.illness = null; } }

    // Health
    let dmg = 0, cause = '';
    let worst = 0;
    const add = (v, c) => { if (v > 0) { dmg += v; if (v > worst) { worst = v; cause = c; } } };
    if (stats.calories <= 0) add(0.035 * hours, 'starvation');
    if (stats.hydration01 <= 0) add(0.12 * hours, 'dehydration');
    if (stats.bodyTempC < 35) add((35 - stats.bodyTempC) * 0.09 * hours, 'hypothermia');
    if (stats.bleeding01 > 0.02) add(stats.bleeding01 * 0.6 * hours, 'blood loss');
    if (stats.illness && stats.hydration01 < 0.15) add(0.02 * hours, stats.illness.name);
    if (dmg > 0) {
      stats.health01 = Math.max(0, stats.health01 - dmg);
      stats.lastDamageCause = cause;
      if (stats.health01 <= 0) { p.kill(cause); return; }
    } else if (stats.calories > 400 && stats.hydration01 > 0.25 && stats.bodyTempC > 36.2 && stats.fatigue01 < 0.85 && stats.bleeding01 < 0.02 && !stats.illness) {
      stats.health01 = Math.min(1, stats.health01 + (p.sleeping ? 0.06 : 0.025) * hours);
    }

    // Smoothed rates per game hour -> trend arrows
    const a = Math.min(1, dtg / 600); // ~10 game minutes smoothing
    for (const k in stats.rates) stats.rates[k] += ((stats[k] - prev[k]) / hours - stats.rates[k]) * a;
    const th = { calories: 160, hydration01: 0.07, bodyTempC: 0.12, wetness01: 0.06, fatigue01: 0.09, health01: 0.008 };
    for (const k in th) { const r = stats.rates[k]; stats.trends[k] = r > th[k] ? 1 : r < -th[k] ? -1 : 0; }
    stats.trends.bleeding01 = stats.bleeding01 > 0.02 ? 1 : 0;
  };

  return stats;
}
