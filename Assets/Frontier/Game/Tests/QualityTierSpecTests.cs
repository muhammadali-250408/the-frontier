using System;
using System.Linq;
using Frontier.Game.Rendering;
using NUnit.Framework;

namespace Frontier.Game.Tests
{
    public class QualityTierSpecTests
    {
        [Test]
        public void TiersAreIndexedByEnumValue()
        {
            Assert.That(QualityTiers.All.Length, Is.EqualTo(Enum.GetValues(typeof(QualityTier)).Length));
            for (int i = 0; i < QualityTiers.All.Length; i++)
                Assert.That((int)QualityTiers.All[i].Tier, Is.EqualTo(i));
        }

        [Test]
        public void EachSpecIsInternallyConsistent()
        {
            foreach (var t in QualityTiers.All)
            {
                Assert.That(t.Name, Is.EqualTo(t.Tier.ToString()));
                Assert.That(new[] { 1, 2, 4, 8 }, Does.Contain(t.Msaa), t.Name);
                Assert.That(t.RenderScale, Is.InRange(0.5f, 1f), t.Name);
                Assert.That(t.ShadowCascades, Is.InRange(1, 4), t.Name);
                Assert.That(t.CascadeSplits.Length, Is.EqualTo(t.ShadowCascades - 1), t.Name);
                for (int i = 0; i < t.CascadeSplits.Length; i++)
                {
                    Assert.That(t.CascadeSplits[i], Is.GreaterThan(i == 0 ? 0f : t.CascadeSplits[i - 1]), t.Name);
                    Assert.That(t.CascadeSplits[i], Is.LessThan(1f), t.Name);
                }
                Assert.That(t.ShadowResolution & (t.ShadowResolution - 1), Is.Zero, t.Name + " shadow map must be a power of two");
                Assert.That(t.ShadowDistance, Is.LessThan(t.FarClip), t.Name);
                Assert.That(t.TerrainBillboardStart, Is.LessThan(t.TerrainTreeDistance), t.Name);
                Assert.That(t.TerrainDetailDistance, Is.LessThan(t.TerrainBasemapDistance), t.Name);
                Assert.That(t.TerrainTreeDistance, Is.LessThanOrEqualTo(t.FarClip), t.Name);
                Assert.That(t.TerrainDetailDensity, Is.InRange(0f, 1f), t.Name);
                Assert.That(new[] { 1, 2, 4, 255 }, Does.Contain(t.SkinWeights), t.Name);
            }
        }

        [Test]
        public void HigherTiersNeverLookWorse()
        {
            for (int i = 1; i < QualityTiers.All.Length; i++)
            {
                var lo = QualityTiers.All[i - 1];
                var hi = QualityTiers.All[i];
                Assert.That(hi.RenderScale, Is.GreaterThanOrEqualTo(lo.RenderScale));
                Assert.That(hi.Msaa, Is.GreaterThanOrEqualTo(lo.Msaa));
                Assert.That(hi.ShadowDistance, Is.GreaterThan(lo.ShadowDistance));
                Assert.That(hi.ShadowResolution, Is.GreaterThanOrEqualTo(lo.ShadowResolution));
                Assert.That(hi.ShadowCascades, Is.GreaterThanOrEqualTo(lo.ShadowCascades));
                Assert.That(hi.LodBias, Is.GreaterThan(lo.LodBias));
                Assert.That(hi.FarClip, Is.GreaterThan(lo.FarClip));
                Assert.That(hi.TerrainPixelError, Is.LessThan(lo.TerrainPixelError));
                Assert.That(hi.TerrainTreeDistance, Is.GreaterThan(lo.TerrainTreeDistance));
                Assert.That(hi.TextureMipmapLimit, Is.LessThanOrEqualTo(lo.TextureMipmapLimit));
            }
        }

        [Test]
        public void LowTierIsCheapEnoughForIntegratedGraphics()
        {
            var low = QualityTiers.Low;
            Assert.That(low.RenderScale, Is.LessThan(1f));
            Assert.That(low.Msaa, Is.EqualTo(1));
            Assert.That(low.ShadowResolution, Is.LessThanOrEqualTo(1024));
            Assert.That(low.ShadowCascades, Is.LessThanOrEqualTo(2));
            Assert.That(low.SoftShadows, Is.EqualTo(TierSoftShadows.Off));
            Assert.That(low.AdditionalLightShadows, Is.False);
            Assert.That(low.OpaqueTexture, Is.False);
        }

        [Test]
        public void FogHidesTheFarClip()
        {
            foreach (var t in QualityTiers.All)
            {
                var d = t.MinFogDensity * t.FarClip;
                var remaining = Math.Exp(-d * d);
                Assert.That(remaining, Is.EqualTo(0.02).Within(1e-4), t.Name);
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => QualityTierSpec.FogDensityForFarClip(0f));
        }

        [TestCase("Intel(R) Iris(R) Xe Graphics", 16384, QualityTier.Low)]
        [TestCase("Intel(R) UHD Graphics 620", 8192, QualityTier.Low)]
        [TestCase("AMD Radeon(TM) Graphics", 16384, QualityTier.Low)]
        [TestCase("AMD Radeon 780M", 8192, QualityTier.Low)]
        [TestCase("AMD Radeon(TM) Vega 8 Graphics", 2048, QualityTier.Low)]
        [TestCase("NVIDIA GeForce MX450", 2048, QualityTier.Low)]
        [TestCase("NVIDIA GeForce GTX 1660 SUPER", 6144, QualityTier.Medium)]
        [TestCase("NVIDIA GeForce RTX 3050 Laptop GPU", 4096, QualityTier.Medium)]
        [TestCase("Intel(R) Arc(TM) A770 Graphics", 16384, QualityTier.High)]
        [TestCase("NVIDIA GeForce RTX 3070", 8192, QualityTier.High)]
        [TestCase("AMD Radeon RX 6800 XT", 16384, QualityTier.High)]
        [TestCase("Unknown GPU", 0, QualityTier.Medium)]
        [TestCase(null, 0, QualityTier.Medium)]
        public void SuggestPicksSensibleTier(string gpu, int vram, QualityTier expected)
        {
            Assert.That(QualityTiers.Suggest(gpu, vram), Is.EqualTo(expected));
        }

        [Test]
        public void GetReturnsMatchingSpec()
        {
            foreach (QualityTier tier in Enum.GetValues(typeof(QualityTier)))
                Assert.That(QualityTiers.Get(tier).Tier, Is.EqualTo(tier));
            Assert.That(QualityTiers.All.Select(t => t.Name).Distinct().Count(), Is.EqualTo(QualityTiers.All.Length));
        }
    }
}
