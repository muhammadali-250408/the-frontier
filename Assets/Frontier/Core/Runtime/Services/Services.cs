using System;
using UnityEngine;

namespace Frontier.Core
{
    /// <summary>
    /// Static access point for the active <see cref="IServiceRegistry"/> and the global <see cref="IEventBus"/>.
    /// <code>
    /// var weather = Services.Get&lt;IWeatherService&gt;();            // cache it
    /// Services.Events.Publish(new ItemCrafted { ... });
    /// </code>
    /// Bootstrap owns the real registry. Tests call <see cref="Push"/> to get a clean, isolated
    /// registry and bus, and dispose the returned scope in TearDown.
    /// State is reset on play-mode entry, so this also works with "Enter Play Mode Options" (no domain reload).
    /// </summary>
    public static class Services
    {
        private static IServiceRegistry _registry;
        private static IEventBus _events;

        /// <summary>The active registry. Created on first use if Bootstrap has not installed one.</summary>
        public static IServiceRegistry Registry
        {
            get
            {
                if (_registry == null) Install(new ServiceRegistry(), new EventBus());
                return _registry;
            }
        }

        /// <summary>The global event bus. Also registered in <see cref="Registry"/> as <see cref="IEventBus"/>.</summary>
        public static IEventBus Events
        {
            get
            {
                if (_registry == null) Install(new ServiceRegistry(), new EventBus());
                return _events;
            }
        }

        public static T Get<T>() where T : class => Registry.Get<T>();

        public static bool TryGet<T>(out T service) where T : class => Registry.TryGet(out service);

        public static void Register<T>(T implementation) where T : class => Registry.Register(implementation);

        public static void Replace<T>(T implementation) where T : class => Registry.Replace(implementation);

        public static bool Unregister<T>(T expected = null) where T : class => Registry.Unregister(expected);

        /// <summary>
        /// Makes <paramref name="registry"/> and <paramref name="events"/> the active pair and registers the bus
        /// as <see cref="IEventBus"/> in the registry. Bootstrap calls this once at startup.
        /// </summary>
        public static void Install(IServiceRegistry registry, IEventBus events)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _events = events ?? throw new ArgumentNullException(nameof(events));
            if (!registry.IsRegistered<IEventBus>()) registry.Register(events);
        }

        /// <summary>
        /// Installs a fresh registry and bus (or the ones given) and returns a scope that restores the
        /// previous pair when disposed. Use in test SetUp/TearDown so tests never share global state.
        /// </summary>
        public static IDisposable Push(IServiceRegistry registry = null, IEventBus events = null)
        {
            var scope = new Scope(_registry, _events);
            Install(registry ?? new ServiceRegistry(), events ?? new EventBus());
            return scope;
        }

        /// <summary>Drops the active registry and bus. The next access creates new empty ones.</summary>
        public static void Reset()
        {
            _events?.Clear();
            _registry?.Clear();
            _registry = null;
            _events = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlayModeEnter() => Reset();

        private sealed class Scope : IDisposable
        {
            private readonly IServiceRegistry _previousRegistry;
            private readonly IEventBus _previousEvents;
            private bool _disposed;

            public Scope(IServiceRegistry previousRegistry, IEventBus previousEvents)
            {
                _previousRegistry = previousRegistry;
                _previousEvents = previousEvents;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _registry = _previousRegistry;
                _events = _previousEvents;
            }
        }
    }
}
