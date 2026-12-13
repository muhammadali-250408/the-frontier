using System.Collections.Generic;
using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class WeaponAndHarvestContractsTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private WeaponDefinition Hawken()
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            _created.Add(w);
            w.SetIdForAuthoring("weapon.hawken_rifle");
            w.SetForAuthoring("item.hawken_rifle", WeaponClass.MuzzleloadingRifle, IgnitionSystem.PercussionCap,
                DamageType.Ballistic, 70f, 1, 1, 520f, true,
                new ItemStack("item.black_powder", 1), new ItemStack("item.lead_ball_53", 1), new ItemStack("item.percussion_cap", 1));
            w.SetMisfireForAuthoring(0.02f, 0.2f);
            return w;
        }

        [Test]
        public void ValidWeaponHasNoErrors()
        {
            var w = Hawken();
            Assert.That(w.Validate(), Is.Empty);
            Assert.That(w.IdPrefix, Is.EqualTo("weapon"));
            Assert.That(w.IsRanged, Is.True);
            Assert.That(w.AmmunitionPerShot.Count, Is.EqualTo(3));
        }

        [Test]
        public void MisfireChanceBlendsDryAndWet()
        {
            var w = Hawken();
            Assert.That(w.MisfireChance(0f), Is.EqualTo(0.02f).Within(1e-6f));
            Assert.That(w.MisfireChance(1f), Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(w.MisfireChance(5f), Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(w.MisfireChance(0.5f), Is.EqualTo(0.11f).Within(1e-6f));
        }

        [Test]
        public void InvalidWeaponsReportErrors()
        {
            var w = Hawken();
            w.SetIdForAuthoring("item.hawken_rifle");
            Assert.That(w.Validate(), Is.Not.Empty, "wrong id prefix");

            w = Hawken();
            w.SetForAuthoring("hawken", WeaponClass.Animal, IgnitionSystem.PercussionCap, DamageType.Ballistic, 0f, 0, 0, 0f, true);
            w.SetMisfireForAuthoring(0.5f, 0.1f);
            var errors = w.Validate();
            Assert.That(errors.Count, Is.GreaterThanOrEqualTo(7), string.Join("\n", errors));

            w = Hawken();
            w.SetForAuthoring("item.bowie_knife", WeaponClass.Knife, IgnitionSystem.None, DamageType.Slash, 25f, 0, 0, 0f, false);
            Assert.That(w.Validate(), Is.Empty, "a knife needs no ammunition or velocity");
            Assert.That(w.IsRanged, Is.False);
        }

        [Test]
        public void HarvestRequestTagMatching()
        {
            var knife = new HarvestRequest("item.skinning_knife", new[] { ItemTags.Tool, ItemTags.EdgeTool });
            Assert.That(knife.HasTag(ItemTags.EdgeTool), Is.True);
            Assert.That(knife.HasTag(ItemTags.ChoppingTool), Is.False);
            Assert.That(knife.HasTag(string.Empty), Is.True);
            var hands = new HarvestRequest(null, null);
            Assert.That(hands.HasTag(ItemTags.EdgeTool), Is.False);
            Assert.That(hands.HasTag(null), Is.True);
            Assert.That(hands.ToolItemId, Is.EqualTo(string.Empty));
            Assert.That(hands.HarvesterId, Is.EqualTo("player"));
        }

        [Test]
        public void HarvestYieldFactories()
        {
            var ok = HarvestYield.Of(1.5f, -2f, new ItemStack("item.elk_hide", 1));
            Assert.That(ok.Succeeded, Is.True);
            Assert.That(ok.Quality01, Is.EqualTo(1f));
            Assert.That(ok.DurationSeconds, Is.EqualTo(0f));
            var failed = HarvestYield.Failed(HarvestFailure.WrongTool);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(failed.Items, Is.Empty);
            Assert.That((int)HarvestKind.Deposit, Is.EqualTo(3));
            Assert.That(typeof(Frontier.Core.IGameEvent).IsAssignableFrom(typeof(HarvestCompleted)), Is.True);
        }
    }
}
