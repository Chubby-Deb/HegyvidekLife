using System.Collections.Generic;
using HL.Contracts;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace HL.Game.Home
{
    /// <summary>
    /// M6 module root and <see cref="IHomeService"/>: the flat inside Böszörményi út 16 (spec 5.5). Lives on the root of
    /// Assets/Generated/Home/HomeRoot.prefab (built by HL.EditorTools.HomeBuilder). Registers IHomeService in Awake (all
    /// geometry is valid from then on), switches home view, owns the wall display modes, the placed objects (instantiation,
    /// smart objects, NavMesh carving, "watch TV" availability, décor input) and the per-room finishes.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    public sealed class HomeRoot : MonoBehaviour, IHomeService
    {
        [SerializeField] private HomeLayoutAsset layout;
        [SerializeField] private MeshRenderer[] floorRenderers = new MeshRenderer[0];
        [SerializeField] private WallSegment[] walls = new WallSegment[0];
        [SerializeField] private MeshRenderer plinthRenderer;
        [SerializeField] private Transform furnitureRoot;
        [SerializeField] private NavMeshLink entranceLink;
        [SerializeField] private Material defaultWallMaterial;
        [SerializeField] private Material defaultFloorMaterial;
        [SerializeField] private Material exteriorMaterial;
        [SerializeField] private Material capMaterial;
        [SerializeField] private WallViewMode initialWallMode = WallViewMode.CutAway;

        private static readonly HomeLayoutData EmptyLayout = new HomeLayoutData();
        private static readonly List<Collider> colliderScratch = new List<Collider>(16);
        private static readonly List<Transform> transformScratch = new List<Transform>(32);

        private HomeLayoutData data;
        private Quaternion rotation = Quaternion.identity;
        private Quaternion inverseRotation = Quaternion.identity;

        private readonly List<PlacedObjectInfo> placed = new List<PlacedObjectInfo>(64);
        private readonly Dictionary<int, PlacedObjectInfo> placedById = new Dictionary<int, PlacedObjectInfo>(64);
        private readonly Dictionary<int, PlacedObject> componentsById = new Dictionary<int, PlacedObject>(64);
        private int nextInstanceId = 1;

        private bool homeView;
        private WallViewMode wallMode;
        private RoomFinishApplier finishes;
        private RoomDecorReporter decor;
        private int batchDepth;
        private bool batchDirty;

        private int viewFrame = -1;
        private bool viewValid;
        private Vector2 viewCamera;
        private float viewCameraHeight;
        private Vector2 viewFocus;

        private ICatalogue catalogue;
        private ISmartObjectRegistry smartObjects;
        private IWorldView worldView;
        private ICameraRig cameraRig;
        private IBuildService buildService;
        private bool warnedCatalogue, warnedRegistry, warnedWorldView, warnedBuild, warnedTag;

        // ------------------------------------------------------------------ lifecycle

        private void Awake()
        {
            if (layout == null || layout.Data == null || !layout.Data.Valid)
            {
                HLLog.Error("HomeRoot has no valid HomeLayout asset; the flat is empty (run HL.EditorTools.HomeBuilder.Build)");
                data = EmptyLayout;
            }
            else data = layout.Data;
            rotation = Quaternion.Euler(0f, data.Yaw, 0f);
            inverseRotation = Quaternion.Inverse(rotation);

            if (data.Valid && ((transform.position - data.Origin).sqrMagnitude > 1e-4f || Quaternion.Angle(transform.rotation, rotation) > 0.01f))
            {
                HLLog.Warn("HomeRoot was moved away from the generated home frame; snapping it back");
                transform.SetPositionAndRotation(data.Origin, rotation);
            }
            if (furnitureRoot == null)
            {
                var go = new GameObject("Furniture");
                furnitureRoot = go.transform;
                furnitureRoot.SetParent(transform, false);
            }

            wallMode = initialWallMode;
            for (int i = 0; i < walls.Length; i++) if (walls[i] != null) walls[i].Bind(this);
            finishes = new RoomFinishApplier(data, floorRenderers, walls, defaultWallMaterial, defaultFloorMaterial, exteriorMaterial, capMaterial);
            decor = new RoomDecorReporter(data);
            ApplyInteriorVisibility();

            Services.Register<IHomeService>(this);
        }

        private void Start()
        {
            ApplyDefaultFinishes();
            decor.RefreshAll(placed, finishes);
        }

        private void OnDestroy()
        {
            ISmartObjectRegistry registry;
            if (Services.TryGet(out registry))
            {
                foreach (var pair in componentsById) if (pair.Value != null) pair.Value.UnregisterSmartObject(registry);
            }
            Services.Unregister<IHomeService>(this);
        }

        // ------------------------------------------------------------------ frame and geometry

        /// <summary>The generated layout (never null).</summary>
        public HomeLayoutData Layout { get { return data ?? EmptyLayout; } }

        /// <inheritdoc/>
        public Vector3 LocalToWorld(Vector3 local) { return Layout.Origin + rotation * local; }
        /// <inheritdoc/>
        public Vector3 WorldToLocal(Vector3 world) { return inverseRotation * (world - Layout.Origin); }
        /// <inheritdoc/>
        public float YawDegrees { get { return Layout.Yaw; } }
        /// <inheritdoc/>
        public Vector2 LocalSize { get { return Layout.Size; } }
        /// <inheritdoc/>
        public float FloorY { get { return Layout.FloorY; } }
        /// <inheritdoc/>
        public IReadOnlyList<RoomInfo> Rooms { get { return Layout.Rooms; } }
        /// <inheritdoc/>
        public IReadOnlyList<WallInfo> Walls { get { return Layout.Walls; } }
        /// <inheritdoc/>
        public IReadOnlyList<DoorInfo> Doors { get { return Layout.Doors; } }
        /// <inheritdoc/>
        public Vector3 EntryOutside { get { return Layout.EntryOutside; } }
        /// <inheritdoc/>
        public Vector3 EntryInside { get { return Layout.EntryInside; } }
        /// <inheritdoc/>
        public Vector3 VisitPoint { get { return Layout.VisitPoint; } }
        /// <inheritdoc/>
        public Vector3 FocusPoint { get { return Layout.FocusPoint; } }

        /// <inheritdoc/>
        public Vector3 GetSpawnPoint(int index)
        {
            Vector3[] points = Layout.SpawnPoints;
            if (points == null || points.Length == 0) return Layout.EntryInside;
            if (index < 0) index = -index;
            return points[index % points.Length];
        }

        /// <inheritdoc/>
        public bool IsInside(Vector3 world)
        {
            HomeLayoutData d = Layout;
            if (!d.Valid) return false;
            Vector3 local = inverseRotation * (world - d.Origin);
            if (local.y > 3f || local.y < -1f) return false;
            float t = d.ExteriorThickness;
            return local.x >= -t && local.x <= d.Size.x + t && local.z >= -t && local.z <= d.Size.y + t;
        }

        /// <inheritdoc/>
        public int RoomAt(Vector3 world)
        {
            if (!IsInside(world)) return -1;
            Vector3 local = inverseRotation * (world - Layout.Origin);
            return RoomAtLocal(local.x, local.z);
        }

        /// <summary>Room id at a home-local (x, z), −1 when in no room. Doorways count to the nearer room.</summary>
        public int RoomAtLocal(float x, float z)
        {
            List<RoomInfo> rooms = Layout.Rooms;
            float grow = Layout.InteriorThickness * 0.5f + 0.01f;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < rooms.Count; i++)
            {
                Rect r = rooms[i].LocalRect;
                if (x >= r.xMin && x <= r.xMax && z >= r.yMin && z <= r.yMax) return i;
                if (x < r.xMin - grow || x > r.xMax + grow || z < r.yMin - grow || z > r.yMax + grow) continue;
                float dx = Mathf.Max(0f, Mathf.Max(r.xMin - x, x - r.xMax));
                float dz = Mathf.Max(0f, Mathf.Max(r.yMin - z, z - r.yMax));
                float dist = dx + dz;
                if (dist < bestDistance) { bestDistance = dist; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ view

        /// <inheritdoc/>
        public bool IsHomeView { get { return homeView; } }
        /// <inheritdoc/>
        public WallViewMode WallMode { get { return wallMode; } }

        /// <inheritdoc/>
        public void SetHomeView(bool on)
        {
            if (on == homeView) return;
            homeView = on;
            IWorldView view = WorldView();
            if (view != null) view.SetHomeShellVisible(!on);
            ApplyInteriorVisibility();
            HLLog.Info(on ? "home view on" : "home view off");
            Services.Events.Publish(new HomeViewChanged(on));
        }

        /// <inheritdoc/>
        public void SetWallMode(WallViewMode mode)
        {
            if (mode == wallMode) return;
            wallMode = mode;
            for (int i = 0; i < walls.Length; i++) if (walls[i] != null) walls[i].SetShown(homeView);
            Services.Events.Publish(new WallModeChanged(mode));
        }

        /// <summary>
        /// Camera position and view focus (camera pivot, clamped into the flat) in home-local (x, z) for the cut-away test.
        /// Computed once per frame. False when there is no camera rig.
        /// </summary>
        internal bool TryGetViewLocal(out Vector2 cameraLocal, out Vector2 focusLocal)
        {
            float height;
            return TryGetViewLocal(out cameraLocal, out focusLocal, out height);
        }

        /// <summary>
        /// As above, plus the camera height above the flat floor (local y, i.e. camera.y − FloorY). Computed once per frame
        /// in Play mode, on every call in edit mode (Time.frameCount does not advance there).
        /// </summary>
        internal bool TryGetViewLocal(out Vector2 cameraLocal, out Vector2 focusLocal, out float cameraHeight)
        {
            int frame = Time.frameCount;
            if (frame != viewFrame || !Application.isPlaying)
            {
                viewFrame = frame;
                viewValid = false;
                ICameraRig rig = CameraRig();
                if (rig != null && rig.Camera != null)
                {
                    Vector3 cam = WorldToLocal(rig.Camera.transform.position);
                    Vector3 focus = WorldToLocal(rig.Pivot);
                    Vector2 size = Layout.Size;
                    viewCamera = new Vector2(cam.x, cam.z);
                    viewCameraHeight = cam.y;
                    viewFocus = new Vector2(Mathf.Clamp(focus.x, 0f, size.x), Mathf.Clamp(focus.z, 0f, size.y));
                    viewValid = true;
                }
            }
            cameraLocal = viewCamera;
            focusLocal = viewFocus;
            cameraHeight = viewCameraHeight;
            return viewValid;
        }

        private void ApplyInteriorVisibility()
        {
            for (int i = 0; i < floorRenderers.Length; i++) if (floorRenderers[i] != null) floorRenderers[i].enabled = homeView;
            if (plinthRenderer != null) plinthRenderer.enabled = homeView;
            for (int i = 0; i < walls.Length; i++) if (walls[i] != null) walls[i].SetShown(homeView);
            foreach (var pair in componentsById) if (pair.Value != null) pair.Value.SetVisible(homeView);
        }

        // ------------------------------------------------------------------ placed objects

        /// <inheritdoc/>
        public IReadOnlyList<PlacedObjectInfo> PlacedObjects { get { return placed; } }

        /// <inheritdoc/>
        public PlacedObjectInfo GetPlaced(int instanceId)
        {
            PlacedObjectInfo info;
            return placedById.TryGetValue(instanceId, out info) ? info : null;
        }

        /// <summary>The runtime component of a placed object, or null.</summary>
        public PlacedObject GetPlacedComponent(int instanceId)
        {
            PlacedObject component;
            return componentsById.TryGetValue(instanceId, out component) ? component : null;
        }

        /// <inheritdoc/>
        public int AddObject(PlacedItemSave item)
        {
            ICatalogue cat = Catalogue();
            if (cat == null) { HLLog.Error("AddObject(" + item.ItemId + "): ICatalogue is not registered"); return 0; }
            CatalogItem catalogItem = string.IsNullOrEmpty(item.ItemId) ? null : cat.Find(item.ItemId);
            if (catalogItem == null) { HLLog.Warn("AddObject: unknown catalogue item '" + item.ItemId + "'"); return 0; }

            int id = item.InstanceId != 0 ? item.InstanceId : nextInstanceId;
            if (placedById.ContainsKey(id))
            {
                HLLog.Warn("AddObject: instance id " + id + " already exists; replacing it");
                RemoveInternal(id);
            }
            if (id >= nextInstanceId) nextInstanceId = id + 1;
            item.InstanceId = id;
            item.Rot = ((item.Rot % 4) + 4) % 4;

            var root = new GameObject("Placed_" + catalogItem.Id + "_" + id);
            root.layer = Layers.Furniture;
            TrySetFurnitureTag(root);
            root.transform.SetParent(furnitureRoot, false);
            root.transform.SetPositionAndRotation(LocalToWorld(new Vector3(item.X, item.Y, item.Z)), Quaternion.Euler(0f, Layout.Yaw + 90f * item.Rot, 0f));

            if (catalogItem.Prefab != null)
            {
                GameObject model = Instantiate(catalogItem.Prefab, root.transform, false);
                model.name = catalogItem.Prefab.name;
            }
            else HLLog.Warn("catalogue item '" + catalogItem.Id + "' has no prefab; placing an invisible collider only");
            SetLayerRecursive(root.transform, Layers.Furniture);
            EnsureCollider(root, catalogItem);
            if (catalogItem.Placement == PlacementKind.Floor || catalogItem.Placement == PlacementKind.Surface) AddObstacle(root, catalogItem);

            var info = new PlacedObjectInfo
            {
                Data = item,
                Item = catalogItem,
                RoomId = RoomAtLocal(item.X, item.Z),
                GameObject = root,
                SmartObjectId = 0,
            };
            var component = root.AddComponent<PlacedObject>();
            component.Initialise(info, homeView);
            UpdateWallHost(component);
            if (catalogItem.Kind != SmartObjectKind.None)
            {
                ISmartObjectRegistry registry = Registry();
                component.RegisterSmartObject(registry);
            }

            placed.Add(info);
            placedById[id] = info;
            componentsById[id] = component;
            LayoutChanged();
            return id;
        }

        /// <inheritdoc/>
        public bool RemoveObject(int instanceId)
        {
            if (!RemoveInternal(instanceId)) return false;
            LayoutChanged();
            return true;
        }

        /// <inheritdoc/>
        public bool MoveObject(int instanceId, PlacedItemSave newPlacement)
        {
            PlacedObjectInfo info;
            PlacedObject component;
            if (!placedById.TryGetValue(instanceId, out info) || !componentsById.TryGetValue(instanceId, out component) || component == null) return false;
            newPlacement.InstanceId = instanceId;
            newPlacement.ItemId = info.Data.ItemId;
            newPlacement.Rot = ((newPlacement.Rot % 4) + 4) % 4;
            info.Data = newPlacement;
            info.RoomId = RoomAtLocal(newPlacement.X, newPlacement.Z);
            // review round 1 (CROSS #2): anyone using or walking to this item holds a slot pose that is about to change;
            // end their action first so nobody stays posed in mid-air at the old spot (covers undo/redo of moves too)
            InterruptOccupants(component.Smart);
            component.transform.SetPositionAndRotation(LocalToWorld(new Vector3(newPlacement.X, newPlacement.Y, newPlacement.Z)),
                                                       Quaternion.Euler(0f, Layout.Yaw + 90f * newPlacement.Rot, 0f));
            component.UpdateSmartPose();
            UpdateWallHost(component);
            LayoutChanged();
            return true;
        }

        /// <inheritdoc/>
        public void ClearObjects()
        {
            if (placed.Count == 0) return;
            BeginBatch();
            while (placed.Count > 0) RemoveInternal(placed[placed.Count - 1].Data.InstanceId);
            batchDirty = true;
            EndBatch();
        }

        private bool RemoveInternal(int instanceId)
        {
            PlacedObjectInfo info;
            if (!placedById.TryGetValue(instanceId, out info)) return false;
            PlacedObject component;
            if (componentsById.TryGetValue(instanceId, out component) && component != null)
            {
                component.UnregisterSmartObject(Registry());
                DetachFromWall(component);
            }
            placedById.Remove(instanceId);
            componentsById.Remove(instanceId);
            placed.Remove(info);
            if (info.GameObject != null)
            {
                info.GameObject.SetActive(false);
                Destroy(info.GameObject);
            }
            return true;
        }

        /// <summary>
        /// Links a wall-mounted item to the wall it hangs on (found from its back face in flat-local XZ), so the item is hidden
        /// while that wall is lowered. Non-wall items and items with no matching wall are detached.
        /// </summary>
        private void UpdateWallHost(PlacedObject component)
        {
            PlacedObjectInfo info = component.Info;
            int host = -1;
            if (info != null && info.Item != null && info.Item.Placement == PlacementKind.Wall)
                host = WallFaceUtil.FindHostWall(Walls, new Vector2(info.Data.X, info.Data.Z), info.Data.Rot, info.Item.Footprint.y);
            if (host == component.HostWallId) return;
            DetachFromWall(component);
            WallSegment segment = FindWallSegment(host);
            if (segment == null) return;
            segment.Attach(component);
            component.HostWallId = host;
        }

        private void DetachFromWall(PlacedObject component)
        {
            if (component.HostWallId < 0) return;
            WallSegment old = FindWallSegment(component.HostWallId);
            if (old != null) old.Detach(component);
            else component.SetWallVisible(true);
            component.HostWallId = -1;
        }

        private WallSegment FindWallSegment(int wallId)
        {
            if (wallId < 0) return null;
            if (wallId < walls.Length && walls[wallId] != null && walls[wallId].WallId == wallId) return walls[wallId];
            for (int i = 0; i < walls.Length; i++) if (walls[i] != null && walls[i].WallId == wallId) return walls[i];
            return null;
        }

        private void EnsureCollider(GameObject root, CatalogItem item)
        {
            colliderScratch.Clear();
            root.GetComponentsInChildren(true, colliderScratch);
            if (colliderScratch.Count > 0) return;
            var box = root.AddComponent<BoxCollider>();
            float h = Mathf.Max(0.05f, item.Height);
            float depth = item.Placement == PlacementKind.Wall ? Mathf.Max(0.05f, item.Footprint.y) : Mathf.Max(0.1f, item.Footprint.y);
            box.size = new Vector3(Mathf.Max(0.1f, item.Footprint.x), h, depth);
            box.center = new Vector3(0f, h * 0.5f, 0f);
        }

        private static void AddObstacle(GameObject root, CatalogItem item)
        {
            var obstacle = root.AddComponent<NavMeshObstacle>();
            float h = Mathf.Max(0.3f, item.Height);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, h * 0.5f, 0f);
            obstacle.size = new Vector3(Mathf.Max(0.1f, item.Footprint.x), h, Mathf.Max(0.1f, item.Footprint.y));
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            transformScratch.Clear();
            root.GetComponentsInChildren(true, transformScratch);
            for (int i = 0; i < transformScratch.Count; i++) transformScratch[i].gameObject.layer = layer;
            transformScratch.Clear();
        }

        private void TrySetFurnitureTag(GameObject go)
        {
            try { go.tag = Tags.Furniture; }
            catch (UnityException)
            {
                if (!warnedTag) { warnedTag = true; HLLog.Warn("tag '" + Tags.Furniture + "' is not defined in the TagManager (run ProjectSettingsBuilder)"); }
            }
        }

        // ------------------------------------------------------------------ change propagation

        /// <summary>Starts a batch: layout events, décor and TV refreshes are deferred to <see cref="EndBatch"/>.</summary>
        internal void BeginBatch() { batchDepth++; }

        /// <summary>Ends a batch and publishes one <see cref="HomeLayoutChanged"/> if anything changed.</summary>
        internal void EndBatch()
        {
            if (batchDepth > 0) batchDepth--;
            if (batchDepth == 0 && batchDirty)
            {
                batchDirty = false;
                PropagateLayout();
            }
        }

        private void LayoutChanged()
        {
            if (batchDepth > 0) { batchDirty = true; return; }
            PropagateLayout();
        }

        private void PropagateLayout()
        {
            RefreshTvAvailability();
            decor.RefreshAll(placed, finishes);
            Services.Events.Publish(new HomeLayoutChanged());
        }

        /// <summary>Switches "watch TV" on for every sofa/armchair that faces a TV in the same room, off for the others.</summary>
        private void RefreshTvAvailability()
        {
            for (int i = 0; i < placed.Count; i++)
            {
                PlacedObjectInfo seat = placed[i];
                if (seat.Item == null || (seat.Item.Kind != SmartObjectKind.Sofa && seat.Item.Kind != SmartObjectKind.Armchair)) continue;
                PlacedObject seatComponent = GetPlacedComponent(seat.Data.InstanceId);
                if (seatComponent == null || seatComponent.Smart == null) continue;
                bool faces = false;
                for (int j = 0; j < placed.Count && !faces; j++)
                {
                    PlacedObjectInfo tv = placed[j];
                    if (tv.Item == null || tv.Item.Kind != SmartObjectKind.Tv || tv.RoomId != seat.RoomId) continue;
                    PlacedObject tvComponent = GetPlacedComponent(tv.Data.InstanceId);
                    if (tvComponent == null) continue;
                    faces = TvFacing.Faces(seatComponent.transform.position, seatComponent.FrontWorld, tvComponent.transform.position, tvComponent.FrontWorld);
                }
                seatComponent.Smart.SetAvailable(InteractionIds.WatchTv, faces);
            }
        }

        // ------------------------------------------------------------------ finishes

        /// <inheritdoc/>
        public string GetWallFinish(int roomId) { return finishes.GetWall(roomId); }
        /// <inheritdoc/>
        public string GetFloorFinish(int roomId) { return finishes.GetFloor(roomId); }

        /// <inheritdoc/>
        public void SetWallFinish(int roomId, string finishId) { SetFinish(roomId, finishId, FinishKind.Wall); }
        /// <inheritdoc/>
        public void SetFloorFinish(int roomId, string finishId) { SetFinish(roomId, finishId, FinishKind.Floor); }

        private void SetFinish(int roomId, string finishId, FinishKind kind)
        {
            if (roomId < 0 || roomId >= Layout.Rooms.Count) { HLLog.Warn("Set" + kind + "Finish: unknown room " + roomId); return; }
            ICatalogue cat = Catalogue();
            FinishDef finish = cat != null && !string.IsNullOrEmpty(finishId) ? cat.FindFinish(finishId) : null;
            if (finish == null) { HLLog.Warn("Set" + kind + "Finish: unknown finish '" + finishId + "'"); return; }
            if (finish.Kind != kind) { HLLog.Warn("Set" + kind + "Finish: '" + finishId + "' is a " + finish.Kind + " finish"); return; }
            if (kind == FinishKind.Wall) finishes.SetWall(roomId, finish);
            else finishes.SetFloor(roomId, finish);
            LayoutChanged();
        }

        private void ApplyDefaultFinishes()
        {
            ICatalogue cat = Catalogue();
            if (cat == null) return;
            FinishDef wall = string.IsNullOrEmpty(cat.DefaultWallFinishId) ? null : cat.FindFinish(cat.DefaultWallFinishId);
            FinishDef floor = string.IsNullOrEmpty(cat.DefaultFloorFinishId) ? null : cat.FindFinish(cat.DefaultFloorFinishId);
            if (wall == null) HLLog.Warn("default wall finish '" + cat.DefaultWallFinishId + "' not in the catalogue; keeping the generated material");
            if (floor == null) HLLog.Warn("default floor finish '" + cat.DefaultFloorFinishId + "' not in the catalogue; keeping the generated material");
            for (int r = 0; r < Layout.Rooms.Count; r++)
            {
                if (wall != null) finishes.SetWall(r, wall);
                if (floor != null) finishes.SetFloor(r, floor);
            }
        }

        // ------------------------------------------------------------------ starter furnishing

        /// <inheritdoc/>
        public void FurnishStarter()
        {
            IBuildService build = Build();
            ICatalogue cat = Catalogue();
            BeginBatch();
            try
            {
                ClearObjects();
                ApplyDefaultFinishes();
                batchDirty = true;
                if (build == null || cat == null)
                {
                    HLLog.Error("FurnishStarter: " + (build == null ? "IBuildService" : "ICatalogue") + " is not registered; the flat stays empty");
                    return;
                }
                StarterFurnisher.Furnish(this, build, cat);
            }
            finally
            {
                EndBatch();
            }
        }

        // ------------------------------------------------------------------ services (resolved lazily, warned once)

        internal ICatalogue Catalogue()
        {
            if (catalogue == null && !Services.TryGet(out catalogue) && !warnedCatalogue)
            {
                warnedCatalogue = true;
                HLLog.Warn("ICatalogue not registered; furniture and finishes are unavailable");
            }
            return catalogue;
        }

        /// <summary>
        /// Fails the current action of every resident holding a slot of <paramref name="so"/> (reason
        /// <see cref="FailReasons.Moved"/>) and frees the slots at once. Selling goes through the registry's Unregister instead.
        /// </summary>
        public static void InterruptOccupants(SmartObject so)
        {
            if (so == null || so.Slots == null) return;
            IResidentRegistry residents;
            Services.TryGet(out residents);
            for (int i = 0; i < so.Slots.Length; i++)
            {
                int occupant = so.Slots[i] != null ? so.Slots[i].OccupantId : 0;
                if (occupant == 0) continue;
                IResident r = residents != null ? residents.Get(occupant) : null;
                ActionItem current = r != null ? r.CurrentAction : null;
                if (current != null && current.Request.SmartObjectId == so.Id) r.FailCurrentAction(FailReasons.Moved);
                so.ReleaseSlot(occupant);
            }
        }

        private ISmartObjectRegistry Registry()
        {
            if (smartObjects == null && !Services.TryGet(out smartObjects) && !warnedRegistry)
            {
                warnedRegistry = true;
                HLLog.Warn("ISmartObjectRegistry not registered; placed furniture is not usable");
            }
            return smartObjects;
        }

        private IWorldView WorldView()
        {
            if (worldView == null && !Services.TryGet(out worldView) && !warnedWorldView)
            {
                warnedWorldView = true;
                HLLog.Warn("IWorldView not registered; the house shell cannot be hidden in home view");
            }
            return worldView;
        }

        private ICameraRig CameraRig()
        {
            if (cameraRig == null) Services.TryGet(out cameraRig);
            return cameraRig;
        }

        private IBuildService Build()
        {
            if (buildService == null && !Services.TryGet(out buildService) && !warnedBuild)
            {
                warnedBuild = true;
                HLLog.Warn("IBuildService not registered");
            }
            return buildService;
        }

        // ------------------------------------------------------------------ editor set-up

        /// <summary>
        /// Editor set-up: the paving slab over the whole house footprint, shown only in home view while the shell is hidden, so
        /// the flat does not sit in a bare hole. Called by HL.EditorTools.HomeBuilder only.
        /// </summary>
        public void ConfigurePlinth(MeshRenderer plinth) { plinthRenderer = plinth; }

        /// <summary>Editor set-up of the generated prefab. Called by HL.EditorTools.HomeBuilder only.</summary>
        public void Configure(HomeLayoutAsset layoutAsset, MeshRenderer[] floors, WallSegment[] wallSegments, Transform furniture,
                              NavMeshLink link, Material wallMaterial, Material floorMaterial, Material exterior, Material cap)
        {
            layout = layoutAsset;
            floorRenderers = floors ?? new MeshRenderer[0];
            walls = wallSegments ?? new WallSegment[0];
            furnitureRoot = furniture;
            entranceLink = link;
            defaultWallMaterial = wallMaterial;
            defaultFloorMaterial = floorMaterial;
            exteriorMaterial = exterior;
            capMaterial = cap;
        }

        /// <summary>The NavMeshLink across the entrance steps (null when the builder did not create one).</summary>
        public NavMeshLink EntranceLink { get { return entranceLink; } }
    }
}
