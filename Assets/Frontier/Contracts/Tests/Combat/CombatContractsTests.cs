using System;
using System.Linq;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Contracts.Tests
{
    public class CombatContractsTests
    {
        [Test]
        public void EnumNumbersArePinned()
        {
            Assert.That((int)DamageType.Ballistic, Is.EqualTo(1));
            Assert.That((int)DamageType.Bleeding, Is.EqualTo(17));
            Assert.That((int)DamageType.Explosion, Is.EqualTo(18));
            Assert.That((int)BodyRegion.Chest, Is.EqualTo(3));
            Assert.That((int)BodyRegion.RightFoot, Is.EqualTo(13));
            Assert.That((int)WeaponClass.PercussionRevolver, Is.EqualTo(9));
            Assert.That((int)WeaponClass.Environment, Is.EqualTo(13));
            Assert.That((int)WoundType.Gunshot, Is.EqualTo(3));
            Assert.That((int)WoundType.Bruise, Is.EqualTo(11));
            Assert.That((int)TreatmentKind.ExtractProjectile, Is.EqualTo(6));
            Assert.That((int)TreatmentKind.Rewarm, Is.EqualTo(10));
            Assert.That((int)MisfireReason.ChainFire, Is.EqualTo(8));
        }

        [Test]
        public void BodyRegionClassification()
        {
            Assert.That(BodyRegions.Located.Count, Is.EqualTo(13));
            Assert.That(BodyRegions.Located, Does.Not.Contain(BodyRegion.None));
            foreach (var r in BodyRegions.Located)
            {
                var kinds = (BodyRegions.IsVital(r) ? 1 : 0) + (BodyRegions.IsArm(r) ? 1 : 0) + (BodyRegions.IsLeg(r) ? 1 : 0);
                Assert.That(kinds, Is.EqualTo(1), r.ToString());
            }
            Assert.That(BodyRegions.IsVital(BodyRegion.None), Is.False);
            Assert.That(BodyRegions.IsLimb(BodyRegion.LeftFoot), Is.True);
            Assert.That(BodyRegions.SideOf(BodyRegion.LeftHand), Is.EqualTo(BodySide.Left));
            Assert.That(BodyRegions.SideOf(BodyRegion.RightLeg), Is.EqualTo(BodySide.Right));
            Assert.That(BodyRegions.SideOf(BodyRegion.Chest), Is.EqualTo(BodySide.Centre));
        }

        [Test]
        public void BodyRegionParsesDebugNames()
        {
            Assert.That(BodyRegions.TryParse("leftleg", out var r), Is.True);
            Assert.That(r, Is.EqualTo(BodyRegion.LeftLeg));
            Assert.That(BodyRegions.TryParse("tail", out _), Is.False);
            Assert.That(BodyRegions.TryParse("99", out _), Is.False);
        }

        [Test]
        public void DamageInfoFactoriesClampAndNormalise()
        {
            var hit = DamageInfo.Hit(-5f, DamageType.Ballistic, BodyRegion.Chest, Vector3.one, new Vector3(0, 0, 10),
                null, "item.hawken_rifle", WeaponClass.MuzzleloadingRifle);
            Assert.That(hit.Amount, Is.EqualTo(0f));
            Assert.That(hit.Direction, Is.EqualTo(Vector3.forward));
            Assert.That(hit.SourceId, Is.EqualTo(string.Empty));

            var bleed = DamageInfo.Unlocated(3f, DamageType.Bleeding, "wounds").With(DamageFlags.OverTime);
            Assert.That(bleed.Region, Is.EqualTo(BodyRegion.None));
            Assert.That(bleed.Has(DamageFlags.OverTime), Is.True);
            Assert.That(bleed.Has(DamageFlags.OverTime | DamageFlags.Projectile), Is.False);
        }

        [Test]
        public void HealthLimitsClamp()
        {
            Assert.That(HealthLimits.Clamp(150f, 100f), Is.EqualTo(100f));
            Assert.That(HealthLimits.Clamp(-1f, 100f), Is.EqualTo(0f));
            Assert.That(HealthLimits.To01(25f, 100f), Is.EqualTo(0.25f));
            Assert.That(HealthLimits.To01(5f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void EveryWoundTypeHasATreatmentExceptNone()
        {
            var kinds = (TreatmentKind[])Enum.GetValues(typeof(TreatmentKind));
            foreach (WoundType wound in Enum.GetValues(typeof(WoundType)))
            {
                var any = kinds.Any(k => TreatmentRules.Applies(k, wound));
                Assert.That(any, Is.EqualTo(wound != WoundType.None), wound.ToString());
            }
            Assert.That(kinds.Any(k => TreatmentRules.Applies(k, WoundType.None)), Is.False);
        }

        [Test]
        public void TreatmentRulesMatchPeriodPractice()
        {
            Assert.That(TreatmentRules.Applies(TreatmentKind.Splint, WoundType.Fracture), Is.True);
            Assert.That(TreatmentRules.Applies(TreatmentKind.Splint, WoundType.Cut), Is.False);
            Assert.That(TreatmentRules.Applies(TreatmentKind.ExtractProjectile, WoundType.Gunshot), Is.True);
            Assert.That(TreatmentRules.Applies(TreatmentKind.Stitch, WoundType.Bruise), Is.False);
            Assert.That(TreatmentRules.FlagFor(TreatmentKind.Bandage), Is.EqualTo(WoundFlags.Bandaged));
            Assert.That(TreatmentRules.FlagFor(TreatmentKind.ExtractProjectile), Is.EqualTo(WoundFlags.None));

            var withBall = new WoundState { Type = WoundType.Gunshot, Flags = WoundFlags.ProjectileRetained };
            Assert.That(TreatmentRules.IsBlocked(TreatmentKind.Stitch, withBall), Is.True);
            Assert.That(TreatmentRules.IsBlocked(TreatmentKind.Bandage, withBall), Is.False);
            var clean = new WoundState { Type = WoundType.Gunshot };
            Assert.That(TreatmentRules.IsBlocked(TreatmentKind.Stitch, clean), Is.False);
        }

        [Test]
        public void TreatmentRequestClampsSkill()
        {
            Assert.That(new TreatmentRequest(1, TreatmentKind.Bandage, null, null, 3f).Skill01, Is.EqualTo(1f));
            Assert.That(new TreatmentRequest(1, TreatmentKind.Bandage, null, null, -1f).Skill01, Is.EqualTo(0f));
            Assert.That(new TreatmentRequest(1, TreatmentKind.Bandage, null, null).ItemId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void CombatEventsAreGameEventStructs()
        {
            var types = new[]
            {
                typeof(DamageDealt), typeof(PlayerDamaged), typeof(PlayerDied), typeof(WoundOpened),
                typeof(WoundTreated), typeof(WoundInfected), typeof(WoundClosed), typeof(ShotFired),
                typeof(WeaponMisfired),
            };
            foreach (var t in types)
            {
                Assert.That(t.IsValueType, Is.True, t.Name);
                Assert.That(typeof(IGameEvent).IsAssignableFrom(t), Is.True, t.Name);
            }
        }
    }
}
