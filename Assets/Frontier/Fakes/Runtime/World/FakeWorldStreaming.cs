using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in for the Terrain module's <see cref="IWorldStreaming"/>. Nothing streams on its own:
    /// call <see cref="Load"/>/<see cref="Unload"/> directly, or <see cref="UpdateFromSources"/> to load every
    /// in-world cell overlapping a source's radius and unload the rest. Loads complete instantly.
    /// Follows the real lifecycle order (providers, then events) so consumer code behaves the same.
    /// With <c>createCellRoots</c> each loaded cell gets an empty GameObject named <c>Cell (x, z)</c>.
    /// </summary>
    public sealed class FakeWorldStreaming : IWorldStreaming, IDisposable
    {
        readonly IEventBus _events;
        readonly bool _createCellRoots;
        readonly Dictionary<CellCoord, CellState> _states = new Dictionary<CellCoord, CellState>();
        readonly Dictionary<CellCoord, GameObject> _roots = new Dictionary<CellCoord, GameObject>();
        readonly List<ICellContentProvider> _providers = new List<ICellContentProvider>();
        readonly List<IStreamingSource> _sources = new List<IStreamingSource>();
        readonly List<CellCoord> _scratch = new List<CellCoord>();

        public FakeWorldStreaming() : this(WorldGridSpec.VerticalSlice) { }

        /// <param name="events">Bus for <see cref="CellLoaded"/>, <see cref="CellUnloaded"/> and <see cref="WorldOriginShifted"/>; null publishes nothing.</param>
        public FakeWorldStreaming(WorldGridSpec grid, IEventBus events = null, bool createCellRoots = true, int worldSeed = 1868)
        {
            Grid = grid;
            _events = events;
            _createCellRoots = createCellRoots;
            WorldSeed = worldSeed;
        }

        public WorldGridSpec Grid { get; }
        public int WorldSeed { get; }
        public CellCoord OriginCell { get; private set; }
        public IReadOnlyList<IStreamingSource> Sources => _sources;

        public CellCoord CellAt(Vector3 worldPos) => Grid.CellAtAbsolute(Grid.ToAbsolute(worldPos, OriginCell));

        public Vector3 CellMinCorner(CellCoord cell) => Grid.ToWorld(Grid.CellMinAbsolute(cell), OriginCell);

        public CellState GetState(CellCoord cell) => _states.TryGetValue(cell, out var s) ? s : CellState.Unloaded;

        public bool IsLoaded(CellCoord cell) => GetState(cell) == CellState.Loaded;

        public int LoadedCellCount
        {
            get
            {
                int n = 0;
                foreach (var kv in _states) if (kv.Value == CellState.Loaded) n++;
                return n;
            }
        }

        public void GetLoadedCells(List<CellCoord> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            results.Clear();
            foreach (var kv in _states) if (kv.Value == CellState.Loaded) results.Add(kv.Key);
        }

        /// <summary>Returns the root GameObject of a loaded cell, or null.</summary>
        public GameObject GetCellRoot(CellCoord cell) => _roots.TryGetValue(cell, out var go) ? go : null;

        public void AddSource(IStreamingSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!_sources.Contains(source)) _sources.Add(source);
        }

        public bool RemoveSource(IStreamingSource source) => _sources.Remove(source);

        public void RegisterContentProvider(ICellContentProvider provider)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            if (_providers.Contains(provider)) return;
            _providers.Add(provider);
            SortProviders();
            GetLoadedCells(_scratch);
            foreach (var cell in _scratch) provider.OnCellLoaded(MakeContext(cell));
        }

        public bool UnregisterContentProvider(ICellContentProvider provider)
        {
            if (!_providers.Remove(provider)) return false;
            GetLoadedCells(_scratch);
            foreach (var cell in _scratch) provider.OnCellUnloading(cell);
            return true;
        }

        /// <summary>Puts a cell in <see cref="CellState.Loading"/> without completing it, to test "not yet loaded" paths.</summary>
        public void MarkLoading(CellCoord cell)
        {
            if (GetState(cell) == CellState.Unloaded && Grid.Contains(cell)) _states[cell] = CellState.Loading;
        }

        /// <summary>Loads a cell instantly. Returns false if it is outside the world or already loaded.</summary>
        public bool Load(CellCoord cell)
        {
            if (!Grid.Contains(cell) || IsLoaded(cell)) return false;
            _states[cell] = CellState.Loading;
            if (_createCellRoots)
            {
                var go = new GameObject("Cell " + cell);
                go.transform.position = CellMinCorner(cell);
                _roots[cell] = go;
            }
            _states[cell] = CellState.Loaded;
            var ctx = MakeContext(cell);
            for (int i = 0; i < _providers.Count; i++) _providers[i].OnCellLoaded(ctx);
            _events?.Publish(new CellLoaded { Cell = cell });
            return true;
        }

        /// <summary>Unloads a cell instantly. Returns false if it was not loaded (a Loading cell is just reset).</summary>
        public bool Unload(CellCoord cell)
        {
            var state = GetState(cell);
            if (state == CellState.Loading) { _states.Remove(cell); return false; }
            if (state != CellState.Loaded) return false;
            _states[cell] = CellState.Unloading;
            for (int i = _providers.Count - 1; i >= 0; i--) _providers[i].OnCellUnloading(cell);
            if (_roots.TryGetValue(cell, out var go))
            {
                _roots.Remove(cell);
                DestroyObject(go);
            }
            _states.Remove(cell);
            _events?.Publish(new CellUnloaded { Cell = cell });
            return true;
        }

        public void UnloadAll()
        {
            GetLoadedCells(_scratch);
            foreach (var cell in _scratch) Unload(cell);
            _states.Clear();
        }

        /// <summary>Loads every in-world cell overlapping any source's radius and unloads every other loaded cell.</summary>
        public void UpdateFromSources()
        {
            var wanted = new HashSet<CellCoord>();
            float size = Grid.CellSizeMetres;
            foreach (var src in _sources)
            {
                Vector3 abs = Grid.ToAbsolute(src.Position, OriginCell);
                float r = Mathf.Max(0f, src.LoadRadiusMetres);
                var min = Grid.CellAtAbsolute(abs - new Vector3(r, 0f, r));
                var max = Grid.CellAtAbsolute(abs + new Vector3(r, 0f, r));
                for (int x = min.X; x <= max.X; x++)
                for (int z = min.Z; z <= max.Z; z++)
                {
                    var cell = new CellCoord(x, z);
                    if (!Grid.Contains(cell)) continue;
                    // Closest point of the cell square to the source, on X/Z.
                    float cx = Mathf.Clamp(abs.x, x * size, (x + 1) * size);
                    float cz = Mathf.Clamp(abs.z, z * size, (z + 1) * size);
                    float dx = cx - abs.x, dz = cz - abs.z;
                    if (dx * dx + dz * dz <= r * r) wanted.Add(cell);
                }
            }
            GetLoadedCells(_scratch);
            foreach (var cell in _scratch) if (!wanted.Contains(cell)) Unload(cell);
            foreach (var cell in wanted) Load(cell);
        }

        /// <summary>Moves the floating origin to <paramref name="newOrigin"/>, moves cell roots and publishes <see cref="WorldOriginShifted"/>.</summary>
        public void ShiftOrigin(CellCoord newOrigin)
        {
            if (newOrigin == OriginCell) return;
            var old = OriginCell;
            Vector3 delta = Grid.CellMinAbsolute(old) - Grid.CellMinAbsolute(newOrigin);
            OriginCell = newOrigin;
            foreach (var go in _roots.Values) if (go != null) go.transform.position += delta;
            _events?.Publish(new WorldOriginShifted { OldOriginCell = old, NewOriginCell = newOrigin, DeltaMetres = delta });
        }

        public void Dispose() => UnloadAll();

        CellLoadContext MakeContext(CellCoord cell) => new CellLoadContext(
            cell, CellMinCorner(cell), Grid.CellSizeMetres, _roots.TryGetValue(cell, out var go) ? go.transform : null, cell.Seed(WorldSeed));

        void SortProviders() => _providers.Sort((a, b) => a.Order.CompareTo(b.Order));

        static void DestroyObject(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
