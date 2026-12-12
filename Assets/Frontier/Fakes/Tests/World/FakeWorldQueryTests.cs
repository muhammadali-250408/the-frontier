using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeWorldQueryTests
    {
        [Test]
        public void Flat_ReturnsConfiguredHeightAndZeroSlope()
        {
            var q = new FakeWorldQuery { FlatHeightMetres = 12.5f };
            var p = new Vector3(100f, 999f, 300f);
            Assert.That(q.HeightAt(p), Is.EqualTo(12.5f));
            Assert.That(q.SlopeDegreesAt(p), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(Vector3.Distance(q.NormalAt(p), Vector3.up), Is.LessThan(1e-4f));
        }

        [Test]
        public void PlaneSlope_GivesExpectedSlopeAndHeight()
        {
            var q = new FakeWorldQuery();
            q.SetPlaneSlope(30f);
            var p = new Vector3(100f, 0f, 100f);
            Assert.That(q.SlopeDegreesAt(p), Is.EqualTo(30f).Within(0.01f));
            Assert.That(q.HeightAt(p), Is.EqualTo(100f * Mathf.Tan(30f * Mathf.Deg2Rad)).Within(1e-3f));
            Assert.That(q.NormalAt(p).x, Is.LessThan(0f), "normal leans away from the uphill direction");
        }

        [Test]
        public void SurfaceAndBiome_UseDefaultsThenLastRectWins()
        {
            var q = new FakeWorldQuery { DefaultSurface = SurfaceType.Dirt };
            q.AddSurfaceRect(new Rect(0f, 0f, 100f, 100f), SurfaceType.Sand);
            q.AddSurfaceRect(new Rect(50f, 50f, 10f, 10f), SurfaceType.Rock);
            q.AddBiomeRect(new Rect(0f, 0f, 100f, 100f), new BiomeId("biome.sw_sonoran_desert"));

            Assert.That(q.SurfaceAt(new Vector3(10f, 0f, 10f)), Is.EqualTo(SurfaceType.Sand));
            Assert.That(q.SurfaceAt(new Vector3(55f, 0f, 55f)), Is.EqualTo(SurfaceType.Rock));
            Assert.That(q.SurfaceAt(new Vector3(500f, 0f, 500f)), Is.EqualTo(SurfaceType.Dirt));
            Assert.That(q.BiomeAt(new Vector3(10f, 0f, 10f)), Is.EqualTo(new BiomeId("biome.sw_sonoran_desert")));
            Assert.That(q.BiomeAt(new Vector3(500f, 0f, 500f)), Is.EqualTo(q.DefaultBiome));
        }

        [Test]
        public void OutsideWorld_UnknownSurfaceNoBiomeClampedHeight()
        {
            var q = new FakeWorldQuery();
            q.SetPlaneSlope(10f);
            var outside = new Vector3(5000f, 0f, 10f);
            Assert.That(q.IsInsideWorld(outside), Is.False);
            Assert.That(q.SurfaceAt(outside), Is.EqualTo(SurfaceType.Unknown));
            Assert.That(q.BiomeAt(outside).IsNone, Is.True);
            Assert.That(q.HeightAt(outside), Is.EqualTo(q.HeightAt(new Vector3(1023.999f, 0f, 10f))).Within(0.01f));
            Assert.That(q.TrySample(outside, out _), Is.False);
            Assert.That(q.IsCellLoaded(outside), Is.False);
        }

        [Test]
        public void TrySample_FillsEveryField()
        {
            var q = new FakeWorldQuery { FlatHeightMetres = 3f, DefaultSurface = SurfaceType.ForestFloor };
            Assert.That(q.TrySample(new Vector3(10f, 0f, 10f), out var s), Is.True);
            Assert.That(s.HeightMetres, Is.EqualTo(3f));
            Assert.That(s.Surface, Is.EqualTo(SurfaceType.ForestFloor));
            Assert.That(s.Biome, Is.EqualTo(q.DefaultBiome));
            Assert.That(s.SlopeDegrees, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(s.IsDetailed, Is.True, "with no streaming attached every in-world cell counts as loaded");
        }

        [Test]
        public void WithStreaming_UsesItsLoadStateAndOrigin()
        {
            var streaming = new FakeWorldStreaming(WorldGridSpec.VerticalSlice, null, createCellRoots: false);
            var q = new FakeWorldQuery(WorldGridSpec.VerticalSlice, streaming);
            q.AddSurfaceRect(new Rect(256f, 0f, 256f, 256f), SurfaceType.Snow); // absolute cell (1,0)

            var p = new Vector3(300f, 0f, 10f);
            Assert.That(q.IsCellLoaded(p), Is.False);
            streaming.Load(new CellCoord(1, 0));
            Assert.That(q.IsCellLoaded(p), Is.True);
            Assert.That(q.SurfaceAt(p), Is.EqualTo(SurfaceType.Snow));

            // After the origin moves to cell (1,0), absolute cell (1,0) starts at Unity world X = 0.
            streaming.ShiftOrigin(new CellCoord(1, 0));
            Assert.That(q.SurfaceAt(new Vector3(10f, 0f, 10f)), Is.EqualTo(SurfaceType.Snow));
            Assert.That(q.IsCellLoaded(new Vector3(10f, 0f, 10f)), Is.True);
        }
    }
}
