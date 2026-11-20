using System;
using System.Collections.Generic;
using HL.Contracts;
using HL.EditorTools.Project;
using HL.Game.Boot;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HL.EditorTools
{
    /// <summary>
    /// Step 4 of <see cref="ProjectBuilder.BuildAll"/> (ARCHITECTURE sections 3 and 4): a new empty scene with the roots of
    /// <see cref="SceneNames.All"/> in order (Boot components, module root prefab instances, the camera rig component, the
    /// NavMesh surface), the NavMesh bake and the scene saved as <see cref="GeneratedPaths.MainScene"/>. It is the only
    /// builder that opens or saves scenes. Idempotent: the scene and the NavMesh data asset are overwritten in place.
    /// </summary>
    public static class SceneBuilder
    {
        /// <summary>Folder next to the scene that holds its generated data.</summary>
        public const string SceneDataDir = "Assets/Scenes/Main";
        /// <summary>Baked NavMesh of street and flat.</summary>
        public const string NavMeshDataPath = "Assets/Scenes/Main/NavMesh.asset";
        /// <summary>Voxel size of the bake in metres (agent radius 0.25 → 2.5 voxels per radius; doors ≥ 0.9 m stay open).</summary>
        public const float NavMeshVoxelSize = 0.1f;

        /// <summary>Problems found while building the scene (missing prefabs, failed bake). Empty after a clean build.</summary>
        public static readonly List<string> Problems = new List<string>();

        /// <summary>Builds and saves Main.unity. Returns true when every root and the NavMesh were created.</summary>
        public static bool Build()
        {
            Problems.Clear();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("cannot build the scene in play mode");
            ModuleBuildRunner.EnsureFolder("Assets/Scenes");
            ModuleBuildRunner.EnsureFolder(SceneDataDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateBoot();
            InstantiateRoot(SceneNames.World, GeneratedPaths.WorldRootPrefab);
            InstantiateRoot(SceneNames.Home, GeneratedPaths.HomeRootPrefab);
            InstantiateRoot(SceneNames.BuildMode, GeneratedPaths.BuildModeRootPrefab);
            InstantiateRoot(SceneNames.Residents, GeneratedPaths.ResidentsRootPrefab);
            InstantiateRoot(SceneNames.Social, GeneratedPaths.SocialRootPrefab);
            CreateCameraRig();
            InstantiateRoot(SceneNames.UI, GeneratedPaths.UIRootPrefab);
            NavMeshSurface surface = CreateNavMeshSurface();

            // docs/requests/M2.md 1: sky, ambient, fog and sun of the saved scene (M9's lighting settings below stay authoritative).
            try { WorldBuilder.ApplySceneLighting(); }
            catch (Exception ex) { HLLog.Warn("WorldBuilder.ApplySceneLighting failed: " + ex.Message); }
            LightingSettings lighting = ProjectSettingsBuilder.CreateOrUpdateLightingSettings();
            Lightmapping.lightingSettings = lighting;

            OrderRoots(scene);
            BakeNavMesh(surface);
            VerifySceneRules(scene);

            if (!EditorSceneManager.SaveScene(scene, GeneratedPaths.MainScene))
            {
                Problems.Add("saving " + GeneratedPaths.MainScene + " failed");
                HLLog.Error("saving " + GeneratedPaths.MainScene + " failed");
                return false;
            }
            AddToBuildSettings();
            HLLog.Info("scene " + GeneratedPaths.MainScene + " saved (" + scene.rootCount + " roots, " + Problems.Count + " problems)");
            return Problems.Count == 0;
        }

        private static void CreateBoot()
        {
            var boot = new GameObject(SceneNames.Boot);
            boot.AddComponent<GameBootstrap>();
            boot.AddComponent<SimulationRunner>();
            boot.AddComponent<GameFlow>();
            boot.AddComponent<SaveLoadService>();
            boot.AddComponent<HL.Game.Boot.SettingsService>();
            boot.AddComponent<HotkeyRouter>();
        }

        private static void InstantiateRoot(string rootName, string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Report(rootName + ": prefab " + prefabPath + " is missing (its module builder failed or has not run); an empty placeholder was added");
                new GameObject(rootName);
                return;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                Report(rootName + ": instantiating " + prefabPath + " failed; an empty placeholder was added");
                new GameObject(rootName);
                return;
            }
            instance.name = rootName;
            instance.transform.SetParent(null, false);
            if (!instance.activeSelf)
            {
                HLLog.Warn(rootName + ": prefab root was inactive; activated in the scene");
                instance.SetActive(true);
            }
        }

        private static void CreateCameraRig()
        {
            var rig = new GameObject(SceneNames.CameraRig);
            if (ModuleBuildRunner.AddGameComponent(rig, GeneratedPaths.CameraInputRootType) == null)
                Report(SceneNames.CameraRig + ": component " + GeneratedPaths.CameraInputRootType + " is missing (M5 code not compiled?)");
        }

        private static NavMeshSurface CreateNavMeshSurface()
        {
            var go = new GameObject(SceneNames.NavMesh);
            var surface = go.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0; // Humanoid, configured by ProjectSettingsBuilder
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = Layers.NavMeshMask;
            surface.defaultArea = 0; // Walkable; modifiers mark buildings and walls Not Walkable
            surface.overrideVoxelSize = true;
            surface.voxelSize = NavMeshVoxelSize;
            surface.buildHeightMesh = true;
            return surface;
        }

        private static void OrderRoots(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < SceneNames.All.Length; i++)
            {
                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r].name == SceneNames.All[i]) { roots[r].transform.SetSiblingIndex(i); break; }
                }
            }
        }

        private static void BakeNavMesh(NavMeshSurface surface)
        {
            Physics.SyncTransforms();
            try
            {
                surface.BuildNavMesh();
            }
            catch (Exception e)
            {
                HLLog.Exception("NavMesh bake failed", e);
                Problems.Add("NavMesh bake failed: " + e.Message);
                return;
            }
            NavMeshData baked = surface.navMeshData;
            if (baked == null)
            {
                Report("NavMesh bake produced no data (no walkable colliders on layers Walkable/HomeFloor?)");
                return;
            }

            int bakedTriangles = CountTriangles();
            NavMeshData stored = SaveNavMeshData(baked, true);
            if (stored != baked)
            {
                surface.RemoveData();
                surface.navMeshData = stored;
                surface.AddData();
                if (CountTriangles() == 0 && bakedTriangles > 0)
                {
                    // The in-place copy did not carry the tiles: store the fresh bake as a new asset instead.
                    HLLog.Warn("updating the NavMesh asset in place lost its data; recreating it");
                    surface.RemoveData();
                    stored = SaveNavMeshData(baked, false);
                    surface.navMeshData = stored;
                    surface.AddData();
                }
            }
            EditorUtility.SetDirty(surface);

            int triangles = CountTriangles();
            if (triangles == 0) Report("the baked NavMesh is empty");
            else HLLog.Info("NavMesh baked: " + triangles + " triangles, bounds " + baked.sourceBounds.size);
        }

        private static int CountTriangles()
        {
            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            return triangulation.indices != null ? triangulation.indices.Length / 3 : 0;
        }

        /// <summary>Stores the bake in the data asset; with <paramref name="inPlace"/> it keeps the existing asset's GUID.</summary>
        private static NavMeshData SaveNavMeshData(NavMeshData baked, bool inPlace)
        {
            var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshDataPath);
            if (existing != null && existing != baked)
            {
                if (inPlace)
                {
                    try
                    {
                        EditorUtility.CopySerialized(baked, existing);
                        existing.name = "NavMesh";
                        EditorUtility.SetDirty(existing);
                        AssetDatabase.SaveAssetIfDirty(existing);
                        return existing;
                    }
                    catch (Exception e)
                    {
                        HLLog.Warn("could not update the NavMesh asset in place (" + e.Message + "); recreating it");
                    }
                }
                AssetDatabase.DeleteAsset(NavMeshDataPath);
            }
            baked.name = "NavMesh";
            AssetDatabase.CreateAsset(baked, NavMeshDataPath);
            return baked;
        }

        private static void VerifySceneRules(Scene scene)
        {
            // ARCHITECTURE section 3: cameras, the EventSystem and the AudioListener are created at runtime by M5/M8;
            // the only light in the saved scene is M2's Sun inside the World prefab.
            int cameras = 0, listeners = 0, directional = 0, eventSystems = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                cameras += roots[i].GetComponentsInChildren<Camera>(true).Length;
                listeners += roots[i].GetComponentsInChildren<AudioListener>(true).Length;
                eventSystems += roots[i].GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true).Length;
                Light[] lights = roots[i].GetComponentsInChildren<Light>(true);
                for (int l = 0; l < lights.Length; l++) if (lights[l].type == LightType.Directional) directional++;
            }
            if (cameras > 1) HLLog.Warn("Main.unity contains " + cameras + " cameras in its prefabs; expected at most one (M5 creates it at runtime)");
            if (listeners > 1) HLLog.Warn("Main.unity contains " + listeners + " AudioListeners; expected at most one");
            if (eventSystems > 1) HLLog.Warn("Main.unity contains " + eventSystems + " EventSystems; expected at most one");
            if (directional > 1) HLLog.Warn("Main.unity contains " + directional + " directional lights; expected one (M2's Sun)");
            if (directional == 0) HLLog.Warn("Main.unity has no directional light in its prefabs (M2 may create the Sun at runtime)");
        }

        /// <summary>Makes Main.unity the only scene of the player build.</summary>
        public static void AddToBuildSettings()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GeneratedPaths.MainScene, true) };
        }

        private static void Report(string problem)
        {
            Problems.Add(problem);
            HLLog.Error("SceneBuilder: " + problem);
        }
    }
}
