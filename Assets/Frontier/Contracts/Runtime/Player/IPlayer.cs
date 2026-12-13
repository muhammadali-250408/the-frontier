using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The player as other modules see it. Provided by Frontier.Player (FirstPersonController),
    /// faked by Frontier.Fakes.FakePlayer. Main thread only; values are current for this frame.
    /// </summary>
    public interface IPlayer
    {
        /// <summary>World position of the player's feet, metres.</summary>
        Vector3 Position { get; }

        /// <summary>World velocity, metres per second.</summary>
        Vector3 Velocity { get; }

        PlayerStance Stance { get; }

        /// <summary>Adds a speed modifier. Adding the same instance twice has no effect.</summary>
        void AddMovementModifier(IMovementModifier modifier);

        void RemoveMovementModifier(IMovementModifier modifier);
    }
}
