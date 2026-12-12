using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="ICraftingService"/> that follows the contract's check order and atomicity. By default every recipe in
    /// the catalog counts as learned (<c>learnAll</c>), so sandbox scenes can craft anything; pass false to test learning.
    /// </summary>
    public class FakeCraftingService : ICraftingService
    {
        private readonly IDefinitionCatalog _catalog;
        private readonly IEventBus _events;
        private readonly bool _learnAll;
        private readonly SortedSet<string> _learned = new SortedSet<string>(StringComparer.Ordinal);

        public FakeCraftingService(IDefinitionCatalog catalog, IEventBus events = null, bool learnAll = true)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _events = events;
            _learnAll = learnAll;
        }

        public IReadOnlyList<string> LearnedRecipeIds
        {
            get
            {
                if (!_learnAll) return new List<string>(_learned);
                var all = new List<string>();
                foreach (var r in _catalog.All<RecipeDefinition>()) all.Add(r.Id);
                return all;
            }
        }

        public bool IsLearned(string recipeId) =>
            recipeId != null && _catalog.TryGet(recipeId, out RecipeDefinition _) && (_learnAll || _learned.Contains(recipeId));

        public bool Learn(string recipeId)
        {
            if (recipeId == null || !_catalog.TryGet(recipeId, out RecipeDefinition _)) return false;
            if (_learnAll || !_learned.Add(recipeId)) return false;
            _events?.Publish(new RecipeLearned { RecipeId = recipeId, CrafterId = "player" });
            return true;
        }

        public CraftCheck Check(string recipeId, in CraftingContext context)
        {
            if (recipeId == null || !_catalog.TryGet(recipeId, out RecipeDefinition recipe))
                return CraftCheck.Blocked(CraftBlockReason.UnknownRecipe, recipeId);
            return Check(recipe, context);
        }

        public bool TryCraft(string recipeId, in CraftingContext context, out CraftResult result, out CraftCheck check)
        {
            result = default;
            check = Check(recipeId, context);
            if (!check.CanCraft) return false;

            var recipe = _catalog.Get<RecipeDefinition>(recipeId);
            var source = context.Source;
            var destination = context.Destination ?? source;

            var taken = new List<InventorySlot>();
            foreach (var input in recipe.InputStacks())
            {
                if (!source.TryTakeItem(input.ItemId, input.Count, taken))
                {
                    Restore(source, taken); // unreachable after Check, kept for safety
                    check = CraftCheck.Blocked(CraftBlockReason.MissingInputs, input.ItemId, input.Count);
                    return false;
                }
            }

            var outputs = recipe.OutputStacks();
            foreach (var output in outputs) destination.TryAdd(output, out _);

            result = new CraftResult { RecipeId = recipe.Id, Outputs = outputs.ToArray(), CraftSeconds = recipe.CraftSeconds };
            _events?.Publish(new ItemCrafted
            {
                RecipeId = recipe.Id, CrafterId = context.CrafterId, Outputs = result.Outputs, CraftSeconds = recipe.CraftSeconds,
            });
            return true;
        }

        public void FindCraftable(in CraftingContext context, List<RecipeDefinition> results)
        {
            if (results == null) throw new ArgumentNullException(nameof(results));
            foreach (var recipe in _catalog.All<RecipeDefinition>())
                if (Check(recipe, context).CanCraft) results.Add(recipe);
        }

        private CraftCheck Check(RecipeDefinition recipe, in CraftingContext context)
        {
            if (!_learnAll && !_learned.Contains(recipe.Id)) return CraftCheck.Blocked(CraftBlockReason.NotLearned, recipe.Id);
            var source = context.Source ?? throw new ArgumentException("CraftingContext.Source is required.");
            var destination = context.Destination ?? source;

            if (!string.IsNullOrEmpty(recipe.RequiredStation) && !Contains(context.StationsInRange, recipe.RequiredStation))
                return CraftCheck.Blocked(CraftBlockReason.MissingStation, recipe.RequiredStation);

            foreach (var tag in recipe.RequiredToolTags)
                if (source.FindFirstWithTag(tag) < 0) return CraftCheck.Blocked(CraftBlockReason.MissingTool, tag);

            // Sum inputs per item, in case a recipe lists the same item twice.
            var needed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var input in recipe.InputStacks())
                needed[input.ItemId] = (needed.TryGetValue(input.ItemId, out var n) ? n : 0) + input.Count;
            foreach (var input in recipe.InputStacks())
            {
                int have = source.Count(input.ItemId);
                if (have < needed[input.ItemId])
                    return CraftCheck.Blocked(CraftBlockReason.MissingInputs, input.ItemId, needed[input.ItemId] - have);
            }

            // Conservative room check: ignores the space the consumed inputs would free.
            var room = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var output in recipe.OutputStacks())
            {
                room[output.ItemId] = (room.TryGetValue(output.ItemId, out var r) ? r : 0) + output.Count;
                if (destination.HowManyCanAdd(output.ItemId) < room[output.ItemId])
                    return CraftCheck.Blocked(CraftBlockReason.NoRoomForOutputs, output.ItemId);
            }
            return CraftCheck.Ok;
        }

        private static void Restore(IInventory inventory, List<InventorySlot> taken)
        {
            foreach (var s in taken) inventory.TryAdd(s, out _);
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], value, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
