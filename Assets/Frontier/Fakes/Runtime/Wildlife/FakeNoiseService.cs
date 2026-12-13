using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// List-backed <see cref="INoiseService"/>. Free-field propagation only (<see cref="SoundPropagation"/>), no
    /// occlusion or wind. Time is whatever tests put in <see cref="NowSeconds"/>; noises older than
    /// <see cref="RetentionSeconds"/> are pruned on the next emit or query.
    /// </summary>
    public sealed class FakeNoiseService : INoiseService
    {
        private readonly List<NoiseEmission> emitted = new List<NoiseEmission>();

        public double NowSeconds { get; set; }
        public float RetentionSeconds { get; set; } = 5f;

        /// <summary>Everything still retained, oldest first.</summary>
        public IReadOnlyList<NoiseEmission> Emitted => emitted;

        public void Emit(NoiseEmission noise)
        {
            Prune();
            emitted.Add(noise);
        }

        public int QueryAudible(Vector3 listenerPosition, float hearingThresholdDb, float maxAgeSeconds, List<HeardNoise> results)
        {
            results.Clear();
            Prune();
            for (int i = 0; i < emitted.Count; i++)
            {
                var n = emitted[i];
                if (NowSeconds - n.TimeSeconds > maxAgeSeconds) continue;
                float distance = Vector3.Distance(listenerPosition, n.Position);
                float level = SoundPropagation.LevelAtDistanceDb(n.LoudnessDb, distance);
                if (level < hearingThresholdDb) continue;
                results.Add(new HeardNoise { Noise = n, LevelDb = level, DistanceMetres = distance });
            }
            results.Sort((a, b) => b.LevelDb.CompareTo(a.LevelDb));
            return results.Count;
        }

        public void Clear() => emitted.Clear();

        private void Prune()
        {
            emitted.RemoveAll(n => NowSeconds - n.TimeSeconds > RetentionSeconds);
        }
    }
}
