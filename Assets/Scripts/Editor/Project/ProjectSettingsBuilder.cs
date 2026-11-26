using System.Collections.Generic;
using HL.Contracts;
using HL.EditorTools.Project;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HL.EditorTools
{
    /// <summary>
    /// Step 1 of <see cref="ProjectBuilder.BuildAll"/> (ARCHITECTURE section 4): TagManager layers and tags, linear colour
    /// space, Input System as the only active input handling, URP pipeline + renderer assets in Assets/Settings tuned for
    /// the performance budget (spec 6) and assigned in Graphics and every Quality level, quality settings, NavMesh agent
    /// settings, lighting settings asset and macOS player settings. Idempotent: assets are loaded-or-created in place.
    /// </summary>
    public static class ProjectSettingsBuilder
    {
        /// <summary>URP pipeline asset path.</summary>
        public const string PipelineAssetPath = "Assets/Settings/HL_URP.asset";
        /// <summary>URP renderer data path.</summary>
        public const string RendererAssetPath = "Assets/Settings/HL_URP_Renderer.asset";
        /// <summary>Scene lighting settings (realtime only, no baking).</summary>
        public const string LightingSettingsPath = "Assets/Settings/HL_Lighting.lighting";
        /// <summary>Product and company name (spec: "Hegyvidek Life").</summary>
        public const string ProductName = "Hegyvidek Life";
        /// <summary>macOS bundle identifier.</summary>
        public const string BundleId = "hu.hegyvidek.life";

        /// <summary>Shadow distance in metres (spec 6: at most 80).</summary>
        public const float ShadowDistance = 80f;
        /// <summary>Number of shadow cascades (ARCHITECTURE section 4).</summary>
        public const int ShadowCascades = 2;
        /// <summary>Index of the quality level used on the Mac.</summary>
        public const int DefaultQualityLevel = 0;

        private const string Ctx = "ProjectSettingsBuilder";
        private const string UrpPackageRoot = "Packages/com.unity.render-pipelines.universal";

        /// <summary>Runs every project-settings step. Throws only for unrecoverable problems (BuildAll catches and reports).</summary>
        public static void Build()
        {
            ModuleBuildRunner.EnsureFolder(GeneratedPaths.SettingsDir);
            WriteLayersAndTags();
            WritePlayerSettings();
            WriteActiveInputHandling();
            UniversalRenderPipelineAsset pipeline = CreateOrUpdatePipeline();
            AssignPipeline(pipeline);
            WriteQualitySettings(pipeline);
            WriteNavMeshAgent();
            CreateOrUpdateLightingSettings();
            AssetDatabase.SaveAssets();
            HLLog.Info("project settings written (layers, tags, linear, Input System, URP, quality, player, NavMesh agent)");
        }

        // ------------------------------------------------------------------ tags and layers

        /// <summary>Writes <see cref="Layers.Names"/> (user layers 6…) and <see cref="Tags.All"/> into the TagManager.</summary>
        public static void WriteLayersAndTags()
        {
            SerializedObject tagManager = SerializedSettings.OpenProjectSettings("ProjectSettings/TagManager.asset");
            if (tagManager == null) throw new System.InvalidOperationException("TagManager.asset cannot be opened");

            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null || !layers.isArray) throw new System.InvalidOperationException("TagManager has no 'layers' array");
            if (layers.arraySize < 32) layers.arraySize = 32;
            // Indices 0–5 are Unity's built-in layers (their names are fixed); our layers start at 6.
            for (int i = 6; i < Layers.Names.Length; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                string wanted = Layers.Names[i];
                if (layer.stringValue != wanted)
                {
                    if (!string.IsNullOrEmpty(layer.stringValue)) HLLog.Warn("layer " + i + " was '" + layer.stringValue + "', renamed to '" + wanted + "'");
                    layer.stringValue = wanted;
                }
            }

            SerializedProperty tags = tagManager.FindProperty("tags");
            if (tags == null || !tags.isArray) throw new System.InvalidOperationException("TagManager has no 'tags' array");
            var existing = new HashSet<string>();
            for (int i = 0; i < tags.arraySize; i++) existing.Add(tags.GetArrayElementAtIndex(i).stringValue);
            for (int i = 0; i < Tags.All.Length; i++)
            {
                if (existing.Contains(Tags.All[i])) continue;
                tags.arraySize++;
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = Tags.All[i];
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ player

        private static void WritePlayerSettings()
        {
            PlayerSettings.companyName = ProductName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            // FrameTimingManager (CPU/GPU frame times) for the built player's perf probe (PlayerSmokeCheck, spec 6 / AC2).
            PlayerSettings.enableFrameTimingStats = true;
            // CPU skinning: 14 residents x ~1k vertices is negligible, and GPU (batched) skinning is never dispatched in
            // batch-mode play mode, where the skinned residents then render as nothing in the PlayMode screenshots.
            PlayerSettings.gpuSkinning = false;
            PlayerSettings.meshDeformation = MeshDeformation.CPU;
            PlayerSettings.stripUnusedMeshComponents = false;
            PlayerSettings.macRetinaSupport = false; // spec 6 budget is 1440×900 points; Retina would quadruple the pixels
        }

        private static void WriteActiveInputHandling()
        {
            SerializedObject player = SerializedSettings.OpenProjectSettings("ProjectSettings/ProjectSettings.asset");
            if (player == null) return;
            SerializedProperty handler = SerializedSettings.Find(player, "activeInputHandler", Ctx);
            if (handler == null) return;
            if (handler.intValue != 1)
            {
                handler.intValue = 1; // 0 = old Input Manager, 1 = Input System package, 2 = both
                player.ApplyModifiedPropertiesWithoutUndo();
                HLLog.Info("active input handling set to the Input System package (takes effect after an editor restart)");
            }
        }

        // ------------------------------------------------------------------ URP

        private static UniversalRenderPipelineAsset CreateOrUpdatePipeline()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "HL_URP_Renderer";
                AssetDatabase.CreateAsset(renderer, RendererAssetPath);
            }
            if (renderer.postProcessData == null)
            {
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UrpPackageRoot + "/Runtime/Data/PostProcessData.asset");
                if (renderer.postProcessData == null) HLLog.Warn("URP PostProcessData.asset not found; post-processing stays off");
            }
            // Forward+ handles the many street-lamp point lights without the per-object light limit of Forward.
            renderer.renderingMode = RenderingMode.ForwardPlus;
            renderer.depthPrimingMode = DepthPrimingMode.Disabled;
            renderer.opaqueLayerMask = ~0;
            renderer.transparentLayerMask = ~0;
            EditorUtility.SetDirty(renderer);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "HL_URP";
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
            }

            var so = new SerializedObject(pipeline);
            SerializedProperty list = SerializedSettings.Find(so, "m_RendererDataList", Ctx);
            if (list != null)
            {
                if (list.arraySize < 1) list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            }
            SerializedSettings.SetInt(so, "m_DefaultRendererIndex", 0, Ctx);
            // Spec 6 performance budget (M1, 8 GB, 1440×900, ≥ 30 fps street / ≥ 45 fps home).
            SerializedSettings.SetBool(so, "m_RequireDepthTexture", false, Ctx);
            SerializedSettings.SetBool(so, "m_RequireOpaqueTexture", false, Ctx);
            SerializedSettings.SetBool(so, "m_SupportsHDR", true, Ctx);
            SerializedSettings.SetInt(so, "m_MSAA", (int)MsaaQuality._2x, Ctx);
            SerializedSettings.SetFloat(so, "m_RenderScale", 1f, Ctx);
            SerializedSettings.SetInt(so, "m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel, Ctx);
            SerializedSettings.SetBool(so, "m_MainLightShadowsSupported", true, Ctx);
            SerializedSettings.SetInt(so, "m_MainLightShadowmapResolution", (int)UnityEngine.Rendering.Universal.ShadowResolution._2048, Ctx);
            SerializedSettings.SetInt(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel, Ctx);
            SerializedSettings.SetInt(so, "m_AdditionalLightsPerObjectLimit", 4, Ctx);
            SerializedSettings.SetBool(so, "m_AdditionalLightShadowsSupported", false, Ctx);
            SerializedSettings.SetFloat(so, "m_ShadowDistance", ShadowDistance, Ctx);
            SerializedSettings.SetInt(so, "m_ShadowCascadeCount", ShadowCascades, Ctx);
            SerializedSettings.SetFloat(so, "m_Cascade2Split", 0.3f, Ctx);
            SerializedSettings.SetBool(so, "m_SoftShadowsSupported", true, Ctx);
            SerializedSettings.SetInt(so, "m_SoftShadowQuality", (int)SoftShadowQuality.Low, Ctx);
            SerializedSettings.SetBool(so, "m_UseSRPBatcher", true, Ctx);
            SerializedSettings.SetBool(so, "m_SupportsDynamicBatching", false, Ctx);
            SerializedSettings.SetBool(so, "m_ReflectionProbeBlending", false, Ctx);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        private static void AssignPipeline(UniversalRenderPipelineAsset pipeline)
        {
            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        private static void WriteQualitySettings(UniversalRenderPipelineAsset pipeline)
        {
            int current = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 1;
                QualitySettings.lodBias = 1f;
                QualitySettings.maximumLODLevel = 0;
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                QualitySettings.realtimeReflectionProbes = false;
                QualitySettings.softParticles = false;
                QualitySettings.shadowDistance = ShadowDistance;
                QualitySettings.shadowCascades = ShadowCascades;
                QualitySettings.skinWeights = SkinWeights.FourBones;
                QualitySettings.asyncUploadBufferSize = 32;
            }
            // One configuration for every level: the game ships a single tuned setup (spec 6), so whichever level a
            // platform defaults to renders the same way.
            QualitySettings.SetQualityLevel(current >= 0 && current < names.Length ? current : DefaultQualityLevel, false);

            // Write the pipeline reference into the asset as well, so it is on disk even if the API change stays in memory.
            SerializedObject quality = SerializedSettings.OpenProjectSettings("ProjectSettings/QualitySettings.asset");
            if (quality == null) return;
            SerializedProperty levels = SerializedSettings.Find(quality, "m_QualitySettings", Ctx);
            if (levels == null || !levels.isArray) return;
            for (int i = 0; i < levels.arraySize; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                SerializedProperty rp = level.FindPropertyRelative("customRenderPipeline");
                if (rp != null) rp.objectReferenceValue = pipeline;
                else HLLog.Warn(Ctx + ": quality level " + i + " has no customRenderPipeline field");
                SerializedSettings.SetRelativeFloat(level, "shadowDistance", ShadowDistance, Ctx);
                SerializedSettings.SetRelativeInt(level, "shadowCascades", ShadowCascades, Ctx);
                SerializedSettings.SetRelativeInt(level, "vSyncCount", 1, Ctx);
            }
            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ NavMesh and lighting

        private static void WriteNavMeshAgent()
        {
            SerializedObject nav = SerializedSettings.OpenProjectSettings("ProjectSettings/NavMeshAreas.asset");
            if (nav == null) return;
            SerializedProperty settings = SerializedSettings.Find(nav, "m_Settings", Ctx);
            if (settings == null || !settings.isArray || settings.arraySize == 0)
            {
                HLLog.Warn("NavMeshAreas has no agent settings; the Humanoid agent keeps Unity's defaults");
                return;
            }
            SerializedProperty humanoid = settings.GetArrayElementAtIndex(0);
            SerializedSettings.SetRelativeFloat(humanoid, "agentRadius", GameConstants.AgentRadius, Ctx);
            SerializedSettings.SetRelativeFloat(humanoid, "agentHeight", 1.8f, Ctx);
            SerializedSettings.SetRelativeFloat(humanoid, "agentClimb", 0.35f, Ctx);
            SerializedSettings.SetRelativeFloat(humanoid, "agentSlope", 30f, Ctx);
            nav.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Realtime-only lighting settings asset (no baked or realtime GI) used by the scene builder.</summary>
        public static LightingSettings CreateOrUpdateLightingSettings()
        {
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (lighting == null)
            {
                lighting = new LightingSettings { name = "HL_Lighting" };
                AssetDatabase.CreateAsset(lighting, LightingSettingsPath);
            }
            lighting.bakedGI = false;
            lighting.realtimeGI = false;
            EditorUtility.SetDirty(lighting);
            return lighting;
        }
    }
}
