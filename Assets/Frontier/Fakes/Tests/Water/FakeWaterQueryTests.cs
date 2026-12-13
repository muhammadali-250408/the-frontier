using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeWaterQueryTests
    {
        [Test]
        public void EmptyFakeIsADryWorld()
        {
            var q = new FakeWaterQuery();
            Assert.That(q.TryGetWater(Vector3.zero, out var s), Is.False);
            Assert.That(s.DepthM, Is.EqualTo(0f));
            Assert.That(q.TryGetSurfaceHeight(Vector3.zero, out _), Is.False);
            Assert.That(q.TryFindNearestWater(Vector3.zero, 1000f, false, out _, out _), Is.False);
        }

        [Test]
        public void SampleInsideBodyReturnsItsValues()
        {
            var q = new FakeWaterQuery();
            q.Add(new FakeWaterBody
            {
                AreaXZ = Rect.MinMaxRect(0f, 0f, 10f, 10f),
                SurfaceHeightM = 5f,
                BedHeightM = 3f,
                FlowVelocityMetresPerSecond = new Vector3(1f, 0f, 0f),
                TemperatureC = 70f,
                BodyType = WaterBodyType.HotSpring,
                Quality = WaterQuality.Clean,
                WaterBodyId = "water.test-spring",
            });

            Assert.That(q.TryGetWater(new Vector3(5f, 100f, 5f), out var s), Is.True);
            Assert.That(s.DepthM, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(s.FlowSpeedMetresPerSecond, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(s.BodyType, Is.EqualTo(WaterBodyType.HotSpring));
            Assert.That(s.IsScalding, Is.True);
            Assert.That(s.IsPotable, Is.False);
            Assert.That(s.WaterBodyId, Is.EqualTo("water.test-spring"));
            Assert.That(q.TryGetSurfaceHeight(new Vector3(5f, 0f, 5f), out float h), Is.True);
            Assert.That(h, Is.EqualTo(5f));
            Assert.That(q.TryGetWater(new Vector3(11f, 0f, 5f), out _), Is.False);
        }

        [Test]
        public void TestRiverBankPassesThroughEveryBand()
        {
            var q = new FakeWaterQuery();
            q.AddTestRiver();
            var seen = new System.Collections.Generic.List<WadingBand>();
            for (float x = -9.9f; x <= 0f; x += 0.1f)
            {
                Assert.That(q.TryGetWater(new Vector3(x, 0f, 0f), out var s), Is.True);
                var band = WadingRules.Evaluate(s, s.BedHeightM, WaderProfile.Human).Band;
                if (seen.Count == 0 || seen[seen.Count - 1] != band) seen.Add(band);
            }
            Assert.That(seen, Is.EqualTo(new[] { WadingBand.Splash, WadingBand.Wade, WadingBand.DeepWade, WadingBand.Swim }));
        }

        [Test]
        public void LastAddedBodyWinsWhereBodiesOverlap()
        {
            var q = new FakeWaterQuery();
            q.Add(new FakeWaterBody { AreaXZ = Rect.MinMaxRect(0f, 0f, 10f, 10f), SurfaceHeightM = 1f });
            q.Add(new FakeWaterBody { AreaXZ = Rect.MinMaxRect(4f, 4f, 6f, 6f), SurfaceHeightM = 2f, BodyType = WaterBodyType.Spring });
            q.TryGetWater(new Vector3(5f, 0f, 5f), out var inner);
            q.TryGetWater(new Vector3(1f, 0f, 1f), out var outer);
            Assert.That(inner.BodyType, Is.EqualTo(WaterBodyType.Spring));
            Assert.That(outer.SurfaceHeightM, Is.EqualTo(1f));
        }

        [Test]
        public void FindsNearestWaterWithinRadius()
        {
            var q = new FakeWaterQuery();
            q.AddTestRiver(centreX: 50f);
            Assert.That(q.TryFindNearestWater(Vector3.zero, 30f, false, out _, out _), Is.False);
            Assert.That(q.TryFindNearestWater(Vector3.zero, 45f, false, out var p, out var s), Is.True);
            Assert.That(p.x, Is.EqualTo(40.01f).Within(1e-3f));
            Assert.That(p.z, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(s.DepthM, Is.GreaterThan(0f));
            Assert.That(q.TryGetWater(p, out _), Is.True);
        }

        [Test]
        public void PotableOnlySkipsBadWater()
        {
            var q = new FakeWaterQuery();
            q.Add(new FakeWaterBody { AreaXZ = Rect.MinMaxRect(5f, -1f, 6f, 1f), SurfaceHeightM = 0f, BedHeightM = -1f, Quality = WaterQuality.Alkali });
            q.Add(new FakeWaterBody { AreaXZ = Rect.MinMaxRect(20f, -1f, 21f, 1f), SurfaceHeightM = 0f, BedHeightM = -1f, Quality = WaterQuality.Clean, BodyType = WaterBodyType.Spring });

            Assert.That(q.TryFindNearestWater(Vector3.zero, 100f, false, out var any, out _), Is.True);
            Assert.That(any.x, Is.EqualTo(5f).Within(0.02f));
            Assert.That(q.TryFindNearestWater(Vector3.zero, 100f, true, out var good, out var s), Is.True);
            Assert.That(good.x, Is.EqualTo(20f).Within(0.02f));
            Assert.That(s.BodyType, Is.EqualTo(WaterBodyType.Spring));
        }

        [Test]
        public void ClearEmptiesTheWorld()
        {
            var q = new FakeWaterQuery();
            q.AddTestRiver();
            q.Clear();
            Assert.That(q.TryGetWater(Vector3.zero, out _), Is.False);
        }
    }
}
