// STUB: replaced by the survival agent. Must set game.items, inventory, stats, crafting, survival (with update).
export async function createSurvival(game) {
  const counts = new Map();
  game.items = { define() {}, get: (id) => ({ id, name: id, weightKg: 0.1 }) };
  game.inventory = {
    add(id, n = 1) { counts.set(id, (counts.get(id) || 0) + n); game.events.emit('inventoryChanged', {}); return n; },
    remove(id, n = 1) { if ((counts.get(id) || 0) < n) return false; counts.set(id, counts.get(id) - n); game.events.emit('inventoryChanged', {}); return true; },
    count: (id) => counts.get(id) || 0, has: (id, n = 1) => (counts.get(id) || 0) >= n, list: () => [...counts].map(([id, n]) => ({ id, n })), totalWeightKg: () => 0,
  };
  game.stats = { calories: 2500, hydration01: 1, bodyTempC: 37, feelsLikeC: 15, wetness01: 0, fatigue01: 0, health01: 1, bleeding01: 0, trends: {},
    eat() {}, drink() {}, damage(a, cause) { this.health01 -= a; if (this.health01 <= 0) game.player.kill(cause); }, heal() {} };
  game.crafting = { recipes: [], canCraft: () => false, craft() {} };
  game.survival = { update() {} };
}
