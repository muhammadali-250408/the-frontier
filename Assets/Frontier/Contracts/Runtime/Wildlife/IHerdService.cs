using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// A herd, flock or pack. The leader decides when to move; followers catch up after finishing their action,
    /// so a herd never moves in lockstep. A herd shares an alarm: when one member is spooked the rest go Alert.
    /// </summary>
    public interface IHerd
    {
        /// <summary>Non-zero.</summary>
        int HerdId { get; }
        string SpeciesId { get; }

        /// <summary>0 if the herd currently has no leader (it picks a new one on its next tick).</summary>
        int LeaderAgentId { get; }

        IReadOnlyList<int> MemberAgentIds { get; }

        /// <summary>Average member position, metres.</summary>
        Vector3 Centroid { get; }

        /// <summary>Where the leader is heading, metres. Equals <see cref="Centroid"/> when the herd is settled.</summary>
        Vector3 Destination { get; }

        HerdRole RoleOf(int agentId);
    }

    /// <summary>
    /// Creates and tracks herds. Wildlife only writes; others read. Publishes <see cref="HerdLeaderChanged"/>.
    /// Main thread only. Fake: <c>FakeHerdService</c>, which promotes the oldest remaining member when the leader leaves.
    /// </summary>
    public interface IHerdService
    {
        bool TryGetHerd(int herdId, out IHerd herd);

        /// <summary>Clears <paramref name="results"/>, fills it with herds whose centroid is within the radius, returns the count.</summary>
        int QueryNearby(Vector3 centre, float radiusMetres, List<IHerd> results);
    }
}
