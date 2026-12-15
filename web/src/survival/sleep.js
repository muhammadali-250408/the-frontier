// Sleeping: fade out, fast-forward the clock (so fire, stats and wildlife all keep simulating), fade in.
// Damage while asleep wakes you.
const FADE = 1.1, FAST_REAL_S = 6;

export function createSleep(game, S) {
  const st = { phase: 'awake', fade01: 0, t: 0, targetS: 0, elapsedS: 0, savedScale: 60, startHours: 0 };
  function canSleepHere() {
    const p = game.player.position;
    return !!S.fires.nearestLitFire(p, 4.5) || S.fires.shelter01At(p) > 0.5;
  }
  st.start = () => {
    const p = game.player;
    if (st.phase !== 'awake' || !p.alive) return false;
    if (!canSleepHere()) { game.ui?.toast?.('You can only sleep beside a lit fire or in a shelter.'); return false; }
    if (S.stats.fatigue01 < 0.15) { game.ui?.toast?.('You are not tired.'); return false; }
    if (p.waterDepthM > 0.05 || p.isSwimming) return false;
    const h = game.clock.hours;
    let hours = (h >= 17 || h < 6.5) ? ((7 - h + 24) % 24) : Math.min(3, S.stats.fatigue01 * 9);
    hours = Math.max(0.5, Math.min(8, hours));
    st.phase = 'fadeout'; st.t = 0; st.targetS = hours * 3600; st.elapsedS = 0; st.startHours = game.clock.totalHours ?? 0;
    S.lighting = null;
    p.sleeping = true;
    game.ui?.toast?.(hours >= 4 ? 'You lie down and sleep…' : 'You rest a while…', 2);
    return true;
  };
  function wake(interrupted) {
    game.clock.timeScale = st.savedScale;
    st.phase = 'fadein'; st.t = 0;
    const hours = (game.clock.totalHours ?? 0) - st.startHours;
    game.events.emit('slept', { hours, interrupted: !!interrupted });
    if (!interrupted) game.ui?.toast?.(`You slept ${hours.toFixed(1)} hours. ${game.clock.label()}.`, 3.5);
  }
  game.events.on('playerDamaged', () => { if (st.phase === 'fast') { wake(true); game.ui?.toast?.('You wake with a start!', 3); } else if (st.phase === 'fadeout') { st.phase = 'fadein'; st.t = 0; } });
  game.events.on('playerDied', () => { if (st.phase === 'fast') game.clock.timeScale = st.savedScale; st.phase = 'awake'; st.fade01 = 0; });

  st.update = (dt) => {
    const p = game.player;
    if (st.phase === 'fadeout') {
      st.t += dt; st.fade01 = Math.min(1, st.t / FADE);
      if (st.t >= FADE) { st.phase = 'fast'; st.savedScale = game.clock.timeScale; game.clock.timeScale = st.targetS / (st.fastSeconds ?? FAST_REAL_S); }
    } else if (st.phase === 'fast') {
      st.fade01 = 1;
      st.elapsedS += game.clock.dtGame;
      const left = st.targetS - st.elapsedS;
      if (left <= 0) wake(false);
      else game.clock.timeScale = Math.min(st.targetS / (st.fastSeconds ?? FAST_REAL_S), Math.max(60, left / Math.max(dt, 0.016)));
    } else if (st.phase === 'fadein') {
      st.t += dt; st.fade01 = Math.max(0, 1 - st.t / FADE);
      if (st.t > FADE * 0.3) p.sleeping = false;
      if (st.t >= FADE) { st.phase = 'awake'; st.fade01 = 0; }
    }
    S.sleepFade01 = st.fade01;
  };
  return st;
}
