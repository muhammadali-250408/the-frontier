using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Core
{
    /// <summary>
    /// Default <see cref="IEventBus"/> implementation.
    /// <list type="bullet">
    /// <item>Publishing with no subscribers costs one dictionary lookup and does not allocate.</item>
    /// <item>Subscribing or unsubscribing from inside a handler is safe: changes apply to the next publish
    /// (an unsubscribed handler is also skipped for the rest of the current publish).</item>
    /// <item>Publishing from inside a handler is allowed and is delivered immediately (depth-first).
    /// Recursion deeper than <see cref="MaxPublishDepth"/> is treated as a bug and throws.</item>
    /// </list>
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        /// <summary>Guard against handlers that publish the event they are handling.</summary>
        public const int MaxPublishDepth = 32;

        private readonly Dictionary<Type, IChannel> _channels = new Dictionary<Type, IChannel>();
        private readonly Action<Exception> _onHandlerException;
        private int _publishDepth;

        /// <param name="onHandlerException">
        /// Called when a handler throws. Defaults to <c>UnityEngine.Debug.LogException</c>.
        /// Tests can pass a collector to assert on failures.
        /// </param>
        public EventBus(Action<Exception> onHandlerException = null)
        {
            _onHandlerException = onHandlerException ?? Debug.LogException;
        }

        public IDisposable Subscribe<T>(Action<T> handler, int order = 0) where T : struct, IGameEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var channel = GetOrCreateChannel<T>();
            var entry = channel.Add(handler, order);
            return new Subscription<T>(channel, entry);
        }

        public bool Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null) return false;
            return _channels.TryGetValue(typeof(T), out var c) && ((Channel<T>)c).Remove(handler);
        }

        public void Publish<T>(T evt) where T : struct, IGameEvent
        {
            if (!_channels.TryGetValue(typeof(T), out var c)) return;
            var channel = (Channel<T>)c;
            if (channel.Count == 0) return;

            if (_publishDepth >= MaxPublishDepth)
                throw new InvalidOperationException(
                    $"EventBus: publish depth exceeded {MaxPublishDepth} while publishing {typeof(T).Name}. " +
                    "A handler is probably re-publishing the event it handles.");

            _publishDepth++;
            try
            {
                channel.Dispatch(evt, _onHandlerException);
            }
            finally
            {
                _publishDepth--;
            }
        }

        public int SubscriberCount<T>() where T : struct, IGameEvent
        {
            return _channels.TryGetValue(typeof(T), out var c) ? c.Count : 0;
        }

        public void Clear()
        {
            foreach (var c in _channels.Values) c.Clear();
            _channels.Clear();
        }

        private Channel<T> GetOrCreateChannel<T>() where T : struct, IGameEvent
        {
            if (_channels.TryGetValue(typeof(T), out var c)) return (Channel<T>)c;
            var channel = new Channel<T>();
            _channels.Add(typeof(T), channel);
            return channel;
        }

        private interface IChannel
        {
            int Count { get; }
            void Clear();
        }

        private sealed class Entry<T>
        {
            public Action<T> Handler;
            public int Order;
            public long Sequence;
            public bool Removed;
        }

        private sealed class Channel<T> : IChannel where T : struct, IGameEvent
        {
            // Sorted by (Order, Sequence). Replaced, never mutated, while a dispatch is running.
            private List<Entry<T>> _entries = new List<Entry<T>>();
            private int _dispatching;
            // True while some running dispatch may be iterating _entries; the next write copies first.
            private bool _shared;
            private long _nextSequence;

            public int Count => _entries.Count;

            public Entry<T> Add(Action<T> handler, int order)
            {
                var entry = new Entry<T> { Handler = handler, Order = order, Sequence = _nextSequence++ };
                var list = WritableList();
                int i = list.Count;
                while (i > 0 && list[i - 1].Order > order) i--;
                list.Insert(i, entry);
                return entry;
            }

            public bool Remove(Action<T> handler)
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].Handler == handler) return RemoveEntry(_entries[i]);
                }
                return false;
            }

            public bool RemoveEntry(Entry<T> entry)
            {
                if (entry.Removed) return false;
                entry.Removed = true;
                WritableList().Remove(entry);
                return true;
            }

            public void Dispatch(T evt, Action<Exception> onException)
            {
                var snapshot = _entries;
                _shared = true;
                _dispatching++;
                try
                {
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        var entry = snapshot[i];
                        if (entry.Removed) continue;
                        try
                        {
                            entry.Handler(evt);
                        }
                        catch (Exception ex)
                        {
                            onException?.Invoke(ex);
                        }
                    }
                }
                finally
                {
                    _dispatching--;
                    if (_dispatching == 0) _shared = false;
                }
            }

            public void Clear()
            {
                foreach (var e in _entries) e.Removed = true;
                _entries = new List<Entry<T>>();
            }

            // Copy-on-write while dispatching so the running loop keeps a stable snapshot.
            private List<Entry<T>> WritableList()
            {
                if (_shared)
                {
                    _entries = new List<Entry<T>>(_entries);
                    _shared = false;
                }
                return _entries;
            }
        }

        private sealed class Subscription<T> : IDisposable where T : struct, IGameEvent
        {
            private Channel<T> _channel;
            private Entry<T> _entry;

            public Subscription(Channel<T> channel, Entry<T> entry)
            {
                _channel = channel;
                _entry = entry;
            }

            public void Dispose()
            {
                if (_channel == null) return;
                _channel.RemoveEntry(_entry);
                _channel = null;
                _entry = null;
            }
        }
    }
}
