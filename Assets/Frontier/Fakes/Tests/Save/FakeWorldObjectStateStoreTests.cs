using System;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeWorldObjectStateStoreTests
    {
        [Test]
        public void StateAndRemovedMarks()
        {
            var store = new FakeWorldObjectStateStore();
            var tree = WorldObjectId.Derive("tree:cell(0,0):1");
            var camp = WorldObjectId.NewRandom();

            store.SetState(camp, "{\"Fuel\":3}");
            Assert.That(store.TryGetState(camp, out var json) && json == "{\"Fuel\":3}", Is.True);

            store.MarkRemoved(tree);
            Assert.That(store.IsRemoved(tree), Is.True);
            Assert.That(store.TryGetState(tree, out _), Is.False);
            Assert.That(store.Count, Is.EqualTo(2));

            store.SetState(tree, "{}");
            Assert.That(store.IsRemoved(tree), Is.False, "setting state clears the removed mark");

            Assert.That(store.Forget(camp), Is.True);
            Assert.That(store.Forget(camp), Is.False);
            Assert.Throws<ArgumentException>(() => store.SetState(WorldObjectId.None, "{}"));
        }

        [Test]
        public void SurvivesSaveAndLoad()
        {
            using (var kernel = GameKernel.Create())
            {
                var store = new FakeWorldObjectStateStore();
                kernel.Saves.Register(store);
                var svc = new FakeSaveService(kernel.Saves, kernel.Events, kernel.Clock);

                var felled = WorldObjectId.Derive("tree:cell(3,4):9");
                var camp = WorldObjectId.NewRandom();
                store.MarkRemoved(felled);
                store.SetState(camp, "{\"Fuel\":3}");
                Assert.That(svc.Save(SaveSlotId.Quicksave).Ok, Is.True);

                store.Clear();
                var r = svc.Load(SaveSlotId.Quicksave);
                Assert.That(r.Ok, Is.True, r.ToString());
                Assert.That(store.IsRemoved(felled), Is.True);
                Assert.That(store.TryGetState(camp, out var json) && json == "{\"Fuel\":3}", Is.True);
                Assert.That(store.Ids.Count, Is.EqualTo(2));
            }
        }
    }
}
