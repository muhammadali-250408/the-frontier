// Procedural ambient audio: wind, rain, river, birds by day, great horned owl by night, thunder.
// Nothing is created until game.audio.ready is true (the context needs a user gesture).

export function createAmbience(game) {
  const audio = game.audio;
  let built = false, ctx, out;
  let wind, windF, windG, gust2F, gust2G, rainG, rainF, riverG, riverF;
  let riverTimer = 0, riverDist = 999, birdT = 4, owlT = 15, woodT = 30;

  function loopNoise(rate = 1) {
    const s = ctx.createBufferSource();
    s.buffer = audio.noiseBuffer; s.loop = true; s.playbackRate.value = rate;
    s.start(0, Math.random() * 1.9);
    return s;
  }

  function build() {
    ctx = audio.ctx;
    out = ctx.createGain(); out.gain.value = 0.9; out.connect(audio.master);
    // Wind: low bandpassed rumble plus a thinner whistle band for gusts.
    wind = loopNoise(0.5);
    windF = ctx.createBiquadFilter(); windF.type = 'bandpass'; windF.frequency.value = 350; windF.Q.value = 0.7;
    windG = ctx.createGain(); windG.gain.value = 0;
    wind.connect(windF).connect(windG).connect(out);
    const w2 = loopNoise(1);
    gust2F = ctx.createBiquadFilter(); gust2F.type = 'bandpass'; gust2F.frequency.value = 900; gust2F.Q.value = 3;
    gust2G = ctx.createGain(); gust2G.gain.value = 0;
    w2.connect(gust2F).connect(gust2G).connect(out);
    // Rain hiss.
    const r = loopNoise(1);
    const rHp = ctx.createBiquadFilter(); rHp.type = 'highpass'; rHp.frequency.value = 900;
    rainF = ctx.createBiquadFilter(); rainF.type = 'lowpass'; rainF.frequency.value = 7000;
    rainG = ctx.createGain(); rainG.gain.value = 0;
    r.connect(rHp).connect(rainF).connect(rainG).connect(out);
    // River rush.
    const rv = loopNoise(0.8);
    riverF = ctx.createBiquadFilter(); riverF.type = 'lowpass'; riverF.frequency.value = 700; riverF.Q.value = 0.3;
    const rvP = ctx.createBiquadFilter(); rvP.type = 'peaking'; rvP.frequency.value = 2400; rvP.gain.value = 4; rvP.Q.value = 0.8;
    riverG = ctx.createGain(); riverG.gain.value = 0;
    rv.connect(riverF).connect(rvP).connect(riverG).connect(out);
    built = true;
  }

  function panner(pan) {
    const p = ctx.createStereoPanner ? ctx.createStereoPanner() : ctx.createGain();
    if (p.pan) p.pan.value = pan;
    p.connect(out);
    return p;
  }

  // Varied thrush: one long, buzzy, ethereal whistled note, then another at a different pitch.
  function thrush() {
    const t0 = ctx.currentTime + 0.05, dest = panner(Math.random() * 1.6 - 0.8);
    const notes = 1 + (Math.random() < 0.6 ? 1 : 0);
    let t = t0;
    for (let i = 0; i < notes; i++) {
      const f = 2200 + Math.random() * 2400, dur = 0.9 + Math.random() * 0.7;
      const o = ctx.createOscillator(); o.type = 'sine'; o.frequency.setValueAtTime(f, t);
      o.frequency.linearRampToValueAtTime(f * (0.97 + Math.random() * 0.05), t + dur);
      const am = ctx.createOscillator(); am.frequency.value = 35 + Math.random() * 30;
      const amG = ctx.createGain(); amG.gain.value = 0.35;
      const g = ctx.createGain(); g.gain.setValueAtTime(0, t);
      g.gain.linearRampToValueAtTime(0.018, t + dur * 0.35); g.gain.linearRampToValueAtTime(0.0, t + dur);
      const vca = ctx.createGain(); vca.gain.value = 0.65;
      am.connect(amG).connect(vca.gain);
      o.connect(vca).connect(g).connect(dest);
      o.start(t); am.start(t); o.stop(t + dur + 0.05); am.stop(t + dur + 0.05);
      t += dur + 1.2 + Math.random() * 1.5;
    }
  }

  // Small songbird (wren/junco-like): a quick trill of descending chips.
  function chirps() {
    const t0 = ctx.currentTime + 0.05, dest = panner(Math.random() * 1.6 - 0.8);
    const n = 4 + Math.floor(Math.random() * 8), base = 3500 + Math.random() * 2500, gap = 0.06 + Math.random() * 0.05;
    for (let i = 0; i < n; i++) {
      const t = t0 + i * gap, f = base * (1 - i * 0.015);
      const o = ctx.createOscillator(); o.type = 'sine';
      o.frequency.setValueAtTime(f * 1.25, t); o.frequency.exponentialRampToValueAtTime(f * 0.8, t + 0.045);
      const g = ctx.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.009, t + 0.008);
      g.gain.exponentialRampToValueAtTime(0.0001, t + 0.05);
      o.connect(g).connect(dest); o.start(t); o.stop(t + 0.06);
    }
  }

  // Woodpecker drum: a fast roll of knocks that fades.
  function woodpecker() {
    const t0 = ctx.currentTime + 0.05, n = 14 + Math.floor(Math.random() * 10), rate = 16 + Math.random() * 6;
    const pan = Math.random() * 1.6 - 0.8, dest = panner(pan);
    for (let i = 0; i < n; i++) {
      const t = t0 + i / rate;
      const s = ctx.createBufferSource(); s.buffer = audio.noiseBuffer;
      const f = ctx.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 1100; f.Q.value = 4;
      const g = ctx.createGain(); g.gain.setValueAtTime(0.05 * (1 - i / n * 0.6), t); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.03);
      s.connect(f).connect(g).connect(dest); s.start(t, Math.random()); s.stop(t + 0.04);
    }
  }

  // Great horned owl: hoo, h'hoo-hoo, hooo, hoo (low, soft, distant).
  function owl() {
    const t0 = ctx.currentTime + 0.05, dest = panner(Math.random() * 1.4 - 0.7);
    const f0 = 290 + Math.random() * 60;
    const pattern = [[0, 0.32, 1], [0.65, 0.12, 0.7], [0.8, 0.22, 0.9], [1.25, 0.55, 1], [2.05, 0.4, 0.85]];
    const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 700; lp.connect(dest);
    for (const [off, dur, a] of pattern) {
      const t = t0 + off;
      const o = ctx.createOscillator(); o.type = 'triangle';
      o.frequency.setValueAtTime(f0 * 0.94, t); o.frequency.linearRampToValueAtTime(f0, t + dur * 0.3);
      o.frequency.linearRampToValueAtTime(f0 * 0.92, t + dur);
      const g = ctx.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.03 * a, t + dur * 0.25);
      g.gain.linearRampToValueAtTime(0.0, t + dur);
      o.connect(g).connect(lp); o.start(t); o.stop(t + dur + 0.05);
    }
  }

  function thunder(distM) {
    if (!built) return;
    const delay = distM / 343, t = ctx.currentTime + delay;
    const near = Math.max(0, 1 - distM / 3000), dur = 3.5 + Math.random() * 3 + (1 - near) * 2;
    const s = ctx.createBufferSource(); s.buffer = audio.noiseBuffer; s.loop = true; s.playbackRate.value = 0.35;
    const f = ctx.createBiquadFilter(); f.type = 'lowpass'; f.frequency.setValueAtTime(250 + near * 900, t);
    f.frequency.exponentialRampToValueAtTime(90, t + dur);
    const g = ctx.createGain(); const peak = 0.16 + near * 0.22;
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(peak, t + 0.08 + (1 - near) * 0.6);
    // Rolling: a few swells.
    for (let i = 1; i < 4; i++) g.gain.exponentialRampToValueAtTime(peak * (0.4 + Math.random() * 0.5) / i, t + dur * i / 4);
    g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    s.connect(f).connect(g).connect(out); s.start(t, Math.random()); s.stop(t + dur + 0.1);
  }

  function nearestWaterM() {
    const w = game.world, p = game.player?.position;
    if (!w?.waterDepthAt || !p) return 999;
    if (w.waterDepthAt(p.x, p.z) > 0) return 0;
    const radii = [6, 14, 26, 45, 70, 100];
    for (const r of radii) {
      for (let k = 0; k < 10; k++) {
        const a = (k / 10) * Math.PI * 2;
        if (w.waterDepthAt(p.x + Math.cos(a) * r, p.z + Math.sin(a) * r) > 0) return r;
      }
    }
    return 999;
  }

  function update(dt, w, sky) {
    if (!audio?.ctx || !audio.ready || !audio.noiseBuffer) return;
    if (!built) build();
    const now = ctx.currentTime, tc = 0.4;
    const ws = w.windSpeedMs ?? 0, precip = w.precipitation01 ?? 0;
    const sleeping = game.player?.sleeping;
    out.gain.setTargetAtTime(sleeping ? 0.35 : 0.9, now, 0.5);

    windG.gain.setTargetAtTime(Math.min(0.22, 0.012 + ws * 0.011), now, tc);
    windF.frequency.setTargetAtTime(220 + ws * 30 + (w.gust01 ?? 0) * 250, now, tc);
    gust2G.gain.setTargetAtTime(Math.max(0, ws - 4) * 0.004 * (w.gust01 ?? 0), now, tc);
    gust2F.frequency.setTargetAtTime(700 + (w.gust01 ?? 0) * 700, now, tc);
    rainG.gain.setTargetAtTime(precip * 0.13, now, 1.0);
    rainF.frequency.setTargetAtTime(4000 + precip * 5000, now, 1.0);

    riverTimer -= dt;
    if (riverTimer <= 0) { riverTimer = 0.5; riverDist = nearestWaterM(); }
    const rv = Math.max(0, 1 - riverDist / 110);
    riverG.gain.setTargetAtTime(0.11 * rv * rv, now, 0.8);
    riverF.frequency.setTargetAtTime(450 + 900 * rv, now, 0.8);

    // Wildlife sounds, quieter in rain and wind.
    const quiet = precip < 0.6 && ws < 9;
    const day = sky.daylight01 ?? 1;
    birdT -= dt; owlT -= dt; woodT -= dt;
    if (birdT <= 0) {
      birdT = 5 + Math.random() * 12 + precip * 15;
      if (quiet && day > 0.35) { if (Math.random() < 0.55) thrush(); else chirps(); }
    }
    if (woodT <= 0) {
      woodT = 25 + Math.random() * 50;
      if (quiet && day > 0.5) woodpecker();
    }
    if (owlT <= 0) {
      owlT = 20 + Math.random() * 45;
      if (quiet && day < 0.1) owl();
    }
  }

  return { update, thunder, get built() { return built; }, get riverDistM() { return riverDist; } };
}
