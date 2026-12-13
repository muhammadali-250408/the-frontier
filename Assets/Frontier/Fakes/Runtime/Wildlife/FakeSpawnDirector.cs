using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="ISpawnDirector"/> that creates <see cref="FakeAnimalAgent"/>s. Species must be added with
    /// <see cref="AddSpecies"/> first. Agents are placed deterministically on a ring of
    /// <see cref="SpacingMetres"/> around the spawn point (first one exactly on it); two or more of a herding species
    /// become one herd led by the first agent. Agent ids start at <see cref="FirstAgentId"/> and count up.
    /// </summary>
    public sealed class FakeSpawnDirector : ISpawnDirector
    {
        public const int FirstAgentId = 1000;

        private readonly Dictionary<string, SpeciesTraits> species = new Dictionary<string, SpeciesTraits>(System.StringComparer.Ordinal);
        private readonly FakeAnimalRegistry agents;
        private readonly FakeHerdService herds;
        private readonly FakePerceivableRegistry perceivables;
        private int nextAgentId = FirstAgentId;

        private readonly IEventBus events;

        public FakeSpawnDirector(FakeAnimalRegistry agents, FakeHerdService herds, FakePerceivableRegistry perceivables = null,
            IEventBus events = null)
        {
            this.agents = agents;
            this.herds = herds;
            this.perceivables = perceivables;
            this.events = events;
        }

        public float SpacingMetres { get; set; } = 3f;

        public void AddSpecies(string speciesId, SpeciesTraits traits) => species[speciesId] = traits;

        public void AddSpecies(SpeciesDefinition definition) => species[definition.Id] = definition.Traits;

        public bool HasSpecies(string speciesId) => speciesId != null && species.ContainsKey(speciesId);

        /// <summary>Species ids known to this director, sorted.</summary>
        public List<string> SpeciesIds()
        {
            var ids = new List<string>(species.Keys);
            ids.Sort(System.StringComparer.Ordinal);
            return ids;
        }

        public int Spawn(string speciesId, Vector3 position, int count)
        {
            if (count < 1 || speciesId == null || !species.TryGetValue(speciesId, out var traits)) return 0;

            var ids = new List<int>(count);
            var spawned = new List<FakeAnimalAgent>(count);
            for (int i = 0; i < count; i++)
            {
                var agent = new FakeAnimalAgent(nextAgentId++, speciesId, PlacementFor(position, i, count))
                {
                    Kind = traits.IsPredator ? PerceivableKind.Predator : PerceivableKind.Prey,
                    Events = events,
                };
                agents.Add(agent);
                perceivables?.Register(agent);
                ids.Add(agent.AgentId);
                spawned.Add(agent);
            }

            if (!traits.IsHerding || count < 2) return ids[0];

            var herd = herds.CreateHerd(speciesId, ids, position);
            for (int i = 0; i < spawned.Count; i++)
            {
                spawned[i].HerdId = herd.HerdId;
                spawned[i].HerdRole = herd.RoleOf(spawned[i].AgentId);
            }
            return herd.HerdId;
        }

        public bool Despawn(int agentId)
        {
            if (!agents.TryGet(agentId, out var agent)) return false;
            if (agent.HerdId != 0) herds.RemoveMember(agent.HerdId, agentId);
            if (agent is IPerceivable p) perceivables?.Unregister(p);
            return agents.Remove(agentId);
        }

        private Vector3 PlacementFor(Vector3 centre, int index, int count)
        {
            if (index == 0) return centre;
            float angle = (index - 1) * Mathf.PI * 2f / Mathf.Max(1, count - 1);
            return centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * SpacingMetres;
        }
    }
}
