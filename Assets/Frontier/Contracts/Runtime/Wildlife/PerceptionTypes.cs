using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>The three senses an animal (and later an NPC) perceives the world with.</summary>
    public enum StimulusKind
    {
        Sight = 0,
        Sound = 1,
        Scent = 2,
    }

    /// <summary>What made a noise. Species react differently (elk ignore birdsong but bolt at gunshots).</summary>
    public enum NoiseKind
    {
        Other = 0,
        Footstep = 1,
        Gunshot = 2,
        Voice = 3,
        AnimalCall = 4,
        Impact = 5,
        Chopping = 6,
        Fire = 7,
        Wagon = 8,
    }

    /// <summary>What a perceivable thing is, so prey can tell a cougar from a cow.</summary>
    public enum PerceivableKind
    {
        Unknown = 0,
        Player = 1,
        Human = 2,
        Horse = 3,
        Predator = 4,
        Prey = 5,
        Livestock = 6,
    }

    /// <summary>
    /// One thing an agent noticed. Produced by the agent's own sensing (sight, polling <see cref="INoiseService"/>
    /// and <see cref="IScentService"/>) and handed to <see cref="IAnimalAgent.Perceive"/>.
    /// <para><see cref="SourceId"/> is the emitter's <see cref="IPerceivable.PerceivableId"/>; 0 means unknown source.</para>
    /// </summary>
    public struct PerceivedStimulus
    {
        public StimulusKind Kind;
        public int SourceId;
        public PerceivableKind SourceKind;
        /// <summary>Where the agent believes the stimulus came from, world space metres.</summary>
        public Vector3 SourcePosition;
        /// <summary>How strongly it was perceived, 0 (barely) to 1 (unmistakable).</summary>
        public float Strength01;
        /// <summary>Only set for <see cref="StimulusKind.Sound"/>.</summary>
        public NoiseKind NoiseKind;
        /// <summary>Game time in seconds since session start (Time.timeAsDouble is fine in Phase 0).</summary>
        public double TimeSeconds;

        public PerceivedStimulus(StimulusKind kind, int sourceId, PerceivableKind sourceKind, Vector3 sourcePosition,
            float strength01, double timeSeconds, NoiseKind noiseKind = NoiseKind.Other)
        {
            Kind = kind;
            SourceId = sourceId;
            SourceKind = sourceKind;
            SourcePosition = sourcePosition;
            Strength01 = Mathf.Clamp01(strength01);
            NoiseKind = noiseKind;
            TimeSeconds = timeSeconds;
        }
    }
}
