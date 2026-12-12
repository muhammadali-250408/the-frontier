using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in player for tests and sandboxes that have no FirstPersonController.
    /// Position, velocity and stance are set directly; modifiers are stored so tests can check them.
    /// </summary>
    public sealed class FakePlayer : IPlayer
    {
        readonly List<IMovementModifier> modifiers = new List<IMovementModifier>();

        public Vector3 Position { get; set; }
        public Vector3 Velocity { get; set; }
        public PlayerStance Stance { get; set; } = PlayerStance.Standing;

        public IReadOnlyList<IMovementModifier> Modifiers => modifiers;

        /// <summary>Product of all modifiers, clamped at 0, the same rule the real controller uses.</summary>
        public float SpeedMultiplier
        {
            get
            {
                float m = 1f;
                foreach (var mod in modifiers) m *= Mathf.Max(0f, mod.SpeedMultiplier);
                return m;
            }
        }

        public void AddMovementModifier(IMovementModifier modifier)
        {
            if (modifier != null && !modifiers.Contains(modifier)) modifiers.Add(modifier);
        }

        public void RemoveMovementModifier(IMovementModifier modifier) => modifiers.Remove(modifier);
    }
}
