using System;
using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>
    /// Collects subscription tokens so a component can drop them all at once.
    /// <code>
    /// private readonly EventSubscriptions _subs = new EventSubscriptions();
    /// void OnEnable()  { _subs.Add(Services.Events.Subscribe&lt;DayStarted&gt;(OnDayStarted)); }
    /// void OnDisable() { _subs.Dispose(); }
    /// </code>
    /// Reusable: after <see cref="Dispose"/> you can add new subscriptions again.
    /// </summary>
    public sealed class EventSubscriptions : IDisposable
    {
        private readonly List<IDisposable> _tokens = new List<IDisposable>();

        public int Count => _tokens.Count;

        public void Add(IDisposable token)
        {
            if (token != null) _tokens.Add(token);
        }

        public void Dispose()
        {
            for (int i = _tokens.Count - 1; i >= 0; i--) _tokens[i].Dispose();
            _tokens.Clear();
        }
    }
}
