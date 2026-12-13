using System;
using System.IO;
using System.Linq;
using Frontier.Game.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Frontier.Game.Editor.Rendering
{
    /// <summary>
    /// Builds the Low / Medium / High URP assets and Quality Settings levels from <see cref="QualityTiers"/>.
    /// Safe to run again: existing assets are updated in place (their GUIDs are kept).
    /// Settings are written through SerializedObject by field name so a URP upgrade that renames
    /// a field logs a warning instead of breaking compilation.
    /// </summary>
    [InitializeOnLoad]
    public static class QualityTierBuilder
    {
        public const string Folder = "Assets/Frontier/Game/Settings/Rendering";
        const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        const string AutoBuildSessionKey = "Frontier.QualityTierBuilder.AutoBuilt";

        static QualityTierBuilder()
        {
            // First open of a fresh clone: no pipeline assigned yet, so build everything once.
            // Never in batch mode (CI, command-line test runs).
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (GraphicsSettings.defaultRenderPipeline != null || SessionState.GetBool(AutoBuildSessionKey, false))
                    return;
                SessionState.SetBool(AutoBuildSessionKey, true);
                Debug.Log("[Frontier] No URP asset assigned. Building quality tiers.");
                Build();
            };
        }

        [MenuItem("Frontier/Rendering/Build Quality Tiers")]
        public static void Build()
        {
            EnsureFolder(Folder);
            var pipelines = QualityTiers.All.Select(BuildPipeline).ToArray();
            AssetDatabase.SaveAssets();

            WriteQualitySettings(pipelines);

            // Low is the default pipeline and the editor's level: the dev machine is an integrated-GPU laptop.
            GraphicsSettings.defaultRenderPipeline = pipelines[(int)QualityTier.Low];
            QualitySettings.SetQualityLevel((int)QualityTier.Low, applyExpensiveChanges: true);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Frontier] Quality tiers built in {Folder}. Commit the assets there plus " +
                      "ProjectSettings/QualitySettings.asset and ProjectSettings/GraphicsSettings.asset.");
        }

        static UniversalRenderPipelineAsset BuildPipeline(QualityTierSpec spec)
        {
            var rendererPath = $"{Folder}/URP-{spec.Name}-Renderer.asset";
            var pipelinePath = $"{Folder}/URP-{spec.Name}.asset";

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            WriteRenderer(renderer, spec);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            WritePipeline(pipeline, renderer, spec);
            return pipeline;
        }

        static void WriteRenderer(UniversalRendererData renderer, QualityTierSpec spec)
        {
            var so = new SerializedObject(renderer);
            var w = new Writer(so, renderer.name);
            w.SetInt("m_RenderingMode", (int)spec.RenderingPath);
            w.SetInt("m_DepthPrimingMode", 0);     // Disabled: priming costs a pass that rarely pays off outdoors
            w.SetInt("m_CopyDepthMode", 0);        // After opaques
            w.SetInt("m_IntermediateTextureMode", 0); // Auto
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
            if (ppd != null)
                w.SetObject(so.FindProperty("postProcessData") != null ? "postProcessData" : "m_PostProcessData", ppd);
            else
                Debug.LogWarning($"[Frontier] PostProcessData not found at {PostProcessDataPath}; post-processing may be missing.");
            w.Apply();
        }

        static void WritePipeline(UniversalRenderPipelineAsset pipeline, ScriptableRendererData renderer, QualityTierSpec spec)
        {
            var so = new SerializedObject(pipeline);
            var w = new Writer(so, pipeline.name);

            var list = so.FindProperty("m_RendererDataList");
            if (list != null)
            {
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            }
            w.SetInt("m_DefaultRendererIndex", 0);

            w.SetBool("m_RequireDepthTexture", spec.DepthTexture);
            w.SetBool("m_RequireOpaqueTexture", spec.OpaqueTexture);
            w.SetInt("m_OpaqueDownsampling", 1);   // 2x bilinear
            w.SetBool("m_SupportsTerrainHoles", true);
            w.SetBool("m_SupportsHDR", spec.Hdr);
            w.SetInt("m_HDRColorBufferPrecision", 0); // 32 bit (R11G11B10): same bandwidth as LDR
            w.SetInt("m_MSAA", spec.Msaa);
            w.SetFloat("m_RenderScale", spec.RenderScale);
            w.SetInt("m_UpscalingFilter", (int)spec.Upscaler);
            w.SetBool("m_EnableLODCrossFade", spec.LodCrossFade);
            w.SetInt("m_LODCrossFadeDitheringType", 1); // Blue noise

            w.SetInt("m_MainLightRenderingMode", 1);  // Per pixel
            w.SetBool("m_MainLightShadowsSupported", true);
            w.SetInt("m_MainLightShadowmapResolution", spec.ShadowResolution);
            w.SetInt("m_AdditionalLightsRenderingMode", 1); // Per pixel
            w.SetInt("m_AdditionalLightsPerObjectLimit", spec.MaxAdditionalLights);
            w.SetBool("m_AdditionalLightShadowsSupported", spec.AdditionalLightShadows);
            w.SetInt("m_AdditionalLightsShadowmapResolution", Math.Max(512, spec.ShadowResolution / 2));

            w.SetFloat("m_ShadowDistance", spec.ShadowDistance);
            w.SetInt("m_ShadowCascadeCount", spec.ShadowCascades);
            var s = spec.CascadeSplits;
            if (spec.ShadowCascades == 2) w.SetFloat("m_Cascade2Split", s[0]);
            if (spec.ShadowCascades == 3) w.SetVector2("m_Cascade3Split", new Vector2(s[0], s[1]));
            if (spec.ShadowCascades == 4) w.SetVector3("m_Cascade4Split", new Vector3(s[0], s[1], s[2]));
            w.SetFloat("m_CascadeBorder", 0.1f);
            w.SetFloat("m_ShadowDepthBias", 1f);
            w.SetFloat("m_ShadowNormalBias", 1f);
            w.SetBool("m_SoftShadowsSupported", spec.SoftShadows != TierSoftShadows.Off);
            if (spec.SoftShadows != TierSoftShadows.Off)
                w.SetInt("m_SoftShadowQuality", (int)spec.SoftShadows);
            w.SetBool("m_ConservativeEnclosingSphere", true); // fewer wasted texels in large outdoor cascades

            w.SetBool("m_UseSRPBatcher", true);
            w.SetBool("m_SupportsDynamicBatching", false);
            w.SetInt("m_GPUResidentDrawerMode", 0);   // Disabled for now: needs Forward+ and "Keep All" BRG variants
            w.SetInt("m_ColorGradingMode", 1);        // HDR
            w.SetInt("m_ColorGradingLutSize", spec.Tier == QualityTier.Low ? 16 : 32);
            w.Apply();
        }

        static void WriteQualitySettings(UniversalRenderPipelineAsset[] pipelines)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if (asset == null)
            {
                Debug.LogError("[Frontier] Could not load ProjectSettings/QualitySettings.asset.");
                return;
            }
            var so = new SerializedObject(asset);
            var levels = so.FindProperty("m_QualitySettings");
            levels.arraySize = QualityTiers.All.Length;

            for (int i = 0; i < QualityTiers.All.Length; i++)
            {
                var spec = QualityTiers.All[i];
                var lvl = levels.GetArrayElementAtIndex(i);
                var w = new Writer(lvl, $"Quality level {spec.Name}");
                w.SetString("name", spec.Name);
                w.SetObject("customRenderPipeline", pipelines[i]);
                w.SetInt("pixelLightCount", spec.MaxAdditionalLights);
                w.SetFloat("lodBias", spec.LodBias);
                w.SetInt("maximumLODLevel", 0);
                w.SetBool("enableLODCrossFade", spec.LodCrossFade);
                w.SetInt("globalTextureMipmapLimit", spec.TextureMipmapLimit);
                w.SetInt("anisotropicTextures", spec.AnisotropicForceOn ? 2 : 1);
                w.SetInt("antiAliasing", 0);          // URP asset owns MSAA
                w.SetBool("softParticles", spec.SoftParticles);
                w.SetBool("realtimeReflectionProbes", spec.RealtimeReflectionProbes);
                w.SetBool("billboardsFaceCameraPosition", true);
                w.SetInt("vSyncCount", spec.VSyncCount);
                w.SetInt("skinWeights", spec.SkinWeights);
                w.SetInt("particleRaycastBudget", spec.ParticleRaycastBudget);
                w.SetBool("streamingMipmapsActive", true);
                w.SetBool("streamingMipmapsAddAllCameras", true);
                w.SetFloat("streamingMipmapsMemoryBudget", spec.StreamingMipmapBudgetMb);
                w.SetInt("asyncUploadTimeSlice", 2);
                w.SetInt("asyncUploadBufferSize", spec.Tier == QualityTier.High ? 32 : 16);

                w.SetInt("terrainQualityOverrides", 255); // override every terrain setting below
                w.SetFloat("terrainPixelError", spec.TerrainPixelError);
                w.SetFloat("terrainBasemapDistance", spec.TerrainBasemapDistance);
                w.SetFloat("terrainDetailDensityScale", spec.TerrainDetailDensity);
                w.SetFloat("terrainDetailDistance", spec.TerrainDetailDistance);
                w.SetFloat("terrainTreeDistance", spec.TerrainTreeDistance);
                w.SetFloat("terrainBillboardStart", spec.TerrainBillboardStart);
                w.SetFloat("terrainFadeLength", spec.TerrainFadeLength);
                w.SetInt("terrainMaxTrees", spec.TerrainMaxMeshTrees);

                var excluded = lvl.FindPropertyRelative("excludedTargetPlatforms");
                if (excluded != null) excluded.arraySize = 0;
            }

            // Every platform starts on Medium; the runtime auto-pick moves integrated GPUs down to Low.
            var perPlatform = so.FindProperty("m_PerPlatformDefaultQuality");
            if (perPlatform != null && perPlatform.isArray)
                for (int i = 0; i < perPlatform.arraySize; i++)
                {
                    var second = perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second");
                    if (second != null) second.intValue = (int)QualityTier.Medium;
                }

            var current = so.FindProperty("m_CurrentQuality");
            if (current != null) current.intValue = (int)QualityTier.Low;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Writes properties by name and warns, rather than throws, when one is missing.</summary>
        readonly struct Writer
        {
            readonly SerializedObject _so;
            readonly SerializedProperty _root;
            readonly string _label;

            public Writer(SerializedObject so, string label) { _so = so; _root = null; _label = label; }
            public Writer(SerializedProperty root, string label) { _so = root.serializedObject; _root = root; _label = label; }

            SerializedProperty Find(string name)
            {
                var p = _root != null ? _root.FindPropertyRelative(name) : _so.FindProperty(name);
                if (p == null)
                    Debug.LogWarning($"[Frontier] {_label}: no serialized field '{name}' (renamed in this Unity/URP version?). Skipped.");
                return p;
            }

            public void SetInt(string n, int v) { var p = Find(n); if (p != null) p.intValue = v; }
            public void SetFloat(string n, float v) { var p = Find(n); if (p != null) p.floatValue = v; }
            public void SetBool(string n, bool v) { var p = Find(n); if (p != null) p.boolValue = v; }
            public void SetString(string n, string v) { var p = Find(n); if (p != null) p.stringValue = v; }
            public void SetVector2(string n, Vector2 v) { var p = Find(n); if (p != null) p.vector2Value = v; }
            public void SetVector3(string n, Vector3 v) { var p = Find(n); if (p != null) p.vector3Value = v; }
            public void SetObject(string n, UnityEngine.Object v) { var p = Find(n); if (p != null) p.objectReferenceValue = v; }
            public void Apply() => _so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
