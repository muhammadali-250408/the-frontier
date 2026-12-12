using System.Text.RegularExpressions;

namespace Frontier.Contracts
{
    /// <summary>
    /// Rules for definition ids. An id is the permanent name of a piece of content: save files, recipes,
    /// loot tables and other modules refer to it, so <b>never change an id after it has been merged</b>
    /// (rename the asset or the display name instead).
    /// <list type="bullet">
    /// <item>Format: <c>&lt;kind&gt;.&lt;name&gt;</c>, for example <c>item.hardtack</c>, <c>recipe.campfire</c>,
    /// <c>species.elk</c>, <c>item.rifle.springfield_1866</c>.</item>
    /// <item>Lowercase ASCII letters, digits and underscores; segments separated by single dots;
    /// each segment starts with a letter; at least two segments; at most <see cref="MaxLength"/> characters.</item>
    /// <item>The first segment is the definition kind (<see cref="Definition.IdPrefix"/>).</item>
    /// </list>
    /// </summary>
    public static class DefinitionIds
    {
        public const int MaxLength = 64;
        public const char Separator = '.';

        private static readonly Regex Pattern =
            new Regex(@"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$", RegexOptions.CultureInvariant);

        private static readonly Regex SegmentPattern =
            new Regex(@"^[a-z][a-z0-9_]*$", RegexOptions.CultureInvariant);

        public static bool IsValid(string id)
        {
            return !string.IsNullOrEmpty(id) && id.Length <= MaxLength && Pattern.IsMatch(id);
        }

        /// <summary>True if <paramref name="id"/> is valid and its first segment equals <paramref name="prefix"/>.</summary>
        public static bool HasPrefix(string id, string prefix)
        {
            return IsValid(id) && !string.IsNullOrEmpty(prefix)
                && id.Length > prefix.Length
                && id[prefix.Length] == Separator
                && string.CompareOrdinal(id, 0, prefix, 0, prefix.Length) == 0;
        }

        /// <summary>True if <paramref name="segment"/> is a valid single id segment or kind prefix.</summary>
        public static bool IsValidSegment(string segment)
        {
            return !string.IsNullOrEmpty(segment) && SegmentPattern.IsMatch(segment);
        }

        /// <summary>
        /// Builds a suggested id from a prefix and a free-form name such as an asset name:
        /// <c>Suggest("item", "Hardtack Biscuit")</c> → <c>item.hardtack_biscuit</c>.
        /// Returns null if nothing usable is left.
        /// </summary>
        public static string Suggest(string prefix, string name)
        {
            if (!IsValidSegment(prefix) || string.IsNullOrEmpty(name)) return null;

            var sb = new System.Text.StringBuilder(name.Length);
            bool lastUnderscore = true; // suppress leading underscores
            foreach (char raw in name)
            {
                char c = char.ToLowerInvariant(raw);
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    lastUnderscore = false;
                }
                else if (!lastUnderscore)
                {
                    sb.Append('_');
                    lastUnderscore = true;
                }
            }
            while (sb.Length > 0 && sb[sb.Length - 1] == '_') sb.Length--;
            if (sb.Length == 0) return null;
            if (sb[0] >= '0' && sb[0] <= '9') sb.Insert(0, 'n');

            // Drop a leading "<prefix>_" from asset names like "Item_Hardtack".
            string body = sb.ToString();
            if (body.StartsWith(prefix + "_", System.StringComparison.Ordinal) && body.Length > prefix.Length + 1)
                body = body.Substring(prefix.Length + 1);

            string id = prefix + Separator + body;
            if (id.Length > MaxLength) id = id.Substring(0, MaxLength).TrimEnd('_');
            return IsValid(id) ? id : null;
        }
    }
}
