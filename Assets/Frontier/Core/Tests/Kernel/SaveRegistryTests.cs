using System;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class SaveRegistryTests
    {
        private sealed class Thing : ISaveable
        {
            public Thing(string key) { SaveKey = key; }
            public string SaveKey { get; }
            public int SchemaVersion => 1;
            public object CaptureState() => null;
            public void RestoreState(object state, int fromVersion) { }
        }

        [Test]
        public void OrderedByKey()
        {
            var r = new SaveRegistry();
            r.Register(new Thing("weather.sim"));
            r.Register(new Thing("core.clock"));
            r.Register(new Thing("survival.player"));
            Assert.That(r.All[0].SaveKey, Is.EqualTo("core.clock"));
            Assert.That(r.All[2].SaveKey, Is.EqualTo("weather.sim"));
        }

        [Test]
        public void DuplicateKeyThrowsButSameInstanceIsFine()
        {
            var r = new SaveRegistry();
            var a = new Thing("a.b");
            r.Register(a);
            r.Register(a);
            Assert.Throws<InvalidOperationException>(() => r.Register(new Thing("a.b")));
        }

        [Test]
        public void UnregisterOnlyRemovesSameInstance()
        {
            var r = new SaveRegistry();
            var a = new Thing("a.b");
            r.Register(a);
            Assert.That(r.Unregister(new Thing("a.b")), Is.False);
            Assert.That(r.Unregister(a), Is.True);
            Assert.That(r.TryGet("a.b", out _), Is.False);
        }
    }
}
