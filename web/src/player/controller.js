// First-person controller: walking on the heightfield, collision with trunk/boulder circles, wading and swimming.
export function createPlayer(game) {
  const { THREE, camera, input, world } = game;
  const WALK = 2.2, SPRINT = 5.2, CROUCH = 1.1, SWIM = 1.3, GRAVITY = 9.81, JUMP = 4.2;
  const STAND_EYE = 1.65, CROUCH_EYE = 1.05, RADIUS = 0.35;
  const sp = world.spawnPoint.clone();
  const player = {
    position: new THREE.Vector3(sp.x, world.heightAt(sp.x, sp.z), sp.z),
    velocity: new THREE.Vector3(), eyeHeight: STAND_EYE,
    yaw: world.spawnYaw ?? 0, pitch: 0,
    onGround: true, waterDepthM: 0, isSwimming: false, isSprinting: false, isCrouching: false,
    exertion01: 0, noiseRadiusM: 10, speedMultiplier: 1, alive: true, sleeping: false, deathCause: '',
    distanceWalkedM: 0, headBob: 0, sensitivity: 0.0022,
    lookDir(out = new THREE.Vector3()) { return camera.getWorldDirection(out); },
    teleport(x, z) { this.position.set(x, world.heightAt(x, z), z); this.velocity.set(0, 0, 0); },
    kill(cause = 'unknown') {
      if (!this.alive) return;
      this.alive = false; this.deathCause = cause;
      game.events.emit('playerDied', { cause });
    },
  };
  const fwd = new THREE.Vector3(), right = new THREE.Vector3(), wish = new THREE.Vector3();

  player.update = (dt) => {
    // Look
    if (player.alive && !game.ui.menuOpen && !player.sleeping) {
      player.yaw -= input.mouseDX * player.sensitivity;
      player.pitch -= input.mouseDY * player.sensitivity;
      // Arrow keys also look (handy without pointer lock).
      if (input.down('ArrowLeft')) player.yaw += 1.8 * dt;
      if (input.down('ArrowRight')) player.yaw -= 1.8 * dt;
      if (input.down('ArrowUp')) player.pitch += 1.4 * dt;
      if (input.down('ArrowDown')) player.pitch -= 1.4 * dt;
      player.pitch = Math.max(-1.5, Math.min(1.5, player.pitch));
    }
    const canMove = player.alive && !game.ui.menuOpen && !player.sleeping;
    const p = player.position;
    const ground = world.heightAt(p.x, p.z);
    const surface = world.waterSurfaceAt(p.x, p.z);
    player.waterDepthM = surface == null ? 0 : Math.max(0, surface - ground);
    player.isSwimming = player.waterDepthM > 1.25;

    // Movement intent
    fwd.set(-Math.sin(player.yaw), 0, -Math.cos(player.yaw));
    right.set(-fwd.z, 0, fwd.x);
    wish.set(0, 0, 0);
    if (canMove) {
      if (input.down('KeyW')) wish.add(fwd);
      if (input.down('KeyS')) wish.sub(fwd);
      if (input.down('KeyD')) wish.add(right);
      if (input.down('KeyA')) wish.sub(right);
    }
    const moving = wish.lengthSq() > 0;
    if (moving) wish.normalize();
    if (canMove && input.pressed('KeyC')) player.isCrouching = !player.isCrouching;
    player.isSprinting = canMove && moving && input.down('ShiftLeft') || canMove && moving && input.down('ShiftRight');
    if (player.isSprinting) player.isCrouching = false;

    let speed = player.isCrouching ? CROUCH : player.isSprinting ? SPRINT : WALK;
    if (player.isSwimming) speed = SWIM * (player.isSprinting ? 1.4 : 1);
    else if (player.waterDepthM > 0.05) speed *= Math.max(0.35, 1 - player.waterDepthM * 0.6); // wading drag
    // Slope: slower uphill, can't climb > ~40°
    const n = world.normalAt(p.x, p.z);
    const slope = Math.acos(Math.min(1, n.y));
    if (moving && !player.isSwimming) {
      const uphill = -(n.x * wish.x + n.z * wish.z); // >0 means moving uphill
      if (uphill > 0) speed *= Math.max(0.15, 1 - uphill * 1.6);
      if (slope > 0.75 && uphill > 0.3) speed *= 0.1;
    }
    speed *= player.speedMultiplier;

    const accel = player.onGround || player.isSwimming ? 12 : 2;
    player.velocity.x += (wish.x * speed - player.velocity.x) * Math.min(1, accel * dt);
    player.velocity.z += (wish.z * speed - player.velocity.z) * Math.min(1, accel * dt);

    if (player.isSwimming) {
      // Float at the surface with head above water; river current pushes downstream if world exposes it.
      const target = surface - 1.35;
      player.velocity.y += ((target - p.y) * 3 - player.velocity.y) * Math.min(1, 4 * dt);
      if (canMove && input.down('Space')) player.velocity.y = Math.max(player.velocity.y, 0.6);
      const cur = world.currentAt ? world.currentAt(p.x, p.z) : null;
      if (cur) { p.x += cur.x * dt; p.z += cur.z * dt; }
      player.onGround = false;
    } else {
      if (player.onGround && canMove && input.pressed('Space') && player.waterDepthM < 0.6) { player.velocity.y = JUMP; player.onGround = false; }
      player.velocity.y -= GRAVITY * dt;
    }

    const ox = p.x, oz = p.z;
    p.x += player.velocity.x * dt; p.z += player.velocity.z * dt; p.y += player.velocity.y * dt;

    // Collide with circles (trees, boulders)
    for (const c of world.collidersNear(p.x, p.z, 2)) {
      const dx = p.x - c.x, dz = p.z - c.z, min = c.r + RADIUS, d2 = dx * dx + dz * dz;
      if (d2 < min * min && d2 > 1e-8) { const d = Math.sqrt(d2), push = (min - d) / d; p.x += dx * push; p.z += dz * push; }
    }
    // World bounds
    const half = world.size / 2 - 4;
    p.x = Math.max(-half, Math.min(half, p.x)); p.z = Math.max(-half, Math.min(half, p.z));

    const g = world.heightAt(p.x, p.z);
    if (p.y <= g) {
      if (!player.onGround && player.velocity.y < -11) {
        const dmg = Math.min(1, (-player.velocity.y - 11) * 0.08);
        game.stats?.damage?.(dmg, 'a fall');
      }
      p.y = g; player.velocity.y = Math.max(0, player.velocity.y); player.onGround = true;
    } else if (!player.isSwimming && p.y - g < 0.3 && player.velocity.y <= 0) {
      p.y = g; player.velocity.y = 0; player.onGround = true; // stick to ground going downhill
    } else player.onGround = false;

    const moved = Math.hypot(p.x - ox, p.z - oz);
    player.distanceWalkedM += moved;

    // Exertion and noise
    const hspeed = Math.hypot(player.velocity.x, player.velocity.z);
    player.exertion01 = player.isSwimming ? (moving ? 1 : 0.5) : player.isSprinting ? 1 : moving ? (player.isCrouching ? 0.2 : 0.35) : 0.05;
    const baseNoise = player.isCrouching ? 6 : player.isSprinting ? 55 : moving ? 22 : 4;
    player.noiseRadiusM = baseNoise * (player.waterDepthM > 0.1 ? 1.5 : 1) * (game.weather?.isRaining ? 0.6 : 1);

    // Camera
    const targetEye = player.isCrouching ? CROUCH_EYE : STAND_EYE;
    player.eyeHeight += (targetEye - player.eyeHeight) * Math.min(1, 10 * dt);
    player.headBob += hspeed * dt * (player.isSprinting ? 1.35 : 1.9);
    const bob = player.onGround ? Math.sin(player.headBob * 2) * 0.035 * Math.min(1, hspeed / 2) : 0;
    let eyeY = p.y + player.eyeHeight + bob;
    if (player.sleeping) eyeY = p.y + 0.35;
    if (!player.alive) eyeY = p.y + 0.25;
    camera.position.set(p.x, eyeY, p.z);
    camera.rotation.set(player.pitch, player.yaw, player.alive ? 0 : 0.6, 'YXZ');
  };
  return player;
}
