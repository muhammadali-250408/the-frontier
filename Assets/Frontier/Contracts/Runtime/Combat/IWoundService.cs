using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Located wounds on one body (the player's, registered in the service registry as <c>IWoundService</c>;
    /// horses and NPCs may own their own). Turns hits into wounds, runs bleeding, infection and healing over game
    /// time, and applies treatments.
    /// <para>The health module decides which hits open which wound and calls <see cref="Open"/>; other modules
    /// (Survival for frostbite, a hazard for a fracture) may call it too. Bleeding and infection damage is dealt
    /// back through <see cref="IDamageable.TakeDamage"/> with <see cref="DamageType.Bleeding"/> or
    /// <see cref="DamageType.Disease"/> and <see cref="DamageFlags.OverTime"/>.</para>
    /// <para>Main thread only. Ticks on Core's tick scheduler at a slow rate (about 1 Hz) in game hours; Survival
    /// reads <see cref="TotalBleedingPerHour"/> and <see cref="ImpairmentOf"/> for stats and movement.</para>
    /// <para>Fake: <c>Frontier.Fakes.FakeWoundService</c> stores wounds, applies treatment flags by
    /// <see cref="TreatmentRules"/>, and only bleeds or heals when a test calls <c>Advance</c>.</para>
    /// </summary>
    public interface IWoundService
    {
        /// <summary>All open wounds, oldest first. Copies; changing them changes nothing.</summary>
        IReadOnlyList<WoundState> Wounds { get; }

        bool TryGet(int woundId, out WoundState wound);

        /// <summary>Opens a wound and returns its id. <paramref name="severity01"/> is clamped to 0–1.
        /// <paramref name="projectileRetained"/> marks a ball or arrowhead left inside.</summary>
        int Open(WoundType type, BodyRegion region, float severity01, string sourceId, bool projectileRetained = false);

        /// <summary>Applies one treatment and reports what happened. Does not touch the inventory.</summary>
        TreatmentOutcome Treat(in TreatmentRequest request);

        /// <summary>Sum of bleeding from all wounds, health points per game hour.</summary>
        float TotalBleedingPerHour { get; }

        /// <summary>How much wounds on this region hamper it, 0 fine to 1 useless. Legs: limp and no sprinting.
        /// Arms and hands: slower reload, more sway. <see cref="BodyRegion.None"/> gives the worst of all regions.</summary>
        float ImpairmentOf(BodyRegion region);

        /// <summary>Removes a wound without healing it (debug, scripted surgery). Returns false if it did not exist.</summary>
        bool Remove(int woundId);
    }
}
