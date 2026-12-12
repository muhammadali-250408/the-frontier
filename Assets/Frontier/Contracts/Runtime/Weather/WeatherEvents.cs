namespace Frontier.Contracts
{
    /// <summary>Published by the weather service when a new weather system starts moving in over the player's region.</summary>
    public struct WeatherFrontArrived : Frontier.Core.IGameEvent
    {
        public WeatherKind From;
        public WeatherKind To;
        /// <summary>Real seconds until the new weather is fully established.</summary>
        public float TransitionSeconds;
        /// <summary>Id of the preset the front is moving toward ("weather.storm"), or empty.</summary>
        public string PresetId;
    }

    /// <summary>Published when lightning strikes (audio thunder, wildlife spooking, fire starting).</summary>
    public struct LightningStruck : Frontier.Core.IGameEvent
    {
        public UnityEngine.Vector3 Position;
    }
}
