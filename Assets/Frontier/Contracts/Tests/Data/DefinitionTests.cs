using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Contracts.Tests
{
    public class DefinitionTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private ItemDefinition Item(string id, float weight = 1f, int stack = 1, params string[] tags)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.name = id ?? "unnamed";
            item.SetIdForAuthoring(id);
            item.SetStatsForAuthoring(weight, stack, tags);
            _created.Add(item);
            return item;
        }

        private RecipeDefinition Recipe(string id, ItemAmount[] inputs, ItemAmount[] outputs)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeDefinition>();
            recipe.name = id;
            recipe.SetIdForAuthoring(id);
            recipe.SetForAuthoring(inputs, outputs, 10f, "campfire", "edge_tool");
            _created.Add(recipe);
            return recipe;
        }

        [Test]
        public void ValidItem_HasNoErrors()
        {
            var item = Item("item.hardtack", 0.1f, 20, "food");
            CollectionAssert.IsEmpty(item.Validate());
            Assert.AreEqual("item", item.IdPrefix);
            Assert.IsTrue(item.HasTag("food"));
            Assert.IsFalse(item.HasTag("fuel"));
            Assert.AreEqual(new ItemStack("item.hardtack", 3), item.Stack(3));
        }

        [Test]
        public void DisplayName_FallsBackToAssetName()
        {
            var item = Item("item.hardtack");
            Assert.AreEqual("item.hardtack", item.DisplayName);
            item.SetDisplayNameForAuthoring("Hardtack");
            Assert.AreEqual("Hardtack", item.DisplayName);
        }

        [TestCase("hardtack")]
        [TestCase("recipe.hardtack")]
        [TestCase("")]
        public void ItemWithBadId_IsReported(string id)
        {
            Assert.IsNotEmpty(Item(id).Validate());
        }

        [Test]
        public void ItemWithBadStatsOrTags_IsReported()
        {
            Assert.IsNotEmpty(Item("item.a", weight: -1f).Validate());
            Assert.IsNotEmpty(Item("item.b", stack: 0).Validate());
            Assert.IsNotEmpty(Item("item.c", 1f, 1, "Bad Tag").Validate());
            Assert.IsNotEmpty(Item("item.d", 1f, 1, "food", "food").Validate());
        }

        [Test]
        public void Recipe_ConvertsAmountsToStacks()
        {
            var stick = Item("item.stick");
            var flint = Item("item.flint");
            var torch = Item("item.torch");
            var recipe = Recipe("recipe.torch",
                new[] { new ItemAmount(stick, 2), new ItemAmount(flint, 1) },
                new[] { new ItemAmount(torch, 1) });

            CollectionAssert.IsEmpty(recipe.Validate());
            CollectionAssert.AreEqual(
                new[] { new ItemStack("item.stick", 2), new ItemStack("item.flint", 1) },
                recipe.InputStacks());
            CollectionAssert.AreEqual(new[] { new ItemStack("item.torch", 1) }, recipe.OutputStacks());
            Assert.AreEqual("campfire", recipe.RequiredStation);
            CollectionAssert.AreEqual(new[] { "edge_tool" }, recipe.RequiredToolTags);
            Assert.AreEqual(10f, recipe.CraftSeconds);
        }

        [Test]
        public void Recipe_WithoutOutputsOrWithMissingItems_IsReported()
        {
            Assert.IsNotEmpty(Recipe("recipe.nothing", new ItemAmount[0], new ItemAmount[0]).Validate());
            Assert.IsNotEmpty(Recipe("recipe.missing",
                new[] { new ItemAmount(null, 1) },
                new[] { new ItemAmount(Item("item.x"), 1) }).Validate());
            Assert.IsNotEmpty(Recipe("recipe.zero",
                new ItemAmount[0],
                new[] { new ItemAmount(Item("item.y"), 0) }).Validate());
        }

        [Test]
        public void Catalog_LooksUpByIdAndType()
        {
            var hardtack = Item("item.hardtack");
            var recipe = Recipe("recipe.hardtack", new ItemAmount[0], new[] { new ItemAmount(hardtack, 1) });
            var catalog = new DefinitionCatalog(new Definition[] { recipe, hardtack });

            Assert.AreEqual(2, catalog.Count);
            Assert.AreSame(hardtack, catalog.Get<ItemDefinition>("item.hardtack"));
            Assert.AreSame(hardtack, catalog.Get<Definition>("item.hardtack"));
            Assert.IsTrue(catalog.TryGet<RecipeDefinition>("recipe.hardtack", out var r));
            Assert.AreSame(recipe, r);
            Assert.IsFalse(catalog.TryGet<RecipeDefinition>("item.hardtack", out _));
            Assert.IsFalse(catalog.TryGet<ItemDefinition>(null, out _));
            Assert.IsTrue(catalog.Contains("item.hardtack"));
            Assert.Throws<KeyNotFoundException>(() => catalog.Get<ItemDefinition>("item.nope"));
            Assert.Throws<KeyNotFoundException>(() => catalog.Get<RecipeDefinition>("item.hardtack"));
        }

        [Test]
        public void Catalog_All_FiltersByTypeInIdOrder()
        {
            var b = Item("item.b");
            var a = Item("item.a");
            var r = Recipe("recipe.r", new ItemAmount[0], new[] { new ItemAmount(a, 1) });
            var catalog = new DefinitionCatalog(new Definition[] { b, r, a });

            CollectionAssert.AreEqual(new[] { a, b }, catalog.All<ItemDefinition>().ToArray());
            CollectionAssert.AreEqual(new Definition[] { a, b, r }, catalog.All<Definition>().ToArray());
        }

        [Test]
        public void Catalog_RejectsDuplicatesAndInvalidIds()
        {
            var first = Item("item.hardtack");
            var catalog = new DefinitionCatalog();
            Assert.IsTrue(catalog.TryAdd(first, out _));
            Assert.IsTrue(catalog.TryAdd(first, out _), "re-adding the same asset is a no-op");
            Assert.IsFalse(catalog.TryAdd(Item("item.hardtack"), out var dupError));
            StringAssert.Contains("Duplicate", dupError);
            Assert.IsFalse(catalog.TryAdd(Item("recipe.wrong_kind"), out _));
            Assert.IsFalse(catalog.TryAdd(null, out _));
            Assert.AreEqual(1, catalog.Count);

            Assert.Throws<ArgumentException>(() => new DefinitionCatalog(new Definition[] { first, Item("item.hardtack") }));
        }

        [Test]
        public void ValidateAll_ReportsDuplicatesAndPerAssetErrors()
        {
            var errors = DefinitionCatalog.ValidateAll(new Definition[]
            {
                Item("item.a"), Item("item.a"), Item("bad"), null
            });
            Assert.AreEqual(2, errors.Count, string.Join("\n", errors));
        }

        [Test]
        public void Database_BuildsCatalogSortedById()
        {
            var db = ScriptableObject.CreateInstance<DefinitionDatabase>();
            _created.Add(db);
            var b = Item("item.b");
            var a = Item("item.a");
            db.SetDefinitionsForAuthoring(new Definition[] { b, null, a });

            CollectionAssert.AreEqual(new Definition[] { a, b }, db.Definitions.ToArray());
            var catalog = db.BuildCatalog();
            Assert.AreSame(a, catalog.Get<ItemDefinition>("item.a"));
        }
    }
}
