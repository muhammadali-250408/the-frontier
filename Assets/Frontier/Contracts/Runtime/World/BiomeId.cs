using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// Identifies a biome. Wraps the id of a <see cref="BiomeDefinition"/>, for example
    /// <c>"biome.pnw_douglas_fir"</c> or <c>"biome.sw_sonoran_desert"</c>.
    /// <c>default(BiomeId)</c> is <see cref="None"/> (outside the world, or no biome painted).
    /// </summary>
    [Serializable]
    public readonly struct BiomeId : IEquatable<BiomeId>
    {
        public static readonly BiomeId None = default;

        /// <summary>The definition id, lowercase and prefixed with <c>biome.</c>; null for <see cref="None"/>.</summary>
        public readonly string Value;

        public BiomeId(string value)
        {
            Value = string.IsNullOrEmpty(value) ? null : value;
        }

        public bool IsNone => Value == null;

        public bool Equals(BiomeId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is BiomeId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? "biome.none";

        public static bool operator ==(BiomeId a, BiomeId b) => a.Equals(b);
        public static bool operator !=(BiomeId a, BiomeId b) => !a.Equals(b);
    }
}
