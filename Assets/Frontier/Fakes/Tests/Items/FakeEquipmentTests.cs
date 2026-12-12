using Frontier.Contracts;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeEquipmentTests
    {
        private ItemsTestData _d;

        [SetUp] public void SetUp() => _d = new ItemsTestData();
        [TearDown] public void TearDown() => _d.Destroy();

        [Test]
        public void EquipMovesItemOutOfInventoryAndCountsWeight()
        {
            var log = new EventLog();
            var eq = new FakeEquipment(_d.Catalog, log.Bus);
            var inv = _d.Inventory();
            inv.TryAdd(_d.Coat.Stack(1), out _);
            Assert.That(eq.TryEquip(inv, 0, EquipSlot.TorsoOuter), Is.True);
            Assert.That(inv.Count("item.wool_coat"), Is.EqualTo(0));
            Assert.That(eq.Get(EquipSlot.TorsoOuter).ItemId, Is.EqualTo("item.wool_coat"));
            Assert.That(eq.TotalWeightKg, Is.EqualTo(2f));
            Assert.That(log.Equipped.Count, Is.EqualTo(1));
        }

        [Test]
        public void RefusesItemsWithoutTheSlotTag()
        {
            var eq = new FakeEquipment(_d.Catalog);
            var inv = _d.Inventory();
            inv.TryAdd(_d.Salt.Stack(1), out _);
            Assert.That(eq.CanEquip("item.salt", EquipSlot.Head), Is.False);
            Assert.That(eq.TryEquip(inv, 0, EquipSlot.Head), Is.False);
            Assert.That(inv.Count("item.salt"), Is.EqualTo(1));
        }

        [Test]
        public void EquippingOverAnItemSwapsItBack()
        {
            var eq = new FakeEquipment(_d.Catalog);
            var inv = _d.Inventory();
            inv.TryAdd(_d.Knife.Stack(1), out _);
            inv.TryAdd(_d.Rifle.Stack(1), out _);
            eq.TryEquip(inv, 0, EquipSlot.Hand);
            Assert.That(eq.TryEquip(inv, 1, EquipSlot.Hand), Is.True);
            Assert.That(eq.Get(EquipSlot.Hand).ItemId, Is.EqualTo("item.rifle"));
            Assert.That(inv.Count("item.knife"), Is.EqualTo(1));
        }

        [Test]
        public void UnequipNeedsRoom()
        {
            var eq = new FakeEquipment(_d.Catalog);
            var inv = _d.Inventory(slots: 1);
            inv.TryAdd(_d.Coat.Stack(1), out _);
            eq.TryEquip(inv, 0, EquipSlot.TorsoOuter);
            inv.TryAdd(_d.Stone.Stack(1), out _);
            Assert.That(eq.TryUnequip(EquipSlot.TorsoOuter, inv), Is.False);
            Assert.That(eq.IsOccupied(EquipSlot.TorsoOuter), Is.True);
            inv.TryRemove("item.stone", 1);
            Assert.That(eq.TryUnequip(EquipSlot.TorsoOuter, inv), Is.True);
            Assert.That(inv.Count("item.wool_coat"), Is.EqualTo(1));
        }

        [Test]
        public void ConditionReachingZeroPublishesBroken()
        {
            var log = new EventLog();
            var eq = new FakeEquipment(_d.Catalog, log.Bus);
            var inv = _d.Inventory();
            inv.TryAdd(_d.Knife.Stack(1), out _);
            eq.TryEquip(inv, 0, EquipSlot.Hand);
            eq.SetCondition(EquipSlot.Hand, 0.5f);
            Assert.That(log.Broken, Is.Empty);
            eq.SetCondition(EquipSlot.Hand, 0f);
            eq.SetCondition(EquipSlot.Hand, 0f);
            Assert.That(log.Broken.Count, Is.EqualTo(1));
        }
    }
}
