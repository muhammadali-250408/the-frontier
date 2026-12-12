using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class WaterSampleTests
    {
        [Test]
        public void DepthIsSurfaceMinusBedAndNeverNegative()
        {
            var s = new WaterSample { SurfaceHeightM = 10f, BedHeightM = 8.5f };
            Assert.That(s.DepthM, Is.EqualTo(1.5f).Within(1e-5f));
            s.BedHeightM = 11f;
            Assert.That(s.DepthM, Is.EqualTo(0f));
        }

        [Test]
        public void FlowSpeedIsVelocityMagnitude()
        {
            var s = new WaterSample { FlowVelocityMetresPerSecond = new Vector3(3f, 0f, 4f) };
            Assert.That(s.FlowSpeedMetresPerSecond, Is.EqualTo(5f).Within(1e-5f));
        }

        [TestCase(WaterQuality.Clean, 10f, true)]
        [TestCase(WaterQuality.Silty, 10f, true)]
        [TestCase(WaterQuality.Stagnant, 10f, false)]
        [TestCase(WaterQuality.Alkali, 10f, false)]
        [TestCase(WaterQuality.Saline, 10f, false)]
        [TestCase(WaterQuality.Fouled, 10f, false)]
        [TestCase(WaterQuality.Clean, 60f, false)]
        public void Potability(WaterQuality quality, float temperatureC, bool potable)
        {
            var s = new WaterSample { Quality = quality, TemperatureC = temperatureC };
            Assert.That(s.IsPotable, Is.EqualTo(potable));
        }

        [Test]
        public void ScaldingThreshold()
        {
            Assert.That(new WaterSample { TemperatureC = 44.9f }.IsScalding, Is.False);
            Assert.That(new WaterSample { TemperatureC = 45f }.IsScalding, Is.True);
        }

        [Test]
        public void SaltWaterIsDenser()
        {
            Assert.That(new WaterSample { BodyType = WaterBodyType.River }.DensityKgPerM3, Is.EqualTo(1000f));
            Assert.That(new WaterSample { BodyType = WaterBodyType.Ocean }.DensityKgPerM3, Is.EqualTo(1025f));
            Assert.That(new WaterSample { BodyType = WaterBodyType.Lake, Quality = WaterQuality.Saline }.DensityKgPerM3, Is.EqualTo(1025f));
        }
    }

    public class WadingRulesTests
    {
        private static WaterSample Still(float surface) => new WaterSample { SurfaceHeightM = surface, BedHeightM = surface - 5f };

        [TestCase(-0.1f, WadingBand.Dry)]   // feet above the surface
        [TestCase(0.0f, WadingBand.Dry)]
        [TestCase(0.2f, WadingBand.Splash)] // ankle
        [TestCase(0.6f, WadingBand.Wade)]   // knee to thigh
        [TestCase(1.0f, WadingBand.DeepWade)] // waist
        [TestCase(1.5f, WadingBand.Swim)]   // chest and above
        [TestCase(3.0f, WadingBand.Swim)]
        public void HumanBandsInStillWater(float immersionM, WadingBand expected)
        {
            var state = WadingRules.Evaluate(Still(0f), -immersionM, WaderProfile.Human);
            Assert.That(state.Band, Is.EqualTo(expected));
        }

        [Test]
        public void FastCurrentSweepsAwayAtWadeDepth()
        {
            var water = Still(0f);
            water.FlowVelocityMetresPerSecond = new Vector3(1.5f, 0f, 0f);
            var state = WadingRules.Evaluate(water, -0.6f, WaderProfile.Human); // 0.6 m × 1.5 m/s = 0.9 m²/s
            Assert.That(state.Band, Is.EqualTo(WadingBand.SweptAway));
            Assert.That(state.HazardDepthTimesSpeedM2PerS, Is.EqualTo(0.9f).Within(1e-4f));
            Assert.That(state.CurrentVelocityMetresPerSecond, Is.EqualTo(water.FlowVelocityMetresPerSecond));
        }

        [Test]
        public void FastCurrentDoesNotSweepAwayAtSplashDepth()
        {
            var water = Still(0f);
            water.FlowVelocityMetresPerSecond = new Vector3(0f, 0f, 4f);
            Assert.That(WadingRules.Evaluate(water, -0.2f, WaderProfile.Human).Band, Is.EqualTo(WadingBand.Splash));
        }

        [Test]
        public void VerticalFlowDoesNotCountTowardHazard()
        {
            var water = Still(0f);
            water.FlowVelocityMetresPerSecond = new Vector3(0f, -5f, 0f);
            var state = WadingRules.Evaluate(water, -0.6f, WaderProfile.Human);
            Assert.That(state.Band, Is.EqualTo(WadingBand.Wade));
            Assert.That(state.HazardDepthTimesSpeedM2PerS, Is.EqualTo(0f));
        }

        [Test]
        public void HorseToleratesCurrentThatSweepsAPersonAway()
        {
            var water = Still(0f);
            water.FlowVelocityMetresPerSecond = new Vector3(0f, 0f, 1.2f);
            Assert.That(WadingRules.Evaluate(water, -0.6f, WaderProfile.Human).Band, Is.EqualTo(WadingBand.SweptAway));
            Assert.That(WadingRules.Evaluate(water, -0.6f, WaderProfile.Horse).Band, Is.EqualTo(WadingBand.Wade));
        }

        [Test]
        public void SwimmerIsSweptAwayOnlyWhenCurrentOutpacesThem()
        {
            var water = Still(0f);
            water.FlowVelocityMetresPerSecond = new Vector3(0f, 0f, 0.8f);
            Assert.That(WadingRules.Evaluate(water, -2f, WaderProfile.Human).Band, Is.EqualTo(WadingBand.Swim));
            water.FlowVelocityMetresPerSecond = new Vector3(0f, 0f, 1.3f);
            Assert.That(WadingRules.Evaluate(water, -2f, WaderProfile.Human).Band, Is.EqualTo(WadingBand.SweptAway));
            Assert.That(WadingRules.Evaluate(water, -2f, WaderProfile.Horse).Band, Is.EqualTo(WadingBand.Swim));
        }

        [Test]
        public void ImmersionFractionIsClamped()
        {
            var state = WadingRules.Evaluate(Still(0f), -10f, WaderProfile.Human);
            Assert.That(state.Immersion01, Is.EqualTo(1f));
            Assert.That(state.ImmersionDepthM, Is.EqualTo(10f).Within(1e-5f));
        }

        [Test]
        public void ZeroHeightProfileIsDry()
        {
            Assert.That(WadingRules.Evaluate(Still(0f), -1f, new WaderProfile(0f, 1f, 1f)).Band, Is.EqualTo(WadingBand.Dry));
        }
    }

    public class BuoyancyMathTests
    {
        [TestCase(-2f, 0f)]   // sphere far above the water
        [TestCase(-1f, 0f)]   // touching from above
        [TestCase(0f, 0.5f)]  // half in
        [TestCase(1f, 1f)]    // touching from below
        [TestCase(5f, 1f)]    // deep under
        public void SphereSubmergedFraction(float surfaceY, float expected)
        {
            Assert.That(BuoyancyMath.SphereSubmergedFraction01(surfaceY, 0f, 1f), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void SphereFractionIsMonotonic()
        {
            float previous = 0f;
            for (float y = -1f; y <= 1f; y += 0.05f)
            {
                float f = BuoyancyMath.SphereSubmergedFraction01(y, 0f, 1f);
                Assert.That(f, Is.GreaterThanOrEqualTo(previous - 1e-6f));
                previous = f;
            }
        }

        [Test]
        public void HalfSubmergedCubicMetreOfFreshWater()
        {
            Assert.That(BuoyancyMath.BuoyantForceNewtons(1f, 0.5f), Is.EqualTo(4905f).Within(0.01f));
        }

        [Test]
        public void ForceClampsInputs()
        {
            Assert.That(BuoyancyMath.BuoyantForceNewtons(-1f, 0.5f), Is.EqualTo(0f));
            Assert.That(BuoyancyMath.BuoyantForceNewtons(1f, 2f), Is.EqualTo(9810f).Within(0.01f));
        }
    }
}
