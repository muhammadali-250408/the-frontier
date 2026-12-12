using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeConditionServiceTests
    {
        private FakeConditionService _conditions;
        private List<ConditionContracted> _contracted;
        private List<ConditionSeverityChanged> _changed;
        private List<ConditionEnded> _ended;

        [SetUp]
        public void SetUp()
        {
            _conditions = new FakeConditionService();
            _contracted = new List<ConditionContracted>();
            _changed = new List<ConditionSeverityChanged>();
            _ended = new List<ConditionEnded>();
            _conditions.Contracted += e => _contracted.Add(e);
            _conditions.SeverityChanged += e => _changed.Add(e);
            _conditions.Ended += e => _ended.Add(e);
        }

        [Test]
        public void ContractAddsOnceAndRaisesEvent()
        {
            Assert.That(_conditions.Contract(ConditionIds.Cholera, "water.alkali_spring"), Is.True);
            Assert.That(_conditions.Contract(ConditionIds.Cholera, "water.alkali_spring"), Is.False);
            Assert.That(_conditions.Active.Count, Is.EqualTo(1));
            Assert.That(_contracted.Count, Is.EqualTo(1));
            Assert.That(_contracted[0].SourceId, Is.EqualTo("water.alkali_spring"));
            Assert.That(_conditions.Has(ConditionIds.Cholera), Is.True);
            Assert.That(_conditions.Has(ConditionIds.Scurvy), Is.False);
        }

        [Test]
        public void ContractingAgainRaisesSeverityButNeverLowersIt()
        {
            _conditions.Contract(ConditionIds.Dysentery, null, 0.3f);
            _conditions.Contract(ConditionIds.Dysentery, null, 0.1f);
            _conditions.TryGet(ConditionIds.Dysentery, out var s);
            Assert.That(s.Severity01, Is.EqualTo(0.3f));
            _conditions.Contract(ConditionIds.Dysentery, null, 0.6f);
            _conditions.TryGet(ConditionIds.Dysentery, out s);
            Assert.That(s.Severity01, Is.EqualTo(0.6f));
        }

        [Test]
        public void SeverityEventsOnlyOnQuarterSteps()
        {
            _conditions.Contract(ConditionIds.MountainFever, "wildlife.tick");
            _conditions.SetSeverity(ConditionIds.MountainFever, 0.2f);
            Assert.That(_changed, Is.Empty);
            _conditions.SetSeverity(ConditionIds.MountainFever, 0.55f);
            Assert.That(_changed.Count, Is.EqualTo(1));
            Assert.That(_changed[0].PreviousSeverity01, Is.EqualTo(0.2f));
            Assert.That(_changed[0].Severity01, Is.EqualTo(0.55f));
            _conditions.SetSeverity(ConditionIds.MountainFever, 5f);
            _conditions.TryGet(ConditionIds.MountainFever, out var s);
            Assert.That(s.Severity01, Is.EqualTo(1f));
        }

        [Test]
        public void TreatMarksTreated()
        {
            Assert.That(_conditions.Treat(ConditionIds.Scurvy, "item.dried_berries", 1f), Is.False);
            _conditions.Contract(ConditionIds.Scurvy, null);
            Assert.That(_conditions.Treat(ConditionIds.Scurvy, "item.dried_berries", 1f), Is.True);
            _conditions.TryGet(ConditionIds.Scurvy, out var s);
            Assert.That(s.IsTreated, Is.True);
            Assert.That(_conditions.LastRemedyId, Is.EqualTo("item.dried_berries"));
        }

        [Test]
        public void EndRemovesAndReportsReason()
        {
            _conditions.Contract(ConditionIds.FoodPoisoning, "item.raw_venison");
            Assert.That(_conditions.End(ConditionIds.FoodPoisoning, ConditionEndReason.Recovered), Is.True);
            Assert.That(_conditions.End(ConditionIds.FoodPoisoning, ConditionEndReason.Recovered), Is.False);
            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].Reason, Is.EqualTo(ConditionEndReason.Recovered));
            Assert.That(_conditions.Active, Is.Empty);
        }

        [Test]
        public void ElapsedAndClear()
        {
            _conditions.Contract(ConditionIds.Chill, null);
            _conditions.Contract(ConditionIds.Cholera, null);
            _conditions.AdvanceElapsed(6f);
            _conditions.TryGet(ConditionIds.Chill, out var s);
            Assert.That(s.ElapsedHours, Is.EqualTo(6f));
            _conditions.Clear();
            Assert.That(_conditions.Active, Is.Empty);
            Assert.That(_ended.Count, Is.EqualTo(2));
            Assert.That(_ended.TrueForAll(e => e.Reason == ConditionEndReason.Cleared), Is.True);
        }
    }
}
