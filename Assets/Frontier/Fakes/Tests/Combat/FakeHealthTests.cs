using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeHealthTests
    {
        private FakeHealth _health;
        private List<DamageResult> _damaged;
        private int _deaths;

        [SetUp]
        public void SetUp()
        {
            _health = new FakeHealth();
            _damaged = new List<DamageResult>();
            _deaths = 0;
            _health.Damaged += (_, r) => _damaged.Add(r);
            _health.Died += _ => _deaths++;
        }

        private static DamageInfo Ball(float amount, BodyRegion region)
        {
            return DamageInfo.Hit(amount, DamageType.Ballistic, region, Vector3.zero, Vector3.forward, "npc.test",
                "item.navy_revolver", WeaponClass.PercussionRevolver).With(DamageFlags.Projectile);
        }

        [Test]
        public void StartsFull()
        {
            Assert.That(_health.Health, Is.EqualTo(HealthLimits.DefaultMaxHealth));
            Assert.That(_health.Health01, Is.EqualTo(1f));
            Assert.That(_health.IsDead, Is.False);
            Assert.That(_health.DamageableId, Is.EqualTo("player"));
        }

        [Test]
        public void TakeDamageSubtractsAndRecords()
        {
            var r = _health.TakeDamage(Ball(30f, BodyRegion.LeftLeg));
            Assert.That(r.Applied, Is.EqualTo(30f));
            Assert.That(r.Remaining, Is.EqualTo(70f));
            Assert.That(r.Killed, Is.False);
            Assert.That(r.WoundId, Is.EqualTo(WoundState.NoWound));
            Assert.That(_health.Hits.Count, Is.EqualTo(1));
            Assert.That(_damaged.Count, Is.EqualTo(1));
        }

        [Test]
        public void LethalHitKillsOnceAndLaterHitsAreIgnored()
        {
            var r = _health.TakeDamage(Ball(250f, BodyRegion.Head));
            Assert.That(r.Killed, Is.True);
            Assert.That(r.Applied, Is.EqualTo(100f));
            Assert.That(_health.IsDead, Is.True);

            var again = _health.TakeDamage(Ball(10f, BodyRegion.Chest));
            Assert.That(again.Ignored, Is.True);
            Assert.That(again.Killed, Is.False);
            Assert.That(_deaths, Is.EqualTo(1));
            Assert.That(_health.Heal(50f, "test"), Is.EqualTo(0f));
        }

        [Test]
        public void RegionMultiplierAndInvulnerable()
        {
            _health.RegionMultiplier = r => r == BodyRegion.Head ? 3f : 1f;
            Assert.That(_health.TakeDamage(Ball(10f, BodyRegion.Head)).Applied, Is.EqualTo(30f));
            _health.Invulnerable = true;
            Assert.That(_health.TakeDamage(Ball(10f, BodyRegion.Head)).Ignored, Is.True);
            Assert.That(_health.Health, Is.EqualTo(70f));
        }

        [Test]
        public void HealKillReviveAndSetters()
        {
            _health.SetHealth(40f);
            Assert.That(_health.Heal(100f, "item.whiskey"), Is.EqualTo(60f));
            _health.Kill(DamageType.Drowning, "water");
            Assert.That(_health.IsDead, Is.True);
            Assert.That(_deaths, Is.EqualTo(1));
            _health.Revive(0f);
            Assert.That(_health.Health, Is.EqualTo(HealthLimits.MinMaxHealth));
            _health.SetMaxHealth(0.5f);
            Assert.That(_health.MaxHealth, Is.EqualTo(HealthLimits.MinMaxHealth));
        }

        [Test]
        public void OpensWoundsWhenWoundServiceIsSet()
        {
            var wounds = new FakeWoundService();
            _health.Wounds = wounds;
            var r = _health.TakeDamage(Ball(20f, BodyRegion.RightArm));
            Assert.That(r.WoundId, Is.Not.EqualTo(WoundState.NoWound));
            Assert.That(wounds.TryGet(r.WoundId, out var w), Is.True);
            Assert.That(w.Type, Is.EqualTo(WoundType.Gunshot));
            Assert.That(w.Region, Is.EqualTo(BodyRegion.RightArm));
            Assert.That(w.Has(WoundFlags.ProjectileRetained), Is.True);
            Assert.That(w.SourceId, Is.EqualTo("item.navy_revolver"));

            var spent = _health.TakeDamage(Ball(5f, BodyRegion.Chest).With(DamageFlags.NoWound));
            Assert.That(spent.WoundId, Is.EqualTo(WoundState.NoWound));
            var bleed = _health.TakeDamage(DamageInfo.Unlocated(5f, DamageType.Bleeding, "wounds"));
            Assert.That(bleed.WoundId, Is.EqualTo(WoundState.NoWound));
            Assert.That(wounds.Wounds.Count, Is.EqualTo(1));
        }
    }
}
