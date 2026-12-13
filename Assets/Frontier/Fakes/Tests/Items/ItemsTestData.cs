using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    /// <summary>A small catalog of frontier items and recipes shared by the Items fake tests.</summary>
    internal sealed class ItemsTestData
    {
        public readonly List<Object> Created = new List<Object>();
        public readonly DefinitionCatalog Catalog = new DefinitionCatalog();

        public ItemDefinition Salt, Knife, Rifle, Coat, Hide, Rope, Rotten, Jerky, Stone;
        public PerishableItemDefinition Venison;
        public RecipeDefinition JerkyRecipe, RopeRecipe;

        public ItemsTestData()
        {
            Salt = Item("item.salt", 0.1f, 50, ItemTags.Material, ItemTags.TradeGood);
            Knife = Item("item.knife", 0.3f, 1, ItemTags.Tool, ItemTags.EdgeTool, ItemTags.EquipTag(EquipSlot.Hand));
            Rifle = Item("item.rifle", 4.5f, 1, ItemTags.Firearm, ItemTags.EquipTag(EquipSlot.PrimaryWeapon), ItemTags.EquipTag(EquipSlot.Hand));
            Coat = Item("item.wool_coat", 2f, 1, ItemTags.Clothing, ItemTags.EquipTag(EquipSlot.TorsoOuter));
            Hide = Item("item.deer_hide", 3f, 5, ItemTags.Hide);
            Rope = Item("item.rope", 0.5f, 5, ItemTags.Material);
            Rotten = Item("item.meat_rotten", 0.5f, 20);
            Jerky = Item("item.jerky", 0.1f, 20, ItemTags.Food);
            Stone = Item("item.stone", 10f, 1);

            Venison = ScriptableObject.CreateInstance<PerishableItemDefinition>();
            Venison.SetIdForAuthoring("item.venison");
            Venison.SetStatsForAuthoring(0.5f, 10, ItemTags.Food, ItemTags.Meat);
            Venison.SetSpoilageForAuthoring(48f, 2f, 0.05f, Rotten);
            Add(Venison);

            JerkyRecipe = Recipe("recipe.jerky",
                new[] { new ItemAmount(Venison, 2), new ItemAmount(Salt, 1) },
                new[] { new ItemAmount(Jerky, 3) }, 3600f, "smoking_rack", ItemTags.EdgeTool);
            RopeRecipe = Recipe("recipe.rope",
                new[] { new ItemAmount(Hide, 1) },
                new[] { new ItemAmount(Rope, 2) }, 600f, "", ItemTags.EdgeTool);
        }

        public FakeInventory Inventory(int slots = 10, float maxKg = float.PositiveInfinity, Frontier.Core.IEventBus bus = null) =>
            new FakeInventory("test", Catalog, slots, maxKg, bus);

        public void Destroy()
        {
            foreach (var o in Created) Object.DestroyImmediate(o);
        }

        private ItemDefinition Item(string id, float kg, int stack, params string[] tags)
        {
            var d = ScriptableObject.CreateInstance<ItemDefinition>();
            d.SetIdForAuthoring(id);
            d.SetStatsForAuthoring(kg, stack, tags);
            Add(d);
            return d;
        }

        private RecipeDefinition Recipe(string id, ItemAmount[] inputs, ItemAmount[] outputs, float seconds, string station,
            params string[] tools)
        {
            var r = ScriptableObject.CreateInstance<RecipeDefinition>();
            r.SetIdForAuthoring(id);
            r.SetForAuthoring(inputs, outputs, seconds, station, tools);
            Add(r);
            return r;
        }

        private void Add(Definition d)
        {
            Created.Add(d);
            if (!Catalog.TryAdd(d, out var error)) throw new System.InvalidOperationException(error);
        }
    }

    /// <summary>Records published events of the types the tests care about.</summary>
    internal sealed class EventLog
    {
        public readonly Frontier.Core.EventBus Bus = new Frontier.Core.EventBus(e => throw e);
        public readonly List<ItemAdded> Added = new List<ItemAdded>();
        public readonly List<ItemRemoved> Removed = new List<ItemRemoved>();
        public readonly List<ItemCrafted> Crafted = new List<ItemCrafted>();
        public readonly List<ItemSpoiled> Spoiled = new List<ItemSpoiled>();
        public readonly List<RecipeLearned> Learned = new List<RecipeLearned>();
        public readonly List<ItemEquipped> Equipped = new List<ItemEquipped>();
        public readonly List<ItemUnequipped> Unequipped = new List<ItemUnequipped>();
        public readonly List<ItemBroken> Broken = new List<ItemBroken>();

        public EventLog()
        {
            Bus.Subscribe<ItemAdded>(Added.Add);
            Bus.Subscribe<ItemRemoved>(Removed.Add);
            Bus.Subscribe<ItemCrafted>(Crafted.Add);
            Bus.Subscribe<ItemSpoiled>(Spoiled.Add);
            Bus.Subscribe<RecipeLearned>(Learned.Add);
            Bus.Subscribe<ItemEquipped>(Equipped.Add);
            Bus.Subscribe<ItemUnequipped>(Unequipped.Add);
            Bus.Subscribe<ItemBroken>(Broken.Add);
        }
    }
}
