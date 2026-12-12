using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>Dictionary-backed <see cref="IAnimalRegistry"/>. Dead agents are skipped by queries but stay gettable.</summary>
    public sealed class FakeAnimalRegistry : IAnimalRegistry
    {
        private readonly Dictionary<int, IAnimalAgent> agents = new Dictionary<int, IAnimalAgent>();
        private readonly List<int> order = new List<int>();

        public int Count => agents.Count;

        public void Add(IAnimalAgent agent)
        {
            if (agents.ContainsKey(agent.AgentId)) return;
            agents.Add(agent.AgentId, agent);
            order.Add(agent.AgentId);
        }

        public bool Remove(int agentId)
        {
            if (!agents.Remove(agentId)) return false;
            order.Remove(agentId);
            return true;
        }

        public bool TryGet(int agentId, out IAnimalAgent agent) => agents.TryGetValue(agentId, out agent);

        public int QueryNearby(Vector3 centre, float radiusMetres, List<IAnimalAgent> results)
        {
            results.Clear();
            float r2 = radiusMetres * radiusMetres;
            for (int i = 0; i < order.Count; i++)
            {
                var a = agents[order[i]];
                if (a.IsAlive && (a.Position - centre).sqrMagnitude <= r2) results.Add(a);
            }
            return results.Count;
        }
    }
}
