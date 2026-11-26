using System;
using System.Collections.Generic;
using System.Globalization;
using HL.Contracts;
using HL.Game.Home;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HL.EditorTools
{
    /// <summary>
    /// M6 builder (idempotent). Reads <see cref="GeneratedPaths.WorldData"/> (M2), generates the flat in the selected
    /// house and writes, under Assets/Generated/Home/:
    ///   HomeLayout.asset   – <see cref="HomeLayoutAsset"/> + the generated floor and wall meshes as sub-assets,
    ///   Materials/*.mat    – default wall, floor, exterior and wall-cap materials (URP Lit),
    ///   HomeRoot.prefab    – floors (HomeFloor), walls with door openings (HomeWall, NavMeshModifier not-walkable),
    ///                        entrance ramp (Walkable) + NavMeshLink, furniture parent, HomeRoot + HomeViewSwitch.
    /// Run through M9's ProjectBuilder (ModuleBuildRunner.Run("HomeBuilder")) after WorldBuilder and BuildModeBuilder.
    /// </summary>
    public static class HomeBuilder
    {
        /// <summary>Layout asset path.</summary>
        public const string LayoutPath = GeneratedPaths.HomeDir + "/HomeLayout.asset";
        /// <summary>Folder of the default materials.</summary>
        public const string MaterialsDir = GeneratedPaths.HomeDir + "/Materials";

        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string InteriorTextures = GeneratedPaths.ThirdPartyDir + "/ambientCG_Interior/";
        private const string PlinthTexture = "Assets/World/Textures/Concrete034_Color.jpg";
        private const int NotWalkableArea = 1;

        /// <summary>Generates every M6 asset. Throws (logged by ModuleBuildRunner) when the world data is missing.</summary>
        public static void Build()
        {
            var world = AssetDatabase.LoadAssetAtPath<ScriptableObject>(GeneratedPaths.WorldData) as IWorldData;
            if (world == null) throw new InvalidOperationException(HLLog.Prefix + "HomeBuilder needs " + GeneratedPaths.WorldData + " (run WorldBuilder first)");
            BuildingInfo house = world.SelectedHouse;
            if (house == null) throw new InvalidOperationException(HLLog.Prefix + "world data has no selected house");

            string error;
            HomeLayoutData data = HomeLayoutGenerator.Generate(house, FindDoorPavement(world, house), out error);
            if (data == null) throw new InvalidOperationException(HLLog.Prefix + "flat generation failed: " + error);

            EnsureFolder(GeneratedPaths.HomeDir);
            EnsureFolder(MaterialsDir);

            HomeLayoutAsset asset = AssetDatabase.LoadAssetAtPath<HomeLayoutAsset>(LayoutPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HomeLayoutAsset>();
                asset.name = "HomeLayout";
                AssetDatabase.CreateAsset(asset, LayoutPath);
            }
            asset.Data = data;
            EditorUtility.SetDirty(asset);

            Material wallMat = LoadOrCreateMaterial("HomeWallDefault", new Color(0.95f, 0.93f, 0.89f), InteriorTextures + "PaintedPlaster017/PaintedPlaster017_1K-JPG_Color.jpg", 2f, 0.15f);
            Material floorMat = LoadOrCreateMaterial("HomeFloorDefault", Color.white, InteriorTextures + "WoodFloor051/WoodFloor051_1K-JPG_Color.jpg", 1.8f, 0.35f);
            Material exteriorMat = LoadOrCreateMaterial("HomeExterior", new Color(0.88f, 0.62f, 0.52f), InteriorTextures + "Plaster001/Plaster001_1K-JPG_Color.jpg", 2f, 0.1f);
            Material capMat = LoadOrCreateMaterial("HomeWallCap", new Color(0.18f, 0.17f, 0.16f), null, 1f, 0.05f);
            Material plinthMat = LoadOrCreateMaterial("HomePlinth", new Color(0.78f, 0.77f, 0.74f), PlinthTexture, 3f, 0.1f);

            var meshes = new MeshStore(asset);
            GameObject root = BuildHierarchy(data, asset, meshes, wallMat, floorMat, exteriorMat, capMat);
            BuildPlinth(root, data, house, meshes, plinthMat);
            meshes.RemoveUnused();
            try
            {
                bool ok;
                PrefabUtility.SaveAsPrefabAsset(root, GeneratedPaths.HomeRootPrefab, out ok);
                if (!ok) throw new InvalidOperationException(HLLog.Prefix + "saving " + GeneratedPaths.HomeRootPrefab + " failed");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();

            float area = data.Size.x * data.Size.y;
            HLLog.Info(string.Format(CultureInfo.InvariantCulture,
                "HomeBuilder: flat {0:0.00} x {1:0.00} m ({2:0.0} m2) in {3}, {4} rooms, {5} walls, {6} doors, floor {7:0.00} m above the entrance pavement",
                data.Size.x, data.Size.y, area, data.Address, data.Rooms.Count, data.Walls.Count, data.Doors.Count, data.FloorY - data.EntryOutside.y));
        }

        // ------------------------------------------------------------------ hierarchy

        private static GameObject BuildHierarchy(HomeLayoutData data, HomeLayoutAsset asset, MeshStore meshes,
                                                 Material wallMat, Material floorMat, Material exteriorMat, Material capMat)
        {
            var root = new GameObject("HomeRoot");
            root.transform.SetPositionAndRotation(data.Origin, data.Rotation);
            var home = root.AddComponent<HomeRoot>();
            var viewSwitch = root.AddComponent<HomeViewSwitch>();
            viewSwitch.Configure(home);

            // floors: one renderer per room (finish slot), one collider for the whole flat
            GameObject floors = Child(root, "Floors", Layers.HomeFloor);
            var floorCollider = floors.AddComponent<BoxCollider>();
            float t = data.ExteriorThickness;
            floorCollider.center = new Vector3(data.Size.x * 0.5f, -0.1f, data.Size.y * 0.5f);
            floorCollider.size = new Vector3(data.Size.x + 2f * t, 0.2f, data.Size.y + 2f * t);
            var floorRenderers = new MeshRenderer[data.Rooms.Count];
            for (int i = 0; i < data.Rooms.Count; i++)
            {
                RoomInfo room = data.Rooms[i];
                GameObject go = Child(floors, "Floor_" + room.Kind, Layers.HomeFloor);
                Mesh mesh = meshes.Get("Floor_" + room.Kind);
                HomeMeshBuilder.BuildFloor(mesh, HomeMeshBuilder.FloorRenderRect(data, room));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = floorMat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                floorRenderers[i] = renderer;
            }

            // walls: not walkable for the NavMesh bake, full + stub renderers, full-height colliders
            GameObject wallsRoot = Child(root, "Walls", Layers.HomeWall);
            var modifier = wallsRoot.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NotWalkableArea;
            modifier.applyToChildren = true;
            var segments = new WallSegment[data.Walls.Count];
            var boxes = new List<HomeMeshBuilder.WallBox>(8);
            for (int i = 0; i < data.Walls.Count; i++)
            {
                WallInfo wall = data.Walls[i];
                bool exterior = i < data.WallBuilds.Count && data.WallBuilds[i].Exterior;
                GameObject go = Child(wallsRoot, "Wall_" + i.ToString("00", CultureInfo.InvariantCulture), Layers.HomeWall);
                Vector3 pos;
                Quaternion rot;
                HomeMeshBuilder.WallPose(wall, out pos, out rot);
                go.transform.localPosition = pos;
                go.transform.localRotation = rot;
                var wallMaterials = new[] { wall.RoomA < 0 ? exteriorMat : wallMat, wall.RoomB < 0 ? exteriorMat : wallMat, capMat };

                Mesh full = meshes.Get("Wall_" + i + "_full");
                HomeMeshBuilder.BuildWall(full, data, i, data.WallHeight, boxes);
                go.AddComponent<MeshFilter>().sharedMesh = full;
                var fullRenderer = go.AddComponent<MeshRenderer>();
                fullRenderer.sharedMaterials = wallMaterials;
                HomeMeshBuilder.GetWallBoxes(data, i, data.WallHeight, boxes);
                for (int b = 0; b < boxes.Count; b++)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = boxes[b].Center;
                    box.size = boxes[b].Size;
                }

                GameObject stubGo = Child(go, "Stub", Layers.HomeWall);
                Mesh stub = meshes.Get("Wall_" + i + "_stub");
                HomeMeshBuilder.BuildWall(stub, data, i, data.StubHeight, boxes);
                stubGo.AddComponent<MeshFilter>().sharedMesh = stub;
                var stubRenderer = stubGo.AddComponent<MeshRenderer>();
                stubRenderer.sharedMaterials = wallMaterials;
                stubRenderer.enabled = false;

                var segment = go.AddComponent<WallSegment>();
                segment.Configure(home, wall, exterior, fullRenderer, stubRenderer);
                segments[i] = segment;
            }

            // entrance: walkable ramp from the pavement up to the floor, plus a NavMeshLink across the steps
            GameObject entrance = Child(root, "Entrance", Layers.Walkable);
            GameObject ramp = Child(entrance, "Ramp", Layers.Walkable);
            Vector3 top = data.RampTopLocal, bottom = data.RampBottomLocal;
            Vector3 along = top - bottom;
            float length = along.magnitude;
            Quaternion rampRot = length > 1e-3f ? Quaternion.LookRotation(along / length, Vector3.up) : Quaternion.identity;
            ramp.transform.localRotation = rampRot;
            ramp.transform.localPosition = (top + bottom) * 0.5f - rampRot * Vector3.up * 0.05f;
            var rampCollider = ramp.AddComponent<BoxCollider>();
            rampCollider.size = new Vector3(data.RampWidth, 0.1f, Mathf.Max(0.2f, length));
            var link = entrance.AddComponent<NavMeshLink>();
            link.agentTypeID = 0;
            link.startPoint = data.WorldToLocal(data.EntryOutside);
            link.endPoint = data.WorldToLocal(data.EntryInside);
            link.width = 1f;
            link.bidirectional = true;
            link.area = 0;
            link.autoUpdate = false;

            GameObject furniture = Child(root, "Furniture", Layers.Furniture);
            home.Configure(asset, floorRenderers, segments, furniture.transform, link, wallMat, floorMat, exteriorMat, capMat);
            return root;
        }

        /// <summary>
        /// Paving slab over the whole house footprint, just below the flat floor (and above the ground), shown in home view
        /// while the shell is hidden. Renderer only: no collider, so the NavMesh bake (physics colliders) ignores it.
        /// </summary>
        private static void BuildPlinth(GameObject root, HomeLayoutData data, BuildingInfo house, MeshStore meshes, Material mat)
        {
            if (house.Footprint == null || house.Footprint.Length < 3) return;
            var poly = new List<Vector2>(house.Footprint.Length);
            for (int i = 0; i < house.Footprint.Length; i++)
            {
                Vector3 local = data.WorldToLocal(house.Footprint[i]);
                poly.Add(new Vector2(local.x, local.z));
            }
            float houseFloor = Mathf.Min(house.FloorY - data.FloorY, 0f) - 0.03f;
            float ground = house.GroundY - data.FloorY + 0.01f;
            float y = Mathf.Min(Mathf.Max(houseFloor, ground), -0.01f);
            GameObject go = Child(root, "Plinth", Layers.Default);
            Mesh mesh = meshes.Get("Plinth");
            HomeMeshBuilder.BuildPlinth(mesh, poly, y);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            root.GetComponent<HomeRoot>().ConfigurePlinth(renderer);
        }

        private static GameObject Child(GameObject parent, string name, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        /// <summary>
        /// Same behaviour as ModuleBuildRunner.EnsureFolder; kept local so the M6 editor folder type-checks on its own.
        /// </summary>
        private static void EnsureFolder(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath) || AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        // ------------------------------------------------------------------ world lookups

        private static Vector3? FindDoorPavement(IWorldData world, BuildingInfo house)
        {
            int index = -1;
            IReadOnlyList<BuildingInfo> buildings = world.Buildings;
            for (int i = 0; buildings != null && i < buildings.Count; i++)
            {
                if (ReferenceEquals(buildings[i], house) || (buildings[i] != null && buildings[i].OsmId == house.OsmId)) { index = i; break; }
            }
            if (index < 0) return null;
            var doors = new List<PoiInfo>();
            world.GetPois(PoiKind.BuildingDoor, doors);
            for (int i = 0; i < doors.Count; i++) if (doors[i] != null && doors[i].BuildingIndex == index) return doors[i].Position;
            HLLog.Warn("HomeBuilder: no BuildingDoor POI for the selected house; the entrance point is derived from the door normal");
            return null;
        }

        // ------------------------------------------------------------------ materials

        private static Material LoadOrCreateMaterial(string name, Color color, string texturePath, float tileMetres, float smoothness)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find(LitShader);
            if (shader == null) throw new InvalidOperationException(HLLog.Prefix + "shader '" + LitShader + "' not found (URP missing?)");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            Texture2D texture = string.IsNullOrEmpty(texturePath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!string.IsNullOrEmpty(texturePath) && texture == null) HLLog.Warn("HomeBuilder: texture " + texturePath + " not found; " + name + " uses its colour only");
            mat.SetTexture("_BaseMap", texture);
            float scale = 1f / Mathf.Max(0.1f, tileMetres);   // mesh UVs are metres
            mat.SetTextureScale("_BaseMap", new Vector2(scale, scale));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ mesh sub-assets (updated in place, so references stay stable)

        private sealed class MeshStore
        {
            private readonly HomeLayoutAsset owner;
            private readonly Dictionary<string, Mesh> existing = new Dictionary<string, Mesh>();
            private readonly HashSet<string> used = new HashSet<string>();

            public MeshStore(HomeLayoutAsset asset)
            {
                owner = asset;
                Object[] all = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset));
                for (int i = 0; i < all.Length; i++)
                {
                    var mesh = all[i] as Mesh;
                    if (mesh != null && !existing.ContainsKey(mesh.name)) existing[mesh.name] = mesh;
                }
            }

            public Mesh Get(string name)
            {
                used.Add(name);
                Mesh mesh;
                if (existing.TryGetValue(name, out mesh) && mesh != null) return mesh;
                mesh = new Mesh { name = name };
                AssetDatabase.AddObjectToAsset(mesh, owner);
                existing[name] = mesh;
                return mesh;
            }

            public void RemoveUnused()
            {
                foreach (var pair in existing)
                {
                    if (used.Contains(pair.Key) || pair.Value == null) continue;
                    AssetDatabase.RemoveObjectFromAsset(pair.Value);
                    Object.DestroyImmediate(pair.Value, true);
                }
                foreach (var pair in existing) if (pair.Value != null) EditorUtility.SetDirty(pair.Value);
            }
        }
    }
}
