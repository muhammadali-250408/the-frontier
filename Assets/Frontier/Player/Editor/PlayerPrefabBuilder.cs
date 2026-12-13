using System.IO;
using UnityEditor;
using UnityEngine;

namespace Frontier.Player.Editor
{
    /// <summary>
    /// Builds the first-person player (CharacterController, camera pivot, camera, debug overlay)
    /// and saves it as Assets/Frontier/Player/Prefabs/Player.prefab.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        public const string PrefabDir = "Assets/Frontier/Player/Prefabs";
        public const string PrefabPath = PrefabDir + "/Player.prefab";

        [MenuItem("Frontier/Player/Rebuild Player Prefab", priority = 200)]
        static void RebuildFromMenu()
        {
            var go = CreatePlayerInScene(Vector3.zero);
            Object.DestroyImmediate(go);
            Debug.Log("[Frontier.Player] Saved " + PrefabPath);
        }

        /// <summary>Creates the player in the open scene, saves/refreshes the prefab and returns the connected instance.</summary>
        public static GameObject CreatePlayerInScene(Vector3 feetPosition, float yawDegrees = 0f)
        {
            EnsureFolder(PrefabDir);

            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(feetPosition, Quaternion.Euler(0f, yawDegrees, 0f));
            player.tag = "Player";

            var cc = player.AddComponent<CharacterController>();
            cc.radius = 0.3f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.05f;
            cc.minMoveDistance = 0f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0f, 1.66f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();

            var controller = player.AddComponent<FirstPersonController>();
            var so = new SerializedObject(controller);
            so.FindProperty("cameraPivot").objectReferenceValue = pivot;
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(PlayerInputReader.DefaultAssetPath);
            if (actions == null) Debug.LogError($"Input actions asset not found at {PlayerInputReader.DefaultAssetPath}");
            so.FindProperty("inputActions").objectReferenceValue = actions;
            so.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<PlayerDebugOverlay>();

            PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabPath, InteractionMode.AutomatedAction);
            return player;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
