using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>An animal noticed a threat and switched to Alert or Flee. Audio, UI hints and tracking listen.</summary>
    public struct AnimalSpooked : IGameEvent
    {
        public int AgentId;
        public string SpeciesId;
        public Vector3 Position;
        public StimulusKind Cause;
        /// <summary>What spooked it, 0 if unknown.</summary>
        public int SourceId;
        public AnimalBehaviour NewBehaviour;
    }

    /// <summary>An animal died. Hunting spawns a carcass, population counts drop, scavengers are drawn in.</summary>
    public struct AnimalKilled : IGameEvent
    {
        public int AgentId;
        public string SpeciesId;
        public Vector3 Position;
        /// <summary>Killer's perceivable id, 0 for natural causes.</summary>
        public int KillerId;
    }

    /// <summary>An agent (animal or, later, NPC) moved to a different simulation tier.</summary>
    public struct AgentLodChanged : IGameEvent
    {
        public int AgentId;
        public SimLodTier From;
        public SimLodTier To;
    }

    /// <summary>A herd's leader changed (died, despawned or was replaced). NewLeaderAgentId is 0 if the herd dissolved.</summary>
    public struct HerdLeaderChanged : IGameEvent
    {
        public int HerdId;
        public int OldLeaderAgentId;
        public int NewLeaderAgentId;
    }

    /// <summary>A species count in a cell changed (hourly simulation, a kill, a fold-back on cell unload).</summary>
    public struct PopulationChanged : IGameEvent
    {
        public Vector2Int Cell;
        public string SpeciesId;
        public int OldCount;
        public int NewCount;
    }
}
