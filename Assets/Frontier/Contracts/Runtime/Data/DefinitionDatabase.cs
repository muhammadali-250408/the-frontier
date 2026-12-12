using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The asset that lists every shipped definition, so builds can load content by id without
    /// <c>Resources</c> or <c>AssetDatabase</c>. Do not edit the list by hand: run
    /// <b>Frontier &gt; Data &gt; Rebuild Definition Database</b>, which finds all <see cref="Definition"/> assets.
    /// Bootstrap calls <see cref="BuildCatalog"/> and registers the result as <see cref="IDefinitionCatalog"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Data/Definition Database", fileName = "DefinitionDatabase", order = 100)]
    public sealed class DefinitionDatabase : ScriptableObject
    {
        [SerializeField] private List<Definition> definitions = new List<Definition>();

        public IReadOnlyList<Definition> Definitions => definitions;

        /// <summary>Builds a catalog. Invalid or duplicate entries are skipped and logged as errors.</summary>
        public DefinitionCatalog BuildCatalog()
        {
            var catalog = new DefinitionCatalog();
            foreach (var error in catalog.AddRange(definitions))
                Debug.LogError($"DefinitionDatabase '{name}': {error}", this);
            return catalog;
        }

        /// <summary>For the editor rebuild tool and tests only.</summary>
        public void SetDefinitionsForAuthoring(IEnumerable<Definition> newDefinitions)
        {
            definitions = new List<Definition>(newDefinitions);
            definitions.RemoveAll(d => d == null);
            definitions.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        }
    }
}
