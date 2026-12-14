using System.IO;
using Frontier.Game.Editor.Rendering;
using Frontier.Player.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Frontier.Game.Editor
{
    /// <summary>
    /// Builds the Phase 0 test scene from code: flat terrain, procedural sky, sun, a small obstacle
    /// course, the first-person player and the GameBootstrap. Everything it writes lives under
    /// Assets/Frontier/Game/Scenes, and re-running it rebuilds the lot, so nothing here needs hand edits.
    /// Kept deliberately light for laptops with integrated graphics: one light, no baking, tiny terrain data.
    /// </summary>
    [InitializeOnLoad]
    public static class TestSceneBuilder
    {
        public const string SceneDir = "Assets/Frontier/Game/Scenes";
        public const string ScenePath = SceneDir + "/Bootstrap.unity";
        const string GeneratedDir = SceneDir + "/Generated";
        const float TerrainSize = 256f;
        const string AutoBuildKey = "Frontier.TestSceneBuilder.AutoBuilt";

        // First time the project is opened without the scene, build and open it once so the
        // person can press Play straight away. Never runs in batch mode (CI).
        static TestSceneBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                // Scenes built before a URP asset existed have Standard-shader materials, which
                // render magenta once URP is active. Repair them in place (GUIDs kept).
                if (File.Exists(ScenePath))
                {
                    // Make sure URP is assigned first: QualityTierBuilder's own first-tick build may
                    // not have run yet (delayCall order between the two classes is not fixed).
                    if (GraphicsSettings.defaultRenderPipeline == null) QualityTierBuilder.Build();
                    RepairMaterials();
                    return;
                }
                if (SessionState.GetBool(AutoBuildKey, false)) return;
                SessionState.SetBool(AutoBuildKey, true);
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Build();
            };
        }

        [MenuItem("Frontier/Build Test Scene", priority = 0)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorUtility.DisplayDialog("Frontier test scene",
                "Built " + ScenePath + ".\n\nPress Play, click in the Game view, then use WASD, mouse, Shift, Ctrl or C, and Space. The ` key opens the debug console (try time.set 18:00).",
                "OK");
        }

        [MenuItem("Frontier/Open Test Scene", priority = 1)]
        public static void OpenFromMenu()
        {
            if (!File.Exists(ScenePath)) { BuildFromMenu(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        /// <summary>Builds and saves the scene. Batch mode: -executeMethod Frontier.Game.Editor.TestSceneBuilder.Build</summary>
        public static void Build()
        {
            EnsureFolder(GeneratedDir);

            // The materials below pick their shader from the active pipeline, so the URP asset must
            // exist first. On a fresh clone this builder and QualityTierBuilder both run on the first
            // editor tick in no fixed order; without this the scene could be built under the
            // Built-in pipeline (Standard shader) and turn magenta a moment later when URP is assigned.
            if (GraphicsSettings.defaultRenderPipeline == null)
                QualityTierBuilder.Build();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            bool urp = GraphicsSettings.currentRenderPipeline != null;
            if (!urp) Debug.LogWarning("[Frontier.Game] URP asset still missing after building quality tiers; using Standard shaders.");
            var mats = new Materials(urp);
            var sun = CreateSun();
            CreateSkyAndFog();
            CreateTerrain(urp);
            CreateCourse(mats);

            var player = PlayerPrefabBuilder.CreatePlayerInScene(new Vector3(0f, 0.05f, -6f));

            var controller = player.GetComponent<Frontier.Player.FirstPersonController>();
            var bootGo = new GameObject("GameBootstrap");
            var boot = bootGo.AddComponent<GameBootstrap>();
            var so = new SerializedObject(boot);
            so.FindProperty("player").objectReferenceValue = controller;
            so.FindProperty("sun").objectReferenceValue = sun;
            so.ApplyModifiedPropertiesWithoutUndo();

            var console = bootGo.AddComponent<DebugConsole>();
            var cso = new SerializedObject(console);
            var list = cso.FindProperty("disableWhileOpen");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = controller;
            cso.ApplyModifiedPropertiesWithoutUndo();
            bootGo.transform.SetAsFirstSibling();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettingsFirst(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Frontier.Game] Test scene built at " + ScenePath + (urp ? " (URP)" : " (Built-in pipeline: no URP asset assigned yet)"));
        }

        // ---------------------------------------------------------------- lighting

        static Light CreateSun()
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            return light;
        }

        static void CreateSkyAndFog()
        {
            var shader = Shader.Find("Skybox/Procedural");
            if (shader != null)
            {
                var sky = SaveAsset(new Material(shader), GeneratedDir + "/Sky.mat");
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 1.0f);
                sky.SetColor("_SkyTint", new Color(0.5f, 0.55f, 0.62f));
                sky.SetColor("_GroundColor", new Color(0.37f, 0.35f, 0.32f));
                sky.SetFloat("_Exposure", 1.25f);
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
            }

            // Three-colour ambient needs no lighting bake, which keeps iteration fast on a laptop.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.63f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.47f, 0.48f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.17f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.7f, 0.76f, 0.82f);
        }

        // ---------------------------------------------------------------- terrain

        static void CreateTerrain(bool urp)
        {
            var tex = SaveAsset(BuildGroundTexture(), GeneratedDir + "/Ground_Albedo.asset");

            var layer = SaveAsset(new TerrainLayer
            {
                diffuseTexture = tex,
                tileSize = new Vector2(3f, 3f),
            }, GeneratedDir + "/Ground.terrainlayer");

            var data = new TerrainData();
            data.heightmapResolution = 33;        // flat, so the smallest heightmap is enough
            data.alphamapResolution = 16;
            data.baseMapResolution = 16;
            data.size = new Vector3(TerrainSize, 20f, TerrainSize);
            data.terrainLayers = new[] { layer };
            var alpha = new float[data.alphamapHeight, data.alphamapWidth, 1];
            for (int y = 0; y < data.alphamapHeight; y++)
                for (int x = 0; x < data.alphamapWidth; x++)
                    alpha[y, x, 0] = 1f;
            data.SetAlphamaps(0, 0, alpha);
            data = SaveAsset(data, GeneratedDir + "/Terrain.asset");

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.position = new Vector3(-TerrainSize * 0.5f, 0f, -TerrainSize * 0.5f);
            go.isStatic = true;

            var terrain = go.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8f;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.drawTreesAndFoliage = false;

            if (urp)
            {
                var terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
                if (terrainShader != null)
                    terrain.materialTemplate = SaveAsset(new Material(terrainShader), GeneratedDir + "/Terrain.mat");
            }
        }

        static Texture2D BuildGroundTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var grass = new Color(0.36f, 0.42f, 0.22f);
            var dirt = new Color(0.45f, 0.38f, 0.27f);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Sample noise around circles so the texture tiles without seams.
                    float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(3f + Mathf.Cos(u) * 1.5f, 7f + Mathf.Sin(v) * 1.5f) * 0.5f
                            + Mathf.PerlinNoise(11f + Mathf.Sin(u) * 4f, 5f + Mathf.Cos(v) * 4f) * 0.5f;
                    float speck = Mathf.PerlinNoise(x * 0.37f, y * 0.41f);
                    Color c = Color.Lerp(grass, dirt, Mathf.SmoothStep(0.35f, 0.75f, n));
                    c *= 0.85f + speck * 0.3f;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        // ---------------------------------------------------------------- obstacle course

        sealed class Materials
        {
            public readonly Material Wood, Stone, Marker;

            public Materials(bool urp)
            {
                // Prefer URP/Lit whenever the package is present: the project always runs on URP, and a
                // pipeline that is still being assigned on first import must not leave Standard materials.
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Wood = Make(shader, "Wood", new Color(0.52f, 0.36f, 0.22f));
                Stone = Make(shader, "Stone", new Color(0.55f, 0.55f, 0.53f));
                Marker = Make(shader, "Marker", new Color(0.85f, 0.45f, 0.15f));
            }

            static Material Make(Shader shader, string name, Color color)
            {
                var m = new Material(shader);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
                return SaveAsset(m, GeneratedDir + "/" + name + ".mat");
            }
        }

        static void CreateCourse(Materials m)
        {
            var course = new GameObject("TestCourse").transform;

            // Steps: 0.3 m walks up on its own, 0.6 m and 1.0 m need a jump, 1.6 m is too high.
            float[] heights = { 0.3f, 0.6f, 1.0f, 1.6f };
            for (int i = 0; i < heights.Length; i++)
            {
                float h = heights[i];
                Box(course, $"Step_{h:0.0}m", new Vector3(-8f + i * 3f, h * 0.5f, 4f), new Vector3(2f, h, 2f), m.Wood);
            }

            // Ramps: 20° and 40° are walkable, 55° is steeper than the 45° slope limit.
            Ramp(course, "Ramp_20deg", new Vector3(6f, 0f, 4f), 20f, m.Stone);
            Ramp(course, "Ramp_40deg", new Vector3(10f, 0f, 4f), 40f, m.Stone);
            Ramp(course, "Ramp_55deg", new Vector3(14f, 0f, 4f), 55f, m.Stone);

            // Crouch tunnel: 1.3 m clearance blocks standing (1.8 m) but fits crouching (1.1 m).
            var tunnel = new GameObject("CrouchTunnel").transform;
            tunnel.SetParent(course, false);
            tunnel.localPosition = new Vector3(0f, 0f, 14f);
            Box(tunnel, "WallLeft", new Vector3(-1.1f, 0.9f, 0f), new Vector3(0.2f, 1.8f, 6f), m.Wood);
            Box(tunnel, "WallRight", new Vector3(1.1f, 0.9f, 0f), new Vector3(0.2f, 1.8f, 6f), m.Wood);
            Box(tunnel, "Roof", new Vector3(0f, 1.4f, 0f), new Vector3(2.4f, 0.2f, 6f), m.Wood);
            Box(tunnel, "Lintel", new Vector3(0f, 1.7f, -3.05f), new Vector3(2.4f, 0.4f, 0.1f), m.Marker);

            // Posts every 10 m along +Z, to judge speed and distance.
            for (int i = 1; i <= 8; i++)
                Box(course, $"Post_{i * 10}m", new Vector3(-4f, 1f, -6f + i * 10f), new Vector3(0.2f, 2f, 0.2f), m.Marker);

            // A ring of far stone pillars so the horizon isn't empty.
            var rng = new System.Random(1868);
            for (int i = 0; i < 10; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = 45f + (float)rng.NextDouble() * 60f;
                float h = 3f + (float)rng.NextDouble() * 8f;
                var p = new Vector3(Mathf.Cos(angle) * dist, h * 0.5f, Mathf.Sin(angle) * dist);
                Box(course, $"Pillar_{i}", p, new Vector3(2f, h, 2f), m.Stone);
            }
        }

        static void Ramp(Transform parent, string name, Vector3 baseFront, float degrees, Material mat)
        {
            const float length = 6f, width = 3f, thickness = 0.3f;
            float rad = degrees * Mathf.Deg2Rad;
            // A slab tilted about X so it rises toward +Z, its lower front edge resting on the ground.
            Vector3 centre = baseFront + new Vector3(0f,
                Mathf.Sin(rad) * length * 0.5f - Mathf.Cos(rad) * thickness * 0.5f + thickness * 0.5f,
                Mathf.Cos(rad) * length * 0.5f);
            var go = Box(parent, name, centre, new Vector3(width, thickness, length), mat);
            go.transform.localRotation = Quaternion.Euler(-degrees, 0f, 0f);
        }

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        // ---------------------------------------------------------------- repair

        /// <summary>
        /// Switches any generated material whose shader the active pipeline can't draw (Standard under
        /// URP, or a missing shader) to URP/Lit, keeping its colour and its asset GUID, so the scene
        /// references stay intact. Returns how many materials it changed.
        /// </summary>
        /// <summary>Kept for old instructions; the menu item is now Frontier &gt; Rendering &gt; Fix Pink Materials (MaterialDoctor).</summary>
        [MenuItem("Frontier/Rendering/Repair Pink Materials", priority = 20)]
        public static void RepairMaterialsFromMenu()
        {
            if (GraphicsSettings.defaultRenderPipeline == null)
                QualityTierBuilder.Build();
            RepairMaterials();
            MaterialDoctor.Run(verbose: true);
        }

        public static int RepairMaterials()
        {
            if (GraphicsSettings.currentRenderPipeline == null || !AssetDatabase.IsValidFolder(GeneratedDir)) return 0;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return 0;

            int fixedCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { GeneratedDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || !NeedsUrpShader(m.shader)) continue;

                Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.15f;
                m.shader = lit;
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smooth);
                EditorUtility.SetDirty(m);
                fixedCount++;
            }
            if (fixedCount > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[Frontier.Game] Switched {fixedCount} test scene material(s) to URP/Lit (they were made before URP was set up).");
            }
            return fixedCount;
        }

        static bool NeedsUrpShader(Shader shader)
        {
            if (shader == null || !shader.isSupported) return true;
            string n = shader.name;
            return n == "Standard" || n == "Standard (Specular setup)" || n == "Hidden/InternalErrorShader";
        }

        // ---------------------------------------------------------------- helpers

        static T SaveAsset<T>(T asset, string path) where T : Object
        {
            asset.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                existing.name = asset.name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(asset);
                return existing;
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddToBuildSettingsFirst(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
