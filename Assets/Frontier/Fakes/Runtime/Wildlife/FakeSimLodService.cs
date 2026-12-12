using System;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="ISimLodService"/> with a settable observer. Every cell counts as loaded unless
    /// <see cref="IsCellLoaded"/> is replaced.
    /// </summary>
    public sealed class FakeSimLodService : ISimLodService
    {
        public SimLodSettings Settings { get; set; } = SimLodSettings.Default;
        public Vector3 ObserverPosition { get; set; }

        /// <summary>Returns whether the cell containing a position is loaded. Defaults to always true.</summary>
        public Func<Vector3, bool> IsCellLoaded { get; set; } = _ => true;

        public SimLodTier TierAt(Vector3 position)
        {
            return Settings.TierFor(Vector3.Distance(ObserverPosition, position), IsCellLoaded(position));
        }
    }
}
