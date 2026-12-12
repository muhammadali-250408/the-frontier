using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// A live animal at Hero, Near or Far tier (Abstract animals are only counts in <see cref="IPopulationService"/>).
    /// Read by hunting, tracking, audio, UI and NPC hunters; only the wildlife module changes its state.
    /// Main thread only.
    /// Fake: <c>FakeAnimalAgent</c>, every property settable, <see cref="Perceive"/> records stimuli and raises fear.
    /// </summary>
    public interface IAnimalAgent
    {
        /// <summary>Same value as the agent's <see cref="IPerceivable.PerceivableId"/>. Non-zero.</summary>
        int AgentId { get; }

        /// <summary>Definition id, e.g. <c>species.elk</c>.</summary>
        string SpeciesId { get; }

        Vector3 Position { get; }
        AnimalBehaviour Behaviour { get; }
        AnimalNeeds Needs { get; }
        SimLodTier LodTier { get; }

        /// <summary>0 when not in a herd.</summary>
        int HerdId { get; }
        HerdRole HerdRole { get; }

        bool IsAlive { get; }

        /// <summary>How alarmed the animal is right now, 0 (unaware) to 1 (spooked and fleeing). Drives UI hints.</summary>
        float Awareness01 { get; }

        /// <summary>
        /// Feeds a stimulus in from outside the agent's own senses (a herd-mate's alarm call, a debug command,
        /// a test). Ignored when dead.
        /// </summary>
        void Perceive(PerceivedStimulus stimulus);
    }

    /// <summary>Lookup of live agents. Fake: <c>FakeAnimalRegistry</c>. Main thread only.</summary>
    public interface IAnimalRegistry
    {
        bool TryGet(int agentId, out IAnimalAgent agent);

        /// <summary>Clears <paramref name="results"/>, fills it with live agents within the radius, returns the count.</summary>
        int QueryNearby(Vector3 centre, float radiusMetres, System.Collections.Generic.List<IAnimalAgent> results);
    }
}
