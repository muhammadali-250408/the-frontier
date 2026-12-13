using Frontier.Contracts;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class SoundPropagationTests
    {
        [Test]
        public void LevelDropsSixDecibelsPerDoubling()
        {
            Assert.AreEqual(100f, SoundPropagation.LevelAtDistanceDb(100f, 1f), 1e-3f);
            Assert.AreEqual(100f - 6.0206f, SoundPropagation.LevelAtDistanceDb(100f, 2f), 1e-3f);
            Assert.AreEqual(60f, SoundPropagation.LevelAtDistanceDb(100f, 100f), 1e-3f);
        }

        [Test]
        public void DistancesInsideOneMetreClampToSourceLevel()
        {
            Assert.AreEqual(80f, SoundPropagation.LevelAtDistanceDb(80f, 0f), 1e-3f);
        }

        [Test]
        public void AudibleRadiusIsInverseOfLevel()
        {
            float r = SoundPropagation.AudibleRadiusMetres(160f, 10f); // rifle heard by a deer
            Assert.AreEqual(10f, SoundPropagation.LevelAtDistanceDb(160f, r), 1e-2f);
            Assert.AreEqual(0f, SoundPropagation.AudibleRadiusMetres(5f, 10f));
        }
    }

    public class AnimalNeedsTests
    {
        [Test]
        public void SettersClamp()
        {
            var n = new AnimalNeeds { Hunger01 = 2f, Fear01 = -1f };
            Assert.AreEqual(1f, n.Hunger01);
            Assert.AreEqual(0f, n.Fear01);
        }

        [Test]
        public void GetAndSetCoverEveryNeed()
        {
            var n = new AnimalNeeds();
            for (int i = 0; i < AnimalNeeds.Count; i++)
            {
                n.Set((AnimalNeed)i, 0.1f * (i + 1));
                Assert.AreEqual(0.1f * (i + 1), n.Get((AnimalNeed)i), 1e-6f);
            }
        }

        [Test]
        public void MostUrgentPicksHighestAndBreaksTiesByOrder()
        {
            var n = new AnimalNeeds { Hunger01 = 0.5f, Thirst01 = 0.5f, Fatigue01 = 0.2f };
            Assert.AreEqual(AnimalNeed.Hunger, n.MostUrgent());
            n.Fear01 = 0.9f;
            Assert.AreEqual(AnimalNeed.Fear, n.MostUrgent());
        }

        [Test]
        public void AdvanceRaisesDrivesAndCalmsFear()
        {
            var n = new AnimalNeeds { Fear01 = 1f };
            n.Advance(AnimalNeedRates.DefaultGrazer, 4f);
            Assert.AreEqual(0.5f, n.Hunger01, 1e-5f);
            Assert.AreEqual(1f / 3f, n.Thirst01, 1e-5f);
            Assert.AreEqual(0f, n.Fear01);
        }

        [Test]
        public void AdvanceIgnoresNonPositiveTime()
        {
            var n = new AnimalNeeds { Hunger01 = 0.3f };
            n.Advance(AnimalNeedRates.DefaultGrazer, -1f);
            Assert.AreEqual(0.3f, n.Hunger01);
        }
    }

    public class SimLodSettingsTests
    {
        [Test]
        public void TierByDistance()
        {
            var s = SimLodSettings.Default;
            Assert.AreEqual(SimLodTier.Hero, s.TierFor(10f, true));
            Assert.AreEqual(SimLodTier.Near, s.TierFor(300f, true));
            Assert.AreEqual(SimLodTier.Far, s.TierFor(1000f, true));
            Assert.AreEqual(SimLodTier.Abstract, s.TierFor(5000f, true));
            Assert.AreEqual(SimLodTier.Abstract, s.TierFor(10f, false));
        }

        [Test]
        public void HysteresisHoldsTierNearBoundary()
        {
            var s = SimLodSettings.Default; // hero 150, hysteresis 20
            Assert.AreEqual(SimLodTier.Hero, s.TierFor(160f, true, SimLodTier.Hero));
            Assert.AreEqual(SimLodTier.Near, s.TierFor(175f, true, SimLodTier.Hero));
            Assert.AreEqual(SimLodTier.Near, s.TierFor(140f, true, SimLodTier.Near));
            Assert.AreEqual(SimLodTier.Hero, s.TierFor(125f, true, SimLodTier.Near));
        }

        [Test]
        public void HysteresisNeverHoldsInUnloadedCell()
        {
            Assert.AreEqual(SimLodTier.Abstract, SimLodSettings.Default.TierFor(10f, false, SimLodTier.Hero));
        }

        [Test]
        public void TickIntervals()
        {
            var s = SimLodSettings.Default;
            Assert.AreEqual(0f, s.TickSecondsFor(SimLodTier.Hero));
            Assert.AreEqual(0.25f, s.TickSecondsFor(SimLodTier.Near));
            Assert.IsTrue(float.IsPositiveInfinity(s.TickSecondsFor(SimLodTier.Abstract)));
        }
    }

    public class SensesProfileTests
    {
        [Test]
        public void ViewConeRespectsAngleAndRange()
        {
            var senses = new SensesProfile { SightRangeMetres = 100f, FieldOfViewDegrees = 180f };
            Vector3 eye = Vector3.zero, fwd = Vector3.forward;
            Assert.IsTrue(senses.InViewCone(eye, fwd, new Vector3(0f, 0f, 50f)));
            Assert.IsTrue(senses.InViewCone(eye, fwd, new Vector3(50f, 0f, 1f)));
            Assert.IsFalse(senses.InViewCone(eye, fwd, new Vector3(0f, 0f, -50f)));
            Assert.IsFalse(senses.InViewCone(eye, fwd, new Vector3(0f, 0f, 150f)));
        }

        [Test]
        public void PreyWithWideFieldSeesBehindTheShoulder()
        {
            var senses = SensesProfile.DefaultPrey; // 300 degrees
            Assert.IsTrue(senses.InViewCone(Vector3.zero, Vector3.forward, new Vector3(30f, 0f, -30f)));
            Assert.IsFalse(senses.InViewCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -30f)));
        }
    }

    public class PerceivedStimulusTests
    {
        [Test]
        public void ConstructorClampsStrength()
        {
            var s = new PerceivedStimulus(StimulusKind.Sound, 1, PerceivableKind.Player, Vector3.zero, 3f, 0.0, NoiseKind.Gunshot);
            Assert.AreEqual(1f, s.Strength01);
            Assert.AreEqual(NoiseKind.Gunshot, s.NoiseKind);
        }
    }
}
