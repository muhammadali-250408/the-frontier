using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>An authored "N of this item" entry. Authoring references the asset; runtime uses <see cref="ToStack"/>.</summary>
    [Serializable]
    public struct ItemAmount
    {
        public ItemDefinition Item;
        [Min(1)] public int Count;

        public ItemAmount(ItemDefinition item, int count)
        {
            Item = item;
            Count = count;
        }

        public ItemStack ToStack() => Item != null ? new ItemStack(Item.Id, Count) : ItemStack.Empty;
    }

    /// <summary>
    /// A crafting recipe: consumes <see cref="Inputs"/>, produces <see cref="Outputs"/>.
    /// Tools are required but not consumed, matched by item tag (any item with the tag works).
    /// Stations ("campfire", "workbench") are matched by station tag; empty means it can be crafted anywhere.
    /// The crafting module owns how recipes are executed; this type only describes them.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Data/Recipe Definition", fileName = "Recipe_New", order = 1)]
    public class RecipeDefinition : Definition
    {
        public const string Prefix = "recipe";

        [SerializeField] private List<ItemAmount> inputs = new List<ItemAmount>();
        [SerializeField] private List<ItemAmount> outputs = new List<ItemAmount>();

        [Tooltip("Item tags the crafter must hold, not consumed (e.g. edge_tool).")]
        [SerializeField] private List<string> requiredToolTags = new List<string>();

        [Tooltip("Station tag required nearby (e.g. campfire). Empty = anywhere.")]
        [SerializeField] private string requiredStation = string.Empty;

        [Tooltip("In-game seconds the craft takes.")]
        [Min(0f)]
        [SerializeField] private float craftSeconds = 5f;

        public override string IdPrefix => Prefix;

        public IReadOnlyList<ItemAmount> Inputs => inputs;
        public IReadOnlyList<ItemAmount> Outputs => outputs;
        public IReadOnlyList<string> RequiredToolTags => requiredToolTags;
        public string RequiredStation => requiredStation;
        public float CraftSeconds => craftSeconds;

        /// <summary>Inputs as id-based stacks, for inventory checks.</summary>
        public List<ItemStack> InputStacks() => ToStacks(inputs);

        /// <summary>Outputs as id-based stacks.</summary>
        public List<ItemStack> OutputStacks() => ToStacks(outputs);

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (outputs.Count == 0) errors.Add($"{Describe()}: needs at least one output.");
            ValidateAmounts(inputs, "input", errors);
            ValidateAmounts(outputs, "output", errors);
            if (craftSeconds < 0f) errors.Add($"{Describe()}: craftSeconds must be >= 0.");
            foreach (var t in requiredToolTags)
                if (!DefinitionIds.IsValidSegment(t))
                    errors.Add($"{Describe()}: tool tag '{t}' must be lowercase letters, digits or underscores.");
            if (!string.IsNullOrEmpty(requiredStation) && !DefinitionIds.IsValidSegment(requiredStation))
                errors.Add($"{Describe()}: station '{requiredStation}' must be lowercase letters, digits or underscores.");
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetForAuthoring(IEnumerable<ItemAmount> newInputs, IEnumerable<ItemAmount> newOutputs,
            float seconds = 5f, string station = "", params string[] toolTags)
        {
            inputs = new List<ItemAmount>(newInputs ?? Array.Empty<ItemAmount>());
            outputs = new List<ItemAmount>(newOutputs ?? Array.Empty<ItemAmount>());
            craftSeconds = seconds;
            requiredStation = station ?? string.Empty;
            requiredToolTags = new List<string>(toolTags ?? Array.Empty<string>());
        }

        private void ValidateAmounts(List<ItemAmount> list, string label, List<string> errors)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Item == null) errors.Add($"{Describe()}: {label} #{i} has no item.");
                if (list[i].Count < 1) errors.Add($"{Describe()}: {label} #{i} count must be >= 1.");
            }
        }

        private static List<ItemStack> ToStacks(List<ItemAmount> list)
        {
            var result = new List<ItemStack>(list.Count);
            foreach (var a in list)
                if (a.Item != null && a.Count > 0) result.Add(a.ToStack());
            return result;
        }
    }
}
