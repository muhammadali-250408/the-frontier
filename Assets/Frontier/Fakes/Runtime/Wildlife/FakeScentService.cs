using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="IScentService"/> with wind from <see cref="IWeatherService.Current"/> (or a test override) and a
    /// simple elongated plume on the XZ plane:
    /// <list type="bullet">
    /// <item>No wind: scent fades linearly to 0 at <see cref="CalmRangeMetres"/> × source strength.</item>
    /// <item>Downwind: reach grows by <see cref="DownwindMetresPerMetrePerSecond"/> for each m/s of wind, inside a
    /// cone that widens with distance.</item>
    /// <item>Upwind and crosswind of the source: reach shrinks to <see cref="UpwindRangeFactor"/> of calm range.</item>
    /// </list>
    /// Height is ignored. Deterministic.
    /// </summary>
    public sealed class FakeScentService : IScentService
    {
        private readonly Dictionary<int, ScentSample> sources = new Dictionary<int, ScentSample>();
        private readonly List<int> order = new List<int>(); // stable iteration for deterministic ties

        private readonly IWeatherService weather;

        public FakeScentService(IWeatherService weather = null)
        {
            this.weather = weather;
        }

        /// <summary>When set, used instead of the weather service's wind. Tests set this; null follows the weather.</summary>
        public Vector3? WindOverrideMetresPerSecond { get; set; }

        /// <summary>Wind in world space, metres per second, blowing toward its direction. Y is ignored.
        /// Setting it sets <see cref="WindOverrideMetresPerSecond"/>.</summary>
        public Vector3 WindMetresPerSecond
        {
            get
            {
                if (WindOverrideMetresPerSecond.HasValue) return WindOverrideMetresPerSecond.Value;
                return weather != null ? weather.Current.WindMetresPerSecond : Vector3.zero;
            }
            set => WindOverrideMetresPerSecond = value;
        }

        public float CalmRangeMetres { get; set; } = 40f;
        public float DownwindMetresPerMetrePerSecond { get; set; } = 40f;
        public float UpwindRangeFactor { get; set; } = 0.25f;
        /// <summary>Plume half-width grows by this many metres per metre travelled downwind.</summary>
        public float PlumeSpread { get; set; } = 0.35f;

        public int SourceCount => sources.Count;

        public void SetSource(int sourceId, PerceivableKind kind, Vector3 position, float strength01)
        {
            if (!sources.ContainsKey(sourceId)) order.Add(sourceId);
            sources[sourceId] = new ScentSample
            {
                SourceId = sourceId,
                Kind = kind,
                SourcePosition = position,
                Strength01 = Mathf.Clamp01(strength01),
            };
        }

        public void RemoveSource(int sourceId)
        {
            if (sources.Remove(sourceId)) order.Remove(sourceId);
        }

        public float Sample01(Vector3 position, out ScentSample strongest)
        {
            strongest = default;
            float best = 0f;
            for (int i = 0; i < order.Count; i++)
            {
                var s = sources[order[i]];
                float v = StrengthFrom(s, position);
                if (v > best)
                {
                    best = v;
                    strongest = s;
                    strongest.Strength01 = v;
                }
            }
            return best;
        }

        private float StrengthFrom(ScentSample source, Vector3 position)
        {
            var d = new Vector2(position.x - source.SourcePosition.x, position.z - source.SourcePosition.z);
            float distance = d.magnitude;
            float calmRange = CalmRangeMetres * source.Strength01;
            if (calmRange <= 0f) return 0f;

            var wind = new Vector2(WindMetresPerSecond.x, WindMetresPerSecond.z);
            float windSpeed = wind.magnitude;
            if (windSpeed < 0.1f)
                return source.Strength01 * Mathf.Clamp01(1f - distance / calmRange);

            Vector2 windDir = wind / windSpeed;
            float along = Vector2.Dot(d, windDir);
            float across = Mathf.Abs(d.x * windDir.y - d.y * windDir.x);

            // Inside the plume: downwind and within its widening cone.
            float halfWidth = calmRange * UpwindRangeFactor + along * PlumeSpread;
            if (along > 0f && across <= halfWidth)
            {
                float reach = calmRange + windSpeed * DownwindMetresPerMetrePerSecond * source.Strength01;
                float lengthFalloff = Mathf.Clamp01(1f - along / reach);
                float widthFalloff = 1f - across / Mathf.Max(halfWidth, 0.01f) * 0.5f;
                return source.Strength01 * lengthFalloff * widthFalloff;
            }

            // Outside the plume: only a short radius around the source.
            float shortRange = calmRange * UpwindRangeFactor;
            return source.Strength01 * Mathf.Clamp01(1f - distance / shortRange);
        }
    }
}
