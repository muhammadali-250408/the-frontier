using System;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class GameKernelTests
    {
        [Test]
        public void RegistersCoreServicesAndRestoresPreviousOnDispose()
        {
            var before = Services.Registry;
            using (var k = GameKernel.Create(new DateTime(1851, 9, 14, 8, 0, 0)))
            {
                Assert.That(Services.Registry, Is.SameAs(k.Registry));
                Assert.That(Services.Get<IGameClock>(), Is.SameAs(k.Clock));
                Assert.That(Services.Get<ITickScheduler>(), Is.SameAs(k.Ticks));
                Assert.That(Services.Get<IDebugCommands>(), Is.SameAs(k.Commands));
                Assert.That(Services.Get<ISaveRegistry>(), Is.SameAs(k.Saves));
                Assert.That(k.Saves.TryGet("core.clock", out _), Is.True);
            }
            Assert.That(Services.Registry, Is.SameAs(before));
        }

        [Test]
        public void HourTicksFollowTheClock()
        {
            using (var k = GameKernel.Create(new DateTime(1851, 9, 14, 8, 0, 0)))
            {
                int hours = 0;
                k.Ticks.Register(TickRate.Hour, _ => hours++);
                k.Clock.TimeScale = 3600f;
                k.Update(3f);
                Assert.That(hours, Is.EqualTo(3));
                Assert.That(k.Commands.Execute("time").Output, Does.StartWith("1851-09-14 11:00"));
            }
        }
    }
}
