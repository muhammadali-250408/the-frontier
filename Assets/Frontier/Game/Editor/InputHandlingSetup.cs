using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Frontier.Game.Editor
{
    /// <summary>
    /// Keeps Player Settings &gt; Active Input Handling on "Input System Package (New)".
    /// ProjectSettings.asset is not committed, so a fresh checkout starts on Unity's default
    /// (the deprecated Input Manager). On editor load this switches it, saves, and offers the
    /// restart Unity needs before the setting takes effect. Also available from
    /// Frontier &gt; Setup &gt; Use Input System.
    /// </summary>
    [InitializeOnLoad]
    static class InputHandlingSetup
    {
        // Player Settings values for activeInputHandler.
        const int OldInputManager = 0;
        const int InputSystemOnly = 1;
        const int Both = 2;

        const string HelpersType = "UnityEngine.InputSystem.Editor.EditorPlayerSettingHelpers, Unity.InputSystem";

        static InputHandlingSetup()
        {
            EditorApplication.delayCall += () => Apply(prompt: !Application.isBatchMode);
        }

        [MenuItem("Frontier/Setup/Use Input System")]
        static void ApplyFromMenu()
        {
            if (!Apply(prompt: true))
                EditorUtility.DisplayDialog("Input System", "Active Input Handling is already set to the Input System package.", "OK");
        }

        /// <summary>Returns true if the setting was changed.</summary>
        static bool Apply(bool prompt)
        {
            int current = ReadActiveInputHandler();
            if (current == InputSystemOnly || current < 0) return false;

            if (!WriteInputSystemOnly())
            {
                Debug.LogError("[Frontier] Could not set Active Input Handling. Set it by hand: Edit > Project Settings > Player > Other Settings > Active Input Handling > Input System Package (New).");
                return false;
            }

            AssetDatabase.SaveAssets();
            string was = current == OldInputManager ? "Input Manager (Old)" : current == Both ? "Both" : current.ToString();
            Debug.Log($"[Frontier] Active Input Handling changed from {was} to Input System Package (New). Restart Unity for it to take effect.");

            if (prompt && EditorUtility.DisplayDialog(
                    "Restart Unity to use the Input System",
                    "The Frontier uses the Input System package. Active Input Handling has been switched to " +
                    "\"Input System Package (New)\". Unity must restart for this to take effect.",
                    "Restart now", "Later"))
            {
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            }
            return true;
        }

        /// <summary>0, 1 or 2, or -1 if it can't be read.</summary>
        static int ReadActiveInputHandler()
        {
            var helpers = Type.GetType(HelpersType);
            if (helpers != null)
            {
                bool? newOn = GetStaticBool(helpers, "newSystemBackendsEnabled");
                bool? oldOn = GetStaticBool(helpers, "oldSystemBackendsEnabled");
                if (newOn.HasValue && oldOn.HasValue)
                    return newOn.Value ? (oldOn.Value ? Both : InputSystemOnly) : OldInputManager;
            }
            var prop = FallbackProperty();
            return prop != null ? prop.intValue : -1;
        }

        static bool WriteInputSystemOnly()
        {
            // Prefer the Input System package's own helper: on Unity 6 it also handles build profiles.
            var helpers = Type.GetType(HelpersType);
            if (helpers != null
                && SetStaticBool(helpers, "newSystemBackendsEnabled", true)
                && SetStaticBool(helpers, "oldSystemBackendsEnabled", false))
                return ReadActiveInputHandler() == InputSystemOnly;

            var prop = FallbackProperty();
            if (prop == null) return false;
            prop.intValue = InputSystemOnly;
            prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static SerializedProperty FallbackProperty()
        {
            var settings = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            return settings != null ? new SerializedObject(settings).FindProperty("activeInputHandler") : null;
        }

        static bool? GetStaticBool(Type type, string name)
        {
            var p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            try { return p != null ? (bool)p.GetValue(null) : (bool?)null; }
            catch (Exception) { return null; }
        }

        static bool SetStaticBool(Type type, string name, bool value)
        {
            var p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null || !p.CanWrite) return false;
            try { p.SetValue(null, value); return true; }
            catch (Exception) { return false; }
        }
    }
}
