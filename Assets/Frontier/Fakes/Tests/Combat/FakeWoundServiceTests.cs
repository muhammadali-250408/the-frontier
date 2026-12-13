using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeWoundServiceTests
    {
        private FakeWoundService _wounds;
        private FakeHealth _body;
        private List<bool> _closed;

        [SetUp]
        public void SetUp()
        {
            _body = new FakeHealth();
            _wounds = new FakeWoundService { Body = _body };
            _closed = new List<bool>();
            _wounds.Closed += (_, healed) => _closed.Add(healed);
        }

        [Test]
        public void OpenAssignsIncreasingIdsAndBleeding()
        {
            var a = _wounds.Open(WoundType.Laceration, BodyRegion.LeftArm, 0.5f, "item.knife");
            var b = _wounds.Open(WoundType.Bruise, BodyRegion.Chest, 2f, "hazard.horse_kick");
            Assert.That(a, Is.Not.EqualTo(WoundState.NoWound));
            Assert.That(b, Is.GreaterThan(a));
            Assert.That(_wounds.TryGet(b, out var bruise), Is.True);
            Assert.That(bruise.Severity01, Is.EqualTo(1f));
            Assert.That(bruise.IsBleeding, Is.False);
            Assert.That(_wounds.TotalBleedingPerHour, Is.EqualTo(20f));
        }

        [Test]
        public void GunshotWithRetainedBallMustBeExtractedBeforeStitching()
        {
            var id = _wounds.Open(WoundType.Gunshot, BodyRegion.RightLeg, 1f, "item.hawken_rifle", projectileRetained: true);
            Assert.That(_wounds.Treat(new TreatmentRequest(id, TreatmentKind.Stitch)), Is.EqualTo(TreatmentOutcome.Blocked));

            _wounds.FailNextExtraction = true;
            Assert.That(_wounds.Treat(new TreatmentRequest(id, TreatmentKind.ExtractProjectile)), Is.EqualTo(TreatmentOutcome.Failed));
            Assert.That(_wounds.Treat(new TreatmentRequest(id, TreatmentKind.ExtractProjectile)), Is.EqualTo(TreatmentOutcome.Applied));
            Assert.That(_wounds.Treat(new TreatmentRequest(id, TreatmentKind.ExtractProjectile)), Is.EqualTo(TreatmentOutcome.AlreadyApplied));

            Assert.That(_wounds.Treat(new TreatmentRequest(id, TreatmentKind.Stitch, "item.sewing_kit")), Is.EqualTo(TreatmentOutcome.Applied));
            _wounds.TryGet(id, out var w);
            Assert.That(w.Has(WoundFlags.Stitched), Is.True);
            Assert.That(w.Has(WoundFlags.ProjectileRetained), Is.False);
            Assert.That(w.BleedingPerHour, Is.EqualTo(15f));
            Assert.That(_wounds.Treatments.Count, Is.EqualTo(5));
        }

        [Test]
        public void TreatmentOutcomes()
        {
            var cut = _wounds.Open(WoundType.Cut, BodyRegion.LeftHand, 1f, "item.knife");
            Assert.That(_wounds.Treat(new TreatmentRequest(cut, TreatmentKind.Splint)), Is.EqualTo(TreatmentOutcome.NotApplicable));
            Assert.That(_wounds.Treat(new TreatmentRequest(999, TreatmentKind.Bandage)), Is.EqualTo(TreatmentOutcome.UnknownWound));
            Assert.That(_wounds.Treat(new TreatmentRequest(cut, TreatmentKind.Bandage)), Is.EqualTo(TreatmentOutcome.Applied));
            Assert.That(_wounds.Treat(new TreatmentRequest(cut, TreatmentKind.Bandage)), Is.EqualTo(TreatmentOutcome.AlreadyApplied));
            _wounds.TryGet(cut, out var w);
            Assert.That(w.BleedingPerHour, Is.EqualTo(2f));
            Assert.That(_wounds.Treat(new TreatmentRequest(cut, TreatmentKind.Cauterise)), Is.EqualTo(TreatmentOutcome.NotApplicable));
        }

        [Test]
        public void FractureImpairsUntilSplinted()
        {
            var id = _wounds.Open(WoundType.Fracture, BodyRegion.LeftLeg, 0.6f, "hazard.wagon");
            Assert.That(_wounds.ImpairmentOf(BodyRegion.LeftLeg), Is.EqualTo(1f));
            Assert.That(_wounds.ImpairmentOf(BodyRegion.RightLeg), Is.EqualTo(0f));
            _wounds.Treat(new TreatmentRequest(id, TreatmentKind.Splint));
            Assert.That(_wounds.ImpairmentOf(BodyRegion.LeftLeg), Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(_wounds.ImpairmentOf(BodyRegion.None), Is.EqualTo(0.6f).Within(1e-5f));
        }

        [Test]
        public void AdvanceBleedsTheBodyAndHeals()
        {
            _wounds.HealingPerHour = 0.5f;
            _wounds.Open(WoundType.Laceration, BodyRegion.LeftArm, 0.5f, "item.knife");
            _wounds.Advance(1f);
            Assert.That(_body.Health, Is.EqualTo(80f));
            Assert.That(_body.Hits[0].Type, Is.EqualTo(DamageType.Bleeding));
            Assert.That(_body.Hits[0].Has(DamageFlags.OverTime), Is.True);
            Assert.That(_wounds.NowGameHours, Is.EqualTo(1.0));

            _wounds.Advance(1f);
            Assert.That(_wounds.Wounds, Is.Empty);
            Assert.That(_closed, Is.EqualTo(new[] { true }));
        }

        [Test]
        public void RetainedBallStopsHealing()
        {
            _wounds.HealingPerHour = 1f;
            var id = _wounds.Open(WoundType.Gunshot, BodyRegion.Abdomen, 0.1f, "item.musket", projectileRetained: true);
            _wounds.Advance(5f);
            Assert.That(_wounds.TryGet(id, out var w), Is.True);
            Assert.That(w.Healing01, Is.EqualTo(0f));
        }

        [Test]
        public void InfectionAndRemove()
        {
            var id = _wounds.Open(WoundType.Bite, BodyRegion.RightArm, 0.4f, "species.wolf");
            var infected = 0;
            _wounds.Infected += _ => infected++;
            _wounds.SetInfection(id, 0.3f);
            _wounds.SetInfection(id, 0.6f);
            Assert.That(infected, Is.EqualTo(1));
            _wounds.TryGet(id, out var w);
            Assert.That(w.IsInfected, Is.True);
            _wounds.SetInfection(id, 0f);
            _wounds.TryGet(id, out w);
            Assert.That(w.IsInfected, Is.False);

            Assert.That(_wounds.Remove(id), Is.True);
            Assert.That(_wounds.Remove(id), Is.False);
            Assert.That(_closed, Is.EqualTo(new[] { false }));
        }
    }
}
