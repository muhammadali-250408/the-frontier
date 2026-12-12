using System;

namespace Frontier.Core
{
    /// <summary>
    /// Holds one implementation per service interface. Modules talk to each other through interfaces
    /// registered here (continuous state you query: weather, time, terrain height), never through
    /// concrete types, singletons or <c>FindObjectOfType</c>.
    /// Register in Bootstrap (or a module installer); look up once and cache the result.
    /// </summary>
    public interface IServiceRegistry
    {
        /// <summary>Registers <paramref name="implementation"/> as the provider of <typeparamref name="T"/>. Throws if one is already registered.</summary>
        void Register<T>(T implementation) where T : class;

        /// <summary>Registers or replaces the provider of <typeparamref name="T"/> (for fakes and debug overrides).</summary>
        void Replace<T>(T implementation) where T : class;

        /// <summary>Removes the provider of <typeparamref name="T"/>. If <paramref name="expected"/> is given, only removes it when it is that instance.</summary>
        bool Unregister<T>(T expected = null) where T : class;

        /// <summary>Returns the provider of <typeparamref name="T"/> or throws <see cref="ServiceNotFoundException"/>.</summary>
        T Get<T>() where T : class;

        bool TryGet<T>(out T service) where T : class;

        bool IsRegistered<T>() where T : class;

        bool IsRegistered(Type serviceType);

        /// <summary>Removes every registration.</summary>
        void Clear();
    }

    public sealed class ServiceNotFoundException : Exception
    {
        public Type ServiceType { get; }

        public ServiceNotFoundException(Type serviceType)
            : base($"No service registered for {serviceType.FullName}. " +
                   "Register it in Bootstrap, or register a fake in your test setup.")
        {
            ServiceType = serviceType;
        }
    }
}
