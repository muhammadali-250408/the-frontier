using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// What the interactive score is doing. Exploration is mostly carried by the soundscape, so the default is
    /// <see cref="Silence"/>; music comes in at vistas, threat, combat, weather turns and camps.
    /// </summary>
    public enum MusicState
    {
        Silence = 0,
        /// <summary>Sparse travelling music, used sparingly.</summary>
        Explore = 1,
        /// <summary>A view opened up or a landmark was discovered.</summary>
        Vista = 2,
        /// <summary>Something is hunting the player, or a hostile is near and aware.</summary>
        Tension = 3,
        Combat = 4,
        /// <summary>Weather turned: storm, blizzard, dust storm.</summary>
        Storm = 5,
        /// <summary>Resting at a fire. Usually diegetic (harmonica, fiddle), played by the camp, not the score.</summary>
        Camp = 6,
        /// <summary>Inside a town or trading post.</summary>
        Settlement = 7,
        /// <summary>Pause and main menu.</summary>
        Menu = 8,
    }

    /// <summary>Priorities for <see cref="IMusicService.Request"/>. Higher wins; use these so modules agree.</summary>
    public static class MusicPriority
    {
        public const int Background = 0;
        public const int Location = 10;
        public const int Weather = 20;
        public const int Discovery = 30;
        public const int Threat = 40;
        public const int Combat = 50;
        public const int Story = 60;
        public const int Menu = 100;
    }

    /// <summary>
    /// The interactive score. Modules ask for a state with a priority and dispose the returned handle when the reason
    /// goes away; the highest priority request wins (latest wins on a tie), no requests = <see cref="MusicState.Silence"/>.
    /// The arbitration rule is <see cref="MusicArbiter"/>. Publishes <see cref="MusicStateChanged"/>.
    /// <para>Main thread only. Owned by the Audio module; <c>FakeMusicService</c> runs the same arbitration and plays nothing.</para>
    /// </summary>
    public interface IMusicService
    {
        MusicState State { get; }

        /// <summary>
        /// 0..1 inside the current state, drives stem layers (drone, pulse, melody, texture). Set by whoever owns
        /// the state (the combat module during a fight). Defaults to 0.5 on a state change.
        /// </summary>
        float Intensity01 { get; set; }

        /// <summary>
        /// Ask for <paramref name="state"/>. Dispose the handle to withdraw. <paramref name="reason"/> is for logs and
        /// the debug overlay ("wildlife.cougar_stalking").
        /// </summary>
        IDisposable Request(MusicState state, int priority, string reason);

        /// <summary>Plays a 2D one-shot music sting over the current state (an <see cref="AudioEventDefinition"/> on the Music bus).</summary>
        void PlayStinger(string audioEventId);
    }
}
