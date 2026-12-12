using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Weather now, elsewhere, and ahead. Provided by the Weather module (WS5.2); a fake is in Frontier.Fakes.
    /// Main thread only. <see cref="Current"/> is cheap (cached per sim tick); <see cref="Sample"/> and
    /// <see cref="Forecast"/> may cost more, so call them at sim-tick rate, not per frame per object.
    /// </summary>
    public interface IWeatherService
    {
        /// <summary>Weather at the player's location.</summary>
        WeatherState Current { get; }

        /// <summary>Weather at any world position (regional and altitude differences).</summary>
        WeatherState Sample(Vector3 worldPos);

        /// <summary>Expected weather at the player's location <paramref name="ahead"/> from now (NPCs and animals reacting early).</summary>
        WeatherState Forecast(TimeSpan ahead);
    }
}
