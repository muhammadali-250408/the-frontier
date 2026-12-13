using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>The drives a utility selector weighs to pick an animal's next behaviour.</summary>
    public enum AnimalNeed
    {
        Hunger = 0,
        Thirst = 1,
        Fatigue = 2,
        Fear = 3,
        /// <summary>Seasonal (rut, calving). Zero outside the breeding season.</summary>
        Reproduction = 4,
    }

    /// <summary>
    /// Current need levels, each 0 (satisfied / calm) to 1 (desperate / terrified). Setters clamp.
    /// Plain value type so it serialises into saves and copies cheaply into LOD-tier simulations.
    /// </summary>
    [Serializable]
    public struct AnimalNeeds
    {
        public const int Count = 5;

        [SerializeField] private float hunger01;
        [SerializeField] private float thirst01;
        [SerializeField] private float fatigue01;
        [SerializeField] private float fear01;
        [SerializeField] private float reproduction01;

        public float Hunger01 { get => hunger01; set => hunger01 = Mathf.Clamp01(value); }
        public float Thirst01 { get => thirst01; set => thirst01 = Mathf.Clamp01(value); }
        public float Fatigue01 { get => fatigue01; set => fatigue01 = Mathf.Clamp01(value); }
        public float Fear01 { get => fear01; set => fear01 = Mathf.Clamp01(value); }
        public float Reproduction01 { get => reproduction01; set => reproduction01 = Mathf.Clamp01(value); }

        public float Get(AnimalNeed need)
        {
            switch (need)
            {
                case AnimalNeed.Hunger: return hunger01;
                case AnimalNeed.Thirst: return thirst01;
                case AnimalNeed.Fatigue: return fatigue01;
                case AnimalNeed.Fear: return fear01;
                case AnimalNeed.Reproduction: return reproduction01;
                default: throw new ArgumentOutOfRangeException(nameof(need), need, null);
            }
        }

        public void Set(AnimalNeed need, float value01)
        {
            switch (need)
            {
                case AnimalNeed.Hunger: Hunger01 = value01; break;
                case AnimalNeed.Thirst: Thirst01 = value01; break;
                case AnimalNeed.Fatigue: Fatigue01 = value01; break;
                case AnimalNeed.Fear: Fear01 = value01; break;
                case AnimalNeed.Reproduction: Reproduction01 = value01; break;
                default: throw new ArgumentOutOfRangeException(nameof(need), need, null);
            }
        }

        /// <summary>The highest need. Ties go to the lower enum value (Hunger before Thirst, and so on).</summary>
        public AnimalNeed MostUrgent()
        {
            var best = AnimalNeed.Hunger;
            float bestValue = hunger01;
            for (int i = 1; i < Count; i++)
            {
                var need = (AnimalNeed)i;
                float v = Get(need);
                if (v > bestValue) { best = need; bestValue = v; }
            }
            return best;
        }

        /// <summary>
        /// Advances needs by <paramref name="hours"/> of game time at <paramref name="rates"/>. Fear decays toward 0;
        /// the others rise. Used by every LOD tier so a far animal and a hero animal get hungry at the same speed.
        /// </summary>
        public void Advance(in AnimalNeedRates rates, float hours)
        {
            if (hours <= 0f) return;
            Hunger01 = hunger01 + rates.HungerPerHour * hours;
            Thirst01 = thirst01 + rates.ThirstPerHour * hours;
            Fatigue01 = fatigue01 + rates.FatiguePerHour * hours;
            Fear01 = fear01 - rates.FearDecayPerHour * hours;
        }
    }

    /// <summary>Per-species need rates, in units of the 0–1 need per in-game hour.</summary>
    [Serializable]
    public struct AnimalNeedRates
    {
        public float HungerPerHour;
        public float ThirstPerHour;
        public float FatiguePerHour;
        /// <summary>How fast fear fades once the threat is gone.</summary>
        public float FearDecayPerHour;

        /// <summary>A mid-sized grazer: hungry after ~8 h, thirsty after ~12 h, tired after ~16 h, calm in ~30 min.</summary>
        public static AnimalNeedRates DefaultGrazer => new AnimalNeedRates
        {
            HungerPerHour = 1f / 8f,
            ThirstPerHour = 1f / 12f,
            FatiguePerHour = 1f / 16f,
            FearDecayPerHour = 2f,
        };
    }
}
