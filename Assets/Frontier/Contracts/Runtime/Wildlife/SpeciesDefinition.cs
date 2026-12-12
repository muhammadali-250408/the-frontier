using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// One animal species (<c>species.elk</c>, <c>species.cougar</c>). Holds the <see cref="SpeciesTraits"/> every
    /// LOD tier reads; prefabs, animation, audio and harvest yields hang off this asset in later workstreams.
    /// Assets live in <c>Assets/Frontier/Wildlife/Data/</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Wildlife/Species Definition", fileName = "Species_New", order = 0)]
    public class SpeciesDefinition : Definition
    {
        public const string Prefix = "species";

        [SerializeField] private SpeciesTraits traits = SpeciesTraits.DefaultGrazer;

        public override string IdPrefix => Prefix;

        public SpeciesTraits Traits => traits;

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            var s = traits.Senses;
            if (s.SightRangeMetres <= 0f) errors.Add($"{Describe()}: sight range must be above 0 m.");
            if (s.FieldOfViewDegrees <= 0f || s.FieldOfViewDegrees > 360f) errors.Add($"{Describe()}: field of view must be in (0, 360] degrees.");
            if (traits.TypicalGroupSize < 1) errors.Add($"{Describe()}: typical group size must be at least 1.");
            if (traits.HomeRangeMetres <= 0f) errors.Add($"{Describe()}: home range must be above 0 m.");
            if (traits.FlightDistanceMetres < 0f) errors.Add($"{Describe()}: flight distance cannot be negative.");
            var r = traits.NeedRates;
            if (r.HungerPerHour < 0f || r.ThirstPerHour < 0f || r.FatiguePerHour < 0f || r.FearDecayPerHour < 0f)
                errors.Add($"{Describe()}: need rates cannot be negative.");
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetTraitsForAuthoring(SpeciesTraits newTraits) => traits = newTraits;
    }
}
