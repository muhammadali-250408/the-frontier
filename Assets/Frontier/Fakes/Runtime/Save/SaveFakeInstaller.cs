using System;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Offers <see cref="FakeSaveService"/> (in-memory storage) and <see cref="FakeWorldObjectStateStore"/> when the
    /// real ones are missing, and registers the store with the kernel's <see cref="ISaveRegistry"/>. Order 100 so
    /// every other fake (and its saveables) exists first.
    /// </summary>
    public sealed class SaveFakeInstaller : IFakeInstaller
    {
        public int Order => 100;

        public void Install(FakeContext ctx)
        {
            if (!ctx.Registry.TryGet(out ISaveRegistry saves))
            {
                Log.Warn("Fakes", "No ISaveRegistry registered; save fakes skipped.");
                return;
            }

            bool hadStore = ctx.Registry.IsRegistered<IWorldObjectStateStore>();
            var store = ctx.Offer<IWorldObjectStateStore>(() => new FakeWorldObjectStateStore());
            if (!hadStore && store is FakeWorldObjectStateStore fakeStore)
            {
                saves.Register(fakeStore);
                ctx.Track(new Unregister(saves, fakeStore));
            }

            bool hadService = ctx.Registry.IsRegistered<ISaveService>();
            var service = ctx.Offer<ISaveService>(() => new FakeSaveService(saves, ctx.Events, ctx.Clock));
            if (!hadService && service is FakeSaveService fake) fake.RegisterCommands(ctx);
        }

        private sealed class Unregister : IDisposable
        {
            private readonly ISaveRegistry _registry;
            private readonly ISaveable _saveable;
            public Unregister(ISaveRegistry registry, ISaveable saveable) { _registry = registry; _saveable = saveable; }
            public void Dispose() => _registry.Unregister(_saveable);
        }
    }
}
