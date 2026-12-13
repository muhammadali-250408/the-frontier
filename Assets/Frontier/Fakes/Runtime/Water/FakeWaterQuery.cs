using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// One rectangular water body for <see cref="FakeWaterQuery"/>. Public fields so tests can set any state.
    /// </summary>
    public sealed class FakeWaterBody
    {
        /// <summary>Footprint on the ground: Rect.x/width map to world X, Rect.y/height map to world Z.</summary>
        public Rect AreaXZ;
        public float SurfaceHeightM;
        /// <summary>Bed height in the middle of the body (full depth).</summary>
        public float BedHeightM;
        /// <summary>
        /// Width of the sloping bank, metres. Depth rises linearly from 0 at the edge to full depth this far inside,
        /// so a walk into the water passes through every wading band. 0 = vertical banks.
        /// </summary>
        public float BankWidthM;
        public Vector3 FlowVelocityMetresPerSecond;
        public float TemperatureC = 10f;
        public float Turbidity01;
        public float Whitewater01;
        public WaterBodyType BodyType = WaterBodyType.River;
        public WaterQuality Quality = WaterQuality.Clean;
        public float IllnessRisk01;
        public string WaterBodyId;

        internal bool Contains(Vector3 p) => AreaXZ.Contains(new Vector2(p.x, p.z));

        internal float DistanceInsideEdge(Vector3 p)
        {
            float dx = Mathf.Min(p.x - AreaXZ.xMin, AreaXZ.xMax - p.x);
            float dz = Mathf.Min(p.z - AreaXZ.yMin, AreaXZ.yMax - p.z);
            return Mathf.Min(dx, dz);
        }

        internal WaterSample SampleAt(Vector3 p)
        {
            float bed = BedHeightM;
            if (BankWidthM > 0f)
                bed = Mathf.Lerp(SurfaceHeightM, BedHeightM, Mathf.Clamp01(DistanceInsideEdge(p) / BankWidthM));
            return new WaterSample
            {
                SurfaceHeightM = SurfaceHeightM,
                BedHeightM = bed,
                FlowVelocityMetresPerSecond = FlowVelocityMetresPerSecond,
                TemperatureC = TemperatureC,
                Turbidity01 = Turbidity01,
                Whitewater01 = Whitewater01,
                BodyType = BodyType,
                Quality = Quality,
                IllnessRisk01 = IllnessRisk01,
                WaterBodyId = WaterBodyId,
            };
        }
    }

    /// <summary>
    /// Deterministic stand-in for the Water module: a list of axis-aligned rectangular water bodies.
    /// Empty by default (a dry world). Where bodies overlap, the one added last wins.
    /// </summary>
    public sealed class FakeWaterQuery : IWaterQuery
    {
        private readonly List<FakeWaterBody> _bodies = new List<FakeWaterBody>();

        public IReadOnlyList<FakeWaterBody> Bodies => _bodies;

        public FakeWaterBody Add(FakeWaterBody body)
        {
            _bodies.Add(body);
            return body;
        }

        public void Clear() => _bodies.Clear();

        /// <summary>
        /// Adds a cold, clean river running north (+Z) along X = <paramref name="centreX"/>, 20 m wide, 1.8 m deep in the
        /// middle with 6 m sloping banks, surface at Y = 0, flowing at <paramref name="flowSpeedMetresPerSecond"/> (the default 0.3 m/s is gentle enough that a person is never swept away).
        /// Walking east from X = centreX - 10 goes Splash, Wade, DeepWade, then Swim.
        /// </summary>
        public FakeWaterBody AddTestRiver(float centreX = 0f, float flowSpeedMetresPerSecond = 0.3f)
        {
            return Add(new FakeWaterBody
            {
                AreaXZ = Rect.MinMaxRect(centreX - 10f, -500f, centreX + 10f, 500f),
                SurfaceHeightM = 0f,
                BedHeightM = -1.8f,
                BankWidthM = 6f,
                FlowVelocityMetresPerSecond = new Vector3(0f, 0f, flowSpeedMetresPerSecond),
                TemperatureC = 8f,
                Turbidity01 = 0.2f,
                BodyType = WaterBodyType.River,
                Quality = WaterQuality.Clean,
                WaterBodyId = "water.fake-river",
            });
        }

        public bool TryGetWater(Vector3 worldPos, out WaterSample sample)
        {
            var body = Find(worldPos);
            if (body == null)
            {
                sample = default;
                return false;
            }
            sample = body.SampleAt(worldPos);
            return true;
        }

        public bool TryGetSurfaceHeight(Vector3 worldPos, out float surfaceHeightM)
        {
            var body = Find(worldPos);
            surfaceHeightM = body != null ? body.SurfaceHeightM : 0f;
            return body != null;
        }

        public bool TryFindNearestWater(Vector3 fromWorldPos, float maxRadiusM, bool potableOnly, out Vector3 point, out WaterSample sample)
        {
            const float inset = 0.01f;
            float best = float.MaxValue;
            point = default;
            sample = default;
            bool found = false;

            foreach (var body in _bodies)
            {
                Rect r = body.AreaXZ;
                float x = Mathf.Clamp(fromWorldPos.x, r.xMin + inset, r.xMax - inset);
                float z = Mathf.Clamp(fromWorldPos.z, r.yMin + inset, r.yMax - inset);
                var candidate = new Vector3(x, body.SurfaceHeightM, z);

                // Respect overlap order: the point must actually belong to this body.
                if (Find(candidate) != body) continue;
                var s = body.SampleAt(candidate);
                if (potableOnly && !s.IsPotable) continue;

                float d = new Vector2(x - fromWorldPos.x, z - fromWorldPos.z).magnitude;
                if (d <= maxRadiusM && d < best)
                {
                    best = d;
                    point = candidate;
                    sample = s;
                    found = true;
                }
            }
            return found;
        }

        private FakeWaterBody Find(Vector3 p)
        {
            for (int i = _bodies.Count - 1; i >= 0; i--)
                if (_bodies[i].Contains(p)) return _bodies[i];
            return null;
        }
    }
}
