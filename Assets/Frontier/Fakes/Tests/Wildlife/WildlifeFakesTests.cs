using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeNoiseServiceTests
    {
        [Test]
        public void GunshotIsHeardFarFootstepIsNot()
        {
            var noise = new FakeNoiseService();
            noise.Emit(new NoiseEmission(Vector3.zero, 160f, NoiseKind.Gunshot, 1, 0.0));
            noise.Emit(new NoiseEmission(Vector3.zero, 30f, NoiseKind.Footstep, 1, 0.0));
            var heard = new List<HeardNoise>();

            Assert.AreEqual(1, noise.QueryAudible(new Vector3(1000f, 0f, 0f), 10f, 5f, heard));
            Assert.AreEqual(NoiseKind.Gunshot, heard[0].Noise.Kind);
            Assert.AreEqual(1000f, heard[0].DistanceMetres, 1e-3f);
        }

        [Test]
        public void ResultsAreLoudestFirst()
        {
            var noise = new FakeNoiseService();
            noise.Emit(new NoiseEmission(new Vector3(50f, 0f, 0f), 80f, NoiseKind.Chopping, 1, 0.0));
            noise.Emit(new NoiseEmission(new Vector3(5f, 0f, 0f), 80f, NoiseKind.Chopping, 2, 0.0));
            var heard = new List<HeardNoise>();
            noise.QueryAudible(Vector3.zero, 0f, 5f, heard);
            Assert.AreEqual(2, heard[0].Noise.SourceId);
        }

        [Test]
        public void OldNoisesExpire()
        {
            var noise = new FakeNoiseService { RetentionSeconds = 5f };
            noise.Emit(new NoiseEmission(Vector3.zero, 160f, NoiseKind.Gunshot, 1, 0.0));
            var heard = new List<HeardNoise>();
            noise.NowSeconds = 2.0;
            Assert.AreEqual(0, noise.QueryAudible(Vector3.zero, 0f, 1f, heard), "outside the caller's max age");
            Assert.AreEqual(1, noise.QueryAudible(Vector3.zero, 0f, 5f, heard));
            noise.NowSeconds = 6.0;
            Assert.AreEqual(0, noise.QueryAudible(Vector3.zero, 0f, 10f, heard), "past retention");
            Assert.AreEqual(0, noise.Emitted.Count);
        }
    }

    public class FakeScentServiceTests
    {
        [Test]
        public void CalmAirFadesWithDistance()
        {
            var scent = new FakeScentService();
            scent.SetSource(1, PerceivableKind.Player, Vector3.zero, 1f);
            float near = scent.Sample01(new Vector3(5f, 0f, 0f), out var sample);
            float far = scent.Sample01(new Vector3(35f, 0f, 0f), out _);
            Assert.Greater(near, far);
            Assert.AreEqual(1, sample.SourceId);
            Assert.AreEqual(0f, scent.Sample01(new Vector3(100f, 0f, 0f), out _));
        }

        [Test]
        public void DownwindCarriesFartherThanUpwind()
        {
            var scent = new FakeScentService { WindMetresPerSecond = new Vector3(5f, 0f, 0f) }; // blowing toward +X
            scent.SetSource(1, PerceivableKind.Player, Vector3.zero, 1f);
            Assert.Greater(scent.Sample01(new Vector3(150f, 0f, 0f), out _), 0f, "downwind animal smells the hunter");
            Assert.AreEqual(0f, scent.Sample01(new Vector3(-30f, 0f, 0f), out _), "upwind animal does not");
            Assert.AreEqual(0f, scent.Sample01(new Vector3(0f, 0f, 60f), out _), "crosswind animal does not");
        }

        [Test]
        public void StrongestSourceWinsAndRemovedSourcesStop()
        {
            var scent = new FakeScentService();
            scent.SetSource(1, PerceivableKind.Player, new Vector3(20f, 0f, 0f), 1f);
            scent.SetSource(2, PerceivableKind.Predator, new Vector3(2f, 0f, 0f), 1f);
            scent.Sample01(Vector3.zero, out var s);
            Assert.AreEqual(2, s.SourceId);
            Assert.AreEqual(PerceivableKind.Predator, s.Kind);
            scent.RemoveSource(2);
            scent.Sample01(Vector3.zero, out s);
            Assert.AreEqual(1, s.SourceId);
        }

        [Test]
        public void MaskedScentReachesLess()
        {
            var scent = new FakeScentService();
            scent.SetSource(1, PerceivableKind.Player, Vector3.zero, 0.2f);
            Assert.AreEqual(0f, scent.Sample01(new Vector3(10f, 0f, 0f), out _));
        }
    }

    public class FakeAnimalAgentTests
    {
        [Test]
        public void PerceiveEscalatesAlertThenFlee()
        {
            var elk = new FakeAnimalAgent(1, "species.elk", Vector3.zero);
            elk.Perceive(new PerceivedStimulus(StimulusKind.Sound, 9, PerceivableKind.Player, Vector3.one, 0.3f, 0.0));
            Assert.AreEqual(AnimalBehaviour.Alert, elk.Behaviour);
            elk.Perceive(new PerceivedStimulus(StimulusKind.Scent, 9, PerceivableKind.Player, Vector3.one, 0.8f, 1.0));
            Assert.AreEqual(AnimalBehaviour.Flee, elk.Behaviour);
            Assert.AreEqual(0.8f, elk.Needs.Fear01, 1e-6f);
            Assert.AreEqual(2, elk.Perceived.Count);
        }

        [Test]
        public void DeadAgentsIgnoreStimuli()
        {
            var elk = new FakeAnimalAgent(1, "species.elk", Vector3.zero);
            elk.Kill();
            elk.Perceive(new PerceivedStimulus(StimulusKind.Sight, 9, PerceivableKind.Player, Vector3.one, 1f, 0.0));
            Assert.AreEqual(AnimalBehaviour.Dead, elk.Behaviour);
            Assert.AreEqual(0, elk.Perceived.Count);
        }
    }

    public class FakeSpawnAndHerdTests
    {
        private FakeAnimalRegistry agents;
        private FakeHerdService herds;
        private FakePerceivableRegistry perceivables;
        private FakeSpawnDirector spawner;

        [SetUp]
        public void SetUp()
        {
            agents = new FakeAnimalRegistry();
            herds = new FakeHerdService(agents);
            perceivables = new FakePerceivableRegistry();
            spawner = new FakeSpawnDirector(agents, herds, perceivables);
            spawner.AddSpecies("species.elk", new SpeciesTraits { TypicalGroupSize = 8 });
            spawner.AddSpecies("species.cougar", new SpeciesTraits { TypicalGroupSize = 1, IsPredator = true });
        }

        [Test]
        public void HerdingSpeciesSpawnsOneHerdWithLeader()
        {
            int herdId = spawner.Spawn("species.elk", new Vector3(10f, 0f, 10f), 3);
            Assert.IsTrue(herds.TryGetHerd(herdId, out var herd));
            Assert.AreEqual(3, herd.MemberAgentIds.Count);
            Assert.AreEqual(FakeSpawnDirector.FirstAgentId, herd.LeaderAgentId);
            Assert.AreEqual(HerdRole.Follower, herd.RoleOf(FakeSpawnDirector.FirstAgentId + 1));
            Assert.AreEqual(3, agents.Count);
            Assert.AreEqual(3, perceivables.All.Count);
        }

        [Test]
        public void SolitarySpeciesReturnsAgentId()
        {
            int id = spawner.Spawn("species.cougar", Vector3.zero, 1);
            Assert.IsTrue(agents.TryGet(id, out var cougar));
            Assert.AreEqual(0, cougar.HerdId);
            Assert.AreEqual(PerceivableKind.Predator, ((IPerceivable)cougar).Kind);
        }

        [Test]
        public void UnknownSpeciesOrZeroCountSpawnsNothing()
        {
            Assert.AreEqual(0, spawner.Spawn("species.unicorn", Vector3.zero, 2));
            Assert.AreEqual(0, spawner.Spawn("species.elk", Vector3.zero, 0));
            Assert.AreEqual(0, agents.Count);
        }

        [Test]
        public void DespawningLeaderPromotesNextAndRaisesEvent()
        {
            int herdId = spawner.Spawn("species.elk", Vector3.zero, 3);
            HerdLeaderChanged? changed = null;
            herds.LeaderChanged += e => changed = e;

            Assert.IsTrue(spawner.Despawn(FakeSpawnDirector.FirstAgentId));

            herds.TryGetHerd(herdId, out var herd);
            Assert.AreEqual(FakeSpawnDirector.FirstAgentId + 1, herd.LeaderAgentId);
            Assert.IsTrue(changed.HasValue);
            Assert.AreEqual(FakeSpawnDirector.FirstAgentId, changed.Value.OldLeaderAgentId);
            Assert.AreEqual(2, perceivables.All.Count);
        }

        [Test]
        public void HerdDissolvesWhenEmpty()
        {
            int herdId = spawner.Spawn("species.elk", Vector3.zero, 2);
            spawner.Despawn(FakeSpawnDirector.FirstAgentId);
            spawner.Despawn(FakeSpawnDirector.FirstAgentId + 1);
            Assert.IsFalse(herds.TryGetHerd(herdId, out _));
        }

        [Test]
        public void CentroidFollowsMembers()
        {
            int herdId = spawner.Spawn("species.elk", Vector3.zero, 2);
            agents.TryGet(FakeSpawnDirector.FirstAgentId, out var a);
            agents.TryGet(FakeSpawnDirector.FirstAgentId + 1, out var b);
            ((FakeAnimalAgent)a).Position = new Vector3(0f, 0f, 0f);
            ((FakeAnimalAgent)b).Position = new Vector3(10f, 0f, 0f);
            herds.TryGetHerd(herdId, out var herd);
            Assert.AreEqual(5f, herd.Centroid.x, 1e-5f);
            var near = new List<IHerd>();
            Assert.AreEqual(1, herds.QueryNearby(new Vector3(5f, 0f, 0f), 1f, near));
        }

        [Test]
        public void RegistryQuerySkipsDead()
        {
            spawner.Spawn("species.elk", Vector3.zero, 2);
            agents.TryGet(FakeSpawnDirector.FirstAgentId, out var a);
            ((FakeAnimalAgent)a).Kill();
            var near = new List<IAnimalAgent>();
            Assert.AreEqual(1, agents.QueryNearby(Vector3.zero, 50f, near));
        }
    }

    public class FakeSimLodAndPopulationTests
    {
        [Test]
        public void LodUsesObserverAndLoadedCells()
        {
            var lod = new FakeSimLodService { ObserverPosition = new Vector3(1000f, 0f, 0f) };
            Assert.AreEqual(SimLodTier.Hero, lod.TierAt(new Vector3(1010f, 0f, 0f)));
            Assert.AreEqual(SimLodTier.Far, lod.TierAt(Vector3.zero));
            lod.IsCellLoaded = p => p.x > 500f;
            Assert.AreEqual(SimLodTier.Abstract, lod.TierAt(Vector3.zero));
        }

        [Test]
        public void PopulationCountsNeverGoNegativeAndReportChanges()
        {
            var pop = new FakePopulationService();
            var cell = new Vector2Int(3, -2);
            var events = new List<PopulationChanged>();
            pop.Changed += e => events.Add(e);

            Assert.AreEqual(12, pop.AddCount(cell, "species.elk", 12));
            Assert.AreEqual(0, pop.AddCount(cell, "species.elk", -20));
            Assert.AreEqual(0, pop.AddCount(cell, "species.elk", -1), "no change, no event");
            Assert.AreEqual(2, events.Count);
            Assert.AreEqual(12, events[1].OldCount);
            Assert.AreEqual(0, events[1].NewCount);
        }

        [Test]
        public void GetCellListsNonZeroSpeciesSorted()
        {
            var pop = new FakePopulationService();
            var cell = new Vector2Int(0, 0);
            pop.AddCount(cell, "species.wolf", 4);
            pop.AddCount(cell, "species.elk", 20);
            pop.AddCount(new Vector2Int(1, 0), "species.bear_grizzly", 1);
            var results = new List<SpeciesCount>();
            pop.GetCell(cell, results);
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual("species.elk", results[0].SpeciesId);
            Assert.AreEqual(4, pop.GetCount(cell, "species.wolf"));
            Assert.AreEqual(0, pop.GetCount(cell, "species.cougar"));
        }
    }
}
