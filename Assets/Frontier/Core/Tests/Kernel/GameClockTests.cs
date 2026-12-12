using System;
using System.Collections.Generic;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class GameClockTests
    {
        private EventBus _bus;
        private List<HourPassed> _hours;
        private List<DayStarted> _days;
        private List<TimeSkipped> _skips;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _hours = new List<HourPassed>();
            _days = new List<DayStarted>();
            _skips = new List<TimeSkipped>();
            _bus.Subscribe<HourPassed>(e => _hours.Add(e));
            _bus.Subscribe<DayStarted>(e => _days.Add(e));
            _bus.Subscribe<TimeSkipped>(e => _skips.Add(e));
        }

        [Test]
        public void StartsAtDefaultStart()
        {
            var clock = new GameClock(_bus);
            Assert.That(clock.Now, Is.EqualTo(GameClock.DefaultStart));
            Assert.That(clock.TimeScale, Is.EqualTo(GameClock.DefaultTimeScale));
            Assert.That(clock.DayIndex, Is.EqualTo(0));
        }

        [Test]
        public void AdvanceUsesTimeScale()
        {
            var clock = new GameClock(_bus, new DateTime(1851, 9, 14, 8, 0, 0)) { TimeScale = 60f };
            clock.Advance(10f); // 600 game seconds
            Assert.That(clock.Now, Is.EqualTo(new DateTime(1851, 9, 14, 8, 10, 0)));
        }

        [Test]
        public void SmallStepsAccumulate()
        {
            var clock = new GameClock(_bus, new DateTime(1851, 1, 1, 0, 0, 0)) { TimeScale = 1f };
            for (int i = 0; i < 1000; i++) clock.Advance(0.001f);
            Assert.That((clock.Now - new DateTime(1851, 1, 1)).TotalSeconds, Is.EqualTo(1.0).Within(1e-3));
        }

        [Test]
        public void PausedOrZeroScaleDoesNotAdvance()
        {
            var start = new DateTime(1851, 9, 14, 8, 0, 0);
            var clock = new GameClock(_bus, start) { IsPaused = true };
            clock.Advance(100f);
            Assert.That(clock.Now, Is.EqualTo(start));
            clock.IsPaused = false;
            clock.TimeScale = 0f;
            clock.Advance(100f);
            Assert.That(clock.Now, Is.EqualTo(start));
        }

        [Test]
        public void NegativeTimeScaleThrows()
        {
            var clock = new GameClock(_bus);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.TimeScale = -1f);
        }

        [Test]
        public void PublishesEachHourCrossed()
        {
            var clock = new GameClock(_bus, new DateTime(1851, 9, 14, 8, 30, 0)) { TimeScale = 3600f };
            clock.Advance(2.75f); // 08:30 -> 11:15
            Assert.That(_hours.ConvertAll(h => h.Hour), Is.EqualTo(new List<int> { 9, 10, 11 }));
            Assert.That(_days, Is.Empty);
        }

        [Test]
        public void PublishesDayStartedAtMidnight()
        {
            var clock = new GameClock(_bus, new DateTime(1851, 11, 30, 23, 0, 0)) { TimeScale = 3600f };
            clock.Advance(1.5f);
            Assert.That(_days.Count, Is.EqualTo(1));
            Assert.That(_days[0].Date, Is.EqualTo(new DateTime(1851, 12, 1)));
            Assert.That(_days[0].DayIndex, Is.EqualTo(1));
            Assert.That(_days[0].Season, Is.EqualTo(Season.Winter));
            Assert.That(_hours[0].Hour, Is.EqualTo(0));
        }

        [Test]
        public void SkipToPublishesOnlyTimeSkipped()
        {
            var from = new DateTime(1851, 9, 14, 20, 0, 0);
            var clock = new GameClock(_bus, from);
            var to = from.AddHours(10);
            clock.SkipTo(to);
            Assert.That(clock.Now, Is.EqualTo(to));
            Assert.That(_skips.Count, Is.EqualTo(1));
            Assert.That(_skips[0].Elapsed, Is.EqualTo(TimeSpan.FromHours(10)));
            Assert.That(_hours, Is.Empty);
            Assert.That(_days, Is.Empty);
        }

        [Test]
        public void SkipToPastIsIgnored()
        {
            var from = new DateTime(1851, 9, 14, 20, 0, 0);
            var clock = new GameClock(_bus, from);
            clock.SkipTo(from.AddHours(-1));
            Assert.That(clock.Now, Is.EqualTo(from));
            Assert.That(_skips, Is.Empty);
        }

        [TestCase(0, 0f)]
        [TestCase(6, 0.25f)]
        [TestCase(12, 0.5f)]
        [TestCase(18, 0.75f)]
        public void DayFraction(int hour, float expected)
        {
            var clock = new GameClock(_bus, new DateTime(1851, 9, 14, hour, 0, 0));
            Assert.That(clock.DayFraction01, Is.EqualTo(expected).Within(1e-5f));
        }

        [TestCase(1, Season.Winter)]
        [TestCase(3, Season.Spring)]
        [TestCase(7, Season.Summer)]
        [TestCase(10, Season.Autumn)]
        [TestCase(12, Season.Winter)]
        public void Seasons(int month, Season expected)
        {
            Assert.That(GameClock.SeasonOf(new DateTime(1851, month, 10)), Is.EqualTo(expected));
        }

        [Test]
        public void SaveRoundTrip()
        {
            var clock = new GameClock(_bus, new DateTime(1851, 9, 14, 8, 0, 0)) { TimeScale = 120f };
            var state = clock.CaptureState();
            var other = new GameClock(_bus);
            other.RestoreState(state, clock.SchemaVersion);
            Assert.That(other.Now, Is.EqualTo(clock.Now));
            Assert.That(other.TimeScale, Is.EqualTo(120f));
        }
    }
}
