using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Frontier.Game.Editor.Rendering
{
    /// <summary>
    /// Finds and fixes "pink" (magenta) materials in the open scenes. A material turns pink when its
    /// shader can't run on the active render pipeline, typically the Built-in "Standard" shader under URP.
    /// <para>Runs automatically when the editor loads, when a scene opens and just before Play, and from
    /// Frontier &gt; Rendering &gt; Fix Pink Materials. Materials under <see cref="AutoFixFolder"/> (generated
    /// test-scene content) and materials embedded in the scene are switched to URP/Lit with their colour kept.
    /// Other project materials are only reported, never changed, because another workstream owns them.</para>
    /// <para>Every run that finds a problem logs one "[Frontier] Pink check" line plus details, so a screenshot
    /// of the Console is enough to diagnose what's left.</para>
    /// </summary>
    [InitializeOnLoad]
    public static class MaterialDoctor
    {
        public const string AutoFixFolder = "Assets/Frontier/Game/Scenes/Generated";
        const string LitShaderName = "Universal Render Pipeline/Lit";

        static MaterialDoctor()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () => Run(verbose: false);
            EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += () => Run(verbose: false);
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) Run(verbose: false);
            };
        }

        [MenuItem("Frontier/Rendering/Fix Pink Materials", priority = 19)]
        static void RunFromMenu() => Run(verbose: true);

        /// <summary>Checks every renderer and terrain in the loaded scenes. Returns how many materials were fixed.</summary>
        public static int Run(bool verbose)
        {
            if (EditorApplication.isPlaying) return 0; // only edit assets in edit mode

            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline == null)
            {
                pipeline = GraphicsSettings.defaultRenderPipeline;
                if (pipeline == null)
                {
                    // No URP asset yet: build the quality tiers (which assign one), then re-check next tick.
                    Debug.LogWarning("[Frontier] Pink check: no render pipeline asset is assigned. Building URP quality tiers now.");
                    QualityTierBuilder.Build();
                    EditorApplication.delayCall += () => Run(verbose);
                    return 0;
                }
            }

            var lit = Shader.Find(LitShaderName);
            var report = new StringBuilder();
            var seen = new HashSet<Material>();
            int problems = 0, fixedCount = 0, renderers = 0;

            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        renderers++;
                        var mats = r.sharedMaterials;
                        bool changedSlots = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var m = mats[i];
                            if (m == null)
                            {
                                problems++;
                                report.AppendLine($"  {Path(r.transform)}: material slot {i} is empty");
                                if (lit != null)
                                {
                                    mats[i] = DefaultLitMaterial(lit);
                                    changedSlots = true;
                                    fixedCount++;
                                }
                                continue;
                            }
                            if (!seen.Add(m)) continue;
                            if (!IsBroken(m.shader)) continue;
                            problems++;
                            if (TryFix(m, lit, out string note)) fixedCount++;
                            report.AppendLine($"  {Path(r.transform)}: '{m.name}' uses '{ShaderName(m.shader)}' (supported: {Supported(m.shader)}) -> {note}");
                        }
                        if (changedSlots)
                        {
                            Undo.RecordObject(r, "Fix empty material slot");
                            r.sharedMaterials = mats;
                            EditorSceneManager.MarkSceneDirty(scene);
                        }
                    }

                    foreach (var t in root.GetComponentsInChildren<Terrain>(true))
                    {
                        var m = t.materialTemplate;
                        if (m == null || !seen.Add(m) || !IsBroken(m.shader)) continue;
                        problems++;
                        var terrainLit = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                        if (terrainLit != null && CanEdit(m))
                        {
                            m.shader = terrainLit;
                            EditorUtility.SetDirty(m);
                            fixedCount++;
                            report.AppendLine($"  {Path(t.transform)}: terrain material '{m.name}' switched to URP Terrain/Lit");
                        }
                        else report.AppendLine($"  {Path(t.transform)}: terrain material '{m.name}' uses '{ShaderName(m.shader)}' (not changed)");
                    }
                }
            }

            if (fixedCount > 0) AssetDatabase.SaveAssets();

            if (problems > 0 || verbose)
            {
                string head = $"[Frontier] Pink check: pipeline '{pipeline.name}' ({pipeline.GetType().Name}), GPU API {SystemInfo.graphicsDeviceType}, " +
                              $"{renderers} renderer(s), {problems} problem material(s), {fixedCount} fixed." +
                              (lit == null ? $" ERROR: shader '{LitShaderName}' not found; is the URP package installed?" : "");
                if (problems > 0) Debug.LogWarning(head + "\n" + report);
                else Debug.Log(head);
            }
            return fixedCount;
        }

        /// <summary>True if the shader can't draw under the active pipeline.</summary>
        public static bool IsBroken(Shader shader)
        {
            if (shader == null || !shader.isSupported) return true;
            string n = shader.name;
            return n == "Hidden/InternalErrorShader"
                || n == "Standard" || n == "Standard (Specular setup)" || n == "Autodesk Interactive"
                || n.StartsWith("Legacy Shaders/") || n.StartsWith("Nature/Terrain/");
        }

        static bool TryFix(Material m, Shader lit, out string note)
        {
            if (lit == null) { note = "not fixed (URP/Lit missing)"; return false; }
            if (m.shader == lit) { note = "URP/Lit itself is unsupported here; send this line to the integrator"; return false; }
            if (!CanEdit(m)) { note = "reported only (owned by another module; fix its source)"; return false; }

            Color color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                        : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap")
                        : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness")
                         : m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.15f;

            m.shader = lit;
            m.SetColor("_BaseColor", color);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            note = "switched to URP/Lit";
            return true;
        }

        /// <summary>Generated test-scene materials and materials embedded in a scene may be fixed automatically.</summary>
        static bool CanEdit(Material m)
        {
            string path = AssetDatabase.GetAssetPath(m);
            return string.IsNullOrEmpty(path) || path.EndsWith(".unity") || path.StartsWith(AutoFixFolder + "/");
        }

        static Material _defaultLit;
        static Material DefaultLitMaterial(Shader lit)
        {
            if (_defaultLit != null) return _defaultLit;
            const string path = AutoFixFolder + "/DefaultLit.mat";
            _defaultLit = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (_defaultLit == null)
            {
                if (!AssetDatabase.IsValidFolder(AutoFixFolder))
                {
                    Debug.LogWarning($"[Frontier] Pink check: {AutoFixFolder} is missing; using an unsaved material.");
                    return _defaultLit = new Material(lit) { name = "DefaultLit" };
                }
                _defaultLit = new Material(lit) { name = "DefaultLit" };
                AssetDatabase.CreateAsset(_defaultLit, path);
            }
            return _defaultLit;
        }

        static string ShaderName(Shader s) => s == null ? "(missing shader)" : s.name;
        static string Supported(Shader s) => s == null ? "no" : (s.isSupported ? "yes" : "no");

        static string Path(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
