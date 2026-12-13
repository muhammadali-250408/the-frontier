using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeSurvivalStatsTests
    {
        private FakeSurvivalStats _stats;
        private List<StatThresholdCrossed> _events;

        [SetUp]
        public void SetUp()
        {
            _stats = new FakeSurvivalStats();
            _events = new List<StatThresholdCrossed>();
            _stats.ThresholdCrossed += e => _events.Add(e);
        }

        [Test]
        public void StartsHealthyAndStill()
        {
            foreach (var stat in SurvivalStatLimits.All)
            {
                Assert.That(_stats.Get(stat), Is.EqualTo(SurvivalStatLimits.Default(stat)));
                Assert.That(_stats.GetRatePerHour(stat), Is.EqualTo(0f));
            }
            _stats.Advance(1000f);
            Assert.That(_stats.Get(StatId.Hunger01), Is.EqualTo(0f));
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void ApplyAddsClampsAndRecords()
        {
            _stats.Apply(new StatDelta(StatId.Thirst01, 0.4f, "test"));
            _stats.Apply(new StatDelta(StatId.Thirst01, -1f, "item.canteen"));
            Assert.That(_stats.Get(StatId.Thirst01), Is.EqualTo(0f));
            Assert.That(_stats.AppliedDeltas.Count, Is.EqualTo(2));
            Assert.That(_stats.AppliedDeltas[1].SourceId, Is.EqualTo("item.canteen"));
        }

        [Test]
        public void CrossingABandRaisesOneEvent()
        {
            _stats.Set(StatId.Hunger01, 0.4f);
            Assert.That(_events, Is.Empty);

            _stats.Set(StatId.Hunger01, 0.8f);
            Assert.That(_events.Count, Is.EqualTo(1));
            Assert.That(_events[0].Stat, Is.EqualTo(StatId.Hunger01));
            Assert.That(_events[0].Previous, Is.EqualTo(StatSeverity.None));
            Assert.That(_events[0].Current, Is.EqualTo(StatSeverity.Serious));
            Assert.That(_events[0].Direction, Is.EqualTo(StatDirection.High));
            Assert.That(_events[0].IsWorsening, Is.True);

            _stats.Set(StatId.Hunger01, 0.0f);
            Assert.That(_events.Count, Is.EqualTo(2));
            Assert.That(_events[1].Current, Is.EqualTo(StatSeverity.None));
            Assert.That(_events[1].Direction, Is.EqualTo(StatDirection.Normal));
        }

        [Test]
        public void HypothermiaReportsLowDirection()
        {
            _stats.Set(StatId.BodyTemperatureC, 34f);
            Assert.That(_events.Count, Is.EqualTo(1));
            Assert.That(_events[0].Current, Is.EqualTo(StatSeverity.Serious));
            Assert.That(_events[0].Direction, Is.EqualTo(StatDirection.Low));
            Assert.That(_stats.GetSeverity(StatId.BodyTemperatureC), Is.EqualTo(StatSeverity.Serious));
        }

        [Test]
        public void ModifiersCombineAsTheContractSays()
        {
            _stats.SetBaseRatePerHour(StatId.Thirst01, 0.04f);
            var heat = new StatModifier("weather.heat", StatId.Thirst01, StatModifierType.RateMultiply, 2.5f);
            var exertion = new StatModifier("player.exertion", StatId.Thirst01, StatModifierType.RateMultiply, 2f);
            var cholera = new StatModifier(ConditionIds.Cholera, StatId.Thirst01, StatModifierType.RateAdd, 0.1f);
            var unrelated = new StatModifier("fire.campfire", StatId.BodyTemperatureC, StatModifierType.RateAdd, 1f);
            _stats.AddModifier(heat);
            _stats.AddModifier(exertion);
            _stats.AddModifier(cholera);
            _stats.AddModifier(unrelated);

            Assert.That(_stats.GetRatePerHour(StatId.Thirst01), Is.EqualTo(0.04f * 2.5f * 2f + 0.1f).Within(1e-6f));
        }

        [Test]
        public void AddingTwiceIsIgnoredAndRemoveIsByReference()
        {
            var fire = new StatModifier("fire.campfire", StatId.BodyTemperatureC, StatModifierType.RateAdd, 1f);
            _stats.AddModifier(fire);
            _stats.AddModifier(fire);
            Assert.That(_stats.Modifiers.Count, Is.EqualTo(1));
            Assert.That(_stats.RemoveModifier(new StatModifier("fire.campfire", StatId.BodyTemperatureC, StatModifierType.RateAdd, 1f)), Is.False);
            Assert.That(_stats.RemoveModifier(fire), Is.True);
            Assert.That(_stats.GetRatePerHour(StatId.BodyTemperatureC), Is.EqualTo(0f));
        }

        [Test]
        public void ModifierValueIsReadLive()
        {
            var fire = new StatModifier("fire.campfire", StatId.BodyTemperatureC, StatModifierType.RateAdd, 1f);
            _stats.AddModifier(fire);
            fire.Value = 0.25f;
            Assert.That(_stats.GetRatePerHour(StatId.BodyTemperatureC), Is.EqualTo(0.25f));
        }

        [Test]
        public void AdvanceMovesStatsByRateTimesHoursAndClamps()
        {
            _stats.SetBaseRatePerHour(StatId.Fatigue01, 0.05f);
            _stats.AddModifier(new StatModifier("weather.rain", StatId.Wetness01, StatModifierType.RateAdd, 0.5f));
            _stats.AddModifier(new StatModifier("weather.cold", StatId.BodyTemperatureC, StatModifierType.RateAdd, -1f));

            _stats.Advance(4f);

            Assert.That(_stats.Get(StatId.Fatigue01), Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(_stats.Get(StatId.Wetness01), Is.EqualTo(1f));
            Assert.That(_stats.Get(StatId.BodyTemperatureC), Is.EqualTo(33f).Within(1e-5f));
            Assert.That(_events.Exists(e => e.Stat == StatId.Wetness01 && e.Current == StatSeverity.Serious), Is.True);
            Assert.That(_events.Exists(e => e.Stat == StatId.BodyTemperatureC && e.Direction == StatDirection.Low), Is.True);
        }

        [Test]
        public void ResetRestoresEverything()
        {
            _stats.Set(StatId.Thirst01, 0.9f);
            _stats.SetBaseRatePerHour(StatId.Thirst01, 1f);
            _stats.AddModifier(new StatModifier("x.y", StatId.Thirst01, StatModifierType.RateAdd, 1f));
            _stats.Reset();
            Assert.That(_stats.Get(StatId.Thirst01), Is.EqualTo(0f));
            Assert.That(_stats.GetRatePerHour(StatId.Thirst01), Is.EqualTo(0f));
            Assert.That(_stats.Modifiers, Is.Empty);
            Assert.That(_stats.AppliedDeltas, Is.Empty);
        }

        [Test]
        public void ImplementsTheContract()
        {
            ISurvivalStats contract = _stats;
            contract.Apply(new StatDelta(StatId.Fatigue01, 0.95f));
            Assert.That(contract.GetSeverity(StatId.Fatigue01), Is.EqualTo(StatSeverity.Critical));
        }
    }
}
