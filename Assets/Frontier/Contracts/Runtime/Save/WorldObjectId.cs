using System;
using System.Text;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Stable id of one object in the world (a placed camp, a dropped item, a cut tree, an animal carcass), so its
    /// state can be saved while its GameObject is streamed out or destroyed. Same value in every session and every
    /// build; never derive it from <c>GetInstanceID()</c> or scene order.
    /// </summary>
    /// <remarks>
    /// Two ways to get one:
    /// <list type="bullet">
    /// <item><see cref="NewRandom"/> for things the player creates at runtime (dropped items, built camps). Store
    /// the id in that object's saved state.</item>
    /// <item><see cref="Derive"/> for things the world generator recreates every session (trees, rocks, berry bushes
    /// in a terrain cell). The same key always gives the same id, so nothing needs saving until the object changes.
    /// Build the key from stable inputs: <c>"tree:cell(12,-4):17"</c>.</item>
    /// </list>
    /// Authored scene objects get a random id once in the editor and keep it in a serialized field.
    /// Text form is 32 lowercase hex digits.
    /// </remarks>
    [Serializable]
    public struct WorldObjectId : IEquatable<WorldObjectId>, IComparable<WorldObjectId>
    {
        public const int HexLength = 32;

        [SerializeField] private string _value;

        private WorldObjectId(string hex) { _value = hex; }

        /// <summary>32 lowercase hex digits, or empty for <see cref="None"/>.</summary>
        public string Value => _value ?? string.Empty;

        public bool IsValid => IsValidValue(_value);

        public static WorldObjectId None => default;

        /// <summary>New unique id from a random GUID.</summary>
        public static WorldObjectId NewRandom() => new WorldObjectId(Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Deterministic id from <paramref name="stableKey"/>: two 64-bit FNV-1a hashes of its UTF-8 bytes. The same
        /// key gives the same id on every machine and build. Throws on null or empty keys.
        /// </summary>
        public static WorldObjectId Derive(string stableKey)
        {
            if (string.IsNullOrEmpty(stableKey)) throw new ArgumentException("Key must not be empty.", nameof(stableKey));
            byte[] bytes = Encoding.UTF8.GetBytes(stableKey);
            ulong a = Fnv1a64(bytes, 14695981039346656037UL);
            ulong b = Fnv1a64(bytes, 0x6c62272e07bb0142UL);
            return new WorldObjectId(a.ToString("x16") + b.ToString("x16"));
        }

        /// <summary>Parse 32 hex digits (case-insensitive). Dashed GUID text is accepted too.</summary>
        public static bool TryParse(string text, out WorldObjectId id)
        {
            id = default;
            if (string.IsNullOrEmpty(text)) return false;
            string hex = text.Replace("-", string.Empty).ToLowerInvariant();
            if (!IsValidValue(hex)) return false;
            id = new WorldObjectId(hex);
            return true;
        }

        public static WorldObjectId Parse(string text)
        {
            if (!TryParse(text, out var id)) throw new FormatException($"'{text}' is not a world object id (32 hex digits).");
            return id;
        }

        private static bool IsValidValue(string v)
        {
            if (v == null || v.Length != HexLength) return false;
            for (int i = 0; i < v.Length; i++)
            {
                char c = v[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            }
            return true;
        }

        private static ulong Fnv1a64(byte[] data, ulong basis)
        {
            ulong h = basis;
            for (int i = 0; i < data.Length; i++)
            {
                h ^= data[i];
                h *= 1099511628211UL;
            }
            return h;
        }

        public bool Equals(WorldObjectId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is WorldObjectId other && Equals(other);
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
        public int CompareTo(WorldObjectId other) => string.CompareOrdinal(Value, other.Value);
        public static bool operator ==(WorldObjectId a, WorldObjectId b) => a.Equals(b);
        public static bool operator !=(WorldObjectId a, WorldObjectId b) => !a.Equals(b);
        public override string ToString() => IsValid ? Value : "none";
    }
}
