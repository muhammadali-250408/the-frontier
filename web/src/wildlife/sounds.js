// Procedural, roughly positional animal sounds (stereo pan + distance gain + distance low-pass) on game.audio.
export function createAnimalSounds(game) {
  const { THREE } = game;
  const camPos = new THREE.Vector3(), camDir = new THREE.Vector3(), rel = new THREE.Vector3();

  function ok() { const a = game.audio; return a && a.ctx && a.ready && a.ctx.state === 'running'; }

  // Returns {ctx, out, t} where out is a node to connect sources into, or null if inaudible.
  function at(pos, refDist = 30, maxDist = 1200, baseGain = 1) {
    if (!ok()) return null;
    const { ctx, master } = game.audio;
    game.camera.getWorldPosition(camPos); game.camera.getWorldDirection(camDir);
    rel.copy(pos).sub(camPos);
    const d = rel.length();
    if (d > maxDist) return null;
    // Right vector of the camera on the ground plane
    const rx = -camDir.z, rz = camDir.x, rl = Math.hypot(rx, rz) || 1;
    const pan = Math.max(-1, Math.min(1, (rel.x * rx + rel.z * rz) / (rl * Math.max(d, 1)))) * 0.85;
    const gain = baseGain * Math.min(1, refDist / Math.max(d, 1));
    if (gain < 0.003) return null;
    const g = ctx.createGain(); g.gain.value = gain;
    const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = Math.max(600, 16000 / (1 + d / 60));
    let p = null;
    if (ctx.createStereoPanner) { p = ctx.createStereoPanner(); p.pan.value = pan; }
    g.connect(lp); if (p) { lp.connect(p); p.connect(master); } else lp.connect(master);
    return { ctx, out: g, t: ctx.currentTime, d };
  }

  function noiseSrc(ctx, t, dur) {
    const s = ctx.createBufferSource(); s.buffer = game.audio.noiseBuffer; s.start(t, Math.random() * 1.5); s.stop(t + dur + 0.05); return s;
  }
  function env(ctx, t, attack, peak, dur) {
    const g = ctx.createGain(); g.gain.setValueAtTime(0.0001, t);
    g.gain.exponentialRampToValueAtTime(peak, t + attack); g.gain.exponentialRampToValueAtTime(0.0001, t + dur); return g;
  }

  return {
    // Deer alarm snort: a sharp nasal blast of air, sometimes doubled.
    snort(pos) {
      const a = at(pos, 25, 400, 0.9); if (!a) return;
      const { ctx, out, t } = a;
      for (let k = 0; k < (Math.random() < 0.5 ? 2 : 1); k++) {
        const t0 = t + k * 0.32;
        const n = noiseSrc(ctx, t0, 0.4);
        const f = ctx.createBiquadFilter(); f.type = 'bandpass'; f.frequency.setValueAtTime(1300, t0); f.frequency.exponentialRampToValueAtTime(600, t0 + 0.3); f.Q.value = 1.2;
        n.connect(f).connect(env(ctx, t0, 0.01, 0.9, 0.35)).connect(out);
      }
    },
    stomp(pos) {
      const a = at(pos, 15, 120, 0.8); if (!a) return;
      const { ctx, out, t } = a;
      const o = ctx.createOscillator(); o.frequency.setValueAtTime(110, t); o.frequency.exponentialRampToValueAtTime(45, t + 0.1);
      o.connect(env(ctx, t, 0.004, 0.8, 0.14)).connect(out); o.start(t); o.stop(t + 0.2);
    },
    hoof(pos, heavy = 1) {
      const a = at(pos, 12, 160, 0.5 * heavy); if (!a) return;
      const { ctx, out, t } = a;
      const n = noiseSrc(ctx, t, 0.12);
      const f = ctx.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 380;
      n.connect(f).connect(env(ctx, t, 0.003, 1, 0.1)).connect(out);
    },
    squeak(pos) {
      const a = at(pos, 8, 80, 0.5); if (!a) return;
      const { ctx, out, t } = a;
      const o = ctx.createOscillator(); o.type = 'triangle';
      o.frequency.setValueAtTime(1900, t); o.frequency.exponentialRampToValueAtTime(2700, t + 0.06); o.frequency.exponentialRampToValueAtTime(2100, t + 0.14);
      o.connect(env(ctx, t, 0.01, 0.5, 0.16)).connect(out); o.start(t); o.stop(t + 0.2);
    },
    // Wolf howl: a rising, wavering pure tone with a soft harmonic and a long echo tail.
    howl(pos, pitch = 1, delay = 0) {
      const a = at(pos, 120, 2500, 0.6); if (!a) return;
      const { ctx, out } = a; const t = a.t + delay;
      const dur = 3.2 + Math.random() * 1.2;
      const base = 360 * pitch, peak = 610 * pitch * (0.95 + Math.random() * 0.1);
      const o = ctx.createOscillator(), o2 = ctx.createOscillator();
      o.type = 'sine'; o2.type = 'sine';
      o.frequency.setValueAtTime(base, t);
      o.frequency.exponentialRampToValueAtTime(peak, t + 0.7);
      o.frequency.setValueAtTime(peak, t + dur * 0.55);
      o.frequency.exponentialRampToValueAtTime(peak * 0.72, t + dur);
      const vib = ctx.createOscillator(); vib.frequency.value = 5.2; const vg = ctx.createGain(); vg.gain.value = 7 * pitch;
      vib.connect(vg); vg.connect(o.frequency);
      const h = ctx.createGain(); h.gain.value = 0.18; // second harmonic
      o2.frequency.setValueAtTime(base * 2, t); o2.frequency.exponentialRampToValueAtTime(peak * 2, t + 0.7);
      o2.frequency.setValueAtTime(peak * 2, t + dur * 0.55); o2.frequency.exponentialRampToValueAtTime(peak * 1.44, t + dur);
      const g = ctx.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.5, t + 0.5);
      g.gain.setValueAtTime(0.5, t + dur * 0.7); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
      o.connect(g); o2.connect(h).connect(g);
      // Valley echo
      const dl = ctx.createDelay(2); dl.delayTime.value = 0.55; const fb = ctx.createGain(); fb.gain.value = 0.35;
      const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1400;
      g.connect(out); g.connect(dl); dl.connect(lp).connect(fb).connect(dl); fb.connect(out);
      for (const x of [o, o2, vib]) { x.start(t); x.stop(t + dur + 0.1); }
      setTimeout(() => { try { fb.disconnect(); dl.disconnect(); } catch (e) { /* already gone */ } }, (delay + dur + 5) * 1000);
    },
    growl(pos) {
      const a = at(pos, 10, 90, 0.9); if (!a) return;
      const { ctx, out, t } = a;
      const dur = 1.1 + Math.random() * 0.6;
      const o = ctx.createOscillator(); o.type = 'sawtooth'; o.frequency.setValueAtTime(78, t); o.frequency.linearRampToValueAtTime(92, t + dur * 0.5); o.frequency.linearRampToValueAtTime(70, t + dur);
      const f = ctx.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 520; f.Q.value = 3;
      const am = ctx.createGain(); am.gain.value = 0.5;
      const rough = noiseSrc(ctx, t, dur); const rf = ctx.createBiquadFilter(); rf.type = 'lowpass'; rf.frequency.value = 30;
      const rg = ctx.createGain(); rg.gain.value = 3; rough.connect(rf).connect(rg).connect(am.gain);
      o.connect(f).connect(am).connect(env(ctx, t, 0.15, 0.9, dur)).connect(out); o.start(t); o.stop(t + dur + 0.1);
    },
    yelp(pos) {
      const a = at(pos, 20, 300, 0.7); if (!a) return;
      const { ctx, out, t } = a;
      const o = ctx.createOscillator(); o.type = 'triangle'; o.frequency.setValueAtTime(1100, t); o.frequency.exponentialRampToValueAtTime(600, t + 0.25);
      o.connect(env(ctx, t, 0.01, 0.6, 0.3)).connect(out); o.start(t); o.stop(t + 0.35);
    },
    bugle(pos) { // elk: rare high whistle
      const a = at(pos, 60, 1500, 0.5); if (!a) return;
      const { ctx, out, t } = a;
      const o = ctx.createOscillator(); o.type = 'sine';
      o.frequency.setValueAtTime(700, t); o.frequency.exponentialRampToValueAtTime(1600, t + 0.6); o.frequency.setValueAtTime(1600, t + 1.4); o.frequency.exponentialRampToValueAtTime(500, t + 2.0);
      o.connect(env(ctx, t, 0.2, 0.4, 2.1)).connect(out); o.start(t); o.stop(t + 2.2);
    },
  };
}
