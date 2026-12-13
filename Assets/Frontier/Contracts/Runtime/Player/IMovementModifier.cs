namespace Frontier.Contracts
{
    /// <summary>
    /// Something that slows or speeds the player: encumbrance, injury, exhaustion, deep snow.
    /// The controller multiplies every active modifier's value into the target ground speed.
    /// Read every frame on the main thread, so keep it cheap.
    /// </summary>
    public interface IMovementModifier
    {
        /// <summary>Multiplier on ground speed. 1 = no effect, 0.5 = half speed, 0 = cannot move. Negative values are treated as 0.</summary>
        float SpeedMultiplier { get; }
    }
}
