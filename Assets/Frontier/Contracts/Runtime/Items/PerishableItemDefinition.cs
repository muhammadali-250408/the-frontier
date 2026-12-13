using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// An item that spoils: raw meat, fish, berries, green hides. Food with nutrition values may subclass this
    /// (or any <see cref="ItemDefinition"/> may implement <see cref="IPerishableItem"/> directly).
    /// Preserved goods (jerky, pemmican, smoked fish) are separate items with long or no shelf life, made by recipes.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Data/Perishable Item Definition", fileName = "Item_New", order = 2)]
    public class PerishableItemDefinition : ItemDefinition, IPerishableItem
    {
        [Tooltip("Game hours from fresh to spoiled at 20 °C in open air.")]
        [Min(0f)]
        [SerializeField] private float shelfLifeHoursAt20C = 48f;

        [Tooltip("Spoilage rate multiplier per 10 °C warmer. About 2 for meat.")]
        [Min(1f)]
        [SerializeField] private float q10 = 2f;

        [Tooltip("Rate multiplier at or below 0 °C.")]
        [Range(0f, 1f)]
        [SerializeField] private float frozenRateMultiplier = 0.05f;

        [Tooltip("What a fully spoiled unit becomes. Empty = it is removed.")]
        [SerializeField] private ItemDefinition spoilsInto;

        public SpoilageProfile Spoilage => new SpoilageProfile
        {
            ShelfLifeHoursAt20C = shelfLifeHoursAt20C,
            Q10 = q10,
            FrozenRateMultiplier = frozenRateMultiplier,
            SpoilsIntoItemId = spoilsInto != null ? spoilsInto.Id : string.Empty,
        };

        public ItemDefinition SpoilsInto => spoilsInto;

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (shelfLifeHoursAt20C <= 0f) errors.Add($"{Describe()}: shelfLifeHoursAt20C must be > 0 for a perishable item.");
            if (q10 < 1f) errors.Add($"{Describe()}: q10 must be >= 1.");
            if (frozenRateMultiplier < 0f || frozenRateMultiplier > 1f) errors.Add($"{Describe()}: frozenRateMultiplier must be 0-1.");
            if (spoilsInto == this) errors.Add($"{Describe()}: an item cannot spoil into itself.");
        }

        /// <summary>For editor tooling and tests only.</summary>
        public void SetSpoilageForAuthoring(float shelfLifeHours, float newQ10 = 2f, float frozenMultiplier = 0.05f,
            ItemDefinition newSpoilsInto = null)
        {
            shelfLifeHoursAt20C = shelfLifeHours;
            q10 = newQ10;
            frozenRateMultiplier = frozenMultiplier;
            spoilsInto = newSpoilsInto;
        }
    }
}
