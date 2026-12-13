using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Base type for all content definitions (items, recipes, species, biomes, weather presets...).
    /// <para>Conventions:</para>
    /// <list type="bullet">
    /// <item>One asset per definition, under <c>Assets/Frontier/&lt;Module&gt;/Data/</c> of the owning module.</item>
    /// <item>Every definition has a stable string <see cref="Id"/> (see <see cref="DefinitionIds"/>). Code, save files
    /// and other modules refer to content by id; authoring data may reference other definitions directly.</item>
    /// <item>Definitions are read-only at runtime. Runtime state (durability, stack counts, spoilage) lives elsewhere.</item>
    /// <item>Subclasses override <see cref="IdPrefix"/> and <see cref="Validate"/>, and add
    /// <c>[CreateAssetMenu(menuName = "Frontier/...")]</c>.</item>
    /// </list>
    /// </summary>
    public abstract class Definition : ScriptableObject
    {
        [Tooltip("Permanent id, e.g. item.hardtack. Never change it after merge: saves and other content refer to it.")]
        [SerializeField] private string id;

        [SerializeField] private string displayName;

        [TextArea(2, 6)]
        [SerializeField] private string description;

        public string Id => id;

        /// <summary>Player-facing name. Falls back to the asset name.</summary>
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;

        public string Description => description;

        /// <summary>The first segment every id of this kind must have, e.g. "item".</summary>
        public abstract string IdPrefix { get; }

        /// <summary>
        /// Appends a message to <paramref name="errors"/> for every problem with this definition.
        /// Overrides must call the base. Run in the editor validator and in EditMode tests over all assets.
        /// </summary>
        public virtual void Validate(List<string> errors)
        {
            if (!DefinitionIds.IsValid(id))
                errors.Add($"{Describe()}: id '{id}' is not valid. Expected lowercase '<kind>.<name>', e.g. '{IdPrefix}.example'.");
            else if (!DefinitionIds.HasPrefix(id, IdPrefix))
                errors.Add($"{Describe()}: id '{id}' must start with '{IdPrefix}.'.");
        }

        /// <summary>Convenience wrapper around <see cref="Validate"/>.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            Validate(errors);
            return errors;
        }

        public override string ToString() => string.IsNullOrEmpty(id) ? $"{GetType().Name}({name})" : id;

        protected string Describe() => $"{GetType().Name} '{name}'";

        /// <summary>For editor tooling and tests only. Ids are otherwise set in the Inspector.</summary>
        public void SetIdForAuthoring(string newId) => id = newId;

        /// <summary>For editor tooling and tests only.</summary>
        public void SetDisplayNameForAuthoring(string newDisplayName) => displayName = newDisplayName;

#if UNITY_EDITOR
        /// <summary>Fills an empty id from the asset name so new assets start valid.</summary>
        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(name))
                id = DefinitionIds.Suggest(IdPrefix, name) ?? string.Empty;
        }
#endif
    }
}
