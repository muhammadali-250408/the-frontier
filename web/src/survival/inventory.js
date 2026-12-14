// Inventory: counts by item id, weight limit. Emits 'inventoryChanged'.
export const MAX_CARRY_KG = 32;
export function createInventory(game) {
  const counts = new Map();
  const emit = () => game.events.emit('inventoryChanged', {});
  const inv = {
    maxCarryKg: MAX_CARRY_KG,
    add(id, n = 1) {
      const def = game.items.get(id);
      const free = MAX_CARRY_KG - inv.totalWeightKg();
      let can = def.weightKg > 0 ? Math.min(n, Math.floor(free / def.weightKg + 1e-6)) : n;
      can = Math.max(0, Math.min(can, (def.stack ?? 999) - inv.count(id)));
      if (can > 0) { counts.set(id, inv.count(id) + can); emit(); }
      return can;
    },
    remove(id, n = 1) {
      const c = inv.count(id); if (c < n) return false;
      if (c - n === 0) counts.delete(id); else counts.set(id, c - n);
      emit(); return true;
    },
    count: (id) => counts.get(id) || 0,
    has: (id, n = 1) => (counts.get(id) || 0) >= n,
    list: () => [...counts].map(([id, n]) => ({ id, n, item: game.items.get(id) })),
    totalWeightKg() { let w = 0; for (const [id, n] of counts) w += game.items.get(id).weightKg * n; return w; },
  };
  return inv;
}
