using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// A named weather condition the simulation and the debug console can move toward ("weather.storm").
    /// Assets live in Assets/Frontier/Weather/Data/.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Weather/Weather Preset", fileName = "WeatherPreset")]
    public class WeatherPreset : Definition
    {
        [SerializeField] private WeatherState state = WeatherState.MildClear;

        [Tooltip("Real seconds to blend into this preset.")]
        [SerializeField] private float transitionSeconds = 60f;

        public override string IdPrefix => "weather";

        public WeatherState State => state;

        public float TransitionSeconds => transitionSeconds;

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (transitionSeconds < 0f) errors.Add($"{Describe()}: transitionSeconds must be >= 0.");
            var c = state.Clamped();
            if (!Mathf.Approximately(c.Humidity01, state.Humidity01) || !Mathf.Approximately(c.Visibility01, state.Visibility01)
                || !Mathf.Approximately(c.CloudCover01, state.CloudCover01) || !Mathf.Approximately(c.Precipitation01, state.Precipitation01))
                errors.Add($"{Describe()}: 0..1 fields must be within 0..1.");
        }

        /// <summary>For tests and editor tooling only.</summary>
        public void SetStateForAuthoring(WeatherState s) => state = s;
    }
}
