using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Simulation level of detail, shared by animals and human NPCs.
    /// <list type="bullet">
    /// <item><b>Hero</b>: full behaviour, full perception, IK and animation.</item>
    /// <item><b>Near</b>: reduced tick rate, simplified perception, crowd movement.</item>
    /// <item><b>Far</b>: position on a coarse graph, schedule and needs only, no animation or perception.</item>
    /// <item><b>Abstract</b>: no agent object; only population counts per cell (<see cref="IPopulationService"/>).</item>
    /// </list>
    /// </summary>
    public enum SimLodTier
    {
        Hero = 0,
        Near = 1,
        Far = 2,
        Abstract = 3,
    }

    /// <summary>
    /// Ranges and tick intervals for each <see cref="SimLodTier"/>. Defaults follow the wildlife research
    /// (hero under 150 m, near to 600 m) and must be profiled. Each boundary has <see cref="HysteresisMetres"/>
    /// so agents near a boundary do not flip tiers every frame.
    /// </summary>
    [Serializable]
    public struct SimLodSettings
    {
        public float HeroRangeMetres;
        public float NearRangeMetres;
        /// <summary>Beyond this, or in an unloaded cell, an agent is Abstract.</summary>
        public float FarRangeMetres;
        public float HysteresisMetres;

        public float HeroTickSeconds;
        public float NearTickSeconds;
        public float FarTickSeconds;

        public static SimLodSettings Default => new SimLodSettings
        {
            HeroRangeMetres = 150f,
            NearRangeMetres = 600f,
            FarRangeMetres = 2000f,
            HysteresisMetres = 20f,
            HeroTickSeconds = 0f,     // every frame
            NearTickSeconds = 0.25f,  // 4 Hz
            FarTickSeconds = 2f,
        };

        /// <summary>Tick interval for a tier in seconds; 0 means every frame, +infinity means not ticked (Abstract).</summary>
        public float TickSecondsFor(SimLodTier tier)
        {
            switch (tier)
            {
                case SimLodTier.Hero: return HeroTickSeconds;
                case SimLodTier.Near: return NearTickSeconds;
                case SimLodTier.Far: return FarTickSeconds;
                default: return float.PositiveInfinity;
            }
        }

        /// <summary>The tier for an agent at <paramref name="distanceMetres"/> from the player, without hysteresis.</summary>
        public SimLodTier TierFor(float distanceMetres, bool cellLoaded)
        {
            if (!cellLoaded) return SimLodTier.Abstract;
            if (distanceMetres < HeroRangeMetres) return SimLodTier.Hero;
            if (distanceMetres < NearRangeMetres) return SimLodTier.Near;
            if (distanceMetres < FarRangeMetres) return SimLodTier.Far;
            return SimLodTier.Abstract;
        }

        /// <summary>
        /// Like <see cref="TierFor(float,bool)"/> but keeps <paramref name="current"/> unless the agent is more than
        /// <see cref="HysteresisMetres"/> past the boundary it would cross. An unloaded cell always means Abstract.
        /// </summary>
        public SimLodTier TierFor(float distanceMetres, bool cellLoaded, SimLodTier current)
        {
            var raw = TierFor(distanceMetres, cellLoaded);
            if (!cellLoaded || raw == current) return raw;
            // Moving to a coarser tier: require distance beyond boundary + hysteresis. Finer tier: beyond boundary - hysteresis.
            float shifted = raw > current ? distanceMetres - HysteresisMetres : distanceMetres + HysteresisMetres;
            var damped = TierFor(Mathf.Max(0f, shifted), true);
            return damped == current ? current : raw;
        }
    }

    /// <summary>
    /// Decides which tier each agent runs at. Owned by wildlife in Phase 0 and shared with NPCs. Reads the player
    /// position and loaded cells; publishes <see cref="AgentLodChanged"/> when an agent changes tier.
    /// Main thread only, re-evaluated at SimTick rate (not every frame).
    /// Fake: <c>FakeSimLodService</c> with a settable observer position and loaded-everywhere world.
    /// </summary>
    public interface ISimLodService
    {
        SimLodSettings Settings { get; }

        /// <summary>The point distances are measured from (normally the player camera), world metres.</summary>
        Vector3 ObserverPosition { get; }

        /// <summary>Tier something at <paramref name="position"/> would get, ignoring hysteresis.</summary>
        SimLodTier TierAt(Vector3 position);
    }
}
