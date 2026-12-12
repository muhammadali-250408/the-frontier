using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Settable <see cref="IThermalProtectionProvider"/>. Starts as plain period work clothes
    /// (<see cref="WorkClothes"/>); set <see cref="Current"/> to test anything else.
    /// </summary>
    public sealed class FakeThermalProtectionProvider : IThermalProtectionProvider
    {
        /// <summary>Wool shirt, canvas trousers, felt hat: modest warmth, keeps some of it when wet.</summary>
        public static readonly ThermalProtection WorkClothes = new ThermalProtection
        {
            InsulationClo = 1.0f,
            WetInsulationRetained01 = 0.5f,
            WindResistance01 = 0.3f,
            WaterResistance01 = 0.1f,
            SunProtection01 = 0.5f,
        };

        public ThermalProtection Current { get; set; } = WorkClothes;
    }
}
