using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class WorldFakeInstallerTests
    {
        [Test]
        public void Install_OffersBothFakesSharingOneStreaming_AndCommandsWork()
        {
            var registry = new ServiceRegistry();
            var commands = new DebugCommandRegistry();
            using (var ctx = new FakeContext(registry, new EventBus(), null, null, commands))
            {
                new WorldFakeInstaller().Install(ctx);

                var streaming = registry.Get<IWorldStreaming>() as FakeWorldStreaming;
                Assert.That(streaming, Is.Not.Null);
                var query = registry.Get<IWorldQuery>() as FakeWorldQuery;
                Assert.That(query, Is.Not.Null);
                Assert.That(query.Streaming, Is.SameAs(streaming));

                Assert.That(commands.Execute("world.load 1 2").Output, Is.EqualTo("loaded (1, 2)"));
                Assert.That(streaming.IsLoaded(new CellCoord(1, 2)), Is.True);
                Assert.That(commands.Execute("world.cells").Output, Is.EqualTo("(1, 2)"));
                Assert.That(commands.Execute("world.load nope").Output, Is.EqualTo("usage: world.load <x> <z>"));
                streaming.Dispose();
            }
        }


        [Test]
        public void Install_KeepsAnAlreadyRegisteredService()
        {
            var registry = new ServiceRegistry();
            var existing = new FakeWorldQuery();
            registry.Register<IWorldQuery>(existing);
            using (var ctx = new FakeContext(registry, null, null, null, null))
            {
                new WorldFakeInstaller().Install(ctx);
                Assert.That(registry.Get<IWorldQuery>(), Is.SameAs(existing));
                ((FakeWorldStreaming)registry.Get<IWorldStreaming>()).Dispose();
            }
        }
    }
}
