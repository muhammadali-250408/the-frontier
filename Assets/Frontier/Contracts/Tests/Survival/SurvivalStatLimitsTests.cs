using System;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Contracts.Tests
{
    public class SurvivalStatLimitsTests
    {
        [Test]
        public void StatIdNumbersAreStable()
        {
            // Saves store stats by number. If this fails, someone renumbered StatId.
            Assert.That((int)StatId.Hunger01, Is.EqualTo(0));
            Assert.That((int)StatId.Thirst01, Is.EqualTo(1));
            Assert.That((int)StatId.Fatigue01, Is.EqualTo(2));
            Assert.That((int)StatId.Wetness01, Is.EqualTo(3));
            Assert.That((int)StatId.BodyTemperatureC, Is.EqualTo(4));
        }

        [Test]
        public void AllListsEveryStatOnceInEnumOrder()
        {
            var values = (StatId[])Enum.GetValues(typeof(StatId));
            Assert.That(SurvivalStatLimits.All, Is.EqualTo(values));
            for (int i = 0; i < SurvivalStatLimits.All.Length; i++)
                Assert.That((int)SurvivalStatLimits.All[i], Is.EqualTo(i), "Fakes index arrays by StatId");
        }

        [Test]
        public void DefaultsAreHealthyAndInRange()
        {
            foreach (var stat in SurvivalStatLimits.All)
            {
                float d = SurvivalStatLimits.Default(stat);
                Assert.That(d, Is.InRange(SurvivalStatLimits.Min(stat), SurvivalStatLimits.Max(stat)), stat.ToString());
                Assert.That(SurvivalStatLimits.SeverityOf(stat, d), Is.EqualTo(StatSeverity.None), stat.ToString());
            }
            Assert.That(SurvivalStatLimits.Default(StatId.BodyTemperatureC), Is.EqualTo(37f));
        }

        [TestCase(StatId.Hunger01, -0.5f, 0f)]
        [TestCase(StatId.Thirst01, 1.7f, 1f)]
        [TestCase(StatId.Wetness01, 0.4f, 0.4f)]
        [TestCase(StatId.BodyTemperatureC, 10f, 24f)]
        [TestCase(StatId.BodyTemperatureC, 50f, 44f)]
        public void ClampKeepsValuesInRange(StatId stat, float input, float expected)
        {
            Assert.That(SurvivalStatLimits.Clamp(stat, input), Is.EqualTo(expected));
        }

        [Test]
        public void ClampTurnsNaNIntoDefault()
        {
            Assert.That(SurvivalStatLimits.Clamp(StatId.BodyTemperatureC, float.NaN), Is.EqualTo(37f));
            Assert.That(SurvivalStatLimits.Clamp(StatId.Thirst01, float.NaN), Is.EqualTo(0f));
        }

        [TestCase(StatId.Hunger01, 0.49f, StatSeverity.None)]
        [TestCase(StatId.Hunger01, 0.5f, StatSeverity.Mild)]
        [TestCase(StatId.Thirst01, 0.75f, StatSeverity.Serious)]
        [TestCase(StatId.Fatigue01, 0.9f, StatSeverity.Critical)]
        [TestCase(StatId.Fatigue01, 1f, StatSeverity.Critical)]
        [TestCase(StatId.Wetness01, 0.2f, StatSeverity.None)]
        [TestCase(StatId.Wetness01, 0.25f, StatSeverity.Mild)]
        [TestCase(StatId.Wetness01, 1f, StatSeverity.Serious)]
        [TestCase(StatId.BodyTemperatureC, 37f, StatSeverity.None)]
        [TestCase(StatId.BodyTemperatureC, 36f, StatSeverity.None)]
        [TestCase(StatId.BodyTemperatureC, 35.9f, StatSeverity.Mild)]
        [TestCase(StatId.BodyTemperatureC, 34.5f, StatSeverity.Serious)]
        [TestCase(StatId.BodyTemperatureC, 31f, StatSeverity.Critical)]
        [TestCase(StatId.BodyTemperatureC, 38.5f, StatSeverity.Mild)]
        [TestCase(StatId.BodyTemperatureC, 39.5f, StatSeverity.Serious)]
        [TestCase(StatId.BodyTemperatureC, 40.5f, StatSeverity.Critical)]
        public void SeverityBands(StatId stat, float value, StatSeverity expected)
        {
            Assert.That(SurvivalStatLimits.SeverityOf(stat, value), Is.EqualTo(expected));
        }

        [Test]
        public void SeverityIsMonotonicForNeeds()
        {
            foreach (var stat in new[] { StatId.Hunger01, StatId.Thirst01, StatId.Fatigue01, StatId.Wetness01 })
            {
                var last = StatSeverity.None;
                for (float v = 0f; v <= 1f; v += 0.01f)
                {
                    var s = SurvivalStatLimits.SeverityOf(stat, v);
                    Assert.That(s, Is.GreaterThanOrEqualTo(last), $"{stat} at {v}");
                    last = s;
                }
            }
        }

        [Test]
        public void DirectionTellsColdFromHot()
        {
            Assert.That(SurvivalStatLimits.DirectionOf(StatId.BodyTemperatureC, 34f), Is.EqualTo(StatDirection.Low));
            Assert.That(SurvivalStatLimits.DirectionOf(StatId.BodyTemperatureC, 39.5f), Is.EqualTo(StatDirection.High));
            Assert.That(SurvivalStatLimits.DirectionOf(StatId.BodyTemperatureC, 37f), Is.EqualTo(StatDirection.Normal));
            Assert.That(SurvivalStatLimits.DirectionOf(StatId.Thirst01, 0.8f), Is.EqualTo(StatDirection.High));
            Assert.That(SurvivalStatLimits.DirectionOf(StatId.Thirst01, 0.1f), Is.EqualTo(StatDirection.Normal));
        }

        [Test]
        public void SurvivalEventsAreGameEventStructs()
        {
            foreach (var t in new[] { typeof(StatThresholdCrossed), typeof(ConditionContracted), typeof(ConditionSeverityChanged), typeof(ConditionEnded) })
            {
                Assert.That(t.IsValueType, Is.True, t.Name);
                Assert.That(typeof(IGameEvent).IsAssignableFrom(t), Is.True, t.Name);
            }
        }

        [Test]
        public void ThresholdEventKnowsWhetherItIsWorsening()
        {
            var worse = new StatThresholdCrossed { Previous = StatSeverity.Mild, Current = StatSeverity.Serious };
            var better = new StatThresholdCrossed { Previous = StatSeverity.Serious, Current = StatSeverity.None };
            Assert.That(worse.IsWorsening, Is.True);
            Assert.That(better.IsWorsening, Is.False);
        }

        [Test]
        public void ConditionIdsAreLowercaseAndPrefixed()
        {
            foreach (var f in typeof(ConditionIds).GetFields())
            {
                if (f.Name == nameof(ConditionIds.Prefix)) continue;
                var id = (string)f.GetValue(null);
                Assert.That(id, Does.StartWith(ConditionIds.Prefix), f.Name);
                Assert.That(id, Is.EqualTo(id.ToLowerInvariant()), f.Name);
            }
        }
    }
}
