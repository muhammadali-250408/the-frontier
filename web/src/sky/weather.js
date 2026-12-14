// STUB: replaced by the sky/weather agent.
export async function createWeather(game) {
  const { THREE } = game;
  return { airTemperatureC: 11, windSpeedMs: 3, windDirRad: 0, windVec: new THREE.Vector3(1, 0, 0), cloudCover01: 0.3,
    precipitation01: 0, fog01: 0.1, humidity01: 0.7, preset: 'clear', isRaining: false, update() {} };
}
