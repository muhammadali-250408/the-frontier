// Sky/weather check: screenshots at several times and weathers, plus a fast-forward of the weather chain.
// Usage: NODE_PATH=$(npm root -g) node web/tools/test-sky.cjs [baseUrl] [outDir]
const { chromium } = require('playwright');
const fs = require('fs');
const base = process.argv[2] || 'http://localhost:8765/';
const outDir = process.argv[3] || '/tmp/sky';
const only = process.argv[4] ? process.argv[4].split(',') : null;
const chain = !only || only.includes('chain');
fs.mkdirSync(outDir, { recursive: true });

const shots = [
  ['t06.5', 'time=6.5&weather=clear', 0.12, 'sun'],
  ['t09', 'time=9&weather=clear', 0.15, 2.4],
  ['t13', 'time=13&weather=clear', 0.25, 3.1],
  ['t17.8', 'time=17.8&weather=clear', 0.1, 'sun'],
  ['t18.4', 'time=18.4&weather=clear', 0.1, 'sun'],
  ['t22', 'time=22&weather=clear', 0.3, 'moon'],
  ['t02', 'time=2&weather=clear', 0.35, 4.0],
  ['shadows', 'time=10&weather=clear', -0.3, 0.3],
  ['rain', 'time=11&weather=rain', 0.05, 3.0],
  ['fog', 'time=8&weather=fog', 0.05, 2.0],
  ['storm', 'time=15&weather=storm', 0.08, 3.0],
];

let browser;
const errs = [];
async function shoot(name, q, pitch, yaw) {
  const p = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  p.on('console', m => { if (m.type() === 'error') errs.push(`${name}: ${m.text()}`); });
  p.on('pageerror', e => errs.push(`${name}: pageerror ${e.message}`));
  try {
  await p.goto(`${base}?debug=1&${q}`);
  await p.waitForFunction(() => window.game && !document.getElementById('start-btn').disabled, null, { timeout: 90000 });
  const aim = ([pitch, yaw]) => {
    if (typeof yaw === 'string') { const d = yaw === 'sun' ? game.sky.sunDir : game.sky.moonDir; yaw = Math.atan2(-d.x, -d.z); }
    game.player.pitch = pitch; game.player.yaw = yaw;
  };
  await p.evaluate(`game.start(); game.clock.timeScale = 0;`);
  await p.evaluate(`(${aim})(${JSON.stringify([pitch, yaw])})`);
  await p.waitForTimeout(2500);
  await p.evaluate(`(${aim})(${JSON.stringify([pitch, yaw])})`);
  await p.waitForTimeout(800);
  await p.screenshot({ path: `${outDir}/${name}.png`, timeout: 180000 });
  const info = await p.evaluate(() => ({
    clock: game.clock.label(), preset: game.weather.preset, T: +game.weather.airTemperatureC.toFixed(1),
    day: +game.sky.daylight01.toFixed(2), moon: +game.sky.moonlight01.toFixed(3), sunI: +game.sky.sunLight.intensity.toFixed(2),
    hemi: +game.sky.ambient.intensity.toFixed(3), exp: +game.renderer.toneMappingExposure.toFixed(2), fog: +game.scene.fog.density.toFixed(4),
  }));
  console.log(name, JSON.stringify(info));
  } finally { await p.close().catch(() => {}); }
}

(async () => {
  const b = browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--autoplay-policy=no-user-gesture-required'] });
  let failed = false;
  for (const [name, q, pitch, yaw] of shots) {
    if (only && !only.includes(name)) continue;
    let ok = false;
    for (let attempt = 0; attempt < 3 && !ok; attempt++) {
      try { await shoot(name, q, pitch, yaw); ok = true; }
      catch (e) { console.log(`${name}: attempt ${attempt + 1} failed (${String(e.message).split('\n')[0]})`); }
    }
    if (!ok) failed = true;
  }

  if (chain) {
  // Weather chain fast-forward: 6 game days in 10-minute steps; check ranges and transitions.
  const p = await b.newPage();
  p.on('pageerror', e => errs.push(`chain: pageerror ${e.message}`));
  await p.goto(`${base}?time=0`);
  await p.waitForFunction(() => window.game && !document.getElementById('start-btn').disabled, null, { timeout: 90000 });
  const res = await p.evaluate(() => {
    const w = game.weather, c = game.clock; const seen = []; let changes = 0, tMin = 99, tMax = -99, bad = 0;
    game.events.on('weatherChanged', (e) => { changes++; seen.push(`${c.label()} ${e.preset}`); });
    c.timeScale = 600;
    for (let i = 0; i < 6 * 24 * 6; i++) {
      c.update(1); w.update(1); game.sky.update(1);
      tMin = Math.min(tMin, w.airTemperatureC); tMax = Math.max(tMax, w.airTemperatureC);
      for (const k of ['cloudCover01', 'precipitation01', 'fog01', 'humidity01']) if (!(w[k] >= 0 && w[k] <= 1)) bad++;
      if (!(Math.abs(w.windVec.length() - 1) < 1e-3) || !Number.isFinite(w.windSpeedMs)) bad++;
    }
    return { changes, tMin: +tMin.toFixed(1), tMax: +tMax.toFixed(1), bad, seen: seen.slice(0, 30) };
  });
  console.log('chain', JSON.stringify(res, null, 1));
  if (res.bad || res.changes < 3 || res.tMin < -5 || res.tMax > 20) { console.log('FAIL: weather chain out of range'); failed = true; }
  }
  await b.close();
  if (errs.length) { console.log('ERRORS:\n' + errs.join('\n')); failed = true; }
  console.log(failed ? 'FAIL' : 'OK');
  process.exit(failed ? 1 : 0);
})();
