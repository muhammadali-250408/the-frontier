// Shared WebAudio context. Modules build their own procedural sounds from ctx/master/noiseBuffer.
export function createAudio() {
  const AC = window.AudioContext || window.webkitAudioContext;
  const audio = { ctx: null, master: null, noiseBuffer: null, ready: false };
  if (!AC) return audio;
  const ctx = new AC();
  const master = ctx.createGain(); master.gain.value = 0.8; master.connect(ctx.destination);
  const len = ctx.sampleRate * 2, buf = ctx.createBuffer(1, len, ctx.sampleRate), d = buf.getChannelData(0);
  for (let i = 0; i < len; i++) d[i] = Math.random() * 2 - 1;
  Object.assign(audio, { ctx, master, noiseBuffer: buf });
  audio.resume = () => ctx.resume().then(() => { audio.ready = true; }).catch(() => {});
  // One-shot helper: filtered noise burst.
  audio.burst = ({ duration = 0.3, gain = 0.5, freq = 1000, q = 0.7, type = 'lowpass', attack = 0.005, at = null } = {}) => {
    if (!audio.ready) return;
    const t = at ?? ctx.currentTime;
    const src = ctx.createBufferSource(); src.buffer = buf;
    const f = ctx.createBiquadFilter(); f.type = type; f.frequency.value = freq; f.Q.value = q;
    const g = ctx.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(gain, t + attack); g.gain.exponentialRampToValueAtTime(0.0001, t + duration);
    src.connect(f).connect(g).connect(master); src.start(t, Math.random()); src.stop(t + duration + 0.05);
  };
  return audio;
}
