using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// How a species senses the world. Lives inside the species definition asset; kept a plain struct so perception
    /// code and tests do not need a ScriptableObject.
    /// </summary>
    [Serializable]
    public struct SensesProfile
    {
        [Tooltip("Furthest distance at which a fully visible, moving target can be seen, metres.")]
        public float SightRangeMetres;

        [Tooltip("Total horizontal field of view, degrees. Prey ~300, predators ~180.")]
        [Range(1f, 360f)] public float FieldOfViewDegrees;

        [Tooltip("0 = sees still and moving targets equally, 1 = practically only sees motion.")]
        [Range(0f, 1f)] public float MotionSensitivity01;

        [Tooltip("Quietest level the species hears, dB at the ear. Deer ~10, humans ~20.")]
        public float HearingThresholdDb;

        [Tooltip("Multiplier on scent samples. Elk and bears ~1, birds ~0.")]
        [Range(0f, 1f)] public float ScentSensitivity01;

        public static SensesProfile DefaultPrey => new SensesProfile
        {
            SightRangeMetres = 200f,
            FieldOfViewDegrees = 300f,
            MotionSensitivity01 = 0.7f,
            HearingThresholdDb = 10f,
            ScentSensitivity01 = 1f,
        };

        /// <summary>
        /// True if <paramref name="target"/> lies inside the view cone and range from <paramref name="eye"/> facing
        /// <paramref name="forward"/>. Horizontal (XZ) angle only; occlusion and lighting are the caller's job.
        /// </summary>
        public bool InViewCone(Vector3 eye, Vector3 forward, Vector3 target)
        {
            Vector3 to = target - eye;
            if (to.sqrMagnitude > SightRangeMetres * SightRangeMetres) return false;
            var toFlat = new Vector2(to.x, to.z);
            var fwdFlat = new Vector2(forward.x, forward.z);
            if (toFlat.sqrMagnitude < 1e-6f) return true;
            if (fwdFlat.sqrMagnitude < 1e-6f) return FieldOfViewDegrees >= 360f;
            return Vector2.Angle(fwdFlat, toFlat) <= FieldOfViewDegrees * 0.5f;
        }
    }

    /// <summary>
    /// The species tuning shared between the Hero agent and the lower LOD tiers. <see cref="SpeciesDefinition"/>
    /// holds one of these, so perception code and tests can use the struct without an asset.
    /// </summary>
    [Serializable]
    public struct SpeciesTraits
    {
        public SensesProfile Senses;
        public AnimalNeedRates NeedRates;

        [Tooltip("Typical group size. 1 = solitary.")]
        [Min(1)] public int TypicalGroupSize;

        [Tooltip("Radius the species roams around its home point, metres.")]
        public float HomeRangeMetres;

        [Tooltip("Flight distance from a seen threat, metres. Inside this the animal flees rather than watches.")]
        public float FlightDistanceMetres;

        public bool IsPredator;

        public bool IsHerding => TypicalGroupSize > 1;

        /// <summary>A herd of mid-sized grazers (elk, mule deer).</summary>
        public static SpeciesTraits DefaultGrazer => new SpeciesTraits
        {
            Senses = SensesProfile.DefaultPrey,
            NeedRates = AnimalNeedRates.DefaultGrazer,
            TypicalGroupSize = 8,
            HomeRangeMetres = 1500f,
            FlightDistanceMetres = 80f,
            IsPredator = false,
        };

        /// <summary>A solitary ambush predator (cougar).</summary>
        public static SpeciesTraits DefaultSolitaryPredator => new SpeciesTraits
        {
            Senses = new SensesProfile
            {
                SightRangeMetres = 150f,
                FieldOfViewDegrees = 200f,
                MotionSensitivity01 = 0.5f,
                HearingThresholdDb = 5f,
                ScentSensitivity01 = 0.6f,
            },
            NeedRates = new AnimalNeedRates { HungerPerHour = 1f / 48f, ThirstPerHour = 1f / 24f, FatiguePerHour = 1f / 14f, FearDecayPerHour = 3f },
            TypicalGroupSize = 1,
            HomeRangeMetres = 5000f,
            FlightDistanceMetres = 30f,
            IsPredator = true,
        };
    }
}
