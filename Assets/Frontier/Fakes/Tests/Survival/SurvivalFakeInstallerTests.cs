using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class SurvivalFakeInstallerTests
    {
        [Test]
        public void InstallsAllSurvivalFakes()
        {
            using (GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(Services.Get<ISurvivalStats>(), Is.InstanceOf<FakeSurvivalStats>());
                Assert.That(Services.Get<IConditionService>(), Is.InstanceOf<FakeConditionService>());
                Assert.That(Services.Get<IHeatSourceRegistry>(), Is.InstanceOf<FakeHeatSourceRegistry>());
                Assert.That(Services.Get<IThermalProtectionProvider>(), Is.InstanceOf<FakeThermalProtectionProvider>());
            }
        }

        [Test]
        public void StatsSetCommandChangesStatAndPublishesThreshold()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var got = new List<StatThresholdCrossed>();
                using (Services.Events.Subscribe<StatThresholdCrossed>(e => got.Add(e)))
                {
                    var result = kernel.Commands.Execute("stats.set thirst 0.8");
                    Assert.That(result.Success, Is.True, result.Output);
                    Assert.That(Services.Get<ISurvivalStats>().Get(StatId.Thirst01), Is.EqualTo(0.8f).Within(1e-6f));
                    Assert.That(got.Count, Is.EqualTo(1));
                    Assert.That(got[0].Current, Is.EqualTo(StatSeverity.Serious));

                    Assert.That(kernel.Commands.Execute("stats.set temp 34").Success, Is.True);
                    Assert.That(got[1].Direction, Is.EqualTo(StatDirection.Low));

                    Assert.That(kernel.Commands.Execute("stats.set nonsense 1").Success, Is.False);
                    Assert.That(kernel.Commands.Execute("stats.set thirst").Success, Is.False);
                    Assert.That(kernel.Commands.Execute("stats.show").Output, Does.Contain("Thirst01"));
                }
            }
        }

        [Test]
        public void ConditionCommandsPublishEvents()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var contracted = new List<ConditionContracted>();
                var ended = new List<ConditionEnded>();
                using (Services.Events.Subscribe<ConditionContracted>(e => contracted.Add(e)))
                using (Services.Events.Subscribe<ConditionEnded>(e => ended.Add(e)))
                {
                    Assert.That(kernel.Commands.Execute("condition.add cholera 0.5").Success, Is.True);
                    Assert.That(Services.Get<IConditionService>().Has(ConditionIds.Cholera), Is.True);
                    Assert.That(contracted.Count, Is.EqualTo(1));
                    Assert.That(kernel.Commands.Execute("condition.end condition.cholera").Success, Is.True);
                    Assert.That(ended.Count, Is.EqualTo(1));
                    Assert.That(ended[0].Reason, Is.EqualTo(ConditionEndReason.Cleared));
                }
            }
        }

        [Test]
        public void DisposingContextStopsForwardingAndRemovesCommands()
        {
            using (var kernel = GameKernel.Create())
            {
                FakeSurvivalStats stats;
                using (FakeServices.InstallAll())
                {
                    stats = (FakeSurvivalStats)Services.Get<ISurvivalStats>();
                }
                var got = new List<StatThresholdCrossed>();
                using (Services.Events.Subscribe<StatThresholdCrossed>(e => got.Add(e)))
                {
                    stats.Set(StatId.Hunger01, 1f);
                    Assert.That(got, Is.Empty);
                }
                Assert.That(kernel.Commands.Execute("stats.set hunger 0.5").Success, Is.False);
            }
        }

        [TestCase("hunger", StatId.Hunger01)]
        [TestCase("Thirst01", StatId.Thirst01)]
        [TestCase("TEMP", StatId.BodyTemperatureC)]
        [TestCase("wetness", StatId.Wetness01)]
        public void ParsesStatNames(string text, StatId expected)
        {
            Assert.That(SurvivalFakeInstaller.TryParseStat(text, out var stat), Is.True);
            Assert.That(stat, Is.EqualTo(expected));
        }

        [Test]
        public void RejectsUnknownStatNames()
        {
            Assert.That(SurvivalFakeInstaller.TryParseStat("health", out _), Is.False);
            Assert.That(SurvivalFakeInstaller.TryParseStat("99", out _), Is.False);
            Assert.That(SurvivalFakeInstaller.TryParseStat("", out _), Is.False);
        }
    }
}
