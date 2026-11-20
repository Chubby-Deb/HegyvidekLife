using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.EditorTools.World;
using HL.Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HL.EditorTools
{
    /// <summary>
    /// M2 module builder (ARCHITECTURE section 7/M2), run by M9's ProjectBuilder through
    /// <c>ModuleBuildRunner.Run(BuilderNames.World)</c>. Idempotent: every output is loaded-or-created in place.
    /// Steps: model and texture import settings → URP Lit materials from materials.json, remapped onto the FBX files →
    /// Blender→Unity mapping from world_markers.fbx (importer scale corrected when the markers are not 100 m apart) →
    /// collision soups → world.json converted into WorldData.asset → collider meshes → WorldRoot.prefab.
    /// Never opens or saves scenes and never bakes the NavMesh (M9 does both).
    /// </summary>
    public static class WorldBuilder
    {
        private const string WorldJson = "world.json";
        private const string MaterialsJson = "materials.json";

        /// <summary>Builds everything M2 owns. Throws on a fatal problem (ModuleBuildRunner logs it).</summary>
        public static void Build()
        {
            var warnings = new List<string>();
            var timer = System.Diagnostics.Stopwatch.StartNew();

            Dictionary<string, object> materialsJson = ReadJson(MaterialsJson);
            Dictionary<string, object> worldJson = ReadJson(WorldJson);

            int textures = WorldMaterials.ConfigureTextures(materialsJson);
            int models = WorldImportSettings.ConfigureModels(1f);
            CoordinateMapping map = CoordinateMapping.FromMarkers(WorldImportSettings.PathOf("world_markers.fbx"));
            if (Mathf.Abs(map.Scale - 1f) > 0.01f)
            {
                float corrected = 1f / map.Scale;
                HLLog.Warn("WorldBuilder: markers are " + (100f * map.Scale).ToString("0.###") + " m apart; re-importing the world with globalScale " + corrected.ToString("0.#####"));
                models += WorldImportSettings.ConfigureModels(corrected);
                map = CoordinateMapping.FromMarkers(WorldImportSettings.PathOf("world_markers.fbx"));
                if (Mathf.Abs(map.Scale - 1f) > 0.01f)
                    throw new System.InvalidOperationException("world scale is still " + map.Scale + " after the importer correction");
            }
            HLLog.Info("WorldBuilder: mapping " + map);

            Dictionary<string, Material> materials = WorldMaterials.BuildAll(materialsJson);
            int remapped = WorldImportSettings.RemapMaterials(materials);
            Material sky = WorldMaterials.BuildSky();
            Material overlay = WorldMaterials.BuildOverlay();

            WorldSoups soups = WorldColliders.Extract(warnings);
            var converter = new WorldDataConverter(map, soups.WalkGrid, soups.PropsWood, soups.PropsLens);
            converter.Convert(worldJson);
            warnings.AddRange(converter.Warnings);

            WorldDataAsset data = SaveWorldData(converter.Contents);

            BuildingInfo house = data.SelectedHouse;
            int moved = WorldColliders.SplitSelected(soups, house != null ? house.Footprint : null);
            if (moved == 0) warnings.Add("no col_buildings triangles lie in the selected house footprint; its prism is missing");
            Dictionary<string, Mesh> colliderMeshes = WorldColliders.SaveMeshes(soups);
            AssetDatabase.SaveAssets();

            WorldPrefab.Build(new WorldPrefab.Inputs
            {
                Data = data,
                Extras = converter.Extras,
                ColliderMeshes = colliderMeshes,
                Materials = materials,
                Sky = sky,
                Overlay = overlay
            }, warnings);
            AssetDatabase.SaveAssets();

            foreach (string w in warnings) HLLog.Warn("WorldBuilder: " + w);
            HLLog.Info("WorldBuilder: " + textures + " textures and " + models + " models re-imported, " + materials.Count + " materials (" + remapped +
                       " models remapped), " + data.Stations.Count + " stations, " + data.SidewalkPoints.Count + " sidewalk points, " + data.Pois.Count +
                       " POIs, " + data.StreetObjects.Count + " street objects, " + data.Lamps.Count + " lamps, " + data.Buildings.Count + " buildings, " +
                       data.Trees.Count + " trees; walkable " + soups.Walkable.TriangleCount + " tris, ground " + soups.Ground.TriangleCount +
                       " tris, buildings " + soups.Buildings.TriangleCount + " tris, selected prism " + soups.SelectedPrism.TriangleCount + " tris; " +
                       (timer.ElapsedMilliseconds / 1000f).ToString("0.0") + " s");
        }

        private static Dictionary<string, object> ReadJson(string file)
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", GeneratedPaths.WorldSourceDir, file);
            if (!File.Exists(path)) throw new FileNotFoundException("world source file missing", path);
            var json = MiniJson.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
            if (json == null) throw new System.InvalidOperationException(file + " is not a JSON object");
            return json;
        }

        private static WorldDataAsset SaveWorldData(WorldDataContents contents)
        {
            WorldFolders.Ensure(GeneratedPaths.WorldDir);
            var asset = AssetDatabase.LoadAssetAtPath<WorldDataAsset>(GeneratedPaths.WorldData);
            bool create = asset == null;
            if (create) asset = ScriptableObject.CreateInstance<WorldDataAsset>();
            asset.name = "WorldData";
            asset.Populate(contents);
            if (create) AssetDatabase.CreateAsset(asset, GeneratedPaths.WorldData);
            else EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// Optional, for M9's SceneBuilder after it created Main.unity: writes the lighting environment of the ACTIVE scene
        /// (procedural sky, trilight ambient, linear fog 450–600 m, Sun from the world prefab instance, no baked or realtime
        /// GI). DayNightCycle sets the same values at runtime, so the game is correct without this call; it only makes the
        /// saved scene look right in the editor and avoids an accidental lightmap bake.
        /// </summary>
        public static void ApplySceneLighting()
        {
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterials.SkyPath);
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.87f);
            RenderSettings.fogStartDistance = 450f;
            RenderSettings.fogEndDistance = 600f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            foreach (WorldRoot root in Object.FindObjectsByType<WorldRoot>(FindObjectsInactive.Include))
            {
                Light sun = null;
                Transform t = root.transform.Find("Sun");
                if (t != null) sun = t.GetComponent<Light>();
                if (sun != null) { RenderSettings.sun = sun; break; }
            }
            Lightmapping.lightingSettings = GetOrCreateLightingSettings();
        }

        private static LightingSettings GetOrCreateLightingSettings()
        {
            const string path = GeneratedPaths.WorldDir + "/WorldLighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            bool create = settings == null;
            if (create) settings = new LightingSettings { name = "WorldLighting" };
            settings.bakedGI = false;
            settings.realtimeGI = false;
            if (create)
            {
                WorldFolders.Ensure(GeneratedPaths.WorldDir);
                AssetDatabase.CreateAsset(settings, path);
            }
            else EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
