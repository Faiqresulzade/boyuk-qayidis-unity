// Project setup, run in CI (no Unity on the cloud session) and from the menu:
//   -executeMethod BQ.EditorTools.ProjectSetup.RunAllBatch      (setup + data import + map import, then exits)
// 1) Android Player Settings (Q4, Q27): com.faig.boyukqayidis, versionCode > 96, min API 25, target 36, IL2CPP ARMv7+ARM64,
//    Vulkan + GLES3, landscape, Linear, new Input System.
// 2) URP: 4 quality tiers (ARXITEKTURA §11.1) — Low / Medium / High / Ultra, each with its own URP asset + renderer.
// 3) Data import (tables -> GameTables) and map import (data/export/maps -> scenes), see DataImporter / MapImporter.
// 4) Boot scene + Build Settings.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BQ.EditorTools
{
    public static class ProjectSetup
    {
        public const string AppId = "com.faig.boyukqayidis";
        /// <summary>Old game: 96 (2.9.16). 97 is kept for the WebView migration-export update (T1.10, Q25).</summary>
        public const int FirstUnityVersionCode = 100;
        public const string SettingsDir = "Assets/_Game/Settings";
        public const string RenderingDir = "Assets/_Game/Settings/Rendering";
        public const string BootScene = "Assets/_Game/Scenes/Boot.unity";

        [MenuItem("Böyük Qayıdış/1. Layihəni qur (hamısı)")]
        public static void RunAll()
        {
            SetupPlayerSettings();
            SetupRenderPipelines();
            DataImporter.ImportAll();
            PolyHavenSetup.Run();
            LicensedSetup.Run();
            FxBuilder.RainPrefab();
            FxBuilder.ImpactPrefab();
            FxBuilder.CasingPrefab();
            FxBuilder.PlumePrefab();
            AssetDatabase.DeleteAsset(EnemySetup.ControllerPath); EnemySetup.Controller();   // before the player: his body uses it too
            PlayerSetup.BuildPrefab();
            MapImporter.ImportFromEnv();
            CreateBootScene();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[BQ] Layihə quruldu.");
        }

        public static void RunAllBatch()
        {
            try { RunAll(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ------------------------------------------------------------------ 1) Player Settings
        public static void SetupPlayerSettings()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.companyName = "Faig";
            PlayerSettings.productName = "Böyük Qayıdış";
            PlayerSettings.bundleVersion = "3.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            if (PlayerSettings.Android.bundleVersionCode < FirstUnityVersionCode) PlayerSettings.Android.bundleVersionCode = FirstUnityVersionCode;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            // new Input System only (1 = Input System, 2 = both)
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var aih = ps.FindProperty("activeInputHandler");
            if (aih != null) { aih.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // ------------------------------------------------------------------ 2) URP tiers (ARXITEKTURA §11.1, numbers confirmed in Faz 3)
        struct Tier
        {
            public string Name; public float RenderScale; public bool Shadows; public int Cascades; public float ShadowDist;
            public int ShadowRes; public bool Soft; public int Msaa; public bool Hdr; public bool Ssao; public bool Decals;
            public int AddLights; public float LodBias; public int MaxLod; public int TexLimit; public bool CrossFade;
        }

        static readonly Tier[] Tiers =
        {
            new Tier { Name = "Low",    RenderScale = 0.7f, Shadows = true, Cascades = 1, ShadowDist = 25,  ShadowRes = 1024, Soft = false, Msaa = 1, Hdr = false, Ssao = false, Decals = false, AddLights = 1, LodBias = 0.6f, MaxLod = 1, TexLimit = 2, CrossFade = false },
            new Tier { Name = "Medium", RenderScale = 0.8f, Shadows = true, Cascades = 2, ShadowDist = 50,  ShadowRes = 1024, Soft = false, Msaa = 1, Hdr = true,  Ssao = false, Decals = true,  AddLights = 2, LodBias = 1.0f, MaxLod = 0, TexLimit = 1, CrossFade = false },
            new Tier { Name = "High",   RenderScale = 0.9f, Shadows = true, Cascades = 3, ShadowDist = 80,  ShadowRes = 2048, Soft = true,  Msaa = 2, Hdr = true,  Ssao = true,  Decals = true,  AddLights = 4, LodBias = 1.5f, MaxLod = 0, TexLimit = 0, CrossFade = true },
            new Tier { Name = "Ultra",  RenderScale = 1.0f, Shadows = true, Cascades = 4, ShadowDist = 120, ShadowRes = 2048, Soft = true,  Msaa = 4, Hdr = true,  Ssao = true,  Decals = true,  AddLights = 8, LodBias = 2.0f, MaxLod = 0, TexLimit = 0, CrossFade = true },
        };

        public static void SetupRenderPipelines()
        {
            Directory.CreateDirectory(RenderingDir);
            var ppData = AssetDatabase.FindAssets("t:PostProcessData", new[] { "Packages/com.unity.render-pipelines.universal" })
                .Select(g => AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            if (ppData == null) Debug.LogWarning("[BQ] PostProcessData tapılmadı.");

            var assets = new UniversalRenderPipelineAsset[Tiers.Length];
            for (int i = 0; i < Tiers.Length; i++)
            {
                var t = Tiers[i];
                string rdPath = $"{RenderingDir}/URP_{t.Name}_Renderer.asset", aPath = $"{RenderingDir}/URP_{t.Name}.asset";
                AssetDatabase.DeleteAsset(rdPath); AssetDatabase.DeleteAsset(aPath);
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, rdPath);
                rd.postProcessData = ppData;
                rd.renderingMode = RenderingMode.ForwardPlus;
                if (t.Ssao) AddRendererFeature(rd, "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion", "SSAO");
                if (t.Decals) AddRendererFeature(rd, "UnityEngine.Rendering.Universal.DecalRendererFeature", "Decals");
                EditorUtility.SetDirty(rd);

                var a = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(a, aPath);
                a.renderScale = t.RenderScale;
                a.msaaSampleCount = t.Msaa;
                a.shadowDistance = t.ShadowDist;
                a.shadowCascadeCount = t.Cascades;
                a.maxAdditionalLightsCount = t.AddLights;
                a.supportsCameraDepthTexture = true;
                var so = new SerializedObject(a);
                Set(so, "m_SupportsHDR", t.Hdr);
                Set(so, "m_MainLightShadowsSupported", t.Shadows);
                Set(so, "m_MainLightShadowmapResolution", t.ShadowRes);
                Set(so, "m_SoftShadowsSupported", t.Soft);
                Set(so, "m_AdditionalLightsRenderingMode", 1);
                Set(so, "m_EnableLODCrossFade", t.CrossFade);
                Set(so, "m_UseSRPBatcher", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
                assets[i] = a;
            }
            AssetDatabase.SaveAssets();
            GraphicsSettings.defaultRenderPipeline = assets[2];

            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var arr = qs.FindProperty("m_QualitySettings");
            arr.arraySize = Tiers.Length;
            for (int i = 0; i < Tiers.Length; i++)
            {
                var t = Tiers[i]; var e = arr.GetArrayElementAtIndex(i);
                SetRel(e, "name", t.Name);
                SetRel(e, "customRenderPipeline", assets[i]);
                SetRel(e, "lodBias", t.LodBias);
                SetRel(e, "maximumLODLevel", t.MaxLod);
                SetRel(e, "globalTextureMipmapLimit", t.TexLimit);
                SetRel(e, "anisotropicTextures", i >= 2 ? 2 : 1);
                SetRel(e, "antiAliasing", 0);
                SetRel(e, "vSyncCount", 0);
                SetRel(e, "realtimeReflectionProbes", false);
                SetRel(e, "softParticles", i >= 2);
            }
            Set(qs, "m_CurrentQuality", 2);
            var per = qs.FindProperty("m_PerPlatformDefaultQuality");
            if (per != null) for (int i = 0; i < per.arraySize; i++) SetRel(per.GetArrayElementAtIndex(i), "second", 2);
            qs.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(2, true);
        }

        static ScriptableRendererFeature AddRendererFeature(ScriptableRendererData rd, string typeName, string name)
        {
            var type = typeof(UniversalRendererData).Assembly.GetType(typeName);
            if (type == null) { Debug.LogWarning("[BQ] Renderer feature tapılmadı: " + typeName); return null; }
            var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            f.name = name;
            AssetDatabase.AddObjectToAsset(f, rd);
            rd.rendererFeatures.Add(f);
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long localId))
            {
                var so = new SerializedObject(rd);
                var map = so.FindProperty("m_RendererFeatureMap");
                if (map != null)
                {
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            return f;
        }

        // ------------------------------------------------------------------ 4) Boot scene, build settings
        public static void CreateBootScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BootScene));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            cam.GetComponent<Camera>().backgroundColor = new Color(0.08f, 0.09f, 0.1f);
            var boot = new GameObject("Boot");
            // T6.9: the way into the game — the main menu and the brief (GameFlow) over the map catalog
            boot.AddComponent<BQ.Gameplay.GameFlow>().catalog = BuildCatalog();
            EditorSceneManager.SaveScene(scene, BootScene);
        }

        public const string CatalogPath = "Assets/_Game/Data/MapCatalog.asset";

        /// <summary>The maps whose scenes exist, in the old menu order (MapInfo.order).</summary>
        public static BQ.Data.MapCatalog BuildCatalog()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var cat = AssetDatabase.LoadAssetAtPath<BQ.Data.MapCatalog>(CatalogPath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<BQ.Data.MapCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            var all = AssetDatabase.FindAssets("t:MapInfo").Select(g => AssetDatabase.LoadAssetAtPath<BQ.Data.MapInfo>(AssetDatabase.GUIDToAssetPath(g))).Where(m => m != null).ToList();
            foreach (var m in all)
            {
                string sp = $"{MapImporter.MapsDir}/{m.id}/{m.id}.unity";
                if (File.Exists(sp) && m.scenePath != sp) { m.scenePath = sp; EditorUtility.SetDirty(m); }   // the scene the importer built
            }
            cat.tables = AssetDatabase.LoadAssetAtPath<BQ.Data.GameTables>(DataImporter.TablesAsset);
            cat.maps = all.Where(m => !string.IsNullOrEmpty(m.scenePath) && File.Exists(m.scenePath)).OrderBy(m => m.order).ToList();
            EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] xəritə kataloqu: {string.Join(", ", cat.maps.Select(m => m.id))}");
            return cat;
        }

        public static void UpdateBuildSettings()
        {
            var scenes = new[] { BootScene }
                .Concat(AssetDatabase.FindAssets("t:Scene", new[] { MapImporter.MapsDir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
                .Where(File.Exists).Distinct()
                .Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            EditorBuildSettings.scenes = scenes;
        }

        // ------------------------------------------------------------------ helpers
        internal static void Set(SerializedObject so, string prop, object v)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning($"[BQ] '{prop}' tapılmadı ({so.targetObject.GetType().Name})."); return; }
            Assign(p, v);
        }

        internal static void SetRel(SerializedProperty parent, string prop, object v)
        {
            var p = parent.FindPropertyRelative(prop);
            if (p == null) { Debug.LogWarning($"[BQ] '{prop}' tapılmadı (QualitySettings)."); return; }
            Assign(p, v);
        }

        static void Assign(SerializedProperty p, object v)
        {
            switch (v)
            {
                case bool b: p.boolValue = b; break;
                // enums: intValue sets the enum's VALUE; enumValueIndex would be the declaration index
                // (URP LightRenderingMode is declared Disabled=0, PerVertex=2, PerPixel=1 -> index 1 is PerVertex)
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
            }
        }
    }
}
