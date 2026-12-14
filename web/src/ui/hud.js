// HUD: body status with trend arrows, compass, time/weather, rifle, screen effects, hints, and the pack/crafting panel.
// Pillar: body first, HUD second. Status rows stay faint unless changing or critical.
import { HUD_CSS } from './hud-css.js';

export async function createHud(game) {
  const style = document.createElement('style'); style.id = 'hud-style'; style.textContent = HUD_CSS; document.head.appendChild(style);
  const hud = document.getElementById('hud');
  const el = (tag, cls, parent = hud, html = '') => { const e = document.createElement(tag); if (cls) e.className = cls; if (html) e.innerHTML = html; parent.appendChild(e); return e; };

  // ---- Screen effects (under everything else in #hud) ----
  const fx = {};
  for (const k of ['frost', 'tired', 'wet', 'lowhp', 'damage', 'sleep']) { fx[k] = el('div', `fx fx-${k}`); hud.insertBefore(fx[k], hud.firstChild); }
  fx.sleep.innerHTML = '<div class="sleep-text"></div>';

  // ---- Status (bottom-left) ----
  const statusBox = el('div', 'hud-status');
  const ROWS = [
    { key: 'food', label: 'Food', icon: '❦' }, { key: 'water', label: 'Water', icon: '≈' }, { key: 'warmth', label: 'Warmth', icon: '✺' },
    { key: 'wet', label: 'Wet', icon: '⌇' }, { key: 'rest', label: 'Rest', icon: '☽︎' }, { key: 'health', label: 'Health', icon: '✚' },
    { key: 'bleed', label: 'Bleeding', icon: '◆' }, { key: 'ill', label: 'Ill', icon: '☣︎' },
  ];
  const rows = {};
  for (const r of ROWS) {
    const row = el('div', 'srow', statusBox, `<span class="sicon">${r.icon}</span><span class="slabel">${r.label}</span><span class="sbar"><i></i></span><span class="strend"></span>`);
    rows[r.key] = { row, fill: row.querySelector('i'), trend: row.querySelector('.strend'), label: row.querySelector('.slabel'), last: {} };
  }

  // ---- Compass (top-centre). North = -z; heading = -yaw. ----
  const compass = el('div', 'hud-compass');
  const strip = el('div', 'cstrip', compass);
  const PPD = 2.6; // px per degree
  const names = { 0: 'N', 45: 'NE', 90: 'E', 135: 'SE', 180: 'S', 225: 'SW', 270: 'W', 315: 'NW' };
  let sh = '';
  for (let rep = -1; rep <= 1; rep++) for (let d = 0; d < 360; d += 15) {
    const x = (d + rep * 360) * PPD;
    sh += names[d] ? `<span class="cl${d % 90 ? '' : ' major'}" style="left:${x}px">${names[d]}</span>` : `<span class="ct" style="left:${x}px"></span>`;
  }
  strip.innerHTML = sh;
  el('div', 'cmark', compass);

  // ---- Time and weather (top-right) ----
  const timeBox = el('div', 'hud-time', hud, '<div class="tglyph"></div><div><div class="tlabel"></div><div class="tweather"></div></div>');
  const tGlyph = timeBox.querySelector('.tglyph'), tLabel = timeBox.querySelector('.tlabel'), tWeather = timeBox.querySelector('.tweather');

  // ---- Rifle (bottom-right) ----
  const rifleBox = el('div', 'hud-rifle', hud, '<div class="rstate"></div><div class="rammo"></div>');
  const rState = rifleBox.querySelector('.rstate'), rAmmo = rifleBox.querySelector('.rammo');

  // ---- Hint ----
  const hintBox = el('div', 'hud-hint');

  // ---- Panel ----
  const panel = document.getElementById('panel');
  panel.classList.add('pack');
  let panelOpen = false, panelDirty = true, panelTimer = 0;
  function openPanel() {
    if (!game.player?.alive) return;
    panelOpen = true; game.ui.menuOpen = true; panel.classList.remove('hidden'); game.input.unlock(); panelDirty = true; renderPanel();
  }
  function closePanel() {
    panelOpen = false; game.ui.menuOpen = false; panel.classList.add('hidden');
    game.input.lock(); // works when closing from a key press; otherwise the next click re-locks
  }
  game.ui.openPanel = openPanel; game.ui.closePanel = closePanel;
  game.ui.togglePanel = () => (panelOpen ? closePanel() : openPanel());
  game.events.on('inventoryChanged', () => { panelDirty = true; });
  game.events.on('playerDied', () => { if (panelOpen) closePanel(); });
  addEventListener('keydown', (e) => { if (panelOpen && e.code === 'Escape') closePanel(); });
  panel.addEventListener('click', (e) => {
    const b = e.target.closest('button[data-act]'); if (!b) return;
    const act = b.dataset.act, id = b.dataset.id;
    if (act === 'use') game.survival?.use?.(id);
    else if (act === 'craft') game.crafting?.craft?.(id);
    else if (act === 'close') closePanel();
    panelDirty = true; renderPanel();
  });

  const fmtKg = (kg) => (kg < 0.1 ? `${Math.round(kg * 1000)} g` : `${kg.toFixed(1)} kg`);
  const F = (c) => Math.round(c * 9 / 5 + 32);
  function useLabel(id, item) {
    if (id === 'canteen') return 'Drink';
    if (id === 'bandage') return 'Bind wound';
    if (id === 'campfire_kit') return 'Lay fire (F)';
    if (id === 'lean_to_kit') return 'Pitch (F)';
    if (item.food) return 'Eat';
    return '';
  }
  function condition() {
    const s = game.stats, sv = game.survival;
    const lines = [];
    const food = s.calories > 2200 ? 'Well fed' : s.calories > 1200 ? 'Peckish' : s.calories > 400 ? 'Hungry' : s.calories > 0 ? 'Starving' : 'Wasting away';
    const water = s.hydration01 > 0.7 ? 'Watered' : s.hydration01 > 0.4 ? 'Thirsty' : s.hydration01 > 0.15 ? 'Parched' : 'Dying of thirst';
    const temp = s.bodyTempC > 36.6 ? 'Warm' : s.bodyTempC > 36 ? 'Chilled' : s.bodyTempC > 35 ? 'Cold, shivering' : 'Hypothermic';
    const rest = s.fatigue01 < 0.35 ? 'Rested' : s.fatigue01 < 0.65 ? 'Tired' : s.fatigue01 < 0.85 ? 'Weary' : 'Exhausted';
    lines.push(`<b>${food}</b> · ${Math.round(s.calories)} kcal`);
    lines.push(`<b>${water}</b>`);
    lines.push(`<b>${temp}</b> · body ${(s.bodyTempC * 9 / 5 + 32).toFixed(1)}°F · feels like ${F(s.feelsLikeC)}°F`);
    lines.push(`<b>${s.wetness01 < 0.1 ? 'Dry' : s.wetness01 < 0.5 ? 'Damp' : 'Soaked'}</b> · <b>${rest}</b>`);
    lines.push(`Health <b>${Math.round(s.health01 * 100)}%</b>${s.bleeding01 > 0.02 ? ' · <span class="bad">bleeding</span>' : ''}${s.illness ? ` · <span class="bad">${s.illness.name} (${Math.ceil(s.illness.hoursLeft)} h)</span>` : ''}`);
    if (sv) lines.push(`Canteen: ${sv.canteenL.toFixed(2)} L${sv.canteenL > 0.01 ? ` (${sv.canteenQuality === 'clean' ? 'boiled' : 'unboiled'})` : ''}`);
    return lines.map((l) => `<div>${l}</div>`).join('');
  }
  function renderPanel() {
    if (!panelOpen || !game.inventory) return;
    panelDirty = false;
    const inv = game.inventory, list = inv.list().sort((a, b) => order(a) - order(b));
    let html = `<div class="ph"><h2>Pack</h2><span class="pw">${fmtKg(inv.totalWeightKg())} / ${inv.maxCarryKg ?? 32} kg</span><button class="pclose" data-act="close">Close  (I)</button></div>`;
    html += `<div class="pcols"><div class="pitems"><div class="grid">`;
    for (const { id, n, item } of list) {
      const it = item || game.items.get(id);
      const ul = useLabel(id, it);
      const extra = id === 'canteen' && game.survival ? `<span class="sub">${game.survival.canteenL.toFixed(2)} L${game.survival.canteenL > 0.01 ? (game.survival.canteenQuality === 'clean' ? ', boiled' : ', unboiled') : ''}</span>` : it.food ? `<span class="sub">${it.food.kcal} kcal${it.food.cooked ? '' : ', raw'}</span>` : '';
      html += `<div class="cell" title="${(it.desc || '').replace(/"/g, '&quot;')}"><span class="ic">${it.icon || '•'}</span><span class="nm">${it.name}${extra}</span><span class="ct">×${n}</span><span class="wt">${fmtKg(it.weightKg * n)}</span>${ul ? `<button data-act="use" data-id="${id}">${ul}</button>` : ''}</div>`;
    }
    html += `</div></div><div class="pside"><h3>Condition</h3><div class="cond">${condition()}</div><h3>Make</h3>`;
    for (const r of game.crafting?.recipes || []) {
      const can = game.crafting.canCraft(r.id);
      const reqs = Object.entries(r.inputs).map(([k, q]) => { const have = inv.count(k); return `<span class="${have >= q ? 'ok' : 'miss'}">${game.items.get(k).name} ${Math.min(have, q)}/${q}</span>`; })
        .concat(r.needs.map((t) => `<span class="${inv.has(t) ? 'ok' : 'miss'}">${game.items.get(t).name}</span>`)).join(' · ');
      html += `<div class="recipe ${can ? 'can' : 'cant'}"><div class="rh"><b>${r.name}</b><button data-act="craft" data-id="${r.id}" ${can ? '' : 'disabled'}>Make</button></div><div class="rq">${reqs}</div><div class="rd">${r.desc || ''}</div></div>`;
    }
    html += `</div></div><div class="pfoot">E gather / use · mouse wheel cycles actions at a fire · F lay fire or pitch lean-to · Z sleep by a fire</div>`;
    panel.innerHTML = html;
  }
  const ORDER = ['canteen', 'hardtack', 'cooked_venison', 'cooked_hare', 'baked_camas', 'berries', 'raw_venison', 'raw_hare', 'camas_bulb', 'bandage', 'campfire_kit', 'lean_to_kit', 'stick', 'tinder', 'cedar_bark', 'stone'];
  const order = (e) => { const i = ORDER.indexOf(e.id); return i < 0 ? 100 + (e.item?.tool ? 0 : 50) : i; };

  // ---- Effects state ----
  let dmgFlash = 0;
  game.events.on('playerDamaged', ({ amount01 }) => { dmgFlash = Math.min(1, dmgFlash + 0.35 + amount01 * 3); });

  const setText = (e, t) => { if (e._t !== t) { e._t = t; e.textContent = t; } };
  const setHTML = (e, t) => { if (e._h !== t) { e._h = t; e.innerHTML = t; } };
  const setOp = (e, v) => { const s = v.toFixed(2); if (e._o !== s) { e._o = s; e.style.opacity = s; } };
  const clamp01 = (v) => Math.max(0, Math.min(1, v));
  const ARROW = { 1: '▲', '-1': '▼', 0: '' };

  function setRow(key, value01, trend, prominent, critical, show = true, risingIsBad = false) {
    const r = rows[key];
    if (r.last.show !== show) { r.last.show = show; r.row.style.display = show ? '' : 'none'; }
    if (!show) return;
    const w = (clamp01(value01) * 100).toFixed(0);
    if (r.last.w !== w) { r.last.w = w; r.fill.style.width = w + '%'; }
    const t = ARROW[trend] || '';
    if (r.last.t !== t) { r.last.t = t; r.trend.textContent = t; }
    const cls = `srow${prominent ? ' on' : ''}${critical ? ' crit' : ''}${trend ? ((trend > 0) !== risingIsBad ? ' up' : ' down') : ''}`;
    if (r.last.cls !== cls) { r.last.cls = cls; r.row.className = cls; }
  }

  let slowT = 0, pulse = 0;
  function update(dt) {
    const p = game.player, s = game.stats;
    if (!p || !s) return;
    // Panel toggle
    if ((game.input.pressed('KeyI') || game.input.pressed('Tab')) && p.alive) (panelOpen ? closePanel() : openPanel());
    if (panelOpen) { panelTimer -= dt; if (panelDirty || panelTimer <= 0) { panelTimer = 1; renderPanel(); } }

    // Compass every frame
    const heading = ((-p.yaw * 180 / Math.PI) % 360 + 360) % 360;
    strip.style.transform = `translateX(${(-heading * PPD).toFixed(1)}px)`;

    // Effects every frame
    dmgFlash = Math.max(0, dmgFlash - dt * 1.4);
    pulse += dt;
    setOp(fx.damage, dmgFlash);
    const cold = clamp01((36.6 - s.bodyTempC) / 2.2);
    setOp(fx.frost, cold * 0.95);
    setOp(fx.tired, clamp01((s.fatigue01 - 0.72) / 0.28) * (0.55 + 0.2 * Math.sin(pulse * 0.9)));
    setOp(fx.wet, clamp01(s.wetness01 - 0.3) * 0.5);
    setOp(fx.lowhp, s.health01 < 0.35 ? (1 - s.health01 / 0.35) * (0.6 + 0.4 * Math.sin(pulse * 3)) : 0);
    const sf = game.survival?.state?.sleepFade01 ?? 0;
    setOp(fx.sleep, sf);
    if (sf > 0.5) setText(fx.sleep.firstChild, game.clock.label()); else setText(fx.sleep.firstChild, '');

    slowT -= dt; if (slowT > 0) return; slowT = 0.2;

    // Status rows
    const T = s.trends || {};
    const food = s.calories / (s.maxCalories || 3000);
    setRow('food', food, T.calories, T.calories !== 0 || food < 0.3, food < 0.1);
    setRow('water', s.hydration01, T.hydration01, T.hydration01 !== 0 || s.hydration01 < 0.35, s.hydration01 < 0.12);
    const warm = (s.bodyTempC - 33) / 4;
    const chill = (s.effectiveC ?? 20) < 14;
    setRow('warmth', warm, T.bodyTempC || (chill ? -1 : 0), T.bodyTempC !== 0 || s.bodyTempC < 36.3 || chill, s.bodyTempC < 35.2);
    setRow('wet', s.wetness01, T.wetness01, s.wetness01 > 0.15, s.wetness01 > 0.75, s.wetness01 > 0.02 || T.wetness01 !== 0, true);
    setRow('rest', 1 - s.fatigue01, -(T.fatigue01 || 0), T.fatigue01 > 0 && s.fatigue01 > 0.5 || s.fatigue01 > 0.65 || T.fatigue01 < 0, s.fatigue01 > 0.9);
    setRow('health', s.health01, T.health01, s.health01 < 0.75 || T.health01 !== 0, s.health01 < 0.25);
    setRow('bleed', s.bleeding01, 0, true, true, s.bleeding01 > 0.02);
    setRow('ill', (s.illness?.hoursLeft ?? 0) / 24, 0, true, false, !!s.illness);
    if (s.illness) setText(rows.ill.label, s.illness.name.replace(/^./, (c) => c.toUpperCase()));
    statusBox.classList.toggle('dead', !p.alive);

    // Time and weather
    const sky = game.sky, w = game.weather, clock = game.clock;
    const day = sky ? sky.daylight01 > 0.15 : !clock.isNight;
    setText(tGlyph, day ? '☀︎' : '☾︎'); tGlyph.classList.toggle('moon', !day);
    setText(tLabel, clock.label());
    if (w) {
      const word = w.isRaining ? (w.precipitation01 > 0.6 ? 'Heavy rain' : 'Rain') : w.fog01 > 0.55 ? 'Fog' : w.cloudCover01 > 0.75 ? 'Overcast' : w.cloudCover01 > 0.35 ? 'Clouds' : 'Clear';
      const wind = w.windSpeedMs > 9 ? ', gale' : w.windSpeedMs > 5 ? ', windy' : '';
      setHTML(tWeather, `${word}${wind} · ${F(w.airTemperatureC)}°F <small>${Math.round(w.airTemperatureC)}°C</small>`);
    }

    // Rifle
    const wp = game.weapon, inv = game.inventory;
    if (wp) {
      const st = String(wp.state || (wp.loaded ? 'loaded' : 'empty'));
      const pretty = st === 'ready' ? (wp.loaded ? 'Loaded' : 'Unloaded') : st.replace(/_/g, ' ').replace(/^./, (c) => c.toUpperCase());
      setHTML(rState, `<span class="rname">Rifle</span> ${pretty}${wp.loaded && st !== 'ready' ? '' : ''}<span class="rdot ${wp.loaded ? 'on' : ''}"></span>`);
      const balls = inv?.count('lead_ball') ?? wp.ammo?.balls ?? 0, pow = inv?.count('powder_shot') ?? wp.ammo?.powderShots ?? 0, caps = inv?.count('percussion_cap') ?? wp.ammo?.caps ?? 0;
      setText(rAmmo, `Ball ${balls} · Powder ${pow} · Caps ${caps}`);
      rifleBox.style.display = '';
    } else rifleBox.style.display = 'none';

    // Hint
    const h = game.survival?.hint;
    setText(hintBox, h ? h.text : '');
    hintBox.classList.toggle('show', !!h);
  }

  return { update, openPanel, closePanel, get panelOpen() { return panelOpen; } };
}
