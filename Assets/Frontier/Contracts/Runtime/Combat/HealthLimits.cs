using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Shared numbers for health, so every module and fake agrees on the scale.</summary>
    public static class HealthLimits
    {
        /// <summary>Health points of a healthy adult player. Animals scale from this (an elk has more).</summary>
        public const float DefaultMaxHealth = 100f;

        /// <summary><see cref="IHealth.MaxHealth"/> never drops below this.</summary>
        public const float MinMaxHealth = 1f;

        /// <summary>At or below this share of max health the player is "badly hurt": HUD vignette, voice, limp.</summary>
        public const float BadlyHurt01 = 0.25f;

        public static float Clamp(float health, float maxHealth)
        {
            return Mathf.Clamp(health, 0f, Mathf.Max(MinMaxHealth, maxHealth));
        }

        public static float To01(float health, float maxHealth)
        {
            var max = Mathf.Max(MinMaxHealth, maxHealth);
            return Mathf.Clamp01(health / max);
        }
    }
}
