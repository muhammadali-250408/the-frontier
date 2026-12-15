// Weather: the one shared WeatherState (CONTRACT.md). Autumn Pacific Northwest valley, driven by game.clock.
// A Markov chain of presets changes every few game hours; values blend toward the preset over ~30 game minutes.

const PRESETS = {
  //          cloud  precip fog   wind(m/s) humidity
  clear:    { cloud: 0.12, precip: 0.0,  fog: 0.04, wind: 2.2,  hum: 0.62 },
  overcast: { cloud: 0.85, precip: 0.0,  fog: 0.12, wind: 3.8,  hum: 0.78 },
  drizzle:  { cloud: 0.92, precip: 0.28, fog: 0.25, wind: 3.2,  hum: 0.9 },
  rain:     { cloud: 0.97, precip: 0.65, fog: 0.22, wind: 6.0,  hum: 0.95 },
  storm:    { cloud: 1.0,  precip: 1.0,  fog: 0.25, wind: 11.5, hum: 0.97 },
  fog:      { cloud: 0.45, precip: 0.0,  fog: 0.92, wind: 0.6,  hum: 0.98 },
};

// Transition weights (from -> to). Autumn: wet spells common, storms come out of rain.
const MARKOV = {
  clear:    { clear: 0.42, overcast: 0.38, fog: 0.08, drizzle: 0.12 },
  overcast: { clear: 0.22, overcast: 0.22, drizzle: 0.28, rain: 0.22, fog: 0.06 },
  drizzle:  { overcast: 0.35, drizzle: 0.18, rain: 0.32, clear: 0.15 },
  rain:     { drizzle: 0.3, rain: 0.22, storm: 0.15, overcast: 0.33 },
  storm:    { rain: 0.6, overcast: 0.4 },
  fog:      { clear: 0.55, overcast: 0.37, drizzle: 0.08 },
};

// Direction the wind comes FROM, in compass radians (0 = north, PI/2 = east). Fronts arrive from the SW/W; fair weather from NW/N.
const WIND_FROM = { clear: 5.6, overcast: 4.2, drizzle: 4.4, rain: 4.0, storm: 3.9, fog: 0.0 };

const COMPASS = ['north', 'northeast', 'east', 'southeast', 'south', 'southwest', 'west', 'northwest'];

export async function createWeather(game) {
  const { THREE, clock } = game;
  const rng = game.rng.makeRng((game.params.seed | 0) * 31 + 7);
  const noise2 = game.rng.noise2;

  const w = {
    airTemperatureC: 9, windSpeedMs: 2, windDirRad: 0, windVec: new THREE.Vector3(1, 0, 0),
    cloudCover01: 0.2, precipitation01: 0, fog01: 0.05, humidity01: 0.7, preset: 'clear', isRaining: false,
    hoursToNext: 3, windFromRad: WIND_FROM.clear,
    setPreset, update, presets: Object.keys(PRESETS),
    windFromLabel: () => COMPASS[Math.round(((w.windFromRad % (2 * Math.PI)) + 2 * Math.PI) / (Math.PI / 4)) % 8],
  };

  let windBase = PRESETS.clear.wind, gustT = 0, hoursClear = 6, lastHour = clock.hours;
  let fromTarget = WIND_FROM.clear;

  function pickNext(from) {
    const row = MARKOV[from]; let r = rng(), acc = 0;
    for (const k in row) { acc += row[k]; if (r <= acc) return k; }
    return from;
  }
  function durationFor(p) {
    if (p === 'fog') return 2 + rng() * 2.5;
    if (p === 'storm') return 1.5 + rng() * 2.5;
    return 2.5 + rng() * 4.5;
  }

  function diurnalTempC(h, cloud) {
    // Min ~6:30 (just before dawn), max ~15:00. Clear: 3..14 C; clouds shrink the swing around a slightly milder mean.
    const mean = 8.5 + cloud * 0.8, amp = 5.5 * (1 - 0.68 * cloud);
    let s;
    if (h >= 6.5 && h < 15) s = -Math.cos(Math.PI * (h - 6.5) / 8.5);
    else { const t = ((h - 15 + 24) % 24) / 15.5; s = Math.cos(Math.PI * t); }
    return mean + amp * s;
  }

  function targetTemp() {
    return diurnalTempC(clock.hours, w.cloudCover01) - 3.2 * w.precipitation01 - 1.2 * w.fog01;
  }

  function setPreset(name, immediate = true, announce = false) {
    if (!PRESETS[name]) { console.warn('[weather] unknown preset', name); return; }
    const prev = w.preset;
    w.preset = name;
    w.hoursToNext = durationFor(name);
    fromTarget = WIND_FROM[name] + (rng() - 0.5) * 0.6;
    const p = PRESETS[name];
    windBase = p.wind * (0.8 + rng() * 0.4);
    if (immediate) {
      w.cloudCover01 = p.cloud; w.precipitation01 = p.precip; w.fog01 = p.fog; w.humidity01 = p.hum;
      w.windFromRad = fromTarget; w.windSpeedMs = windBase;
      w.airTemperatureC = targetTemp();
    }
    if (prev !== name) {
      game.events?.emit('weatherChanged', { preset: name, previous: prev });
      if (announce) {
        const msg = message(name, prev);
        if (msg) game.events?.emit('toast', { text: msg, seconds: 5 });
      }
    }
  }

  function message(name, prev) {
    const dir = COMPASS[Math.round(((fromTarget % (2 * Math.PI)) + 2 * Math.PI) / (Math.PI / 4)) % 8];
    switch (name) {
      case 'clear': return prev === 'fog' ? 'The fog is burning off.' : 'The clouds are breaking up.';
      case 'overcast': return prev === 'fog' ? 'The fog lifts into a low grey ceiling.' : 'Clouds are thickening overhead.';
      case 'drizzle': return prev === 'rain' ? 'The rain eases to a drizzle.' : 'A fine drizzle begins to fall.';
      case 'rain': return prev === 'storm' ? 'The storm is passing; steady rain remains.' : `Rain is coming in from the ${dir}.`;
      case 'storm': return `A storm is building in the ${dir}. Thunder rolls.`;
      case 'fog': return 'Fog is settling into the valley.';
    }
    return null;
  }

  function update(dt) {
    const dtg = clock.dtGame || 0;
    const dh = dtg / 3600;
    gustT += dt;

    // Preset scheduling (game hours).
    if (dh > 0) {
      w.hoursToNext -= dh;
      if (w.preset === 'clear') hoursClear += dh; else hoursClear = 0;
      // Morning valley fog after a clear night: checked once when the clock passes 04:30.
      const h = clock.hours;
      const crossed = (lastHour < 4.5 && h >= 4.5) || (dh > 12);
      if (crossed && w.preset === 'clear' && hoursClear > 3 && rng() < 0.55) {
        setPreset('fog', false, true);
        w.hoursToNext = Math.max(1.5, 10 + rng() * 1.5 - h);
      } else if (w.hoursToNext <= 0) {
        let next = pickNext(w.preset);
        // Fog rarely forms mid-afternoon.
        if (next === 'fog' && h > 11 && h < 18) next = 'overcast';
        if (next === w.preset) w.hoursToNext = durationFor(next);
        else setPreset(next, false, true);
      }
    }
    lastHour = clock.hours;

    // Blend toward preset (time constant 10 game min => ~95% in 30 game min). Long skips (sleep) snap.
    const p = PRESETS[w.preset];
    const k = 1 - Math.exp(-dtg / 600);
    w.cloudCover01 += (p.cloud - w.cloudCover01) * k;
    w.precipitation01 += (p.precip - w.precipitation01) * k;
    // Fog thins by afternoon even in the fog preset; thickens in the cool of night.
    const h = clock.hours;
    const fogDiurnal = (h > 12 && h < 18) ? 0.55 : 1;
    const nightHumidFog = (h < 8 || h > 21) ? 0.05 : 0;
    w.fog01 += (Math.min(1, p.fog * fogDiurnal + nightHumidFog) - w.fog01) * k;
    const humTarget = Math.min(1, p.hum + ((h < 8 || h > 20) ? 0.05 : 0));
    w.humidity01 += (humTarget - w.humidity01) * k;

    // Wind direction drifts toward the preset's source direction with a slow wobble.
    let d = fromTarget - w.windFromRad; d = Math.atan2(Math.sin(d), Math.cos(d));
    w.windFromRad += d * k;
    const wobble = noise2(gustT * 0.01, 3.3) * 0.25;
    const from = w.windFromRad + wobble;
    // Compass (0 = north = -z, east = +x) -> blowing-toward vector.
    const tx = -Math.sin(from), tz = Math.cos(from);
    w.windVec.set(tx, 0, tz);
    w.windDirRad = Math.atan2(tz, tx);

    // Gusts: two octaves of noise in real time, stronger in storms.
    const g = noise2(gustT * 0.15, 11.1) * 0.65 + noise2(gustT * 0.6, 27.4) * 0.35;
    const gustAmp = w.preset === 'storm' ? 0.55 : 0.4;
    const base = (w.windSpeedMs0 ?? windBase) + (windBase - (w.windSpeedMs0 ?? windBase)) * k;
    w.windSpeedMs0 = base;
    w.gust01 = Math.max(0, g);
    w.windSpeedMs = Math.max(0, base * (1 + gustAmp * g));

    // Temperature lags toward the diurnal target (time constant 20 game minutes).
    const kt = 1 - Math.exp(-dtg / 1200);
    w.airTemperatureC += (targetTemp() - w.airTemperatureC) * kt;

    w.isRaining = w.precipitation01 > 0.05;
  }

  // Initial state: forced preset from the URL, otherwise a plausible start for the hour.
  const forced = game.params.weather && PRESETS[game.params.weather] ? game.params.weather : null;
  let start = forced;
  if (!start) {
    const r = rng();
    start = r < 0.5 ? 'clear' : r < 0.8 ? 'overcast' : 'drizzle';
    if (clock.hours < 9.5 && clock.hours > 4.5 && rng() < 0.4) start = 'fog';
  }
  w.preset = start;
  setPreset(start, true, false);
  w.preset = start;
  if (forced) w.hoursToNext = Math.max(w.hoursToNext, 4);
  update(0);

  game.debug = game.debug || {};
  game.debug.setWeather = (name) => setPreset(name, true, true);
  return w;
}
