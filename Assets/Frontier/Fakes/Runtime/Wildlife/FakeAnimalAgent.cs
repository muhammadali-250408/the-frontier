using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="IAnimalAgent"/> and <see cref="IPerceivable"/> with public setters. <see cref="Perceive"/> records
    /// the stimulus, raises <see cref="Awareness01"/> and fear to at least the stimulus strength, and switches to
    /// <see cref="AnimalBehaviour.Alert"/> (strength ≥ <see cref="AlertThreshold01"/>) or
    /// <see cref="AnimalBehaviour.Flee"/> (strength ≥ <see cref="FleeThreshold01"/>), publishing <see cref="AnimalSpooked"/>
    /// on <see cref="Events"/> when the behaviour changes. <see cref="Kill"/> publishes <see cref="AnimalKilled"/>.
    /// No other behaviour.
    /// </summary>
    public sealed class FakeAnimalAgent : IAnimalAgent, IPerceivable
    {
        private readonly List<PerceivedStimulus> perceived = new List<PerceivedStimulus>();
        private AnimalNeeds needs;

        public FakeAnimalAgent(int agentId, string speciesId, Vector3 position)
        {
            AgentId = agentId;
            SpeciesId = speciesId;
            Position = position;
            IsAlive = true;
        }

        public int AgentId { get; }
        public string SpeciesId { get; }
        public Vector3 Position { get; set; }
        public AnimalBehaviour Behaviour { get; set; } = AnimalBehaviour.Graze;
        public AnimalNeeds Needs { get => needs; set => needs = value; }
        public SimLodTier LodTier { get; set; } = SimLodTier.Hero;
        public int HerdId { get; set; }
        public HerdRole HerdRole { get; set; } = HerdRole.Solitary;
        public bool IsAlive { get; private set; }
        public float Awareness01 { get; set; }

        /// <summary>Bus to publish on; null publishes nothing.</summary>
        public IEventBus Events { get; set; }

        public float AlertThreshold01 { get; set; } = 0.2f;
        public float FleeThreshold01 { get; set; } = 0.6f;

        public IReadOnlyList<PerceivedStimulus> Perceived => perceived;

        // IPerceivable
        int IPerceivable.PerceivableId => AgentId;
        public PerceivableKind Kind { get; set; } = PerceivableKind.Prey;
        public Vector3 VelocityMetresPerSecond { get; set; }
        public float Visibility01 { get; set; } = 1f;

        public void Perceive(PerceivedStimulus stimulus)
        {
            if (!IsAlive) return;
            perceived.Add(stimulus);
            Awareness01 = Mathf.Max(Awareness01, stimulus.Strength01);
            needs.Fear01 = Mathf.Max(needs.Fear01, stimulus.Strength01);
            var before = Behaviour;
            if (stimulus.Strength01 >= FleeThreshold01) Behaviour = AnimalBehaviour.Flee;
            else if (stimulus.Strength01 >= AlertThreshold01 && Behaviour != AnimalBehaviour.Flee) Behaviour = AnimalBehaviour.Alert;
            if (Behaviour != before)
                Events?.Publish(new AnimalSpooked
                {
                    AgentId = AgentId, SpeciesId = SpeciesId, Position = Position,
                    Cause = stimulus.Kind, SourceId = stimulus.SourceId, NewBehaviour = Behaviour,
                });
        }

        /// <param name="killerId">Killer's perceivable id, 0 for natural causes.</param>
        public void Kill(int killerId = 0)
        {
            if (!IsAlive) return;
            IsAlive = false;
            Behaviour = AnimalBehaviour.Dead;
            Awareness01 = 0f;
            Events?.Publish(new AnimalKilled { AgentId = AgentId, SpeciesId = SpeciesId, Position = Position, KillerId = killerId });
        }
    }
}
