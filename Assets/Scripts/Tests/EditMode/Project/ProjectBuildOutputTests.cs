using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HL.Contracts;
using HL.EditorTools;
using HL.Game.Boot;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HL.Tests.EditMode.Project
{
    /// <summary>
    /// Checks the output of <see cref="ProjectBuilder.BuildAll"/> without entering play mode (M9): project settings,
    /// generated prefabs, world materials with textures, the catalogue and Main.unity with its NavMesh.
    /// Run after BuildAll: <c>tools/unity.sh editmode -nographics -runTests -testPlatform EditMode …</c>.
    /// </summary>
    [TestFixture]
    [Category("Project")]
    public sealed class ProjectBuildOutputTests
    {
        private const string CataloguePath = GeneratedPaths.BuildDir + "/Catalogue.asset";
        private const string WorldMaterialsDir = GeneratedPaths.WorldDir + "/Materials";

        [Test]
        public void LayersAreWrittenAtTheirFixedIndices()
        {
            for (int i = 6; i < Layers.Names.Length; i++)
                Assert.AreEqual(Layers.Names[i], LayerMask.LayerToName(i), "layer " + i);
            Assert.AreEqual(Layers.Ground, LayerMask.NameToLayer("Ground"));
            Assert.AreEqual(Layers.Overlay, LayerMask.NameToLayer("Overlay"));
        }

        [Test]
        public void TagsAreWritten()
        {
            var tags = new List<string>(InternalEditorUtility.tags);
            for (int i = 0; i < Tags.All.Length; i++) CollectionAssert.Contains(tags, Tags.All[i], "tag " + Tags.All[i]);
        }

        [Test]
        public void ColourSpaceIsLinearAndInputSystemIsActive()
        {
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
            Assert.AreEqual(ProjectSettingsBuilder.ProductName, PlayerSettings.productName);
            Object[] objects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            Assert.IsNotEmpty(objects);
            SerializedProperty handler = new SerializedObject(objects[0]).FindProperty("activeInputHandler");
            Assert.IsNotNull(handler, "activeInputHandler not found");
            Assert.AreEqual(1, handler.intValue, "active input handling must be the Input System package");
        }

        [Test]
        public void UrpPipelineIsAssignedInGraphicsAndEveryQualityLevel()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ProjectSettingsBuilder.PipelineAssetPath);
            Assert.IsNotNull(pipeline, ProjectSettingsBuilder.PipelineAssetPath + " is missing");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ProjectSettingsBuilder.RendererAssetPath), "renderer data is missing");
            Assert.AreSame(pipeline, GraphicsSettings.defaultRenderPipeline, "Graphics settings use another pipeline");
            Assert.LessOrEqual(pipeline.shadowDistance, 80f, "spec 6: shadow distance ≤ 80 m");
            Assert.AreEqual(ProjectSettingsBuilder.ShadowCascades, pipeline.shadowCascadeCount);
            // WIN-1: level 0 is the school-PC preset with its own cheaper pipeline; every other level uses the full one
            var school = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ProjectSettingsBuilder.SchoolPipelineAssetPath);
            Assert.IsNotNull(school, ProjectSettingsBuilder.SchoolPipelineAssetPath + " is missing");
            Assert.AreSame(school, QualitySettings.GetRenderPipelineAssetAt(0), "quality level " + QualitySettings.names[0]);
            Assert.AreEqual(1, school.msaaSampleCount, "school preset: no MSAA");
            Assert.LessOrEqual(school.shadowDistance, pipeline.shadowDistance);
            for (int i = 1; i < QualitySettings.names.Length; i++)
                Assert.AreSame(pipeline, QualitySettings.GetRenderPipelineAssetAt(i), "quality level " + QualitySettings.names[i]);
        }

        [Test]
        public void NavMeshAgentMatchesTheArchitecture()
        {
            NavMeshBuildSettings agent = NavMesh.GetSettingsByID(0);
            Assert.AreEqual(GameConstants.AgentRadius, agent.agentRadius, 0.001f, "agent radius");
            Assert.AreEqual(1.8f, agent.agentHeight, 0.001f, "agent height");
            Assert.AreEqual(0.35f, agent.agentClimb, 0.001f, "step height");
            Assert.AreEqual(30f, agent.agentSlope, 0.001f, "max slope");
        }

        [Test]
        public void ModuleRootPrefabsExist()
        {
            string[] prefabs =
            {
                GeneratedPaths.WorldRootPrefab, GeneratedPaths.HomeRootPrefab, GeneratedPaths.BuildModeRootPrefab,
                GeneratedPaths.ResidentsRootPrefab, GeneratedPaths.SocialRootPrefab, GeneratedPaths.UIRootPrefab
            };
            for (int i = 0; i < prefabs.Length; i++)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]), prefabs[i] + " is missing");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ScriptableObject>(GeneratedPaths.WorldData), GeneratedPaths.WorldData + " is missing");
        }

        [Test]
        public void WorldMaterialsExistWithTextures()
        {
            string json = File.ReadAllText(Path.Combine(GeneratedPaths.WorldSourceDir, "materials.json"));
            MatchCollection entries = Regex.Matches(json, "\"([^\"]+)\"\\s*:\\s*\\{([^{}]*)\\}");
            Assert.Greater(entries.Count, 0, "materials.json has no entries");
            var missing = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                string name = entries[i].Groups[1].Value;
                string body = entries[i].Groups[2].Value;
                string path = WorldMaterialsDir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { missing.Add(path + " (missing)"); continue; }
                if (mat.shader == null || !mat.shader.name.StartsWith("Universal Render Pipeline")) missing.Add(path + " (not a URP shader)");
                bool hasColourMap = Regex.IsMatch(body, "\"color\"\\s*:\\s*\"[^\"]+\"");
                if (hasColourMap && (!mat.HasProperty("_BaseMap") || mat.GetTexture("_BaseMap") == null)) missing.Add(path + " (no _BaseMap texture)");
                bool alphaClip = Regex.IsMatch(body, "\"alphaClip\"\\s*:\\s*true");
                if (alphaClip && mat.HasProperty("_AlphaClip") && mat.GetFloat("_AlphaClip") < 0.5f) missing.Add(path + " (alpha clipping off)");
            }
            Assert.IsEmpty(missing, "world materials:\n" + string.Join("\n", missing.ToArray()));
        }

        [Test]
        public void CatalogueIsNotEmptyAndHasEveryRequiredItem()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CataloguePath);
            Assert.IsNotNull(asset, CataloguePath + " is missing");
            var catalogue = asset as ICatalogue;
            Assert.IsNotNull(catalogue, CataloguePath + " does not implement ICatalogue");
            Assert.Greater(catalogue.Items.Count, 0, "the catalogue is empty");
            for (int i = 0; i < CatalogIds.Required.Length; i++)
            {
                CatalogItem item = catalogue.Find(CatalogIds.Required[i]);
                Assert.IsNotNull(item, "required item " + CatalogIds.Required[i] + " is missing");
                Assert.IsNotNull(item.Prefab, "item " + item.Id + " has no prefab");
                Assert.Greater(item.Price, 0, "item " + item.Id + " has no price");
            }
            Assert.GreaterOrEqual(catalogue.WallFinishes.Count, 12, "spec 5.5: ≥ 12 wall finishes");
            Assert.GreaterOrEqual(catalogue.FloorFinishes.Count, 8, "spec 5.5: ≥ 8 floor finishes");
        }

        [Test]
        public void MainSceneIsInBuildSettings()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(GeneratedPaths.MainScene), GeneratedPaths.MainScene + " is missing");
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(1, scenes.Length, "build settings must contain exactly Main.unity");
            Assert.AreEqual(GeneratedPaths.MainScene, scenes[0].path);
            Assert.IsTrue(scenes[0].enabled);
        }

        [Test]
        public void MainSceneHasTheDocumentedHierarchyAndABakedNavMesh()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(GeneratedPaths.MainScene), GeneratedPaths.MainScene + " is missing");
            Scene scene = EditorSceneManager.OpenScene(GeneratedPaths.MainScene, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Assert.AreEqual(SceneNames.All.Length, roots.Length, "number of root objects");
                for (int i = 0; i < SceneNames.All.Length; i++) Assert.AreEqual(SceneNames.All[i], roots[i].name, "root " + i);

                GameObject boot = roots[0];
                Assert.IsNotNull(boot.GetComponent<GameBootstrap>(), "Boot has no GameBootstrap");
                Assert.IsNotNull(boot.GetComponent<SimulationRunner>(), "Boot has no SimulationRunner");
                Assert.IsNotNull(boot.GetComponent<GameFlow>(), "Boot has no GameFlow");
                Assert.IsNotNull(boot.GetComponent<SaveLoadService>(), "Boot has no SaveLoadService");
                Assert.IsNotNull(boot.GetComponent<HL.Game.Boot.SettingsService>(), "Boot has no SettingsService");
                Assert.IsNotNull(boot.GetComponent<HotkeyRouter>(), "Boot has no HotkeyRouter");

                for (int i = 1; i < roots.Length; i++)
                {
                    string name = roots[i].name;
                    if (name == SceneNames.CameraRig || name == SceneNames.NavMesh) continue;
                    Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(roots[i]), name + " is not a prefab instance (its builder failed?)");
                }
                GameObject rig = roots[System.Array.IndexOf(SceneNames.All, SceneNames.CameraRig)];
                Assert.IsNotNull(rig.GetComponent(GeneratedPaths.CameraInputRootType.Substring(GeneratedPaths.CameraInputRootType.LastIndexOf('.') + 1)),
                    "CameraRig has no CameraInputRoot");

                GameObject nav = roots[System.Array.IndexOf(SceneNames.All, SceneNames.NavMesh)];
                NavMeshSurface surface = nav.GetComponent<NavMeshSurface>();
                Assert.IsNotNull(surface, "NavMesh root has no NavMeshSurface");
                Assert.IsNotNull(surface.navMeshData, "the NavMesh is not baked");
                Assert.AreEqual(Layers.NavMeshMask, surface.layerMask.value, "NavMesh layer mask");
                Assert.AreEqual(NavMeshCollectGeometry.PhysicsColliders, surface.useGeometry);
                Assert.Greater(surface.navMeshData.sourceBounds.size.sqrMagnitude, 100f, "the baked NavMesh is tiny");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
