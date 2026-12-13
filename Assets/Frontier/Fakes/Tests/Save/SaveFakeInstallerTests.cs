using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class SaveFakeInstallerTests
    {
        [Test]
        public void InstallsServiceStoreAndCommands()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(Services.Get<ISaveService>(), Is.InstanceOf<FakeSaveService>());
                Assert.That(Services.Get<IWorldObjectStateStore>(), Is.InstanceOf<FakeWorldObjectStateStore>());
                Assert.That(kernel.Saves.TryGet(FakeWorldObjectStateStore.Key, out _), Is.True);

                var save = kernel.Commands.Execute("save slot01 Test camp");
                Assert.That(save.Success, Is.True, save.Output);
                Assert.That(kernel.Commands.Execute("save.list").Output, Does.Contain("Test camp"));
                var load = kernel.Commands.Execute("load slot01");
                Assert.That(load.Success, Is.True, load.Output);
                Assert.That(kernel.Commands.Execute("load slot02").Success, Is.False);
                Assert.That(kernel.Commands.Execute("save BAD").Success, Is.False);
                Assert.That(kernel.Commands.Execute("save.delete slot01").Success, Is.True);
            }
        }

        [Test]
        public void EveryInstalledFakeSaves()
        {
            // Every saveable any fake registers must survive a JSON round trip through the shared format.
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var svc = Services.Get<ISaveService>();
                var saved = svc.Save(SaveSlotId.Quicksave);
                Assert.That(saved.Ok, Is.True, saved.ToString());
                var loaded = svc.Load(SaveSlotId.Quicksave);
                Assert.That(loaded.Ok, Is.True, loaded.ToString());
                Assert.That(loaded.FailedKeys, Is.Empty, string.Join(", ", loaded.FailedKeys));
            }
        }

        [Test]
        public void DisposingRemovesCommandsAndSaveable()
        {
            using (var kernel = GameKernel.Create())
            {
                FakeServices.InstallAll().Dispose();
                Assert.That(kernel.Commands.Execute("save").Success, Is.False);
                Assert.That(kernel.Saves.TryGet(FakeWorldObjectStateStore.Key, out _), Is.False);
            }
        }
    }
}
