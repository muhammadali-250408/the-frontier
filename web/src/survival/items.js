// Item registry. Every item has a stable id; other modules (rifle, wildlife) read these ids.
export function createItems() {
  const defs = new Map();
  const items = {
    define(def) {
      const d = { weightKg: 0.1, icon: '•', stack: 99, ...def };
      d.name ??= d.id;
      defs.set(d.id, d);
      return d;
    },
    get(id) { return defs.get(id) || { id, name: id, weightKg: 0.1, icon: '•' }; },
    has(id) { return defs.has(id); },
    all() { return [...defs.values()]; },
  };
  const D = (o) => items.define(o);
  // Kit
  D({ id: 'knife', name: 'Sheath knife', weightKg: 0.3, icon: '†', tool: true, desc: 'For butchering, bark and cordage.' });
  D({ id: 'flint_steel', name: 'Flint and steel', weightKg: 0.15, icon: '✦', tool: true, desc: 'Strikes sparks into dry tinder.' });
  D({ id: 'tin_cup', name: 'Tin cup', weightKg: 0.2, icon: '◡', tool: true, desc: 'Boil water at a fire to make it safe.' });
  D({ id: 'wool_blanket', name: 'Wool blanket', weightKg: 2.0, icon: '▤', tool: true, desc: 'Keeps you warmer when sleeping.' });
  D({ id: 'canteen', name: 'Canteen (1 L)', weightKg: 0.4, icon: '⚱', tool: true, stack: 1, desc: 'Fill at the river. Boil to make it safe.' });
  // Rifle ammunition (read by weapons/rifle.js by these exact ids)
  D({ id: 'lead_ball', name: 'Lead ball (.54)', weightKg: 0.03, icon: '●', stack: 200 });
  D({ id: 'powder_shot', name: 'Powder charge', weightKg: 0.007, icon: '⁂', stack: 200, desc: 'Measured charges of black powder in the horn. Keep it dry.' });
  D({ id: 'percussion_cap', name: 'Percussion cap', weightKg: 0.001, icon: '◦', stack: 500 });
  // Food
  D({ id: 'hardtack', name: 'Hardtack', weightKg: 0.1, icon: '▦', food: { kcal: 420, cooked: true } });
  D({ id: 'raw_venison', name: 'Raw venison', weightKg: 0.5, icon: '◖', food: { kcal: 450, cooked: false, spoilsHours: 48, sickChance: 0.12 } });
  D({ id: 'cooked_venison', name: 'Cooked venison', weightKg: 0.4, icon: '◗', food: { kcal: 650, cooked: true, spoilsHours: 96 } });
  D({ id: 'raw_hare', name: 'Raw hare', weightKg: 0.6, icon: '◖', food: { kcal: 300, cooked: false, spoilsHours: 36, sickChance: 0.15 } });
  D({ id: 'cooked_hare', name: 'Cooked hare', weightKg: 0.5, icon: '◗', food: { kcal: 420, cooked: true, spoilsHours: 72 } });
  D({ id: 'berries', name: 'Berries (handful)', weightKg: 0.1, icon: '❀', food: { kcal: 45, cooked: true, water01: 0.02 }, desc: 'Salal, huckleberry and salmonberry.' });
  D({ id: 'camas_bulb', name: 'Camas bulb (raw)', weightKg: 0.08, icon: '◍', food: { kcal: 30, cooked: false, sickChance: 0.3 }, desc: 'Must be baked at a fire to be digestible.' });
  D({ id: 'baked_camas', name: 'Baked camas', weightKg: 0.07, icon: '◉', food: { kcal: 140, cooked: true } });
  // Hides
  D({ id: 'deer_hide', name: 'Deer hide', weightKg: 3.0, icon: '▰' });
  D({ id: 'hare_pelt', name: 'Hare pelt', weightKg: 0.2, icon: '▱' });
  // Gathered
  D({ id: 'stick', name: 'Deadfall branch', weightKg: 0.6, icon: '╱' });
  D({ id: 'tinder', name: 'Dry tinder', weightKg: 0.05, icon: '≋' });
  D({ id: 'stone', name: 'Stone', weightKg: 1.0, icon: '⬢' });
  D({ id: 'cedar_bark', name: 'Cedar bark strips', weightKg: 0.2, icon: '≡', desc: 'Fibrous inner bark: cordage, bandages, roofing.' });
  // Crafted
  D({ id: 'bandage', name: 'Bark-fibre bandage', weightKg: 0.05, icon: '✚', desc: 'Stops bleeding.' });
  D({ id: 'campfire_kit', name: 'Campfire (unbuilt)', weightKg: 3.2, icon: '♨', desc: 'Press F to lay it on the ground.' });
  D({ id: 'lean_to_kit', name: 'Lean-to (unbuilt)', weightKg: 5.6, icon: '⌂', desc: 'Press F to pitch it. Keeps off rain and wind.' });
  return items;
}
