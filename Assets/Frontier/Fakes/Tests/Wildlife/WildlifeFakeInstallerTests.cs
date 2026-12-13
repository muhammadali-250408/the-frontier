using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class WildlifeFakeInstallerTests
    {
        [Test]
        public void InstallsEveryWildlifeService()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(Services.Get<IPerceivableRegistry>(), Is.InstanceOf<FakePerceivableRegistry>());
                Assert.That(Services.Get<IAnimalRegistry>(), Is.InstanceOf<FakeAnimalRegistry>());
                Assert.That(Services.Get<IHerdService>(), Is.InstanceOf<FakeHerdService>());
                Assert.That(Services.Get<INoiseService>(), Is.InstanceOf<FakeNoiseService>());
                Assert.That(Services.Get<IScentService>(), Is.InstanceOf<FakeScentService>());
                Assert.That(Services.Get<ISimLodService>(), Is.InstanceOf<FakeSimLodService>());
                Assert.That(Services.Get<IPopulationService>(), Is.InstanceOf<FakePopulationService>());
                Assert.That(Services.Get<ISpawnDirector>(), Is.InstanceOf<FakeSpawnDirector>());
            }
        }

        [Test]
        public void SpawnCommandCreatesAHerd()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(kernel.Commands.Execute("spawn elk 3").Success, Is.True);
                var near = new List<IAnimalAgent>();
                Assert.That(Services.Get<IAnimalRegistry>().QueryNearby(Vector3.zero, 50f, near), Is.EqualTo(3));
                Assert.That(near[0].HerdId, Is.Not.EqualTo(0));
                Assert.That(kernel.Commands.Execute("spawn unicorn").Success, Is.False);
                Assert.That(kernel.Commands.Execute("wildlife").Output, Does.StartWith("3 animals"));
            }
        }

        [Test]
        public void ScentFollowsWeatherWind()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var weather = (FakeWeatherService)Services.Get<IWeatherService>();
                var s = weather.Current;
                s.WindMetresPerSecond = new Vector3(6f, 0f, 0f);
                weather.Set(s);
                var scent = (FakeScentService)Services.Get<IScentService>();
                Assert.That(scent.WindMetresPerSecond.x, Is.EqualTo(6f).Within(1e-4f));
            }
        }
    }

    public class WildlifeFakeEventTests
    {
        [Test]
        public void AgentPublishesSpookedOnceAndKilled()
        {
            var bus = new EventBus();
            var spooked = new List<AnimalSpooked>();
            var killed = new List<AnimalKilled>();
            bus.Subscribe<AnimalSpooked>(spooked.Add);
            bus.Subscribe<AnimalKilled>(killed.Add);
            var elk = new FakeAnimalAgent(7, "species.elk", Vector3.zero) { Events = bus };

            elk.Perceive(new PerceivedStimulus(StimulusKind.Scent, 1, PerceivableKind.Player, Vector3.one, 0.9f, 0.0));
            elk.Perceive(new PerceivedStimulus(StimulusKind.Sound, 1, PerceivableKind.Player, Vector3.one, 0.9f, 0.1));
            elk.Kill(1);
            elk.Kill(1);

            Assert.That(spooked, Has.Count.EqualTo(1), "only on a behaviour change");
            Assert.That(spooked[0].Cause, Is.EqualTo(StimulusKind.Scent));
            Assert.That(spooked[0].NewBehaviour, Is.EqualTo(AnimalBehaviour.Flee));
            Assert.That(killed, Has.Count.EqualTo(1));
            Assert.That(killed[0].KillerId, Is.EqualTo(1));
        }

        [Test]
        public void HerdAndPopulationPublish()
        {
            var bus = new EventBus();
            var leaders = new List<HerdLeaderChanged>();
            var pops = new List<PopulationChanged>();
            bus.Subscribe<HerdLeaderChanged>(leaders.Add);
            bus.Subscribe<PopulationChanged>(pops.Add);

            var agents = new FakeAnimalRegistry();
            var herds = new FakeHerdService(agents, bus);
            var spawner = new FakeSpawnDirector(agents, herds, null, bus);
            spawner.AddSpecies("species.elk", SpeciesTraits.DefaultGrazer);
            int herdId = spawner.Spawn("species.elk", Vector3.zero, 2);
            spawner.Despawn(FakeSpawnDirector.FirstAgentId);
            Assert.That(leaders, Has.Count.EqualTo(1));
            Assert.That(leaders[0].HerdId, Is.EqualTo(herdId));

            new FakePopulationService(bus).AddCount(new Vector2Int(0, 0), "species.elk", 5);
            Assert.That(pops, Has.Count.EqualTo(1));
        }

        [Test]
        public void LodUpdatePublishesTierChanges()
        {
            var bus = new EventBus();
            var changes = new List<AgentLodChanged>();
            bus.Subscribe<AgentLodChanged>(changes.Add);
            var lod = new FakeSimLodService(bus);
            var elk = new FakeAnimalAgent(7, "species.elk", new Vector3(160f, 0f, 0f));

            Assert.That(lod.Update(elk), Is.False, "160 m is inside hero hysteresis");
            elk.Position = new Vector3(400f, 0f, 0f);
            Assert.That(lod.Update(elk), Is.True);
            Assert.That(elk.LodTier, Is.EqualTo(SimLodTier.Near));
            Assert.That(changes[0].From, Is.EqualTo(SimLodTier.Hero));
        }
    }
}
