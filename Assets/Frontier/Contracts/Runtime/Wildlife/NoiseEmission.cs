using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// A noise made in the world. <see cref="LoudnessDb"/> is the sound level measured 1 metre from the source,
    /// in dB SPL. Reference levels (approximate): footstep on duff 30, walking on gravel 45, talking 60,
    /// chopping wood 85, horse at gallop 80, pistol shot 155, rifle shot 160.
    /// </summary>
    public struct NoiseEmission
    {
        public Vector3 Position;
        public float LoudnessDb;
        public NoiseKind Kind;
        /// <summary>Emitter's <see cref="IPerceivable.PerceivableId"/>, 0 if none.</summary>
        public int SourceId;
        /// <summary>Game time in seconds when the noise started.</summary>
        public double TimeSeconds;

        public NoiseEmission(Vector3 position, float loudnessDb, NoiseKind kind, int sourceId, double timeSeconds)
        {
            Position = position;
            LoudnessDb = loudnessDb;
            Kind = kind;
            SourceId = sourceId;
            TimeSeconds = timeSeconds;
        }
    }

    /// <summary>
    /// Free-field sound attenuation helpers shared by wildlife, NPCs and audio so they agree on how far a sound
    /// carries. Inverse-square spreading only (-6 dB per doubling of distance); the real noise service may subtract
    /// extra for vegetation, terrain occlusion and wind direction on top of this.
    /// </summary>
    public static class SoundPropagation
    {
        /// <summary>Distances below this are treated as 1 m so the formula never goes to infinity.</summary>
        public const float ReferenceDistanceMetres = 1f;

        /// <summary>Level in dB at <paramref name="distanceMetres"/> from a source of <paramref name="loudnessDbAt1m"/>.</summary>
        public static float LevelAtDistanceDb(float loudnessDbAt1m, float distanceMetres)
        {
            float d = Mathf.Max(distanceMetres, ReferenceDistanceMetres);
            return loudnessDbAt1m - 20f * Mathf.Log10(d / ReferenceDistanceMetres);
        }

        /// <summary>
        /// Distance at which the level drops to <paramref name="thresholdDb"/>. Returns 0 if the source is
        /// already quieter than the threshold at 1 m.
        /// </summary>
        public static float AudibleRadiusMetres(float loudnessDbAt1m, float thresholdDb)
        {
            if (loudnessDbAt1m < thresholdDb) return 0f;
            return ReferenceDistanceMetres * Mathf.Pow(10f, (loudnessDbAt1m - thresholdDb) / 20f);
        }
    }
}
