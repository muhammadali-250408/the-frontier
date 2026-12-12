using System;
using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>Default <see cref="IServiceRegistry"/>. Main thread only.</summary>
    public sealed class ServiceRegistry : IServiceRegistry
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public int Count => _services.Count;

        public void Register<T>(T implementation) where T : class
        {
            if (implementation == null) throw new ArgumentNullException(nameof(implementation));
            if (_services.TryGetValue(typeof(T), out var existing))
                throw new InvalidOperationException(
                    $"Service {typeof(T).FullName} is already registered ({existing.GetType().FullName}). " +
                    "Use Replace<T>() to swap it on purpose.");
            _services.Add(typeof(T), implementation);
        }

        public void Replace<T>(T implementation) where T : class
        {
            if (implementation == null) throw new ArgumentNullException(nameof(implementation));
            _services[typeof(T)] = implementation;
        }

        public bool Unregister<T>(T expected = null) where T : class
        {
            if (!_services.TryGetValue(typeof(T), out var existing)) return false;
            if (expected != null && !ReferenceEquals(existing, expected)) return false;
            return _services.Remove(typeof(T));
        }

        public T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var s)) return (T)s;
            throw new ServiceNotFoundException(typeof(T));
        }

        public bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var s))
            {
                service = (T)s;
                return true;
            }
            service = null;
            return false;
        }

        public bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

        public bool IsRegistered(Type serviceType) => serviceType != null && _services.ContainsKey(serviceType);

        public void Clear() => _services.Clear();
    }
}
