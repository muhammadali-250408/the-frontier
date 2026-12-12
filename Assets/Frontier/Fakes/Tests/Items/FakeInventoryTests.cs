using System.Collections.Generic;
using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeInventoryTests
    {
        private ItemsTestData _d;

        [SetUp] public void SetUp() => _d = new ItemsTestData();
        [TearDown] public void TearDown() => _d.Destroy();

        [Test]
        public void AddStacksUpToMaxStackThenUsesNewSlots()
        {
            var inv = _d.Inventory();
            Assert.That(inv.TryAdd(_d.Salt.Stack(120), out var rest), Is.True);
            Assert.That(rest.IsEmpty, Is.True);
            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(50));
            Assert.That(inv.GetSlot(1).Count, Is.EqualTo(50));
            Assert.That(inv.GetSlot(2).Count, Is.EqualTo(20));
            Assert.That(inv.Count("item.salt"), Is.EqualTo(120));
        }

        [Test]
        public void AddTopsUpExistingStackBeforeEmptySlot()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Salt.Stack(10), out _);
            inv.TryAdd(_d.Knife.Stack(1), out _);
            inv.TryAdd(_d.Salt.Stack(5), out _);
            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(15));
            Assert.That(inv.GetSlot(2).IsEmpty, Is.True);
        }

        [Test]
        public void NonStackingItemsTakeOneSlotEach()
        {
            var inv = _d.Inventory(slots: 2);
            Assert.That(inv.TryAdd(_d.Knife.Stack(3), out var rest), Is.False);
            Assert.That(rest.Count, Is.EqualTo(1));
            Assert.That(inv.Count("item.knife"), Is.EqualTo(2));
        }

        [Test]
        public void WeightLimitIsHard()
        {
            var inv = _d.Inventory(maxKg: 1f);
            Assert.That(inv.TryAdd(_d.Salt.Stack(15), out var rest), Is.False);
            Assert.That(inv.Count("item.salt"), Is.EqualTo(10));
            Assert.That(rest.Count, Is.EqualTo(5));
            Assert.That(inv.TotalWeightKg, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(inv.HowManyCanAdd("item.salt"), Is.EqualTo(0));
        }

        [Test]
        public void UnknownItemIsRejected()
        {
            var inv = _d.Inventory();
            Assert.That(inv.TryAdd(new ItemStack("item.unobtainium", 1), out var rest), Is.False);
            Assert.That(rest.Count, Is.EqualTo(1));
            Assert.That(inv.HowManyCanAdd("item.unobtainium"), Is.EqualTo(0));
        }

        [Test]
        public void TotalWeightSumsCountTimesUnitWeight()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Salt.Stack(10), out _);  // 1.0
            inv.TryAdd(_d.Rifle.Stack(1), out _);  // 4.5
            Assert.That(inv.TotalWeightKg, Is.EqualTo(5.5f).Within(1e-4f));
        }

        [Test]
        public void RemoveIsAllOrNothing()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Salt.Stack(5), out _);
            Assert.That(inv.TryRemove("item.salt", 6), Is.False);
            Assert.That(inv.Count("item.salt"), Is.EqualTo(5));
            Assert.That(inv.TryRemove("item.salt", 5), Is.True);
            Assert.That(inv.Count("item.salt"), Is.EqualTo(0));
            Assert.That(inv.GetSlot(0).IsEmpty, Is.True);
        }

        [Test]
        public void RemoveTakesLeastFreshFirst()
        {
            var inv = _d.Inventory();
            inv.TryAdd(new InventorySlot(_d.Venison.Stack(10), 1f, 0.9f), out _); // fills slot 0 (MaxStack 10)
            inv.TryAdd(new InventorySlot(_d.Venison.Stack(2), 1f, 0.3f), out _);  // slot 1
            var taken = new List<InventorySlot>();
            Assert.That(inv.TryTakeItem("item.venison", 3, taken), Is.True);
            Assert.That(taken.Count, Is.EqualTo(2));
            Assert.That(taken[0].Freshness01, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(taken[0].Count, Is.EqualTo(2));
            Assert.That(taken[1].Count, Is.EqualTo(1));
            Assert.That(inv.GetSlot(1).IsEmpty, Is.True);
            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(9));
        }

        [Test]
        public void AddingStateMergesFreshnessByWeightedAverage()
        {
            var inv = _d.Inventory();
            inv.TryAdd(new InventorySlot(_d.Venison.Stack(1), 1f, 1f), out _);
            inv.TryAdd(new InventorySlot(_d.Venison.Stack(1), 1f, 0.5f), out _);
            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(2));
            Assert.That(inv.GetSlot(0).Freshness01, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void TakeFromSlotKeepsState()
        {
            var inv = _d.Inventory();
            inv.TryAdd(new InventorySlot(_d.Knife.Stack(1), 0.4f, 1f), out _);
            Assert.That(inv.TryTakeFromSlot(0, 5, out var taken), Is.True);
            Assert.That(taken.Count, Is.EqualTo(1));
            Assert.That(taken.Condition01, Is.EqualTo(0.4f));
            Assert.That(inv.TryTakeFromSlot(0, 1, out _), Is.False);
        }

        [Test]
        public void TagQueries()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Salt.Stack(3), out _);
            inv.TryAdd(_d.Knife.Stack(1), out _);
            Assert.That(inv.FindFirstWithTag(ItemTags.EdgeTool), Is.EqualTo(1));
            Assert.That(inv.FindFirstWithTag(ItemTags.Firearm), Is.EqualTo(-1));
            Assert.That(inv.CountWithTag(ItemTags.TradeGood), Is.EqualTo(3));
        }

        [Test]
        public void SetSlotStateClampsAndIgnoresEmptySlots()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Knife.Stack(1), out _);
            Assert.That(inv.SetSlotState(0, -1f, 2f), Is.True);
            Assert.That(inv.GetSlot(0).Condition01, Is.EqualTo(0f));
            Assert.That(inv.GetSlot(0).Freshness01, Is.EqualTo(1f));
            Assert.That(inv.SetSlotState(5, 1f, 1f), Is.False);
        }

        [Test]
        public void PublishesOneEventPerCallAndItem()
        {
            var log = new EventLog();
            var inv = _d.Inventory(bus: log.Bus);
            inv.TryAdd(_d.Salt.Stack(120), out _);
            inv.TryRemove("item.salt", 60);
            Assert.That(log.Added.Count, Is.EqualTo(1));
            Assert.That(log.Added[0].Count, Is.EqualTo(120));
            Assert.That(log.Added[0].InventoryId, Is.EqualTo("test"));
            Assert.That(log.Removed.Count, Is.EqualTo(1));
            Assert.That(log.Removed[0].Count, Is.EqualTo(60));
        }

        [Test]
        public void FailedRemoveAndFullAddPublishNothing()
        {
            var log = new EventLog();
            var inv = _d.Inventory(slots: 1, bus: log.Bus);
            inv.TryAdd(_d.Stone.Stack(1), out _);
            log.Added.Clear();
            inv.TryAdd(_d.Salt.Stack(1), out _);
            inv.TryRemove("item.salt", 1);
            Assert.That(log.Added, Is.Empty);
            Assert.That(log.Removed, Is.Empty);
        }
    }

    public class FakeInventoryServiceTests
    {
        private ItemsTestData _d;

        [SetUp] public void SetUp() => _d = new ItemsTestData();
        [TearDown] public void TearDown() => _d.Destroy();

        [Test]
        public void HasARegisteredPlayerInventory()
        {
            var svc = new FakeInventoryService(_d.Catalog);
            Assert.That(svc.Player, Is.Not.Null);
            Assert.That(svc.TryGet("player", out var p), Is.True);
            Assert.That(p, Is.SameAs(svc.Player));
            Assert.That(svc.Unregister("player"), Is.False);
        }

        [Test]
        public void RegisterRejectsDuplicateIds()
        {
            var svc = new FakeInventoryService(_d.Catalog);
            var a = new FakeInventory("crate", _d.Catalog);
            Assert.That(svc.Register(a), Is.True);
            Assert.That(svc.Register(a), Is.True);
            Assert.That(svc.Register(new FakeInventory("crate", _d.Catalog)), Is.False);
            Assert.That(svc.Unregister("crate"), Is.True);
            Assert.That(svc.TryGet("crate", out _), Is.False);
        }

        [Test]
        public void FindsContainersNearestFirst()
        {
            var svc = new FakeInventoryService(_d.Catalog);
            svc.Register(new FakeContainer("far", _d.Catalog, new Vector3(8, 0, 0)));
            svc.Register(new FakeContainer("near", _d.Catalog, new Vector3(2, 0, 0)));
            svc.Register(new FakeContainer("out", _d.Catalog, new Vector3(50, 0, 0)));
            var found = new List<IContainer>();
            svc.FindContainersNear(Vector3.zero, 10f, found);
            Assert.That(found.Count, Is.EqualTo(2));
            Assert.That(found[0].InventoryId, Is.EqualTo("near"));
            Assert.That(found[1].InventoryId, Is.EqualTo("far"));
        }

        [Test]
        public void TransferKeepsStateAndLeavesWhatDoesNotFit()
        {
            var svc = new FakeInventoryService(_d.Catalog);
            var crate = new FakeContainer("crate", _d.Catalog, Vector3.zero, maxWeightKg: 1f);
            svc.Player.TryAdd(new InventorySlot(_d.Venison.Stack(4), 1f, 0.6f), out _);
            int moved = svc.Transfer(svc.Player, 0, 4, crate);
            Assert.That(moved, Is.EqualTo(2)); // 2 x 0.5 kg fills the 1 kg crate
            Assert.That(crate.GetSlot(0).Freshness01, Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(svc.Player.Count("item.venison"), Is.EqualTo(2));
        }
    }
}
