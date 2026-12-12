using System;
using System.Collections.Generic;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>What a fake installer gets: the registry and the core services, plus bookkeeping for cleanup.</summary>
    public sealed class FakeContext : IDisposable
    {
        public IServiceRegistry Registry { get; }
        public IEventBus Events { get; }
        public IGameClock Clock { get; }
        public ITickScheduler Ticks { get; }
        public IDebugCommands Commands { get; }

        private readonly List<IDisposable> _handles = new List<IDisposable>();
        private readonly List<string> _installed = new List<string>();

        public FakeContext(IServiceRegistry registry, IEventBus events, IGameClock clock, ITickScheduler ticks, IDebugCommands commands)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Events = events;
            Clock = clock;
            Ticks = ticks;
            Commands = commands;
        }

        /// <summary>Build a context from whatever the active <see cref="Services"/> registry holds.</summary>
        public static FakeContext FromServices()
        {
            var r = Services.Registry;
            r.TryGet(out IGameClock clock);
            r.TryGet(out ITickScheduler ticks);
            r.TryGet(out IDebugCommands commands);
            return new FakeContext(r, Services.Events, clock, ticks, commands);
        }

        /// <summary>Names of the services this context registered (for the debug console and logs).</summary>
        public IReadOnlyList<string> Installed => _installed;

        /// <summary>
        /// Register <paramref name="create"/>() as <typeparamref name="T"/> only if nothing is registered yet, so a
        /// real implementation registered earlier wins. Returns the instance now registered (real or fake).
        /// </summary>
        public T Offer<T>(Func<T> create) where T : class
        {
            if (Registry.TryGet(out T existing)) return existing;
            var instance = create();
            Registry.Register(instance);
            _installed.Add(typeof(T).Name + " -> " + instance.GetType().Name);
            if (instance is IDisposable d) _handles.Add(d);
            return instance;
        }

        /// <summary>Keep a subscription, tick registration or command handle; disposed with the context.</summary>
        public void Track(IDisposable handle)
        {
            if (handle != null) _handles.Add(handle);
        }

        /// <summary>Register a debug command if a command registry exists.</summary>
        public void Command(string name, string usage, Func<string[], string> handler)
        {
            if (Commands != null) Track(Commands.Register(name, usage, handler));
        }

        public void Dispose()
        {
            for (int i = _handles.Count - 1; i >= 0; i--)
            {
                try { _handles[i].Dispose(); }
                catch (Exception e) { Log.Exception(e); }
            }
            _handles.Clear();
        }
    }
}
