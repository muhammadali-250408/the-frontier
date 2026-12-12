using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="IHerdService"/> whose herds are built by tests or <see cref="FakeSpawnDirector"/>. Centroids come
    /// from the agent registry when one is given, otherwise stay where they were set. When the leader is removed the
    /// earliest-added remaining member becomes leader and <see cref="HerdLeaderChanged"/> is published on the bus
    /// (if given) and raised on <see cref="LeaderChanged"/>.
    /// </summary>
    public sealed class FakeHerdService : IHerdService
    {
        private readonly Dictionary<int, FakeHerd> herds = new Dictionary<int, FakeHerd>();
        private readonly List<int> order = new List<int>();
        private readonly IAnimalRegistry agents;
        private readonly IEventBus events;
        private int nextId = 1;

        public FakeHerdService(IAnimalRegistry agents = null, IEventBus events = null)
        {
            this.agents = agents;
            this.events = events;
        }

        public event Action<HerdLeaderChanged> LeaderChanged;

        public FakeHerd CreateHerd(string speciesId, IReadOnlyList<int> memberAgentIds, Vector3 centroid)
        {
            var herd = new FakeHerd(nextId++, speciesId, this);
            for (int i = 0; i < memberAgentIds.Count; i++) herd.Members.Add(memberAgentIds[i]);
            herd.LeaderAgentId = memberAgentIds.Count > 0 ? memberAgentIds[0] : 0;
            herd.StoredCentroid = centroid;
            herd.Destination = centroid;
            herds.Add(herd.HerdId, herd);
            order.Add(herd.HerdId);
            return herd;
        }

        /// <summary>Removes a member; promotes a new leader if needed; removes the herd once empty.</summary>
        public bool RemoveMember(int herdId, int agentId)
        {
            if (!herds.TryGetValue(herdId, out var herd) || !herd.Members.Remove(agentId)) return false;
            if (herd.LeaderAgentId == agentId)
            {
                int newLeader = herd.Members.Count > 0 ? herd.Members[0] : 0;
                herd.LeaderAgentId = newLeader;
                var e = new HerdLeaderChanged { HerdId = herdId, OldLeaderAgentId = agentId, NewLeaderAgentId = newLeader };
                events?.Publish(e);
                LeaderChanged?.Invoke(e);
            }
            if (herd.Members.Count == 0)
            {
                herds.Remove(herdId);
                order.Remove(herdId);
            }
            return true;
        }

        public bool TryGetHerd(int herdId, out IHerd herd)
        {
            bool found = herds.TryGetValue(herdId, out var h);
            herd = h;
            return found;
        }

        public int QueryNearby(Vector3 centre, float radiusMetres, List<IHerd> results)
        {
            results.Clear();
            float r2 = radiusMetres * radiusMetres;
            for (int i = 0; i < order.Count; i++)
            {
                var h = herds[order[i]];
                if ((h.Centroid - centre).sqrMagnitude <= r2) results.Add(h);
            }
            return results.Count;
        }

        internal Vector3 ComputeCentroid(FakeHerd herd)
        {
            if (agents == null || herd.Members.Count == 0) return herd.StoredCentroid;
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < herd.Members.Count; i++)
                if (agents.TryGet(herd.Members[i], out var a)) { sum += a.Position; n++; }
            return n > 0 ? sum / n : herd.StoredCentroid;
        }

        public sealed class FakeHerd : IHerd
        {
            private readonly FakeHerdService owner;

            internal FakeHerd(int herdId, string speciesId, FakeHerdService owner)
            {
                HerdId = herdId;
                SpeciesId = speciesId;
                this.owner = owner;
            }

            internal readonly List<int> Members = new List<int>();
            internal Vector3 StoredCentroid;

            public int HerdId { get; }
            public string SpeciesId { get; }
            public int LeaderAgentId { get; set; }
            public IReadOnlyList<int> MemberAgentIds => Members;
            public Vector3 Centroid => owner.ComputeCentroid(this);
            public Vector3 Destination { get; set; }

            /// <summary>Leader, then Follower for every other member; Solitary for non-members.</summary>
            public HerdRole RoleOf(int agentId)
            {
                if (!Members.Contains(agentId)) return HerdRole.Solitary;
                return agentId == LeaderAgentId ? HerdRole.Leader : HerdRole.Follower;
            }
        }
    }
}
