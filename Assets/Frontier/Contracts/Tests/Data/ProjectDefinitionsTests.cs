using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Frontier.Contracts.Tests
{
    /// <summary>
    /// Guards real content: every Definition asset in the project must be valid with a unique id,
    /// and the DefinitionDatabase (if present) must list all of them.
    /// Fix failures with Frontier &gt; Data &gt; Validate Definitions / Rebuild Definition Database.
    /// </summary>
    public class ProjectDefinitionsTests
    {
        private static List<T> FindAll<T>() where T : UnityEngine.Object
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(a => a != null)
                .ToList();
        }

        [Test]
        public void AllDefinitionAssets_AreValid()
        {
            var errors = DefinitionCatalog.ValidateAll(FindAll<Definition>());
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void DefinitionDatabase_IsUniqueAndUpToDate()
        {
            var definitions = FindAll<Definition>();
            var databases = FindAll<DefinitionDatabase>();
            Assert.LessOrEqual(databases.Count, 1, "Only one DefinitionDatabase asset may exist.");
            if (databases.Count == 0)
            {
                Assert.IsEmpty(definitions,
                    "Definitions exist but there is no DefinitionDatabase. Run Frontier > Data > Rebuild Definition Database.");
                return;
            }

            var expected = definitions.Select(d => d.Id).OrderBy(i => i, StringComparer.Ordinal).ToArray();
            var actual = databases[0].Definitions.Where(d => d != null).Select(d => d.Id)
                .OrderBy(i => i, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(expected, actual,
                "DefinitionDatabase is stale. Run Frontier > Data > Rebuild Definition Database and commit it.");
        }
    }
}
