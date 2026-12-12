using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// The agreed range, starting value and severity bands of every <see cref="StatId"/>.
    /// Every module that reads or writes stats uses these numbers, so a HUD, a voice line and the
    /// health module all agree on when the player is "starving" or "hypothermic".
    /// Difficulty never changes these bands; it changes rates (see <see cref="StatModifierType.RateMultiply"/>).
    /// </summary>
    public static class SurvivalStatLimits
    {
        /// <summary>Normal core body temperature, °C.</summary>
        public const float NormalBodyTemperatureC = 37f;

        /// <summary>Lowest body temperature the simulation keeps, °C (below this the player is dead anyway).</summary>
        public const float MinBodyTemperatureC = 24f;

        /// <summary>Highest body temperature the simulation keeps, °C.</summary>
        public const float MaxBodyTemperatureC = 44f;

        // Bands for the 0–1 "need" stats (0 good, 1 bad). Value at or above the threshold has that severity.
        public const float NeedMildAt01 = 0.5f;
        public const float NeedSeriousAt01 = 0.75f;
        public const float NeedCriticalAt01 = 0.9f;

        // Wetness never kills on its own (it makes cold worse), so it stops at Serious.
        public const float WetnessMildAt01 = 0.25f;
        public const float WetnessSeriousAt01 = 0.6f;

        // Body temperature bands, °C, from clinical staging: mild hypothermia below 35 °C,
        // moderate below 32 °C; heat exhaustion around 39 °C, heat stroke above 40 °C.
        public const float ColdMildBelowC = 36f;
        public const float ColdSeriousBelowC = 35f;
        public const float ColdCriticalBelowC = 32f;
        public const float HotMildAboveC = 38f;
        public const float HotSeriousAboveC = 39f;
        public const float HotCriticalAboveC = 40f;

        /// <summary>Smallest value the stat can hold.</summary>
        public static float Min(StatId stat)
        {
            return stat == StatId.BodyTemperatureC ? MinBodyTemperatureC : 0f;
        }

        /// <summary>Largest value the stat can hold.</summary>
        public static float Max(StatId stat)
        {
            return stat == StatId.BodyTemperatureC ? MaxBodyTemperatureC : 1f;
        }

        /// <summary>Value for a fresh, healthy character: 0 for needs, 37 °C for body temperature.</summary>
        public static float Default(StatId stat)
        {
            return stat == StatId.BodyTemperatureC ? NormalBodyTemperatureC : 0f;
        }

        /// <summary>Clamps <paramref name="value"/> into the stat's range. NaN becomes the default.</summary>
        public static float Clamp(StatId stat, float value)
        {
            if (float.IsNaN(value)) return Default(stat);
            float min = Min(stat), max = Max(stat);
            return value < min ? min : (value > max ? max : value);
        }

        /// <summary>Severity of <paramref name="value"/> for <paramref name="stat"/>.</summary>
        public static StatSeverity SeverityOf(StatId stat, float value)
        {
            switch (stat)
            {
                case StatId.BodyTemperatureC:
                    if (value < ColdCriticalBelowC || value > HotCriticalAboveC) return StatSeverity.Critical;
                    if (value < ColdSeriousBelowC || value > HotSeriousAboveC) return StatSeverity.Serious;
                    if (value < ColdMildBelowC || value > HotMildAboveC) return StatSeverity.Mild;
                    return StatSeverity.None;
                case StatId.Wetness01:
                    if (value >= WetnessSeriousAt01) return StatSeverity.Serious;
                    if (value >= WetnessMildAt01) return StatSeverity.Mild;
                    return StatSeverity.None;
                case StatId.Hunger01:
                case StatId.Thirst01:
                case StatId.Fatigue01:
                    if (value >= NeedCriticalAt01) return StatSeverity.Critical;
                    if (value >= NeedSeriousAt01) return StatSeverity.Serious;
                    if (value >= NeedMildAt01) return StatSeverity.Mild;
                    return StatSeverity.None;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stat), stat, "Unknown StatId");
            }
        }

        /// <summary>Which side of normal <paramref name="value"/> is on; <see cref="StatDirection.Normal"/> when severity is None.</summary>
        public static StatDirection DirectionOf(StatId stat, float value)
        {
            if (SeverityOf(stat, value) == StatSeverity.None) return StatDirection.Normal;
            if (stat == StatId.BodyTemperatureC && value < NormalBodyTemperatureC) return StatDirection.Low;
            return StatDirection.High;
        }

        /// <summary>All stats, in enum order. Do not modify the array.</summary>
        public static readonly StatId[] All =
        {
            StatId.Hunger01, StatId.Thirst01, StatId.Fatigue01, StatId.Wetness01, StatId.BodyTemperatureC,
        };
    }
}
