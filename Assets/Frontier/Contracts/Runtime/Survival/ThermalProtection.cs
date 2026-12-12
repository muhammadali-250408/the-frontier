using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// What the player's clothing (and shelter) does against cold, wind, rain and sun, summed over all worn layers.
    /// Survival reads this to work out the feels-like temperature and how fast the player gets wet and dries.
    /// </summary>
    [Serializable]
    public struct ThermalProtection
    {
        /// <summary>Insulation in clo (0 = naked, 1 ≈ a business suit, 3–4 ≈ heavy winter furs).</summary>
        public float InsulationClo;

        /// <summary>
        /// Share of insulation kept when soaked, 0–1. Wool and fur ≈ 0.6–0.8, buckskin ≈ 0.4, cotton ≈ 0.1.
        /// Survival scales <see cref="InsulationClo"/> by this as <see cref="StatId.Wetness01"/> rises.
        /// </summary>
        public float WetInsulationRetained01;

        /// <summary>How much wind chill is blocked, 0–1.</summary>
        public float WindResistance01;

        /// <summary>How much rain and splash is kept out, 0–1. An oilcloth slicker ≈ 0.9.</summary>
        public float WaterResistance01;

        /// <summary>How much direct sun heat is blocked, 0–1. A wide-brimmed hat and light long sleeves help.</summary>
        public float SunProtection01;

        /// <summary>No clothing at all.</summary>
        public static ThermalProtection None => default;
    }

    /// <summary>
    /// Supplies the player's current <see cref="ThermalProtection"/>. Implemented by the equipment owner
    /// (<c>Items/</c>, from worn clothing) and consumed by Survival. Main thread only, cheap to read every tick.
    /// Fake: <c>Frontier.Fakes.FakeThermalProtectionProvider</c>.
    /// </summary>
    public interface IThermalProtectionProvider
    {
        ThermalProtection Current { get; }
    }
}
