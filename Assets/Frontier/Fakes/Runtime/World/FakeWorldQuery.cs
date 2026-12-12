using System;
using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in for the Terrain module's <see cref="IWorldQuery"/>. Height comes from <see cref="HeightFunction"/>
    /// (absolute X, Z in metres → world Y) or, when that is null, from <see cref="FlatHeightMetres"/>.
    /// Surface and biome come from rectangle overrides (last added wins) or the defaults.
    /// Normals and slope are central differences of the height function, so slopes are exact for planes.
    /// When <see cref="Streaming"/> is set, positions honour its floating origin and <see cref="IsCellLoaded"/>
    /// asks it; otherwise every in-world cell counts as loaded.
    /// </summary>
    public sealed class FakeWorldQuery : IWorldQuery
    {
        const float NormalStepMetres = 0.5f;

        struct RectOverride<T>
        {
            public Rect AbsoluteXZ;
            public T Value;
        }

        readonly List<RectOverride<SurfaceType>> _surfaces = new List<RectOverride<SurfaceType>>();
        readonly List<RectOverride<BiomeId>> _biomes = new List<RectOverride<BiomeId>>();

        public FakeWorldQuery() : this(WorldGridSpec.VerticalSlice) { }

        public FakeWorldQuery(WorldGridSpec grid, IWorldStreaming streaming = null)
        {
            Grid = grid;
            Streaming = streaming;
        }

        public WorldGridSpec Grid { get; set; }
        public IWorldStreaming Streaming { get; set; }

        public float FlatHeightMetres { get; set; }
        /// <summary>Optional height field: (absoluteX, absoluteZ) → world Y in metres.</summary>
        public Func<float, float, float> HeightFunction { get; set; }
        public SurfaceType DefaultSurface { get; set; } = SurfaceType.Grass;
        public BiomeId DefaultBiome { get; set; } = new BiomeId("biome.test");

        /// <summary>Makes the ground a plane rising <paramref name="degrees"/> along +X, through <see cref="FlatHeightMetres"/> at X = 0.</summary>
        public void SetPlaneSlope(float degrees)
        {
            float rise = Mathf.Tan(degrees * Mathf.Deg2Rad);
            float baseHeight = FlatHeightMetres;
            HeightFunction = (x, z) => baseHeight + x * rise;
        }

        /// <summary>Overrides the surface inside an absolute X/Z rectangle (x = X, y = Z).</summary>
        public void AddSurfaceRect(Rect absoluteXZ, SurfaceType surface) =>
            _surfaces.Add(new RectOverride<SurfaceType> { AbsoluteXZ = absoluteXZ, Value = surface });

        /// <summary>Overrides the biome inside an absolute X/Z rectangle (x = X, y = Z).</summary>
        public void AddBiomeRect(Rect absoluteXZ, BiomeId biome) =>
            _biomes.Add(new RectOverride<BiomeId> { AbsoluteXZ = absoluteXZ, Value = biome });

        public void ClearOverrides()
        {
            _surfaces.Clear();
            _biomes.Clear();
        }

        public float HeightAt(Vector3 worldPos)
        {
            Vector3 abs = ClampToWorld(ToAbsolute(worldPos));
            return RawHeight(abs.x, abs.z);
        }

        public Vector3 NormalAt(Vector3 worldPos)
        {
            Vector3 abs = ClampToWorld(ToAbsolute(worldPos));
            float h = NormalStepMetres;
            float dx = RawHeight(abs.x + h, abs.z) - RawHeight(abs.x - h, abs.z);
            float dz = RawHeight(abs.x, abs.z + h) - RawHeight(abs.x, abs.z - h);
            return new Vector3(-dx, 2f * h, -dz).normalized;
        }

        public float SlopeDegreesAt(Vector3 worldPos)
        {
            float y = Mathf.Clamp(NormalAt(worldPos).y, -1f, 1f);
            return Mathf.Acos(y) * Mathf.Rad2Deg;
        }

        public SurfaceType SurfaceAt(Vector3 worldPos)
        {
            Vector3 abs = ToAbsolute(worldPos);
            if (!InsideAbsolute(abs)) return SurfaceType.Unknown;
            for (int i = _surfaces.Count - 1; i >= 0; i--)
                if (_surfaces[i].AbsoluteXZ.Contains(new Vector2(abs.x, abs.z))) return _surfaces[i].Value;
            return DefaultSurface;
        }

        public BiomeId BiomeAt(Vector3 worldPos)
        {
            Vector3 abs = ToAbsolute(worldPos);
            if (!InsideAbsolute(abs)) return BiomeId.None;
            for (int i = _biomes.Count - 1; i >= 0; i--)
                if (_biomes[i].AbsoluteXZ.Contains(new Vector2(abs.x, abs.z))) return _biomes[i].Value;
            return DefaultBiome;
        }

        public bool TrySample(Vector3 worldPos, out TerrainSample sample)
        {
            if (!IsInsideWorld(worldPos))
            {
                sample = default;
                return false;
            }
            Vector3 normal = NormalAt(worldPos);
            sample = new TerrainSample
            {
                HeightMetres = HeightAt(worldPos),
                Normal = normal,
                SlopeDegrees = Mathf.Acos(Mathf.Clamp(normal.y, -1f, 1f)) * Mathf.Rad2Deg,
                Surface = SurfaceAt(worldPos),
                Biome = BiomeAt(worldPos),
                IsDetailed = IsCellLoaded(worldPos),
            };
            return true;
        }

        public bool IsInsideWorld(Vector3 worldPos) => InsideAbsolute(ToAbsolute(worldPos));

        public bool IsCellLoaded(Vector3 worldPos)
        {
            if (!IsInsideWorld(worldPos)) return false;
            if (Streaming == null) return true;
            return Streaming.IsLoaded(Streaming.CellAt(worldPos));
        }

        float RawHeight(float absX, float absZ) => HeightFunction != null ? HeightFunction(absX, absZ) : FlatHeightMetres;

        Vector3 ToAbsolute(Vector3 worldPos) =>
            Streaming != null ? Grid.ToAbsolute(worldPos, Streaming.OriginCell) : worldPos;

        bool InsideAbsolute(Vector3 abs) => Grid.Contains(Grid.CellAtAbsolute(abs));

        Vector3 ClampToWorld(Vector3 abs)
        {
            Vector3 min = Grid.CellMinAbsolute(Grid.MinCell);
            Vector3 max = Grid.CellMinAbsolute(Grid.MaxCell) + new Vector3(Grid.CellSizeMetres, 0f, Grid.CellSizeMetres);
            // Keep strictly inside the last cell so the clamped point maps back into the world.
            const float inset = 0.001f;
            return new Vector3(Mathf.Clamp(abs.x, min.x, max.x - inset), abs.y, Mathf.Clamp(abs.z, min.z, max.z - inset));
        }
    }
}
