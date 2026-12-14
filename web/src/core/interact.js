// "Look at it and press E" interaction. See CONTRACT.md "Interaction".
export function createInteract(game) {
  const { THREE } = game;
  const items = new Set(), providers = [];
  const eye = new THREE.Vector3(), dir = new THREE.Vector3(), to = new THREE.Vector3();
  const interact = {
    current: null,
    register(obj) { obj.radius ??= 1; items.add(obj); return obj; },
    unregister(obj) { items.delete(obj); },
    addProvider(fn) { providers.push(fn); },
    update() {
      interact.current = null;
      const p = game.player;
      if (!p || !p.alive || game.ui.menuOpen) { game.ui.setPrompt(''); return; }
      game.camera.getWorldPosition(eye); game.camera.getWorldDirection(dir);
      let best = null, bestD = Infinity;
      for (const o of items) {
        if (o.enabled && !o.enabled()) continue;
        to.copy(o.position).sub(eye);
        const d = to.length();
        if (d > 3 + o.radius) continue;
        // Accept if the look ray passes within the object's radius, or roughly points at it.
        const along = to.dot(dir);
        if (along < 0) continue;
        const perp = Math.sqrt(Math.max(0, d * d - along * along));
        if (perp > o.radius && along / Math.max(d, 1e-3) < 0.85) continue;
        if (d < bestD) { bestD = d; best = o; }
      }
      if (!best) for (const fn of providers) {
        const c = fn(); if (c && c.distance < bestD) { best = c; bestD = c.distance; }
      }
      interact.current = best;
      game.ui.setPrompt(best ? `E  ${typeof best.label === 'function' ? best.label() : best.label}` : '');
      if (best && game.input.pressed('KeyE')) best.onUse();
    },
  };
  return interact;
}
