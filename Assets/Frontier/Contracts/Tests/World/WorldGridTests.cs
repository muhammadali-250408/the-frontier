using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class WorldGridTests
    {
        [Test]
        public void CellCoord_EqualityAndHash()
        {
            Assert.That(new CellCoord(2, -3), Is.EqualTo(new CellCoord(2, -3)));
            Assert.That(new CellCoord(2, -3) == new CellCoord(2, -3), Is.True);
            Assert.That(new CellCoord(2, -3) != new CellCoord(-3, 2), Is.True);
            Assert.That(new CellCoord(2, -3).GetHashCode(), Is.EqualTo(new CellCoord(2, -3).GetHashCode()));
        }

        [Test]
        public void CellCoord_ChebyshevDistance()
        {
            Assert.That(new CellCoord(0, 0).ChebyshevDistance(new CellCoord(2, -1)), Is.EqualTo(2));
            Assert.That(new CellCoord(5, 5).ChebyshevDistance(new CellCoord(5, 5)), Is.EqualTo(0));
        }

        [Test]
        public void CellCoord_SeedIsDeterministicAndVaries()
        {
            var a = new CellCoord(1, 2);
            Assert.That(a.Seed(42), Is.EqualTo(new CellCoord(1, 2).Seed(42)));
            Assert.That(a.Seed(42), Is.Not.EqualTo(new CellCoord(2, 1).Seed(42)));
            Assert.That(a.Seed(42), Is.Not.EqualTo(a.Seed(43)));
        }

        [Test]
        public void Grid_CellAtAbsolute_IsHalfOpenAndFloorsNegatives()
        {
            var g = WorldGridSpec.VerticalSlice;
            Assert.That(g.CellAtAbsolute(new Vector3(0f, 0f, 0f)), Is.EqualTo(new CellCoord(0, 0)));
            Assert.That(g.CellAtAbsolute(new Vector3(255.9f, 0f, 10f)), Is.EqualTo(new CellCoord(0, 0)));
            Assert.That(g.CellAtAbsolute(new Vector3(256f, 0f, 512f)), Is.EqualTo(new CellCoord(1, 2)));
            Assert.That(g.CellAtAbsolute(new Vector3(-0.1f, 0f, -300f)), Is.EqualTo(new CellCoord(-1, -2)));
        }

        [Test]
        public void Grid_VerticalSlice_IsFourByFourCellsOf256m()
        {
            var g = WorldGridSpec.VerticalSlice;
            Assert.That(g.CellSizeMetres, Is.EqualTo(256f));
            Assert.That(g.CellCountX, Is.EqualTo(4));
            Assert.That(g.CellCountZ, Is.EqualTo(4));
            Assert.That(g.Contains(new CellCoord(3, 3)), Is.True);
            Assert.That(g.Contains(new CellCoord(4, 0)), Is.False);
            Assert.That(g.Contains(new CellCoord(0, -1)), Is.False);
        }

        [Test]
        public void Grid_CornersAndCentres()
        {
            var g = WorldGridSpec.VerticalSlice;
            Assert.That(g.CellMinAbsolute(new CellCoord(1, 2)), Is.EqualTo(new Vector3(256f, 0f, 512f)));
            Assert.That(g.CellCentreAbsolute(new CellCoord(0, 0)), Is.EqualTo(new Vector3(128f, 0f, 128f)));
        }

        [Test]
        public void Grid_WorldAbsoluteRoundTripWithOrigin()
        {
            var g = WorldGridSpec.VerticalSlice;
            var origin = new CellCoord(2, 1);
            var world = new Vector3(10f, 5f, -20f);
            var abs = g.ToAbsolute(world, origin);
            Assert.That(abs, Is.EqualTo(new Vector3(522f, 5f, 236f)));
            Assert.That(g.ToWorld(abs, origin), Is.EqualTo(world));
        }

        [Test]
        public void Grid_RejectsBadSpec()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldGridSpec(0f, new CellCoord(0, 0), new CellCoord(1, 1)));
            Assert.Throws<System.ArgumentException>(() => new WorldGridSpec(256f, new CellCoord(2, 0), new CellCoord(1, 1)));
        }

        [Test]
        public void BiomeId_DefaultIsNoneAndEmptyStringIsNone()
        {
            Assert.That(default(BiomeId).IsNone, Is.True);
            Assert.That(new BiomeId("").IsNone, Is.True);
            Assert.That(new BiomeId("") == BiomeId.None, Is.True);
            Assert.That(new BiomeId("biome.pnw_douglas_fir"), Is.EqualTo(new BiomeId("biome.pnw_douglas_fir")));
            Assert.That(new BiomeId("biome.a") != new BiomeId("biome.b"), Is.True);
        }

        [Test]
        public void SurfaceType_ValuesAreStable()
        {
            // Saved data and audio tables store these as integers; changing one is a breaking change.
            Assert.That((int)SurfaceType.Unknown, Is.EqualTo(0));
            Assert.That((int)SurfaceType.Grass, Is.EqualTo(1));
            Assert.That((int)SurfaceType.Rock, Is.EqualTo(6));
            Assert.That((int)SurfaceType.Hardpan, Is.EqualTo(10));
        }

        [Test]
        public void CellLoadContext_Contains_IsHalfOpen()
        {
            var ctx = new CellLoadContext(new CellCoord(0, 0), new Vector3(100f, 0f, 200f), 256f, null, 0);
            Assert.That(ctx.Contains(new Vector3(100f, 50f, 200f)), Is.True);
            Assert.That(ctx.Contains(new Vector3(355.9f, 0f, 455.9f)), Is.True);
            Assert.That(ctx.Contains(new Vector3(356f, 0f, 300f)), Is.False);
        }
    }
}
