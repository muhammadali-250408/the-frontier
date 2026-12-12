using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs the wildlife and perception fakes for any service that has no real implementation yet, and seeds
    /// <see cref="FakeSpawnDirector"/> with a few placeholder species so <c>spawn elk 3</c> works before species
    /// assets exist. Runs after weather (scent reads the weather wind).
    /// <para>Commands: <c>spawn &lt;species&gt; [count]</c> (at the LOD observer position), <c>wildlife</c> (list agents).</para>
    /// </summary>
    public sealed class WildlifeFakeInstaller : IFakeInstaller
    {
        public int Order => 10;

        /// <summary>Placeholder species seeded into the fake spawn director. Ids follow the content id rules.</summary>
        public static readonly string[] DefaultSpeciesIds =
        {
            "species.elk", "species.mule_deer", "species.pronghorn", "species.wolf", "species.cougar", "species.grizzly_bear",
        };

        public void Install(FakeContext ctx)
        {
            ctx.Registry.TryGet(out IWeatherService weather);

            var perceivables = ctx.Offer<IPerceivableRegistry>(() => new FakePerceivableRegistry());
            var agents = ctx.Offer<IAnimalRegistry>(() => new FakeAnimalRegistry());
            var herds = ctx.Offer<IHerdService>(() => new FakeHerdService(agents, ctx.Events));
            ctx.Offer<INoiseService>(() => new FakeNoiseService());
            ctx.Offer<IScentService>(() => new FakeScentService(weather));
            var lod = ctx.Offer<ISimLodService>(() => new FakeSimLodService(ctx.Events));
            ctx.Offer<IPopulationService>(() => new FakePopulationService(ctx.Events));

            bool hadSpawner = ctx.Registry.IsRegistered<ISpawnDirector>();
            var fakeAgents = agents as FakeAnimalRegistry;
            var fakeHerds = herds as FakeHerdService;
            if (hadSpawner || fakeAgents == null || fakeHerds == null)
            {
                // A real registry or herd service exists; the fake spawner cannot feed it, so leave spawning alone.
                return;
            }

            var spawner = (FakeSpawnDirector)ctx.Offer<ISpawnDirector>(() =>
                new FakeSpawnDirector(fakeAgents, fakeHerds, perceivables as FakePerceivableRegistry, ctx.Events));
            SeedDefaultSpecies(spawner);
            RegisterCommands(ctx, spawner, fakeAgents, lod);
        }

        public static void SeedDefaultSpecies(FakeSpawnDirector spawner)
        {
            var grazer = SpeciesTraits.DefaultGrazer;
            var predator = SpeciesTraits.DefaultSolitaryPredator;
            var pack = predator;
            pack.TypicalGroupSize = 6;

            spawner.AddSpecies("species.elk", grazer);
            spawner.AddSpecies("species.mule_deer", grazer);
            spawner.AddSpecies("species.pronghorn", grazer);
            spawner.AddSpecies("species.wolf", pack);
            spawner.AddSpecies("species.cougar", predator);
            spawner.AddSpecies("species.grizzly_bear", predator);
        }

        private static void RegisterCommands(FakeContext ctx, FakeSpawnDirector spawner, FakeAnimalRegistry agents, ISimLodService lod)
        {
            ctx.Command("spawn", "spawn <species, e.g. elk or species.elk> [count] - spawn animals at the observer", args =>
            {
                string name = DebugCommandRegistry.Require(args, 0, "species");
                int count = args.Length > 1 ? DebugCommandRegistry.ParseInt(args, 1, "count") : 1;
                string id = name.StartsWith(SpeciesDefinition.Prefix + ".") ? name : SpeciesDefinition.Prefix + "." + name;
                if (!spawner.HasSpecies(id))
                    throw new DebugCommandException($"unknown species '{name}'. Known: {string.Join(", ", spawner.SpeciesIds())}");
                Vector3 at = lod != null ? lod.ObserverPosition : Vector3.zero;
                int result = spawner.Spawn(id, at, count);
                if (result == 0) throw new DebugCommandException("count must be at least 1");
                return $"spawned {count} {id} (id {result})";
            });
            ctx.Command("wildlife", "wildlife - list live animals", _ =>
            {
                var live = new List<IAnimalAgent>();
                Vector3 at = lod != null ? lod.ObserverPosition : Vector3.zero;
                agents.QueryNearby(at, 1e6f, live);
                var lines = new List<string> { $"{live.Count} animals" };
                for (int i = 0; i < live.Count; i++)
                    lines.Add($"{live[i].AgentId} {live[i].SpeciesId} {live[i].Behaviour} herd {live[i].HerdId}");
                return string.Join("\n", lines);
            });
        }
    }
}
