// World test: screenshots from spawn (morning and evening), a high viewpoint, and standing in the river.
// Usage: NODE_PATH=$(npm root -g) node web/tools/test-world.cjs [baseUrl] [outDir]
const { chromium } = require('playwright');
const base = process.argv[2] || 'http://localhost:8765/';
const out = process.argv[3] || '/tmp/world';
let current = null;
require('fs').mkdirSync(out, { recursive: true });

async function open(_b, query) {
  if (current) await current.close();
  const b = current = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const p = await b.newPage({ viewport: { width: 1024, height: 576 } });
  p.setDefaultTimeout(180000);
  const errs = [];
  p.on('console', (m) => { if (m.type() === 'error') errs.push(m.text()); });
  p.on('pageerror', (e) => errs.push('pageerror: ' + e.message));
  await p.goto(base + query);
  await p.waitForFunction(() => window.game && !document.getElementById('start-btn').disabled, null, { timeout: 120000 });
  await p.evaluate(() => game.start());
  await p.waitForTimeout(700);
  return { p, errs };
}
// Render and read back the canvas in one task (robust under slow software GL; HUD overlay not included).
async function shot(p, path) {
  const url = await p.evaluate(() => { game.renderer.render(game.scene, game.camera); return game.renderer.domElement.toDataURL('image/png'); });
  require('fs').writeFileSync(path, Buffer.from(url.split(',')[1], 'base64'));
}
const info = (p) => p.evaluate(() => {
  const r = game.renderer.info.render, w = game.world, pl = game.player.position;
  return { calls: r.calls, tris: r.triangles, pos: pl.toArray().map((v) => +v.toFixed(2)), ground: +w.heightAt(pl.x, pl.z).toFixed(2),
    biome: w.biomeAt(pl.x, pl.z), depth: +w.waterDepthAt(pl.x, pl.z).toFixed(2), stats: w.stats, trees: w.trees.length, colliders: w.colliders.length };
});

(async () => {
  const b = null;
  let failed = false;
  // 1. Spawn, morning
  {
    const { p, errs } = await open(b, '?time=9&debug=1');
    await shot(p, `${out}/spawn-9.png`);
    const i = await info(p);
    console.log('spawn 9h', JSON.stringify(i));
    // Contract checks
    const checks = await p.evaluate(() => {
      const w = game.world, res = {};
      res.size = w.size === 1024;
      res.spawnDry = w.waterDepthAt(w.spawnPoint.x, w.spawnPoint.z) === 0;
      res.spawnBiome = w.biomeAt(w.spawnPoint.x, w.spawnPoint.z);
      // river crosses the map: find water along a north-south line at several x
      res.riverCrossings = [-400, -200, 0, 200, 400].map((x) => { for (let z = -500; z < 500; z += 1) if (w.waterSurfaceAt(x, z) != null) return z; return null; });
      let maxD = 0; for (let z = -300; z < 300; z += 0.5) maxD = Math.max(maxD, w.waterDepthAt(0, z));
      res.maxDepthAtX0 = +maxD.toFixed(2);
      const lp = w.randomLandPoint(game.rng, { biome: 'meadow' }); res.meadowPoint = !!lp;
      res.forestPoint = !!w.randomLandPoint(game.rng, { biome: 'forest' });
      const t0 = performance.now(); let s = 0; for (let k = 0; k < 100000; k++) s += w.heightAt(Math.sin(k) * 500, Math.cos(k * 1.3) * 500);
      res.heightAt100kMs = +(performance.now() - t0).toFixed(1);
      res.current = (() => { for (let z = -300; z < 300; z += 1) { const c = w.currentAt(0, z); if (c) return [+c.x.toFixed(2), +c.z.toFixed(2)]; } return null; })();
      res.ford = (() => { const x = w.landmarks.fordX; let m = 0; for (let z = -300; z < 300; z += 0.5) m = Math.max(m, w.waterDepthAt(x, z)); return +m.toFixed(2); })();
      return res;
    });
    console.log('checks', JSON.stringify(checks));
    if (!checks.spawnDry || checks.riverCrossings.includes(null)) failed = true;
    console.log('errors:', errs.length ? errs.join('\n') : 'none'); if (errs.length) failed = true;
  }
  {
    const { p, errs } = await open(b, '?time=9');
    // High viewpoint: freeze player, set camera.
    await p.evaluate(() => { game.player.update = () => {}; const w = game.world, s = w.spawnPoint; game.camera.position.set(s.x - 160, s.y + 150, s.z + 200); game.camera.lookAt(s.x + 80, s.y, s.z - 80); });
    await p.waitForTimeout(700);
    await shot(p, `${out}/high.png`);
    console.log('high', JSON.stringify(await info(p)));
    console.log('errors:', errs.length ? errs.join('\n') : 'none'); if (errs.length) failed = true;
    await p.close();
  }
  // 2. Evening
  {
    const { p, errs } = await open(b, '?time=18&debug=1');
    await shot(p, `${out}/spawn-18.png`);
    console.log('spawn 18h', JSON.stringify(await info(p)));
    // 3. Wade into the river: walk toward it
    await p.evaluate(() => {
      const w = game.world, s = w.spawnPoint;
      const dx = -Math.sin(w.spawnYaw), dz = -Math.cos(w.spawnYaw);
      for (let d = 0; d < 80; d += 0.5) { const x = s.x + dx * d, z = s.z + dz * d; if (w.waterDepthAt(x, z) > 0.5) { game.player.teleport(x, z); break; } }
    });
    await p.waitForTimeout(700);
    await shot(p, `${out}/river.png`);
    const ri = await info(p);
    console.log('river', JSON.stringify(ri));
    const feet = await p.evaluate(() => { const pl = game.player; return +(pl.position.y - game.world.heightAt(pl.position.x, pl.position.z)).toFixed(3); });
    console.log('feet above ground (in water, wading/swimming may float):', feet);
    console.log('errors:', errs.length ? errs.join('\n') : 'none'); if (errs.length) failed = true;
  }
  {
    const { p, errs } = await open(b, '?time=11');
    // 4. Forest floor (ferns, salal, trunks)
    await p.evaluate(() => { const q = game.world.randomLandPoint(game.rng.makeRng(5), { biome: 'forest', maxSlopeDeg: 15 }); game.player.teleport(q.x, q.z); game.player.pitch = -0.15; });
    await p.waitForTimeout(700);
    await shot(p, `${out}/forest.png`);
    console.log('forest', JSON.stringify(await info(p)));
    console.log('errors:', errs.length ? errs.join('\n') : 'none'); if (errs.length) failed = true;
    await p.close();
  }
  if (current) await current.close();
  console.log(failed ? 'FAIL' : 'OK');
  process.exit(failed ? 1 : 0);
})();
