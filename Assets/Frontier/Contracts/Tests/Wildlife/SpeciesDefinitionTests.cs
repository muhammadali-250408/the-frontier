using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Contracts.Tests
{
    public class SpeciesDefinitionTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private SpeciesDefinition Species(string id, SpeciesTraits traits)
        {
            var s = ScriptableObject.CreateInstance<SpeciesDefinition>();
            s.name = id;
            s.SetIdForAuthoring(id);
            s.SetTraitsForAuthoring(traits);
            created.Add(s);
            return s;
        }

        [Test]
        public void DefaultTraitsAreValid()
        {
            Assert.That(Species("species.elk", SpeciesTraits.DefaultGrazer).Validate(), Is.Empty);
            Assert.That(Species("species.cougar", SpeciesTraits.DefaultSolitaryPredator).Validate(), Is.Empty);
        }

        [Test]
        public void RequiresSpeciesPrefix()
        {
            Assert.That(Species("item.elk", SpeciesTraits.DefaultGrazer).Validate(), Has.Count.EqualTo(1));
        }

        [Test]
        public void RejectsBadTraits()
        {
            var t = SpeciesTraits.DefaultGrazer;
            t.TypicalGroupSize = 0;
            t.Senses.SightRangeMetres = 0f;
            t.NeedRates.HungerPerHour = -1f;
            Assert.That(Species("species.elk", t).Validate(), Has.Count.EqualTo(3));
        }

        [Test]
        public void DefaultsDescribeHerdsAndPredators()
        {
            Assert.IsTrue(SpeciesTraits.DefaultGrazer.IsHerding);
            Assert.IsFalse(SpeciesTraits.DefaultSolitaryPredator.IsHerding);
            Assert.IsTrue(SpeciesTraits.DefaultSolitaryPredator.IsPredator);
        }
    }
}
