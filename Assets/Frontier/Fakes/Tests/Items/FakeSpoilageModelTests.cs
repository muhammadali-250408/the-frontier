using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeSpoilageModelTests
    {
        private ItemsTestData _d;
        private readonly FakeSpoilageModel _model = new FakeSpoilageModel();

        [SetUp] public void SetUp() => _d = new ItemsTestData();
        [TearDown] public void TearDown() => _d.Destroy();

        [Test]
        public void RateFollowsShelfLifeAndQ10()
        {
            var p = _d.Venison.Spoilage; // 48 h, Q10 2
            Assert.That(_model.FreshnessLossPerHour(p, new SpoilageConditions(20f)), Is.EqualTo(1f / 48f).Within(1e-6f));
            Assert.That(_model.FreshnessLossPerHour(p, new SpoilageConditions(30f)), Is.EqualTo(2f / 48f).Within(1e-6f));
            Assert.That(_model.FreshnessLossPerHour(p, new SpoilageConditions(10f)), Is.EqualTo(0.5f / 48f).Within(1e-6f));
        }

        [Test]
        public void FrozenAndStoredSlowSpoilage()
        {
            var p = _d.Venison.Spoilage;
            float atZero = (1f / 48f) * Mathf.Pow(2f, -2f) * 0.05f;
            Assert.That(_model.FreshnessLossPerHour(p, new SpoilageConditions(0f)), Is.EqualTo(atZero).Within(1e-7f));
            Assert.That(_model.FreshnessLossPerHour(p, new SpoilageConditions(20f, 0.5f, 0.5f)), Is.EqualTo(0.5f / 48f).Within(1e-6f));
        }

        [Test]
        public void NonPerishableNeverSpoils()
        {
            Assert.That(_model.FreshnessLossPerHour(SpoilageProfile.NonPerishable, new SpoilageConditions(40f)), Is.EqualTo(0f));
        }

        [Test]
        public void ApplyAgesPerishablesOnly()
        {
            var inv = _d.Inventory();
            inv.TryAdd(_d.Venison.Stack(2), out _);
            inv.TryAdd(_d.Salt.Stack(2), out _);
            _model.Apply(inv, _d.Catalog, 24f, new SpoilageConditions(20f));
            Assert.That(inv.GetSlot(0).Freshness01, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(inv.GetSlot(1).Freshness01, Is.EqualTo(1f));
        }

        [Test]
        public void ApplyTurnsSpoiledMeatRottenAndPublishes()
        {
            var log = new EventLog();
            var inv = _d.Inventory(bus: log.Bus);
            inv.TryAdd(_d.Venison.Stack(3), out _);
            _model.Apply(inv, _d.Catalog, 48f, new SpoilageConditions(20f), log.Bus);
            Assert.That(inv.Count("item.venison"), Is.EqualTo(0));
            Assert.That(inv.Count("item.meat_rotten"), Is.EqualTo(3));
            Assert.That(log.Spoiled.Count, Is.EqualTo(1));
            Assert.That(log.Spoiled[0].SpoiledIntoItemId, Is.EqualTo("item.meat_rotten"));
            Assert.That(log.Spoiled[0].Count, Is.EqualTo(3));
        }

        [Test]
        public void ContainerMultiplierApplies()
        {
            var cellar = new FakeContainer("cellar", _d.Catalog, Vector3.zero, ContainerKind.Cellar, spoilageRateMultiplier: 0.5f);
            cellar.TryAdd(_d.Venison.Stack(1), out _);
            _model.Apply(cellar, _d.Catalog, 24f, new SpoilageConditions(20f));
            Assert.That(cellar.GetSlot(0).Freshness01, Is.EqualTo(0.75f).Within(1e-5f));
        }
    }
}
