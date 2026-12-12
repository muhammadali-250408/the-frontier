using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Contracts.Editor
{
    /// <summary>Editor menu items for content definitions.</summary>
    public static class DefinitionTools
    {
        public const string DefaultDatabasePath = "Assets/Frontier/Contracts/Data/DefinitionDatabase.asset";

        /// <summary>Every <see cref="Definition"/> asset in the project, in id order.</summary>
        public static List<Definition> FindAllDefinitions()
        {
            return AssetDatabase.FindAssets("t:" + nameof(Definition))
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Definition>)
                .Where(d => d != null)
                .OrderBy(d => d.Id, System.StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>The project's database asset, or null if there is none yet.</summary>
        public static DefinitionDatabase FindDatabase()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(DefinitionDatabase));
            if (guids.Length > 1)
                Debug.LogWarning("More than one DefinitionDatabase asset exists; using the first. Delete the extras.");
            return guids.Length == 0
                ? null
                : AssetDatabase.LoadAssetAtPath<DefinitionDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        [MenuItem("Frontier/Data/Validate Definitions")]
        public static bool ValidateMenu()
        {
            var errors = DefinitionCatalog.ValidateAll(FindAllDefinitions());
            foreach (var e in errors) Debug.LogError(e);
            if (errors.Count == 0) Debug.Log("Frontier: all definitions are valid.");
            return errors.Count == 0;
        }

        [MenuItem("Frontier/Data/Rebuild Definition Database")]
        public static void RebuildDatabaseMenu()
        {
            var all = FindAllDefinitions();
            var errors = DefinitionCatalog.ValidateAll(all);
            foreach (var e in errors) Debug.LogError(e);

            var db = FindDatabase();
            if (db == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(DefaultDatabasePath));
                db = ScriptableObject.CreateInstance<DefinitionDatabase>();
                AssetDatabase.CreateAsset(db, DefaultDatabasePath);
            }

            db.SetDefinitionsForAuthoring(all);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"Frontier: definition database rebuilt with {all.Count} definitions ({errors.Count} errors).", db);
        }
    }
}
