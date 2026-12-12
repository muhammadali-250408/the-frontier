using System;
using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// In-memory id → definition index. Ids are unique across all kinds (the kind prefix makes collisions
    /// between kinds impossible when ids are valid). Not thread-safe; build it once at load.
    /// </summary>
    public sealed class DefinitionCatalog : IDefinitionCatalog
    {
        private readonly Dictionary<string, Definition> _byId = new Dictionary<string, Definition>(StringComparer.Ordinal);
        private readonly List<Definition> _sorted = new List<Definition>();
        private bool _sortedDirty;

        public DefinitionCatalog()
        {
        }

        /// <summary>Builds a catalog, throwing if any definition is invalid or an id is duplicated.</summary>
        public DefinitionCatalog(IEnumerable<Definition> definitions)
        {
            var errors = AddRange(definitions);
            if (errors.Count > 0)
                throw new ArgumentException("Invalid definitions:\n" + string.Join("\n", errors));
        }

        public int Count => _byId.Count;

        /// <summary>
        /// Adds a definition. Returns false and leaves the catalog unchanged if it is null, has an invalid id,
        /// or its id is already taken by a different asset (adding the same asset twice is a no-op that returns true).
        /// </summary>
        public bool TryAdd(Definition definition, out string error)
        {
            error = null;
            if (definition == null)
            {
                error = "Null definition.";
                return false;
            }
            var id = definition.Id;
            if (!DefinitionIds.IsValid(id) || !DefinitionIds.HasPrefix(id, definition.IdPrefix))
            {
                error = $"{definition.GetType().Name} '{definition.name}' has invalid id '{id}'.";
                return false;
            }
            if (_byId.TryGetValue(id, out var existing))
            {
                if (ReferenceEquals(existing, definition)) return true;
                error = $"Duplicate id '{id}': '{existing.name}' and '{definition.name}'.";
                return false;
            }
            _byId.Add(id, definition);
            _sorted.Add(definition);
            _sortedDirty = true;
            return true;
        }

        /// <summary>Adds every definition it can and returns the errors for the ones it could not.</summary>
        public List<string> AddRange(IEnumerable<Definition> definitions)
        {
            var errors = new List<string>();
            if (definitions == null) return errors;
            foreach (var d in definitions)
                if (!TryAdd(d, out var error)) errors.Add(error);
            return errors;
        }

        public bool TryGet<T>(string id, out T definition) where T : Definition
        {
            if (id != null && _byId.TryGetValue(id, out var d) && d is T typed)
            {
                definition = typed;
                return true;
            }
            definition = null;
            return false;
        }

        public T Get<T>(string id) where T : Definition
        {
            if (TryGet<T>(id, out var d)) return d;
            if (id != null && _byId.TryGetValue(id, out var other))
                throw new KeyNotFoundException($"Definition '{id}' is a {other.GetType().Name}, not a {typeof(T).Name}.");
            throw new KeyNotFoundException($"No definition with id '{id}'.");
        }

        public bool Contains(string id) => id != null && _byId.ContainsKey(id);

        public IEnumerable<T> All<T>() where T : Definition
        {
            if (_sortedDirty)
            {
                _sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                _sortedDirty = false;
            }
            for (int i = 0; i < _sorted.Count; i++)
                if (_sorted[i] is T typed) yield return typed;
        }

        /// <summary>
        /// Checks a set of definitions without building a catalog: each definition's own
        /// <see cref="Definition.Validate(List{string})"/> plus duplicate ids. Used by the editor validator and tests.
        /// </summary>
        public static List<string> ValidateAll(IEnumerable<Definition> definitions)
        {
            var errors = new List<string>();
            var seen = new Dictionary<string, Definition>(StringComparer.Ordinal);
            foreach (var d in definitions)
            {
                if (d == null) continue;
                d.Validate(errors);
                if (string.IsNullOrEmpty(d.Id)) continue;
                if (seen.TryGetValue(d.Id, out var first))
                    errors.Add($"Duplicate id '{d.Id}': '{first.name}' and '{d.name}'.");
                else
                    seen.Add(d.Id, d);
            }
            return errors;
        }
    }
}
