using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Names one save slot. Lowercase letters, digits, '-' and '_', 1 to 32 characters, so it is safe as a file
    /// name on every platform. Well-known slots: <see cref="Autosave"/>, <see cref="Quicksave"/>, and numbered manual
    /// slots from <see cref="Manual"/> ("slot01".."slot99").
    /// </summary>
    [Serializable]
    public struct SaveSlotId : IEquatable<SaveSlotId>
    {
        public const int MaxLength = 32;

        [SerializeField] private string _value;

        public static readonly SaveSlotId Autosave = new SaveSlotId("auto");
        public static readonly SaveSlotId Quicksave = new SaveSlotId("quick");

        /// <summary>Throws <see cref="ArgumentException"/> if <paramref name="value"/> is not a valid slot id.</summary>
        public SaveSlotId(string value)
        {
            if (!IsValidValue(value)) throw new ArgumentException($"Invalid save slot id '{value}'. Use 1-{MaxLength} chars of a-z, 0-9, '-' or '_'.", nameof(value));
            _value = value;
        }

        /// <summary>The slot id string ("auto", "slot03"). Empty for the default (invalid) value.</summary>
        public string Value => _value ?? string.Empty;

        /// <summary>False for <c>default(SaveSlotId)</c>.</summary>
        public bool IsValid => IsValidValue(_value);

        /// <summary>Numbered manual slot, 1 to 99: Manual(3) is "slot03".</summary>
        public static SaveSlotId Manual(int number)
        {
            if (number < 1 || number > 99) throw new ArgumentOutOfRangeException(nameof(number), "Manual slots are 1 to 99.");
            return new SaveSlotId("slot" + number.ToString("00"));
        }

        public static bool TryParse(string value, out SaveSlotId slot)
        {
            if (IsValidValue(value))
            {
                slot = new SaveSlotId(value);
                return true;
            }
            slot = default;
            return false;
        }

        public static bool IsValidValue(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxLength) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok) return false;
            }
            return true;
        }

        public bool Equals(SaveSlotId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is SaveSlotId other && Equals(other);
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
        public static bool operator ==(SaveSlotId a, SaveSlotId b) => a.Equals(b);
        public static bool operator !=(SaveSlotId a, SaveSlotId b) => !a.Equals(b);
        public override string ToString() => Value;
    }
}
