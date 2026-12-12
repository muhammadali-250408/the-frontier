using System;

namespace Frontier.Core
{
    /// <summary>
    /// Typed, synchronous publish/subscribe bus for discrete "this happened" events.
    /// Main thread only. Handlers run immediately, in ascending <c>order</c>, then in subscription order.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// Subscribe to events of type <typeparamref name="T"/>. Dispose the returned token to unsubscribe
        /// (for MonoBehaviours, do it in <c>OnDisable</c>, or use <see cref="EventSubscriptions"/>).
        /// </summary>
        /// <param name="handler">Called for every published event of this type.</param>
        /// <param name="order">Lower runs first. Default 0. Use sparingly (for example, save or logging hooks).</param>
        IDisposable Subscribe<T>(Action<T> handler, int order = 0) where T : struct, IGameEvent;

        /// <summary>Removes a handler that was passed to <see cref="Subscribe{T}"/>. Returns false if it was not subscribed.</summary>
        bool Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent;

        /// <summary>
        /// Delivers <paramref name="evt"/> to every current subscriber of <typeparamref name="T"/>.
        /// A handler that throws is logged and skipped; the remaining handlers still run.
        /// </summary>
        void Publish<T>(T evt) where T : struct, IGameEvent;

        /// <summary>Number of live subscribers for <typeparamref name="T"/>. Intended for tests and the debug console.</summary>
        int SubscriberCount<T>() where T : struct, IGameEvent;

        /// <summary>Removes every subscriber of every event type.</summary>
        void Clear();
    }
}
