using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// How fast one perishable item loses freshness. Authored on the item definition
    /// (see <see cref="IPerishableItem"/>); runtime freshness lives on <see cref="InventorySlot.Freshness01"/>.
    /// <para>Reference model (what the fake does; the real module may refine it but must keep the meaning of the fields):
    /// loss per game hour = (1 / ShelfLifeHoursAt20C) x Q10^((T - 20) / 10) x StorageMultiplier,
    /// and x <see cref="FrozenRateMultiplier"/> when T &lt;= 0 °C. So fresh venison with a 48 h shelf life and Q10 = 2
    /// lasts about 1 day at 30 °C (desert summer) and about 8 days at 0 °C (Northwest winter, before freezing).</para>
    /// </summary>
    [Serializable]
    public struct SpoilageProfile
    {
        /// <summary>Game hours from fully fresh to spoiled at 20 °C in open air. 0 or less = never spoils.</summary>
        public float ShelfLifeHoursAt20C;

        /// <summary>Rate multiplier per 10 °C warmer (about 2 for meat). Values below 1 are treated as 1.</summary>
        public float Q10;

        /// <summary>Rate multiplier when the temperature is at or below 0 °C (frozen). 0–1, typically 0.05.</summary>
        public float FrozenRateMultiplier;

        /// <summary>Item that replaces a fully spoiled one (for example <c>item.meat_rotten</c>); empty = it is removed.</summary>
        public string SpoilsIntoItemId;

        public bool IsPerishable => ShelfLifeHoursAt20C > 0f;

        public static SpoilageProfile NonPerishable => default;
    }

    /// <summary>The environment a perishable item sits in for a spoilage update.</summary>
    public struct SpoilageConditions
    {
        /// <summary>Air temperature at the item, °C (usually <c>IWeatherService.Sample(position).AirTemperatureC</c>).</summary>
        public float TemperatureC;

        /// <summary>Relative humidity 0–1. Reserved for later models (drying, mould); the reference model ignores it.</summary>
        public float Humidity01;

        /// <summary>Container multiplier, see <see cref="IContainer.SpoilageRateMultiplier"/>. 1 = open air.</summary>
        public float StorageMultiplier;

        public SpoilageConditions(float temperatureC, float humidity01 = 0.5f, float storageMultiplier = 1f)
        {
            TemperatureC = temperatureC;
            Humidity01 = humidity01;
            StorageMultiplier = storageMultiplier;
        }
    }

    /// <summary>Freshness shown to the player and read by survival (stale food gives less, spoiled food can sicken).</summary>
    public enum FreshnessBand
    {
        Fresh = 0,
        Stale = 1,
        Spoiled = 2,
    }

    /// <summary>Shared thresholds for <see cref="InventorySlot.Freshness01"/>.</summary>
    public static class Freshness
    {
        /// <summary>Below this the item is <see cref="FreshnessBand.Stale"/>.</summary>
        public const float StaleBelow01 = 0.35f;

        /// <summary>At or below this the item is <see cref="FreshnessBand.Spoiled"/> and gets replaced or removed.</summary>
        public const float SpoiledAtOrBelow01 = 0f;

        public static FreshnessBand BandOf(float freshness01)
        {
            if (freshness01 <= SpoiledAtOrBelow01) return FreshnessBand.Spoiled;
            if (freshness01 < StaleBelow01) return FreshnessBand.Stale;
            return FreshnessBand.Fresh;
        }
    }

    /// <summary>
    /// Implemented by item definitions that spoil (raw meat, fish, berries, green hides).
    /// Survival's food definition should implement it too, so the inventory can spoil any item without knowing its type.
    /// </summary>
    public interface IPerishableItem
    {
        SpoilageProfile Spoilage { get; }
    }

    /// <summary>
    /// Computes the freshness loss rate. The Inventory module applies it to every registered inventory on each
    /// <c>HourPassed</c> (and for the whole span on <c>TimeSkipped</c>), turns spoiled stacks into
    /// <see cref="SpoilageProfile.SpoilsIntoItemId"/> and publishes <see cref="ItemSpoiled"/>.
    /// Pure function: no state, safe from any thread.
    /// </summary>
    public interface ISpoilageModel
    {
        /// <summary>Freshness lost per game hour (0–1 scale). 0 for non-perishables.</summary>
        float FreshnessLossPerHour(in SpoilageProfile profile, in SpoilageConditions conditions);
    }
}
