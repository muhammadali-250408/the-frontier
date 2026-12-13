using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Anything that can sit in an inventory. Specialised items (weapons, food, clothing) subclass this
    /// and keep <see cref="IdPrefix"/> = "item" so every item shares one id space.
    /// Tags are lowercase ids without a prefix (e.g. "food", "tool", "fuel", "edge_tool") that recipes,
    /// trade and UI can filter on; each module documents the tags it reads in its contract page.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Data/Item Definition", fileName = "Item_New", order = 0)]
    public class ItemDefinition : Definition
    {
        public const string Prefix = "item";

        [SerializeField] private Sprite icon;

        [Tooltip("Mass of one unit in kilograms.")]
        [Min(0f)]
        [SerializeField] private float weightKg = 0.1f;

        [Tooltip("Units per inventory slot. 1 = does not stack.")]
        [Min(1)]
        [SerializeField] private int maxStack = 1;

        [SerializeField] private List<string> tags = new List<string>();

        public override string IdPrefix => Prefix;

        public Sprite Icon => icon;
        public float WeightKg => weightKg;
        public int MaxStack => maxStack;
        public IReadOnlyList<string> Tags => tags;

        public bool HasTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            for (int i = 0; i < tags.Count; i++)
                if (string.Equals(tags[i], tag, System.StringComparison.Ordinal)) return true;
            return false;
        }

        public ItemStack Stack(int count) => new ItemStack(Id, count);

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (weightKg < 0f) errors.Add($"{Describe()}: weightKg must be >= 0.");
            if (maxStack < 1) errors.Add($"{Describe()}: maxStack must be >= 1.");
            var seen = new HashSet<string>();
            foreach (var t in tags)
            {
                if (!DefinitionIds.IsValidSegment(t))
                    errors.Add($"{Describe()}: tag '{t}' must be lowercase letters, digits or underscores.");
                else if (!seen.Add(t))
                    errors.Add($"{Describe()}: duplicate tag '{t}'.");
            }
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetStatsForAuthoring(float weight, int stack, params string[] newTags)
        {
            weightKg = weight;
            maxStack = stack;
            tags = new List<string>(newTags ?? new string[0]);
        }
    }
}
