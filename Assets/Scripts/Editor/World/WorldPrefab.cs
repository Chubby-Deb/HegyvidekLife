using System.Collections.Generic;
using HL.Contracts;
using HL.Game.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HL.EditorTools.World
{
    /// <summary>
    /// Assembles Assets/Generated/World/WorldRoot.prefab (ARCHITECTURE sections 2, 3 and 7/M2): world model instances at
    /// the identity with static flags and shadow modes, the selected house as its own toggleable shell, collider objects by
    /// layer (Walkable pavements and crossings, Ground, Buildings with a not-walkable NavMeshModifier, Shade crowns,
    /// shelter roofs and the selected prism), street smart-object click boxes, the Sun, street lamps, the heat overlay
    /// and the chunk culler. Editor-only (M2).
    /// </summary>
    public static class WorldPrefab
    {
        /// <summary>Real point lights shared by all street lamps (the nearest lamps get them, the rest glow only).</summary>
        public const int LampLightCount = 16;
        /// <summary>Crown spheres per collider GameObject.</summary>
        private const int CollidersPerObject = 64;
        /// <summary>NavMesh built-in area "Not Walkable".</summary>
        private const int NotWalkableArea = 1;

        private const StaticEditorFlags RenderStatic =
            StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        /// <summary>Everything the prefab needs from the earlier build steps.</summary>
        public sealed class Inputs
        {
            public WorldDataAsset Data;
            public WorldBuildExtras Extras;
            public Dictionary<string, Mesh> ColliderMeshes;
            public Dictionary<string, Material> Materials;
            public Material Sky;
            public Material Overlay;
        }

        /// <summary>Builds the prefab and saves it at <see cref="GeneratedPaths.WorldRootPrefab"/> (GUID kept).</summary>
        public static GameObject Build(Inputs input, List<string> warnings)
        {
            var root = new GameObject("WorldRoot");
            try
            {
                root.layer = Layers.Ground;
                var heat = root.AddComponent<HeatService>();
                var dayNight = root.AddComponent<DayNightCycle>();
                var culler = root.AddComponent<ChunkCuller>();
                var worldRoot = root.AddComponent<WorldRoot>();

                Light sun = CreateSun(root.transform);

                var treeChunks = new List<Renderer>();
                var farChunks = new List<Renderer>();
                Transform models = Child(root.transform, "Models", Layers.Ground).transform;
                GameObject street = InstantiateModel("world_street.fbx", "Street", models, Layers.Ground, ShadowCastingMode.On, warnings);
                InstantiateModel("world_ground.fbx", "Ground", models, Layers.Ground, ShadowCastingMode.Off, warnings);
                GameObject buildings = InstantiateModel("world_buildings.fbx", "Buildings", models, Layers.Buildings, ShadowCastingMode.On, warnings);
                GameObject trees = InstantiateModel("world_trees.fbx", "Trees", models, Layers.Shade, ShadowCastingMode.On, warnings);
                GameObject backdrop = InstantiateModel("world_backdrop.fbx", "Backdrop", models, Layers.Ground, ShadowCastingMode.Off, warnings);
                if (trees != null) treeChunks.AddRange(trees.GetComponentsInChildren<Renderer>(true));
                if (buildings != null) farChunks.AddRange(buildings.GetComponentsInChildren<Renderer>(true));
                if (backdrop != null)
                {
                    foreach (Renderer r in backdrop.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.gameObject.name.StartsWith("backdroptrees_")) farChunks.Add(r);
                    }
                }
                culler.Configure(treeChunks.ToArray(), farChunks.ToArray());

                GameObject shell;
                HomeShellClickTarget shellClick = CreateShell(root.transform, input, warnings, out shell);

                Transform colliders = Child(root.transform, "Colliders", Layers.Ground).transform;
                AddMeshCollider(colliders, "Walkable", Layers.Walkable, input.ColliderMeshes, "Walkable", warnings);
                AddMeshCollider(colliders, "Ground", Layers.Ground, input.ColliderMeshes, "Ground", warnings);
                CreateCrossings(colliders, input.Extras.Crossings);
                GameObject buildingCols = AddMeshCollider(colliders, "Buildings", Layers.Buildings, input.ColliderMeshes, "Buildings", warnings);
                if (buildingCols == null) buildingCols = Child(colliders, "Buildings", Layers.Buildings);
                NavMeshModifier modifier = buildingCols.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = NotWalkableArea;
                modifier.applyToChildren = true;
                CreateTrunks(buildingCols.transform, input.Data);
                AddMeshCollider(colliders, "SelectedHouseShade", Layers.Shade, input.ColliderMeshes, "SelectedHouse", warnings);
                CreateCrowns(colliders, input.Data);
                CreateBoxes(Child(colliders, "ShelterRoofs", Layers.Shade).transform, "Roof", input.Extras.ShelterRoofs, Layers.Shade);

                StreetObjectClickTarget[] clicks = CreateClickTargets(root.transform, input.Data, input.Extras, warnings);
                StreetLampPool lamps = CreateLamps(root.transform, input, street, warnings);
                HeatOverlay overlay = CreateOverlay(root.transform, heat, input.Overlay);

                heat.Configure(input.Data, overlay);
                dayNight.Configure(heat, sun, lamps, input.Sky);
                worldRoot.Configure(input.Data, heat, shell, shellClick, clicks);

                WorldFolders.Ensure(GeneratedPaths.WorldDir);
                bool ok;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, GeneratedPaths.WorldRootPrefab, out ok);
                if (!ok || saved == null) throw new System.InvalidOperationException("could not save " + GeneratedPaths.WorldRootPrefab);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ helpers
        private static GameObject Child(Transform parent, string name, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        private static GameObject InstantiateModel(string file, string name, Transform parent, int layer, ShadowCastingMode shadows, List<string> warnings)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WorldImportSettings.PathOf(file));
            if (asset == null)
            {
                warnings.Add("model " + file + " is missing; " + name + " is not in the world prefab");
                return null;
            }
            var go = (GameObject)Object.Instantiate(asset, parent, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            SetLayerRecursive(go, layer);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, RenderStatic);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = shadows;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.allowOcclusionWhenDynamic = true;
            }
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        private static GameObject AddMeshCollider(Transform parent, string name, int layer, Dictionary<string, Mesh> meshes, string key, List<string> warnings)
        {
            Mesh mesh;
            if (meshes == null || !meshes.TryGetValue(key, out mesh) || mesh == null)
            {
                warnings.Add("collider mesh '" + key + "' is empty; no " + name + " collider");
                return null;
            }
            GameObject go = Child(parent, name, layer);
            go.isStatic = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
            mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning |
                                MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
            return go;
        }

        private static Light CreateSun(Transform parent)
        {
            GameObject go = Child(parent, "Sun", Layers.Default);
            go.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.89f);
            light.intensity = 1.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            light.shadowBias = 0.05f;
            light.shadowNormalBias = 0.4f;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return light;
        }

        private static HomeShellClickTarget CreateShell(Transform parent, Inputs input, List<string> warnings, out GameObject shell)
        {
            shell = InstantiateModel("world_house_selected.fbx", "HouseSelected", parent, Layers.Buildings, ShadowCastingMode.On, warnings);
            if (shell == null)
            {
                warnings.Add("the selected house shell is missing: home view cannot hide it and the house cannot be clicked");
                return null;
            }
            try { shell.tag = Tags.HomeShell; }
            catch (UnityException)
            {
                warnings.Add("tag '" + Tags.HomeShell + "' is not defined yet (M9 ProjectSettingsBuilder must run first); the shell is untagged");
            }
            Mesh prism;
            Collider click = null;
            if (input.ColliderMeshes != null && input.ColliderMeshes.TryGetValue("SelectedHouse", out prism) && prism != null)
            {
                GameObject clickGo = Child(shell.transform, "ShellClick", Layers.Interactable);
                var mc = clickGo.AddComponent<MeshCollider>();
                mc.sharedMesh = prism;
                click = mc;
            }
            else
            {
                BuildingInfo house = input.Data.SelectedHouse;
                if (house != null && house.Footprint != null && house.Footprint.Length > 0)
                {
                    var b = new Bounds(house.Footprint[0], Vector3.zero);
                    foreach (Vector3 p in house.Footprint) b.Encapsulate(p);
                    b.Encapsulate(new Vector3(b.center.x, house.TopY, b.center.z));
                    GameObject clickGo = Child(shell.transform, "ShellClick", Layers.Interactable);
                    var box = clickGo.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                    click = box;
                    warnings.Add("selected prism not found in col_buildings; the shell click collider is the footprint box");
                }
                else warnings.Add("no selected-house footprint: the shell has no click collider");
            }
            var target = shell.AddComponent<HomeShellClickTarget>();
            target.Configure("Home: " + (input.Data.SelectedHouse != null ? input.Data.SelectedHouse.Address : "selected house"),
                click, shell.GetComponentsInChildren<Renderer>(true));
            return target;
        }

        private static void CreateCrossings(Transform parent, List<CrossingSpan> crossings)
        {
            GameObject group = Child(parent, "Crossings", Layers.Walkable);
            const float kerb = 0.15f, width = 3.0f, thickness = 0.1f, overlap = 0.6f;
            for (int i = 0; i < crossings.Count; i++)
            {
                CrossingSpan c = crossings[i];
                Vector3 a = c.West - Vector3.up * kerb, b = c.East - Vector3.up * kerb;
                Vector3 dir = b - a;
                if (dir.sqrMagnitude < 0.25f) continue;
                GameObject go = Child(group.transform, "Crossing_" + Mathf.RoundToInt(c.S), Layers.Walkable);
                go.isStatic = true;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                go.transform.SetPositionAndRotation((a + b) * 0.5f - rot * Vector3.up * (thickness * 0.5f), rot);
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(width, thickness, dir.magnitude + overlap * 2f);
            }
        }

        private static void CreateCrowns(Transform parent, WorldDataAsset data)
        {
            GameObject group = Child(parent, "TreeCrowns", Layers.Shade);
            GameObject current = null;
            int n = 0, made = 0;
            foreach (TreeInfo t in data.Trees)
            {
                if (t.Backdrop || t.CrownRadius <= 0.1f) continue;
                if (current == null || n == CollidersPerObject)
                {
                    current = Child(group.transform, "Crowns_" + made / CollidersPerObject, Layers.Shade);
                    current.isStatic = true;
                    n = 0;
                }
                var s = current.AddComponent<SphereCollider>();
                float r = t.CrownRadius;
                s.center = t.Position + Vector3.up * Mathf.Max(r, t.Height - r);
                s.radius = r;
                n++; made++;
            }
        }

        private static void CreateTrunks(Transform parent, WorldDataAsset data)
        {
            GameObject group = Child(parent, "TreeTrunks", Layers.Buildings);
            GameObject current = null;
            int n = 0, made = 0;
            foreach (TreeInfo t in data.Trees)
            {
                if (t.Backdrop || t.Height <= 1f) continue;
                if (current == null || n == CollidersPerObject)
                {
                    current = Child(group.transform, "Trunks_" + made / CollidersPerObject, Layers.Buildings);
                    current.isStatic = true;
                    n = 0;
                }
                float h = Mathf.Max(1.5f, t.Height - 1.5f * t.CrownRadius);
                var c = current.AddComponent<CapsuleCollider>();
                c.direction = 1;
                c.radius = 0.22f;
                c.height = h;
                c.center = t.Position + Vector3.up * (h * 0.5f);
                n++; made++;
            }
        }

        private static void CreateBoxes(Transform parent, string prefix, List<WorldBox> boxes, int layer)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                WorldBox w = boxes[i];
                GameObject go = Child(parent, prefix + "_" + i, layer);
                go.isStatic = true;
                go.transform.SetPositionAndRotation(w.Centre, Quaternion.Euler(0f, w.Yaw, 0f));
                go.AddComponent<BoxCollider>().size = w.Size;
            }
        }

        private static StreetObjectClickTarget[] CreateClickTargets(Transform parent, WorldDataAsset data, WorldBuildExtras extras, List<string> warnings)
        {
            GameObject group = Child(parent, "StreetObjects", Layers.Interactable);
            IReadOnlyList<StreetObjectDef> defs = data.StreetObjects;
            if (defs.Count != extras.ClickBoxes.Count)
                warnings.Add("street objects (" + defs.Count + ") and click boxes (" + extras.ClickBoxes.Count + ") differ in number");
            int count = Mathf.Min(defs.Count, extras.ClickBoxes.Count);
            var result = new StreetObjectClickTarget[count];
            for (int i = 0; i < count; i++)
            {
                StreetObjectDef def = defs[i];
                WorldBox w = extras.ClickBoxes[i];
                GameObject go = Child(group.transform, def.Kind + "_" + def.PoiId, Layers.Interactable);
                go.transform.SetPositionAndRotation(w.Centre, Quaternion.Euler(0f, w.Yaw, 0f));
                var box = go.AddComponent<BoxCollider>();
                box.size = w.Size;
                box.isTrigger = false;
                var target = go.AddComponent<StreetObjectClickTarget>();
                target.Configure(i, def.DisplayName, box);
                result[i] = target;
            }
            return result;
        }

        private static StreetLampPool CreateLamps(Transform parent, Inputs input, GameObject street, List<string> warnings)
        {
            GameObject group = Child(parent, "Lamps", Layers.Default);
            var pool = group.AddComponent<StreetLampPool>();
            IReadOnlyList<LampDef> defs = input.Data.Lamps;
            var lamps = new StreetLamp[defs.Count];
            for (int i = 0; i < defs.Count; i++)
            {
                GameObject go = Child(group.transform, "Lamp_" + defs[i].PoiId, Layers.Default);
                go.transform.position = defs[i].Head;
                lamps[i] = go.AddComponent<StreetLamp>();
                lamps[i].Configure(defs[i].PoiId);
            }
            var lights = new Light[Mathf.Min(LampLightCount, defs.Count)];
            for (int i = 0; i < lights.Length; i++)
            {
                GameObject go = Child(group.transform, "LampLight_" + i, Layers.Default);
                var light = go.AddComponent<Light>();
                // Downward spot (no shadows): clear pools under the lamps for less pixel cost than a point light.
                // StreetLampPool re-applies type, angles and rotation at runtime and moves the light to a lamp head.
                light.type = LightType.Spot;
                light.spotAngle = 120f;
                light.innerSpotAngle = 70f;
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                light.shadows = LightShadows.None;
                light.lightmapBakeType = LightmapBakeType.Realtime;
                light.enabled = false;
                lights[i] = light;
            }
            Material lens;
            input.Materials.TryGetValue(WorldMaterials.LensName, out lens);
            var lensUsers = new List<Renderer>();
            if (lens != null && street != null)
            {
                foreach (Renderer r in street.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == lens) { lensUsers.Add(r); break; }
                    }
                }
            }
            if (lens == null) warnings.Add("no 'lens' material: street lamps will not glow");
            else if (lensUsers.Count == 0) warnings.Add("no street renderer uses the 'lens' material: street lamps will not glow");
            pool.Configure(lamps, lights, lensUsers.ToArray(), lens);
            return pool;
        }

        private static HeatOverlay CreateOverlay(Transform parent, HeatService heat, Material material)
        {
            GameObject go = Child(parent, "HeatOverlay", Layers.Overlay);
            var overlay = go.AddComponent<HeatOverlay>();
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;
            overlay.Configure(heat);
            return overlay;
        }
    }
}
