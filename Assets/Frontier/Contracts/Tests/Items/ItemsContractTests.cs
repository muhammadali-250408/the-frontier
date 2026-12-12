using System;
using System.Linq;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class InventorySlotTests
    {
        [Test]
        public void MergeAddsCountsAndWeightsFreshness()
        {
            var a = new InventorySlot(new ItemStack("item.venison", 3), 1f, 1f);
            var b = new InventorySlot(new ItemStack("item.venison", 1), 1f, 0.2f);
            var m = InventorySlot.Merge(a, b);
            Assert.That(m.Count, Is.EqualTo(4));
            Assert.That(m.Freshness01, Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void MergeKeepsLowerCondition()
        {
            var a = new InventorySlot(new ItemStack("item.rope", 1), 0.9f, 1f);
            var b = new InventorySlot(new ItemStack("item.rope", 1), 0.4f, 1f);
            Assert.That(InventorySlot.Merge(a, b).Condition01, Is.EqualTo(0.4f));
        }

        [Test]
        public void MergeWithEmptyReturnsOther()
        {
            var a = InventorySlot.New(new ItemStack("item.salt", 2));
            Assert.That(InventorySlot.Merge(InventorySlot.Empty, a), Is.EqualTo(a));
            Assert.That(InventorySlot.Merge(a, InventorySlot.Empty), Is.EqualTo(a));
        }

        [Test]
        public void MergeDifferentItemsThrows()
        {
            var a = InventorySlot.New(new ItemStack("item.salt", 2));
            var b = InventorySlot.New(new ItemStack("item.sugar", 2));
            Assert.Throws<ArgumentException>(() => InventorySlot.Merge(a, b));
        }

        [Test]
        public void ConstructorClampsState()
        {
            var s = new InventorySlot(new ItemStack("item.salt", 1), 2f, -1f);
            Assert.That(s.Condition01, Is.EqualTo(1f));
            Assert.That(s.Freshness01, Is.EqualTo(0f));
        }

        [Test]
        public void NewSlotIsFullConditionAndFresh()
        {
            var s = InventorySlot.New(new ItemStack("item.salt", 1));
            Assert.That(s.Condition01, Is.EqualTo(1f));
            Assert.That(s.Freshness01, Is.EqualTo(1f));
            Assert.That(InventorySlot.Empty.IsEmpty, Is.True);
        }
    }

    public class FreshnessTests
    {
        [TestCase(1f, FreshnessBand.Fresh)]
        [TestCase(0.35f, FreshnessBand.Fresh)]
        [TestCase(0.34f, FreshnessBand.Stale)]
        [TestCase(0.01f, FreshnessBand.Stale)]
        [TestCase(0f, FreshnessBand.Spoiled)]
        [TestCase(-0.5f, FreshnessBand.Spoiled)]
        public void Bands(float freshness, FreshnessBand expected)
        {
            Assert.That(Freshness.BandOf(freshness), Is.EqualTo(expected));
        }

        [Test]
        public void DefaultProfileIsNotPerishable()
        {
            Assert.That(SpoilageProfile.NonPerishable.IsPerishable, Is.False);
        }
    }

    public class ItemTagsTests
    {
        [Test]
        public void EveryEquipSlotHasAValidTag()
        {
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
            {
                var tag = ItemTags.EquipTag(slot);
                Assert.That(DefinitionIds.IsValidSegment(tag), Is.True, $"{slot} -> {tag}");
            }
        }

        [Test]
        public void EquipTagsAreDistinct()
        {
            var tags = Enum.GetValues(typeof(EquipSlot)).Cast<EquipSlot>().Select(ItemTags.EquipTag).ToList();
            Assert.That(tags.Distinct().Count(), Is.EqualTo(tags.Count));
        }

        [Test]
        public void WellKnownTagsAreValidSegments()
        {
            foreach (var f in typeof(ItemTags).GetFields().Where(f => f.IsLiteral))
                Assert.That(DefinitionIds.IsValidSegment((string)f.GetValue(null)), Is.True, f.Name);
        }
    }

    public class PerishableItemDefinitionTests
    {
        private PerishableItemDefinition _meat;
        private ItemDefinition _rotten;

        [SetUp]
        public void SetUp()
        {
            _rotten = ScriptableObject.CreateInstance<ItemDefinition>();
            _rotten.SetIdForAuthoring("item.meat_rotten");
            _meat = ScriptableObject.CreateInstance<PerishableItemDefinition>();
            _meat.SetIdForAuthoring("item.venison");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_meat);
            UnityEngine.Object.DestroyImmediate(_rotten);
        }

        [Test]
        public void ProfileReflectsAuthoredValues()
        {
            _meat.SetSpoilageForAuthoring(48f, 2.5f, 0.1f, _rotten);
            var p = _meat.Spoilage;
            Assert.That(p.ShelfLifeHoursAt20C, Is.EqualTo(48f));
            Assert.That(p.Q10, Is.EqualTo(2.5f));
            Assert.That(p.FrozenRateMultiplier, Is.EqualTo(0.1f));
            Assert.That(p.SpoilsIntoItemId, Is.EqualTo("item.meat_rotten"));
            Assert.That(p.IsPerishable, Is.True);
            Assert.That(_meat.Validate(), Is.Empty);
        }

        [Test]
        public void NoSpoilsIntoMeansEmptyId()
        {
            _meat.SetSpoilageForAuthoring(48f);
            Assert.That(_meat.Spoilage.SpoilsIntoItemId, Is.Empty);
        }

        [Test]
        public void ValidateRejectsBadValues()
        {
            _meat.SetSpoilageForAuthoring(0f, 0.5f, 2f, _meat);
            var errors = _meat.Validate();
            Assert.That(errors.Count, Is.EqualTo(4), string.Join("\n", errors));
        }

        [Test]
        public void IsAnItemDefinitionWithTheItemPrefix()
        {
            Assert.That(_meat.IdPrefix, Is.EqualTo(ItemDefinition.Prefix));
            Assert.That(_meat, Is.InstanceOf<IPerishableItem>());
        }
    }

    public class ItemsEventsTests
    {
        [Test]
        public void AllItemsEventsAreGameEventStructs()
        {
            var types = new[]
            {
                typeof(ItemAdded), typeof(ItemRemoved), typeof(ItemCrafted), typeof(RecipeLearned), typeof(ItemSpoiled),
                typeof(ItemBroken), typeof(ItemEquipped), typeof(ItemUnequipped), typeof(CampPlaced), typeof(FireLit),
                typeof(FireExtinguished),
            };
            foreach (var t in types)
            {
                Assert.That(t.IsValueType, Is.True, t.Name);
                Assert.That(typeof(IGameEvent).IsAssignableFrom(t), Is.True, t.Name);
            }
        }
    }

    public class CraftCheckTests
    {
        [Test]
        public void OkCanCraftAndBlockedCannot()
        {
            Assert.That(CraftCheck.Ok.CanCraft, Is.True);
            var b = CraftCheck.Blocked(CraftBlockReason.MissingTool, "edge_tool");
            Assert.That(b.CanCraft, Is.False);
            Assert.That(b.MissingId, Is.EqualTo("edge_tool"));
        }
    }
}
