using System.Collections.Generic;
using Frontier.Contracts;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakeCraftingServiceTests
    {
        private static readonly string[] SmokingRack = { "smoking_rack" };
        private ItemsTestData _d;
        private FakeInventory _inv;

        [SetUp]
        public void SetUp()
        {
            _d = new ItemsTestData();
            _inv = _d.Inventory();
        }

        [TearDown] public void TearDown() => _d.Destroy();

        private void StockJerkyInputs()
        {
            _inv.TryAdd(_d.Knife.Stack(1), out _);
            _inv.TryAdd(_d.Venison.Stack(2), out _);
            _inv.TryAdd(_d.Salt.Stack(1), out _);
        }

        [Test]
        public void CraftsConsumesInputsKeepsToolAndPublishes()
        {
            var log = new EventLog();
            var svc = new FakeCraftingService(_d.Catalog, log.Bus);
            StockJerkyInputs();
            var ctx = new CraftingContext(_inv, SmokingRack);

            Assert.That(svc.TryCraft("recipe.jerky", ctx, out var result, out var check), Is.True, check.ToString());
            Assert.That(_inv.Count("item.jerky"), Is.EqualTo(3));
            Assert.That(_inv.Count("item.venison"), Is.EqualTo(0));
            Assert.That(_inv.Count("item.salt"), Is.EqualTo(0));
            Assert.That(_inv.Count("item.knife"), Is.EqualTo(1));
            Assert.That(result.CraftSeconds, Is.EqualTo(3600f));
            Assert.That(result.Outputs[0], Is.EqualTo(new ItemStack("item.jerky", 3)));
            Assert.That(log.Crafted.Count, Is.EqualTo(1));
            Assert.That(log.Crafted[0].RecipeId, Is.EqualTo("recipe.jerky"));
            Assert.That(log.Crafted[0].CrafterId, Is.EqualTo("player"));
        }

        [Test]
        public void ReportsFirstFailureInContractOrder()
        {
            var svc = new FakeCraftingService(_d.Catalog);
            var noStation = new CraftingContext(_inv);
            var atRack = new CraftingContext(_inv, SmokingRack);

            Assert.That(svc.Check("recipe.nope", atRack).Reason, Is.EqualTo(CraftBlockReason.UnknownRecipe));
            Assert.That(svc.Check("recipe.jerky", noStation).Reason, Is.EqualTo(CraftBlockReason.MissingStation));
            var tool = svc.Check("recipe.jerky", atRack);
            Assert.That(tool.Reason, Is.EqualTo(CraftBlockReason.MissingTool));
            Assert.That(tool.MissingId, Is.EqualTo(ItemTags.EdgeTool));

            _inv.TryAdd(_d.Knife.Stack(1), out _);
            _inv.TryAdd(_d.Venison.Stack(1), out _);
            var inputs = svc.Check("recipe.jerky", atRack);
            Assert.That(inputs.Reason, Is.EqualTo(CraftBlockReason.MissingInputs));
            Assert.That(inputs.MissingId, Is.EqualTo("item.venison"));
            Assert.That(inputs.MissingCount, Is.EqualTo(1));
        }

        [Test]
        public void BlockedCraftConsumesNothing()
        {
            var svc = new FakeCraftingService(_d.Catalog);
            _inv.TryAdd(_d.Knife.Stack(1), out _);
            _inv.TryAdd(_d.Venison.Stack(2), out _);
            Assert.That(svc.TryCraft("recipe.jerky", new CraftingContext(_inv, SmokingRack), out _, out var check), Is.False);
            Assert.That(check.Reason, Is.EqualTo(CraftBlockReason.MissingInputs));
            Assert.That(_inv.Count("item.venison"), Is.EqualTo(2));
        }

        [Test]
        public void NoRoomForOutputsBlocks()
        {
            var svc = new FakeCraftingService(_d.Catalog);
            StockJerkyInputs();
            var full = new FakeInventory("full", _d.Catalog, 1);
            full.TryAdd(_d.Stone.Stack(1), out _);
            var ctx = new CraftingContext(_inv, SmokingRack, destination: full);
            Assert.That(svc.Check("recipe.jerky", ctx).Reason, Is.EqualTo(CraftBlockReason.NoRoomForOutputs));
        }

        [Test]
        public void OutputsGoToDestination()
        {
            var svc = new FakeCraftingService(_d.Catalog);
            StockJerkyInputs();
            var bag = new FakeInventory("bag", _d.Catalog);
            Assert.That(svc.TryCraft("recipe.jerky", new CraftingContext(_inv, SmokingRack, bag), out _, out _), Is.True);
            Assert.That(bag.Count("item.jerky"), Is.EqualTo(3));
            Assert.That(_inv.Count("item.jerky"), Is.EqualTo(0));
        }

        [Test]
        public void LearningIsTrackedWhenNotLearnAll()
        {
            var log = new EventLog();
            var svc = new FakeCraftingService(_d.Catalog, log.Bus, learnAll: false);
            _inv.TryAdd(_d.Knife.Stack(1), out _);
            _inv.TryAdd(_d.Hide.Stack(1), out _);
            var ctx = new CraftingContext(_inv);

            Assert.That(svc.Check("recipe.rope", ctx).Reason, Is.EqualTo(CraftBlockReason.NotLearned));
            Assert.That(svc.Learn("recipe.rope"), Is.True);
            Assert.That(svc.Learn("recipe.rope"), Is.False);
            Assert.That(svc.Learn("recipe.nope"), Is.False);
            Assert.That(svc.IsLearned("recipe.rope"), Is.True);
            Assert.That(svc.LearnedRecipeIds, Is.EqualTo(new[] { "recipe.rope" }));
            Assert.That(log.Learned.Count, Is.EqualTo(1));
            Assert.That(svc.Check("recipe.rope", ctx).CanCraft, Is.True);
        }

        [Test]
        public void FindCraftableListsOnlyWhatCanBeMadeNow()
        {
            var svc = new FakeCraftingService(_d.Catalog);
            _inv.TryAdd(_d.Knife.Stack(1), out _);
            _inv.TryAdd(_d.Hide.Stack(1), out _);
            var results = new List<RecipeDefinition>();
            svc.FindCraftable(new CraftingContext(_inv, SmokingRack), results);
            Assert.That(results, Is.EqualTo(new[] { _d.RopeRecipe }));
        }
    }
}
