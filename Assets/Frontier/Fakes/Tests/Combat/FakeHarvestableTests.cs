using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeHarvestableTests
    {
        private static readonly string[] KnifeTags = { ItemTags.Tool, ItemTags.EdgeTool };

        private static FakeHarvestable ElkCarcass(int uses = 1)
        {
            return new FakeHarvestable("carcass.1", HarvestKind.Carcass, "species.elk", ItemTags.EdgeTool,
                HarvestYield.Of(0.9f, 300f, new ItemStack("item.elk_hide", 1), new ItemStack("item.elk_meat", 8)), uses);
        }

        [Test]
        public void HarvestsWithTheRightToolUntilDepleted()
        {
            var carcass = ElkCarcass();
            var events = new List<HarvestCompleted>();
            carcass.Harvested += e => events.Add(e);

            var y = carcass.Harvest(new HarvestRequest("item.skinning_knife", KnifeTags));
            Assert.That(y.Succeeded, Is.True);
            Assert.That(y.Items.Length, Is.EqualTo(2));
            Assert.That(y.Quality01, Is.EqualTo(0.9f).Within(1e-6f));
            Assert.That(carcass.IsDepleted, Is.True);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Depleted, Is.True);
            Assert.That(events[0].ToolItemId, Is.EqualTo("item.skinning_knife"));

            Assert.That(carcass.Harvest(new HarvestRequest("item.skinning_knife", KnifeTags)).Failure,
                Is.EqualTo(HarvestFailure.Depleted));
            Assert.That(events.Count, Is.EqualTo(1));
        }

        [Test]
        public void WrongToolAndNotReadyChangeNothing()
        {
            var carcass = ElkCarcass(2);
            Assert.That(carcass.Harvest(new HarvestRequest(null, null)).Failure, Is.EqualTo(HarvestFailure.WrongTool));
            carcass.Ready = false;
            Assert.That(carcass.Harvest(new HarvestRequest("item.skinning_knife", KnifeTags)).Failure,
                Is.EqualTo(HarvestFailure.NotReady));
            Assert.That(carcass.UsesLeft, Is.EqualTo(2));
            Assert.That(carcass.HarvestCount, Is.EqualTo(0));
        }

        [Test]
        public void BareHandsWorkWhenNoToolIsRequired()
        {
            var berries = new FakeHarvestable("plant.7", HarvestKind.Plant, "plant.chokecherry", string.Empty,
                HarvestYield.Of(1f, 10f, new ItemStack("item.chokecherries", 5)), 3);
            Assert.That(berries.Harvest(new HarvestRequest(null, null)).Succeeded, Is.True);
            Assert.That(berries.UsesLeft, Is.EqualTo(2));
        }
    }
}
