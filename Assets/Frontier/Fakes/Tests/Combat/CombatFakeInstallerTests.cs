using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class CombatFakeInstallerTests
    {
        [Test]
        public void InstallsLinkedHealthAndWounds()
        {
            using (GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var health = Services.Get<IHealth>();
                var wounds = Services.Get<IWoundService>();
                Assert.That(health, Is.InstanceOf<FakeHealth>());
                Assert.That(wounds, Is.InstanceOf<FakeWoundService>());
                Assert.That(((FakeHealth)health).Wounds, Is.SameAs(wounds));
                Assert.That(((FakeWoundService)wounds).Body, Is.SameAs(health));
            }
        }

        [Test]
        public void HitsPublishDamageWoundAndDeathEvents()
        {
            using (GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var dealt = new List<DamageDealt>();
                var damaged = new List<PlayerDamaged>();
                var opened = new List<WoundOpened>();
                var died = new List<PlayerDied>();
                using (Services.Events.Subscribe<DamageDealt>(e => dealt.Add(e)))
                using (Services.Events.Subscribe<PlayerDamaged>(e => damaged.Add(e)))
                using (Services.Events.Subscribe<WoundOpened>(e => opened.Add(e)))
                using (Services.Events.Subscribe<PlayerDied>(e => died.Add(e)))
                {
                    var health = Services.Get<IHealth>();
                    var hit = DamageInfo.Hit(30f, DamageType.Ballistic, BodyRegion.LeftLeg, Vector3.zero, Vector3.forward,
                        "npc.test", "weapon.navy_revolver", WeaponClass.PercussionRevolver).With(DamageFlags.Projectile);
                    health.TakeDamage(hit);

                    Assert.That(dealt.Count, Is.EqualTo(1));
                    Assert.That(dealt[0].TargetId, Is.EqualTo("player"));
                    Assert.That(damaged.Count, Is.EqualTo(1));
                    Assert.That(damaged[0].HealthAfter, Is.EqualTo(70f));
                    Assert.That(opened.Count, Is.EqualTo(1));
                    Assert.That(opened[0].Wound.Type, Is.EqualTo(WoundType.Gunshot));

                    health.TakeDamage(DamageInfo.Unlocated(500f, DamageType.Fall, "hazard.cliff"));
                    Assert.That(died.Count, Is.EqualTo(1));
                    Assert.That(died[0].Cause, Is.EqualTo(DamageType.Fall));
                }
            }
        }

        [Test]
        public void BleedingTicksPublishPlayerDamagedButNotDamageDealt()
        {
            using (GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var dealt = new List<DamageDealt>();
                var damaged = new List<PlayerDamaged>();
                using (Services.Events.Subscribe<DamageDealt>(e => dealt.Add(e)))
                using (Services.Events.Subscribe<PlayerDamaged>(e => damaged.Add(e)))
                {
                    var wounds = (FakeWoundService)Services.Get<IWoundService>();
                    wounds.Open(WoundType.Laceration, BodyRegion.LeftArm, 0.5f, "weapon.bowie_knife");
                    wounds.Advance(1f);
                    Assert.That(dealt, Is.Empty);
                    Assert.That(damaged.Count, Is.EqualTo(1));
                    Assert.That(damaged[0].Damage.Type, Is.EqualTo(DamageType.Bleeding));
                    Assert.That(Services.Get<IHealth>().Health, Is.EqualTo(80f));
                }
            }
        }

        [Test]
        public void DebugCommands()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var treated = new List<WoundTreated>();
                using (Services.Events.Subscribe<WoundTreated>(e => treated.Add(e)))
                {
                    var c = kernel.Commands;
                    var r = c.Execute("damage 25 ballistic rightarm");
                    Assert.That(r.Success, Is.True, r.Output);
                    Assert.That(Services.Get<IHealth>().Health, Is.EqualTo(75f));
                    Assert.That(Services.Get<IWoundService>().Wounds.Count, Is.EqualTo(1));
                    int id = Services.Get<IWoundService>().Wounds[0].Id;

                    Assert.That(c.Execute($"treat {id} bandage").Output, Does.Contain("Applied"));
                    Assert.That(treated.Count, Is.EqualTo(1));
                    Assert.That(c.Execute("wound fracture leftleg 0.4").Success, Is.True);
                    Assert.That(c.Execute("wounds").Output, Does.Contain("Fracture"));
                    Assert.That(c.Execute("heal 10").Success, Is.True);
                    Assert.That(Services.Get<IHealth>().Health, Is.EqualTo(85f));

                    Assert.That(c.Execute("god on").Success, Is.True);
                    c.Execute("damage 50");
                    Assert.That(Services.Get<IHealth>().Health, Is.EqualTo(85f));
                    c.Execute("god off");

                    Assert.That(c.Execute("kill").Output, Does.Contain("dead"));
                    Assert.That(c.Execute("revive").Success, Is.True);
                    Assert.That(Services.Get<IHealth>().IsDead, Is.False);

                    Assert.That(c.Execute("damage 5 lasers").Success, Is.False);
                    Assert.That(c.Execute("wound gunshot tail").Success, Is.False);
                    Assert.That(c.Execute("treat 1 prayer").Success, Is.False);
                    Assert.That(c.Execute("wounds.advance 1").Success, Is.True);
                }
            }
        }

        [Test]
        public void RealServicesWinAndAreNotWired()
        {
            using (GameKernel.Create())
            {
                var real = new FakeHealth("real");
                Services.Registry.Register<IHealth>(real);
                using (FakeServices.InstallAll())
                {
                    Assert.That(Services.Get<IHealth>(), Is.SameAs(real));
                    Assert.That(real.Wounds, Is.Null);
                    Assert.That(((FakeWoundService)Services.Get<IWoundService>()).Body, Is.SameAs(real));
                }
            }
        }

        [Test]
        public void ParseEnumRejectsNumbersAndJunk()
        {
            Assert.That(CombatFakeInstaller.TryParseEnum("GUNSHOT", out WoundType t), Is.True);
            Assert.That(t, Is.EqualTo(WoundType.Gunshot));
            Assert.That(CombatFakeInstaller.TryParseEnum("42", out WoundType _), Is.False);
            Assert.That(CombatFakeInstaller.TryParseEnum("", out WoundType _), Is.False);
        }
    }
}
