using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Core
{
    /// <summary>
    /// Switches for unfinished features, so they can merge to main while staying off. One asset lives at
    /// Assets/Frontier/Game/Settings/FeatureFlags.asset (owned by the integrator); the bootstrap installs it with
    /// <see cref="Features.Install"/>. Flag names are lowercase and dotted, module first: "weather.volumetric_clouds".
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Core/Feature Flags", fileName = "FeatureFlags")]
    public sealed class FeatureFlags : ScriptableObject
    {
        [Serializable]
        public struct Flag
        {
            public string Name;
            public bool Enabled;
            [TextArea] public string Notes;
        }

        [SerializeField] private List<Flag> _flags = new List<Flag>();

        public IReadOnlyList<Flag> Flags => _flags;

        /// <summary>Value of <paramref name="name"/>, or <paramref name="fallback"/> if the asset doesn't list it.</summary>
        public bool IsEnabled(string name, bool fallback = false)
        {
            for (int i = 0; i < _flags.Count; i++)
                if (string.Equals(_flags[i].Name, name, StringComparison.Ordinal)) return _flags[i].Enabled;
            return fallback;
        }

        /// <summary>Runtime override (tests, debug console). Does not dirty the asset on disk unless saved in the editor.</summary>
        public void Set(string name, bool enabled)
        {
            for (int i = 0; i < _flags.Count; i++)
            {
                if (string.Equals(_flags[i].Name, name, StringComparison.Ordinal))
                {
                    var f = _flags[i]; f.Enabled = enabled; _flags[i] = f;
                    return;
                }
            }
            _flags.Add(new Flag { Name = name, Enabled = enabled });
        }
    }

    /// <summary>Static access to the installed <see cref="FeatureFlags"/>. With none installed, every flag reads its fallback.</summary>
    public static class Features
    {
        private static FeatureFlags _flags;
        private static readonly Dictionary<string, bool> _overrides = new Dictionary<string, bool>(StringComparer.Ordinal);

        public static void Install(FeatureFlags flags) { _flags = flags; }

        public static bool IsOn(string name, bool fallback = false)
        {
            if (_overrides.TryGetValue(name, out bool v)) return v;
            return _flags != null ? _flags.IsEnabled(name, fallback) : fallback;
        }

        /// <summary>Session-only override that never touches the asset (use from tests and the console).</summary>
        public static void Override(string name, bool enabled) => _overrides[name] = enabled;

        public static void ClearOverrides() => _overrides.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlayModeEnter()
        {
            _flags = null;
            _overrides.Clear();
        }
    }
}
