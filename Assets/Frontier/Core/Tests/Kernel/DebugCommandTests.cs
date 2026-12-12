using System;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class DebugCommandTests
    {
        [Test]
        public void RunsRegisteredCommand()
        {
            var r = new DebugCommandRegistry();
            r.Register("echo", "echo <text>", args => string.Join("|", args));
            var result = r.Execute("echo a \"b c\"  d");
            Assert.That(result.Success, Is.True);
            Assert.That(result.Output, Is.EqualTo("a|b c|d"));
        }

        [Test]
        public void UnknownAndEmptyFail()
        {
            var r = new DebugCommandRegistry();
            Assert.That(r.Execute("nope").Success, Is.False);
            Assert.That(r.Execute("   ").Success, Is.False);
        }

        [Test]
        public void NamesAreCaseInsensitive()
        {
            var r = new DebugCommandRegistry();
            r.Register("Stats.Set", "stats.set", _ => "ok");
            Assert.That(r.Execute("STATS.SET").Output, Is.EqualTo("ok"));
        }

        [Test]
        public void DuplicateNameThrows()
        {
            var r = new DebugCommandRegistry();
            r.Register("x", "x", _ => "");
            Assert.Throws<InvalidOperationException>(() => r.Register("x", "x", _ => ""));
        }

        [Test]
        public void HandlerErrorsBecomeFailedResults()
        {
            var r = new DebugCommandRegistry();
            r.Register("bad", "bad <n>", args => DebugCommandRegistry.ParseInt(args, 0, "n").ToString());
            var result = r.Execute("bad");
            Assert.That(result.Success, Is.False);
            Assert.That(result.Output, Does.Contain("missing n"));
        }

        [Test]
        public void DisposeRemovesCommand()
        {
            var r = new DebugCommandRegistry();
            var h = r.Register("tmp", "tmp", _ => "");
            h.Dispose();
            Assert.That(r.Execute("tmp").Success, Is.False);
        }

        [Test]
        public void HelpListsCommands()
        {
            var r = new DebugCommandRegistry();
            r.Register("weather.set", "weather.set <kind>", _ => "");
            Assert.That(r.Execute("help weather").Output, Is.EqualTo("weather.set <kind>"));
        }

        [Test]
        public void ClockCommands()
        {
            var r = new DebugCommandRegistry();
            var clock = new GameClock(null, new DateTime(1851, 9, 14, 8, 0, 0));
            CoreDebugCommands.RegisterClockCommands(r, clock);

            Assert.That(r.Execute("time.set 18:30").Success, Is.True);
            Assert.That(clock.Now, Is.EqualTo(new DateTime(1851, 9, 14, 18, 30, 0)));

            r.Execute("time.set 06:00"); // earlier than now -> tomorrow
            Assert.That(clock.Now, Is.EqualTo(new DateTime(1851, 9, 15, 6, 0, 0)));

            r.Execute("time.scale 600");
            Assert.That(clock.TimeScale, Is.EqualTo(600f));

            r.Execute("time.pause");
            Assert.That(clock.IsPaused, Is.True);

            r.Execute("time.date 1851-12-25");
            Assert.That(clock.Season, Is.EqualTo(Season.Winter));
            Assert.That(clock.Now.TimeOfDay, Is.EqualTo(TimeSpan.FromHours(6)));

            Assert.That(r.Execute("time.set 25:00").Success, Is.False);
        }
    }
}
