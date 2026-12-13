using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The shared hearing channel. Player, weapons, horses, NPCs and animals call <see cref="Emit"/> whenever they
    /// make a noise; listeners (animals, NPCs) poll <see cref="QueryAudible"/> on their perception tick.
    /// <para>Main thread only. Noises are kept for <see cref="RetentionSeconds"/> then dropped. Emitting does not
    /// play audio. Sounds played through <c>IAudioService.Play</c> already forward the AI noise authored on their
    /// audio event, so emitters call either the audio service or this, never both for the same sound.</para>
    /// <para>Fake: <c>FakeNoiseService</c> keeps a list, applies <see cref="SoundPropagation"/> only (no occlusion),
    /// and lets tests read <c>Emitted</c> and set the clock.</para>
    /// </summary>
    public interface INoiseService
    {
        /// <summary>How long an emitted noise stays queryable, seconds of game time.</summary>
        float RetentionSeconds { get; }

        void Emit(NoiseEmission noise);

        /// <summary>
        /// Clears <paramref name="results"/> and fills it with noises emitted in the last <paramref name="maxAgeSeconds"/>
        /// whose level at <paramref name="listenerPosition"/> is at or above <paramref name="hearingThresholdDb"/>,
        /// loudest first. Returns the count. No allocation.
        /// </summary>
        int QueryAudible(Vector3 listenerPosition, float hearingThresholdDb, float maxAgeSeconds, List<HeardNoise> results);
    }

    /// <summary>A noise as heard at a listener's position.</summary>
    public struct HeardNoise
    {
        public NoiseEmission Noise;
        /// <summary>Level at the listener after propagation, dB.</summary>
        public float LevelDb;
        /// <summary>Distance from the listener to the source, metres.</summary>
        public float DistanceMetres;
    }
}
