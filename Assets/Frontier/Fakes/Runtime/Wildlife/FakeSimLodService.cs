using System;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="ISimLodService"/> with a settable observer. Every cell counts as loaded unless
    /// <see cref="IsCellLoaded"/> is replaced. <see cref="Update"/> re-tiers a fake agent with hysteresis and
    /// publishes <see cref="AgentLodChanged"/>.
    /// </summary>
    public sealed class FakeSimLodService : ISimLodService
    {
        private readonly IEventBus events;

        public FakeSimLodService(IEventBus events = null)
        {
            this.events = events;
        }

        public SimLodSettings Settings { get; set; } = SimLodSettings.Default;
        public Vector3 ObserverPosition { get; set; }

        /// <summary>Returns whether the cell containing a position is loaded. Defaults to always true.</summary>
        public Func<Vector3, bool> IsCellLoaded { get; set; } = _ => true;

        public SimLodTier TierAt(Vector3 position)
        {
            return Settings.TierFor(Vector3.Distance(ObserverPosition, position), IsCellLoaded(position));
        }

        /// <summary>Moves <paramref name="agent"/> to its tier (with hysteresis). Returns true if it changed.</summary>
        public bool Update(FakeAnimalAgent agent)
        {
            var from = agent.LodTier;
            var to = Settings.TierFor(Vector3.Distance(ObserverPosition, agent.Position), IsCellLoaded(agent.Position), from);
            if (to == from) return false;
            agent.LodTier = to;
            events?.Publish(new AgentLodChanged { AgentId = agent.AgentId, From = from, To = to });
            return true;
        }
    }
}
