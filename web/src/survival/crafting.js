// Recipes. Tools (needs) are not consumed.
export function createCrafting(game) {
  const recipes = [
    { id: 'campfire_kit', name: 'Campfire', out: 'campfire_kit', n: 1, needs: [], inputs: { stick: 5, tinder: 2 },
      desc: 'Deadfall laid over dry tinder. Place with F, light with flint and steel.' },
    { id: 'bandage', name: 'Bark-fibre bandage', out: 'bandage', n: 1, needs: ['knife'], inputs: { cedar_bark: 2 },
      desc: 'Soft inner cedar bark, shredded and folded. Stops bleeding.' },
    { id: 'lean_to_kit', name: 'Lean-to shelter', out: 'lean_to_kit', n: 1, needs: ['knife'], inputs: { stick: 8, cedar_bark: 4 },
      desc: 'Poles on a ridge, thatched with bark. Keeps off rain and wind. Pitch with F.' },
  ];
  const crafting = {
    recipes,
    get: (id) => recipes.find((r) => r.id === id),
    missing(id) {
      const r = crafting.get(id); if (!r) return ['unknown recipe'];
      const m = [];
      for (const t of r.needs) if (!game.inventory.has(t)) m.push(game.items.get(t).name);
      for (const k in r.inputs) { const have = game.inventory.count(k); if (have < r.inputs[k]) m.push(`${r.inputs[k] - have} more ${game.items.get(k).name.toLowerCase()}`); }
      return m;
    },
    canCraft: (id) => crafting.missing(id).length === 0,
    craft(id) {
      const r = crafting.get(id);
      if (!r || !crafting.canCraft(id)) { game.ui?.toast?.(`Missing: ${crafting.missing(id).join(', ')}`); return false; }
      for (const k in r.inputs) game.inventory.remove(k, r.inputs[k]);
      if (game.inventory.add(r.out, r.n) < r.n) { for (const k in r.inputs) game.inventory.add(k, r.inputs[k]); game.ui?.toast?.('Too heavy to carry.'); return false; }
      game.ui?.toast?.(`Made: ${r.name}.`, 2.5);
      game.audio?.burst?.({ duration: 0.3, gain: 0.25, freq: 600 });
      game.events.emit('crafted', { id });
      return true;
    },
  };
  return crafting;
}
