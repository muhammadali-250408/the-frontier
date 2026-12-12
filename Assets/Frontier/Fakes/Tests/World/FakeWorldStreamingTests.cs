using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeWorldStreamingTests
    {
        sealed class RecordingProvider : ICellContentProvider
        {
            readonly List<string> _log;
            public RecordingProvider(string id, int order, List<string> log) { ProviderId = id; Order = order; _log = log; }
            public string ProviderId { get; }
            public int Order { get; }
            public Transform LastRoot;
            public int LastSeed;
            public void OnCellLoaded(in CellLoadContext context)
            {
                LastRoot = context.Root;
                LastSeed = context.Seed;
                _log.Add(ProviderId + ".load" + context.Cell);
            }
            public void OnCellUnloading(CellCoord cell) => _log.Add(ProviderId + ".unload" + cell + (LastRoot != null ? "+root" : ""));
        }

        sealed class Source : IStreamingSource
        {
            public Vector3 Position { get; set; }
            public float LoadRadiusMetres { get; set; }
        }

        EventBus _bus;
        FakeWorldStreaming _streaming;
        List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _streaming = new FakeWorldStreaming(WorldGridSpec.VerticalSlice, _bus);
            _log = new List<string>();
            _bus.Subscribe<CellLoaded>(e => _log.Add("event.loaded" + e.Cell));
            _bus.Subscribe<CellUnloaded>(e => _log.Add("event.unloaded" + e.Cell));
        }

        [TearDown]
        public void TearDown() => _streaming.Dispose();

        [Test]
        public void Load_RunsProvidersInOrderThenPublishes()
        {
            _streaming.RegisterContentProvider(new RecordingProvider("wildlife", 200, _log));
            _streaming.RegisterContentProvider(new RecordingProvider("vegetation", 100, _log));

            Assert.That(_streaming.Load(new CellCoord(1, 1)), Is.True);

            Assert.That(_log, Is.EqualTo(new[] { "vegetation.load(1, 1)", "wildlife.load(1, 1)", "event.loaded(1, 1)" }));
            Assert.That(_streaming.GetState(new CellCoord(1, 1)), Is.EqualTo(CellState.Loaded));
            Assert.That(_streaming.LoadedCellCount, Is.EqualTo(1));
        }

        [Test]
        public void Unload_RunsProvidersInReverseWhileRootExistsThenPublishes()
        {
            var veg = new RecordingProvider("vegetation", 100, _log);
            _streaming.RegisterContentProvider(veg);
            _streaming.RegisterContentProvider(new RecordingProvider("wildlife", 200, _log));
            var cell = new CellCoord(0, 0);
            _streaming.Load(cell);
            Assert.That(veg.LastRoot, Is.Not.Null);
            _log.Clear();

            Assert.That(_streaming.Unload(cell), Is.True);

            Assert.That(_log, Is.EqualTo(new[] { "wildlife.unload(0, 0)+root", "vegetation.unload(0, 0)+root", "event.unloaded(0, 0)" }));
            Assert.That(_streaming.IsLoaded(cell), Is.False);
            Assert.That(_streaming.GetCellRoot(cell), Is.Null);
        }

        [Test]
        public void Load_RejectsOutsideWorldAndDoubleLoad()
        {
            Assert.That(_streaming.Load(new CellCoord(9, 9)), Is.False);
            Assert.That(_streaming.Load(new CellCoord(0, 0)), Is.True);
            Assert.That(_streaming.Load(new CellCoord(0, 0)), Is.False);
            Assert.That(_log, Is.EqualTo(new[] { "event.loaded(0, 0)" }));
        }

        [Test]
        public void LateProvider_GetsAlreadyLoadedCells_AndUnregisterCleansUp()
        {
            _streaming.Load(new CellCoord(0, 0));
            _log.Clear();
            var p = new RecordingProvider("audio", 300, _log);

            _streaming.RegisterContentProvider(p);
            Assert.That(_log, Is.EqualTo(new[] { "audio.load(0, 0)" }));

            _log.Clear();
            Assert.That(_streaming.UnregisterContentProvider(p), Is.True);
            Assert.That(_log, Is.EqualTo(new[] { "audio.unload(0, 0)+root" }));
        }

        [Test]
        public void ContextSeed_IsDeterministicPerCell()
        {
            var p = new RecordingProvider("veg", 0, _log);
            _streaming.RegisterContentProvider(p);
            _streaming.Load(new CellCoord(2, 3));
            int first = p.LastSeed;
            _streaming.Unload(new CellCoord(2, 3));
            _streaming.Load(new CellCoord(2, 3));
            Assert.That(p.LastSeed, Is.EqualTo(first));
            Assert.That(first, Is.EqualTo(new CellCoord(2, 3).Seed(_streaming.WorldSeed)));
        }

        [Test]
        public void UpdateFromSources_LoadsCellsInRadiusAndUnloadsTheRest()
        {
            var src = new Source { Position = new Vector3(250f, 0f, 250f), LoadRadiusMetres = 10f };
            _streaming.AddSource(src);
            _streaming.UpdateFromSources();

            var loaded = new List<CellCoord>();
            _streaming.GetLoadedCells(loaded);
            Assert.That(loaded, Is.EquivalentTo(new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(0, 1), new CellCoord(1, 1) }));

            src.Position = new Vector3(128f, 0f, 128f);
            _streaming.UpdateFromSources();
            _streaming.GetLoadedCells(loaded);
            Assert.That(loaded, Is.EquivalentTo(new[] { new CellCoord(0, 0) }));
        }

        [Test]
        public void UpdateFromSources_DiagonalCornerOutsideRadiusIsNotLoaded()
        {
            // 20 m from both edges: neighbours along X and Z are 20 m away, the diagonal is ~28 m away.
            _streaming.AddSource(new Source { Position = new Vector3(236f, 0f, 236f), LoadRadiusMetres = 25f });
            _streaming.UpdateFromSources();
            Assert.That(_streaming.IsLoaded(new CellCoord(1, 0)), Is.True);
            Assert.That(_streaming.IsLoaded(new CellCoord(0, 1)), Is.True);
            Assert.That(_streaming.IsLoaded(new CellCoord(1, 1)), Is.False);
        }

        [Test]
        public void ShiftOrigin_MovesRootsAndPublishesDelta()
        {
            WorldOriginShifted? shifted = null;
            _bus.Subscribe<WorldOriginShifted>(e => shifted = e);
            var cell = new CellCoord(2, 1);
            _streaming.Load(cell);
            Assert.That(_streaming.GetCellRoot(cell).transform.position, Is.EqualTo(new Vector3(512f, 0f, 256f)));

            _streaming.ShiftOrigin(new CellCoord(2, 1));

            Assert.That(shifted.HasValue, Is.True);
            Assert.That(shifted.Value.DeltaMetres, Is.EqualTo(new Vector3(-512f, 0f, -256f)));
            Assert.That(shifted.Value.NewOriginCell, Is.EqualTo(cell));
            Assert.That(_streaming.GetCellRoot(cell).transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(_streaming.CellMinCorner(cell), Is.EqualTo(Vector3.zero));
            Assert.That(_streaming.CellAt(new Vector3(1f, 0f, 1f)), Is.EqualTo(cell));
        }

        [Test]
        public void MarkLoading_IsNotLoadedUntilLoadCompletes()
        {
            var cell = new CellCoord(0, 0);
            _streaming.MarkLoading(cell);
            Assert.That(_streaming.GetState(cell), Is.EqualTo(CellState.Loading));
            Assert.That(_streaming.IsLoaded(cell), Is.False);
            Assert.That(_streaming.Load(cell), Is.True);
            Assert.That(_streaming.IsLoaded(cell), Is.True);
        }
    }
}
