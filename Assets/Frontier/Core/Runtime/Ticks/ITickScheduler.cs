using System;

namespace Frontier.Core
{
    /// <summary>How often a registered tick runs.</summary>
    public enum TickRate
    {
        /// <summary>Every rendered frame. Delta = real seconds (scaled by Unity's Time.timeScale).</summary>
        EveryFrame = 0,
        /// <summary>Every physics step. Delta = fixed delta seconds.</summary>
        Fixed = 1,
        /// <summary>Simulation tick at <see cref="ITickScheduler.SimTicksPerSecond"/> (4 Hz). Delta = real seconds since last sim tick. Use for hunger, weather, AI thinking.</summary>
        Sim = 2,
        /// <summary>Once per in-game hour (driven by <see cref="HourPassed"/>). Delta = 3600 game seconds.</summary>
        Hour = 3,
    }

    /// <summary>
    /// One place that controls update order and cost. Systems register a callback instead of writing
    /// their own Update(). Dispose the returned handle to unregister.
    /// </summary>
    public interface ITickScheduler
    {
        /// <summary>Simulation ticks per real second (4).</summary>
        float SimTicksPerSecond { get; }

        /// <summary>
        /// Register <paramref name="tick"/> to run at <paramref name="rate"/>. Lower <paramref name="order"/> runs first
        /// within the same rate; equal orders run in registration order. The callback receives a delta in seconds.
        /// </summary>
        IDisposable Register(TickRate rate, Action<float> tick, int order = 0);
    }
}
