using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Sun and moon, derived from the game clock. Provided by the Weather/sky module (WS5.1). Main thread only;
    /// values update every frame and are cheap to read.
    /// </summary>
    public interface ISkyService
    {
        /// <summary>Unit vector in world space pointing FROM the ground TOWARD the sun. Y below 0 means night.</summary>
        Vector3 SunDirection { get; }

        /// <summary>Unit vector toward the moon.</summary>
        Vector3 MoonDirection { get; }

        /// <summary>Direct sunlight reaching the ground, 0..1, after cloud cover.</summary>
        float SunIntensity01 { get; }

        /// <summary>Moon phase 0..1: 0 = new, 0.5 = full.</summary>
        float MoonPhase01 { get; }

        /// <summary>Overall outdoor light level 0..1 (sun, moon and sky combined). Use for AI sight and the player's visibility.</summary>
        float AmbientLight01 { get; }

        /// <summary>True between sunset and sunrise.</summary>
        bool IsNight { get; }
    }
}
