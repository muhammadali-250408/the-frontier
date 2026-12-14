// STUB: replaced by the sky/weather agent.
export async function createSky(game) {
  const { THREE, scene } = game;
  scene.background = new THREE.Color(0x9cc0e0);
  scene.fog = new THREE.Fog(0x9cc0e0, 50, 900);
  const sunLight = new THREE.DirectionalLight(0xffffff, 2.5); sunLight.position.set(100, 200, 50); scene.add(sunLight);
  const ambient = new THREE.HemisphereLight(0xbfd8ff, 0x405030, 1); scene.add(ambient);
  return { sunDir: sunLight.position.clone().normalize(), daylight01: 1, moonlight01: 0, sunLight, ambient, setShadowCenter() {}, update() {} };
}
