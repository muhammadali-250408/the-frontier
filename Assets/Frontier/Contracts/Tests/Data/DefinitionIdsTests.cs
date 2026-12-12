using NUnit.Framework;

namespace Frontier.Contracts.Tests
{
    public class DefinitionIdsTests
    {
        [TestCase("item.hardtack")]
        [TestCase("recipe.campfire")]
        [TestCase("item.rifle.springfield_1866")]
        [TestCase("species.elk")]
        [TestCase("item.a1")]
        public void ValidIds(string id) => Assert.IsTrue(DefinitionIds.IsValid(id), id);

        [TestCase(null)]
        [TestCase("")]
        [TestCase("hardtack")]
        [TestCase("Item.Hardtack")]
        [TestCase("item..hardtack")]
        [TestCase("item.hardtack.")]
        [TestCase(".item")]
        [TestCase("item.1866_rifle")]
        [TestCase("item.hard tack")]
        [TestCase("item.hard-tack")]
        [TestCase("item._hidden")]
        public void InvalidIds(string id) => Assert.IsFalse(DefinitionIds.IsValid(id), id ?? "null");

        [Test]
        public void TooLong_IsInvalid()
        {
            Assert.IsFalse(DefinitionIds.IsValid("item." + new string('a', DefinitionIds.MaxLength)));
        }

        [Test]
        public void HasPrefix_MatchesWholeFirstSegmentOnly()
        {
            Assert.IsTrue(DefinitionIds.HasPrefix("item.hardtack", "item"));
            Assert.IsFalse(DefinitionIds.HasPrefix("items.hardtack", "item"));
            Assert.IsFalse(DefinitionIds.HasPrefix("recipe.hardtack", "item"));
            Assert.IsFalse(DefinitionIds.HasPrefix("item", "item"));
            Assert.IsFalse(DefinitionIds.HasPrefix("item.hardtack", null));
        }

        [TestCase("item", "Hardtack Biscuit", "item.hardtack_biscuit")]
        [TestCase("item", "Item_Hardtack", "item.hardtack")]
        [TestCase("item", "  Colt -- 1851 Navy ", "item.colt_1851_navy")]
        [TestCase("item", "1866 Rifle", "item.n1866_rifle")]
        [TestCase("recipe", "Recipe_Campfire", "recipe.campfire")]
        public void Suggest_ProducesValidIds(string prefix, string name, string expected)
        {
            var id = DefinitionIds.Suggest(prefix, name);
            Assert.AreEqual(expected, id);
            Assert.IsTrue(DefinitionIds.IsValid(id));
        }

        [Test]
        public void Suggest_ReturnsNullWhenNothingUsable()
        {
            Assert.IsNull(DefinitionIds.Suggest("item", "!!!"));
            Assert.IsNull(DefinitionIds.Suggest("Bad Prefix", "thing"));
        }

        [Test]
        public void Suggest_TruncatesToMaxLength()
        {
            var id = DefinitionIds.Suggest("item", new string('x', 200));
            Assert.LessOrEqual(id.Length, DefinitionIds.MaxLength);
            Assert.IsTrue(DefinitionIds.IsValid(id));
        }
    }

    public class ItemStackTests
    {
        [Test]
        public void EmptyStacks()
        {
            Assert.IsTrue(ItemStack.Empty.IsEmpty);
            Assert.IsTrue(new ItemStack("item.hardtack", 0).IsEmpty);
            Assert.IsTrue(new ItemStack(null, 3).IsEmpty);
            Assert.IsFalse(new ItemStack("item.hardtack", 1).IsEmpty);
        }

        [Test]
        public void Equality_IsByValue()
        {
            Assert.AreEqual(new ItemStack("item.a", 2), new ItemStack("item.a", 2));
            Assert.IsTrue(new ItemStack("item.a", 2) == new ItemStack("item.a", 2));
            Assert.IsTrue(new ItemStack("item.a", 2) != new ItemStack("item.a", 3));
            Assert.AreEqual(new ItemStack("item.a", 2).GetHashCode(), new ItemStack("item.a", 2).GetHashCode());
        }

        [Test]
        public void WithCount_KeepsId()
        {
            var s = new ItemStack("item.a", 2).WithCount(9);
            Assert.AreEqual("item.a", s.ItemId);
            Assert.AreEqual(9, s.Count);
        }
    }
}
