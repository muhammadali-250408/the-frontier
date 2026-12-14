// STUB: replaced by the world agent. Flat ground with a river strip along z = 0.
export async function createWorld(game) {
  const { THREE, scene } = game;
  const size = 1024;
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(size, size).rotateX(-Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0x4a6b35 }));
  mesh.receiveShadow = true; scene.add(mesh);
  const up = new THREE.Vector3(0, 1, 0);
  return {
    size, spawnPoint: new THREE.Vector3(0, 0, 20), spawnYaw: 0,
    heightAt: () => 0, normalAt: () => up,
    waterSurfaceAt: (x, z) => Math.abs(z) < 6 ? 0.5 : null,
    waterDepthAt: (x, z) => Math.abs(z) < 6 ? 0.5 : 0,
    collidersNear: () => [],
    randomLandPoint: (rng) => new THREE.Vector3((rng() - 0.5) * 400, 0, 20 + rng() * 200),
    biomeAt: (x, z) => Math.abs(z) < 6 ? 'river' : 'meadow',
    update() {},
  };
}
