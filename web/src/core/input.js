// Keyboard and mouse state with per-frame "pressed" edges and pointer lock.
export function createInput(game, element) {
  const down = new Set(), pressed = new Set(), mDown = new Set(), mPressed = new Set();
  const input = {
    mouseDX: 0, mouseDY: 0, wheel: 0, locked: false,
    down: (c) => down.has(c), pressed: (c) => pressed.has(c),
    mouseDown: (b) => mDown.has(b), mousePressed: (b) => mPressed.has(b),
    lock() { if (!input.locked && element.requestPointerLock) { try { const p = element.requestPointerLock(); if (p && p.catch) p.catch(() => {}); } catch (e) {} } },
    unlock() { if (document.pointerLockElement) document.exitPointerLock(); },
    // For tests: simulate key presses.
    simulateKey(code, isDown) { if (isDown) { if (!down.has(code)) pressed.add(code); down.add(code); } else down.delete(code); },
    endFrame() { pressed.clear(); mPressed.clear(); input.mouseDX = 0; input.mouseDY = 0; input.wheel = 0; },
  };
  const gameKeys = new Set(['Tab', 'Space', 'KeyW', 'KeyA', 'KeyS', 'KeyD']);
  addEventListener('keydown', (e) => {
    if (gameKeys.has(e.code) && game.started) e.preventDefault();
    if (!down.has(e.code)) pressed.add(e.code);
    down.add(e.code);
  });
  addEventListener('keyup', (e) => down.delete(e.code));
  addEventListener('blur', () => { down.clear(); mDown.clear(); });
  element.addEventListener('mousedown', (e) => {
    if (!input.locked && !game.ui?.menuOpen && game.started) { input.lock(); return; }
    mDown.add(e.button); mPressed.add(e.button);
  });
  addEventListener('mouseup', (e) => mDown.delete(e.button));
  addEventListener('contextmenu', (e) => { if (game.started) e.preventDefault(); });
  addEventListener('mousemove', (e) => { if (input.locked) { input.mouseDX += e.movementX; input.mouseDY += e.movementY; } });
  addEventListener('wheel', (e) => { input.wheel += Math.sign(e.deltaY); }, { passive: true });
  document.addEventListener('pointerlockchange', () => { input.locked = document.pointerLockElement === element; if (!input.locked) mDown.clear(); });
  return input;
}
