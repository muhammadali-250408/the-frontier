using System;
using System.Collections.Generic;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class TickSchedulerTests
    {
        [Test]
        public void EveryFrameRunsWithDelta()
        {
            var s = new TickScheduler();
            float got = 0f;
            s.Register(TickRate.EveryFrame, dt => got += dt);
            s.Update(0.1f);
            s.Update(0.2f);
            Assert.That(got, Is.EqualTo(0.3f).Within(1e-5f));
        }

        [Test]
        public void SimRunsAtFourHz()
        {
            var s = new TickScheduler(4f);
            int ticks = 0;
            s.Register(TickRate.Sim, dt => { ticks++; Assert.That(dt, Is.EqualTo(0.25f).Within(1e-6f)); });
            for (int i = 0; i < 60; i++) s.Update(1f / 60f); // one real second
            Assert.That(ticks, Is.EqualTo(4));
        }

        [Test]
        public void SimCatchUpIsCapped()
        {
            var s = new TickScheduler(4f);
            int ticks = 0;
            s.Register(TickRate.Sim, _ => ticks++);
            s.Update(10f); // a 10 s hitch must not run 40 ticks
            Assert.That(ticks, Is.EqualTo(4));
        }

        [Test]
        public void OrderThenRegistrationOrder()
        {
            var s = new TickScheduler();
            var log = new List<string>();
            s.Register(TickRate.EveryFrame, _ => log.Add("b0"), 0);
            s.Register(TickRate.EveryFrame, _ => log.Add("a-10"), -10);
            s.Register(TickRate.EveryFrame, _ => log.Add("c0"), 0);
            s.Update(0.01f);
            Assert.That(log, Is.EqualTo(new List<string> { "a-10", "b0", "c0" }));
        }

        [Test]
        public void DisposeUnregisters()
        {
            var s = new TickScheduler();
            int n = 0;
            var h = s.Register(TickRate.EveryFrame, _ => n++);
            s.Update(0.01f);
            h.Dispose();
            h.Dispose();
            s.Update(0.01f);
            Assert.That(n, Is.EqualTo(1));
            Assert.That(s.Count(TickRate.EveryFrame), Is.EqualTo(0));
        }

        [Test]
        public void RegisterDuringTickTakesEffectNextTick()
        {
            var s = new TickScheduler();
            int inner = 0;
            s.Register(TickRate.EveryFrame, _ => s.Register(TickRate.EveryFrame, __ => inner++));
            s.Update(0.01f);
            Assert.That(inner, Is.EqualTo(0));
            s.Update(0.01f);
            Assert.That(inner, Is.EqualTo(1));
        }

        [Test]
        public void ExceptionDoesNotStopOthers()
        {
            var errors = new List<Exception>();
            var s = new TickScheduler(4f, errors.Add);
            bool ran = false;
            s.Register(TickRate.Fixed, _ => throw new InvalidOperationException("boom"));
            s.Register(TickRate.Fixed, _ => ran = true);
            s.FixedUpdate(0.02f);
            Assert.That(ran, Is.True);
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void HourTickPassesGameHour()
        {
            var s = new TickScheduler();
            float got = 0f;
            s.Register(TickRate.Hour, dt => got = dt);
            s.RunHourTick();
            Assert.That(got, Is.EqualTo(3600f));
        }
    }
}
