using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Module root of M3 (on <c>Assets/Generated/Residents/ResidentsRoot.prefab</c>). Registers <see cref="IResidentViews"/>
    /// in Awake; on <see cref="GameStarted"/> spawns one view per resident (household at the flat's spawn points,
    /// neighbours at their own building door or a tram stop, or at their saved positions after loading), assigns each
    /// neighbour a home door, publishes <see cref="ResidentViewSpawned"/>/<see cref="ResidentViewRemoved"/>, and routes the
    /// per-resident events (ActionEnded, MoodChanged, ResidentAwayChanged, ThoughtShown, SelectionChanged) to the views.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    [DisallowMultipleComponent]
    public sealed class ResidentsRoot : MonoBehaviour, IResidentViews
    {
        private const int MaxNeighboursPerDoor = 2;
        private const int NearestDoorCandidates = 26;

        [SerializeField] private CharacterLibrary library;
        [SerializeField] private Transform container;

        private readonly ResidentServices svc = new ResidentServices();
        private readonly Dictionary<int, ResidentView> byId = new Dictionary<int, ResidentView>();
        private readonly List<IResidentView> all = new List<IResidentView>();
        private readonly List<PoiInfo> doors = new List<PoiInfo>();
        private readonly List<PoiInfo> tramStops = new List<PoiInfo>();
        /// <summary>Every door a neighbour can walk to (connected to the street NavMesh), for ducking in out of the heat.</summary>
        private readonly List<PoiInfo> reachableDoors = new List<PoiInfo>();
        private readonly List<int> doorUse = new List<int>();
        private readonly StreetSmartObjects streetObjects = new StreetSmartObjects();
        private SelectionMarker marker;
        private Sprite ringSprite;
        private bool subscribed;
        private bool warnedLibrary;
        private float selectedHouseS = -1f;

        /// <summary>Shared collaborators (resolved in Start and on every game start).</summary>
        public ResidentServices ServicesInUse { get { return svc; } }
        /// <summary>The fallback street-object registrar (empty when M2 registers them).</summary>
        public StreetSmartObjects StreetObjects { get { return streetObjects; } }

        /// <summary>Editor builder only: wires the prefab.</summary>
        public void BuilderConfigure(CharacterLibrary characters, Transform viewContainer)
        {
            library = characters;
            container = viewContainer;
        }

        // ------------------------------------------------------------------ IResidentViews

        /// <inheritdoc/>
        public IResidentView Get(int residentId)
        {
            ResidentView view;
            return byId.TryGetValue(residentId, out view) ? view : null;
        }

        /// <inheritdoc/>
        public IReadOnlyList<IResidentView> All { get { return all; } }

        /// <summary>The concrete view of a resident, or null.</summary>
        public ResidentView GetView(int residentId)
        {
            ResidentView view;
            return byId.TryGetValue(residentId, out view) ? view : null;
        }

        // ------------------------------------------------------------------ lifecycle

        private void Awake()
        {
            Services.Register<IResidentViews>(this);
            if (container == null)
            {
                var go = new GameObject("Views");
                go.transform.SetParent(transform, false);
                container = go.transform;
            }
            ringSprite = library != null && library.RingSprite != null ? library.RingSprite : RingSpriteFactory.RuntimeSprite();
            var markerGo = new GameObject("SelectionMarker");
            markerGo.transform.SetParent(transform, false);
            marker = markerGo.AddComponent<SelectionMarker>();
            marker.Initialize(ringSprite);
            ObjectGates.ObjectReachable = AgentCanReach;
        }

        /// <summary>The ObjectGates gate for Core autonomy: can the resident's agent walk to a free slot of the object.</summary>
        private bool AgentCanReach(int residentId, SmartObject so)
        {
            ResidentView view = GetView(residentId);
            ResidentAgent agent = view != null ? view.Agent : null;
            return agent == null || agent.CanReachObject(so);
        }

        private void Start()
        {
            svc.Resolve();
            IEventHub hub = Services.Events;
            hub.Subscribe<GameStarted>(OnGameStarted);
            hub.Subscribe<ResidentsReset>(OnResidentsReset);
            hub.Subscribe<ActionEnded>(OnActionEnded);
            hub.Subscribe<MoodChanged>(OnMoodChanged);
            hub.Subscribe<SelectionChanged>(OnSelectionChanged);
            hub.Subscribe<ResidentAwayChanged>(OnAwayChanged);
            hub.Subscribe<ThoughtShown>(OnThoughtShown);
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (subscribed)
            {
                IEventHub hub = Services.Events;
                hub.Unsubscribe<GameStarted>(OnGameStarted);
                hub.Unsubscribe<ResidentsReset>(OnResidentsReset);
                hub.Unsubscribe<ActionEnded>(OnActionEnded);
                hub.Unsubscribe<MoodChanged>(OnMoodChanged);
                hub.Unsubscribe<SelectionChanged>(OnSelectionChanged);
                hub.Unsubscribe<ResidentAwayChanged>(OnAwayChanged);
                hub.Unsubscribe<ThoughtShown>(OnThoughtShown);
            }
            if (ObjectGates.ObjectReachable == (System.Func<int, SmartObject, bool>)AgentCanReach) ObjectGates.Reset();
            Services.Unregister<IResidentViews>(this);
        }

        private void Update()
        {
            streetObjects.Tick(svc, Time.deltaTime);
        }

        // ------------------------------------------------------------------ events

        private void OnGameStarted(GameStarted evt)
        {
            svc.Resolve();
            NavReach.Clear(); // a new game may come with a rebuilt NavMesh
            streetObjects.EnsureRegistered(svc);
            CacheWorldPoints();
            DespawnAll();
            SpawnAll(evt.IsNewGame);
            if (svc.Selection != null) marker.SetTarget(GetView(svc.Selection.SelectedId));
        }

        private void OnResidentsReset(ResidentsReset evt) { DespawnAll(); }

        private void OnActionEnded(ActionEnded evt)
        {
            ResidentView view = GetView(evt.ResidentId);
            if (view != null && view.Agent != null) view.Agent.OnActionEnded(evt);
        }

        private void OnMoodChanged(MoodChanged evt)
        {
            ResidentView view = GetView(evt.ResidentId);
            if (view != null && view.MoodRing != null) view.MoodRing.Refresh();
        }

        private void OnSelectionChanged(SelectionChanged evt) { marker.SetTarget(GetView(evt.ResidentId)); }

        private void OnAwayChanged(ResidentAwayChanged evt)
        {
            ResidentView view = GetView(evt.ResidentId);
            if (view != null) SyncVisibility(view);
        }

        private void OnThoughtShown(ThoughtShown evt)
        {
            ResidentView view = GetView(evt.ResidentId);
            if (view != null && view.MoodRing != null) view.MoodRing.ShowThought(evt.Minutes);
        }

        /// <summary>Shows or hides a view to match <see cref="IResident.IsAway"/>.</summary>
        public void SyncVisibility(ResidentView view)
        {
            if (view == null || view.Resident == null) return;
            view.SetVisible(!view.Resident.IsAway);
        }

        // ------------------------------------------------------------------ spawning

        private void SpawnAll(bool isNewGame)
        {
            if (svc.Residents == null) return;
            IReadOnlyList<IResident> residents = svc.Residents.All;
            int householdIndex = 0;
            int neighbourIndex = 0;
            for (int i = 0; i < residents.Count; i++)
            {
                IResident r = residents[i];
                if (r == null) continue;
                ResidentView view = CreateView(r);
                if (view == null) continue;
                byId[r.Id] = view;
                all.Add(view);
                if (r.IsHousehold) PlaceHousehold(view, r, householdIndex++, isNewGame);
                else PlaceNeighbour(view, r, neighbourIndex++, isNewGame);
                Services.Events.Publish(new ResidentViewSpawned(r.Id));
            }
            HLLog.Info("Residents: spawned " + all.Count + " resident views (" + householdIndex + " household, " + neighbourIndex + " neighbours)");
        }

        private ResidentView CreateView(IResident r)
        {
            GameObject prefab = library != null ? library.Get(r.Appearance) : null;
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, container);
            }
            else
            {
                if (!warnedLibrary)
                {
                    warnedLibrary = true;
                    HLLog.Error("Residents: CharacterLibrary is missing or empty (run HL.EditorTools.ResidentsBuilder.Build); using plain capsules");
                }
                go = CreateFallbackBody();
            }
            var view = go.GetComponent<ResidentView>();
            if (view == null)
            {
                HLLog.Error("Residents: prefab " + go.name + " has no ResidentView");
                Destroy(go);
                return null;
            }
            view.Initialize(r, svc, this, ringSprite);
            return view;
        }

        private GameObject CreateFallbackBody()
        {
            var go = new GameObject("Resident (fallback)");
            go.transform.SetParent(container, false);
            go.tag = Tags.Resident;
            go.layer = Layers.Residents;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.layer = Layers.Residents;
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.5f, GameConstants.ResidentHeight * 0.5f, 0.5f);
            body.transform.localPosition = Vector3.up * (GameConstants.ResidentHeight * 0.5f);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = GameConstants.ResidentHeight;
            capsule.radius = 0.3f;
            capsule.center = Vector3.up * (GameConstants.ResidentHeight * 0.5f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            go.AddComponent<ResidentAnimatorDriver>();
            go.AddComponent<ExposureSampler>();
            go.AddComponent<NeighbourRoutine>();
            go.AddComponent<MoodRing>();
            go.AddComponent<ResidentAgent>();
            go.AddComponent<ResidentView>();
            return go;
        }

        private void PlaceHousehold(ResidentView view, IResident r, int index, bool isNewGame)
        {
            Vector3 position;
            float yaw = r.Yaw;
            bool restored = !isNewGame && r.HasPosition;
            if (restored) position = r.Position;
            else if (svc.Home != null) { position = svc.Home.GetSpawnPoint(index); yaw = svc.Home.YawDegrees + 180f * index; }
            else position = StreetFallbackPoint(index);
            view.SetVisible(true);
            view.Agent.PlaceAt(position, yaw, restored);
            view.Exposure.SampleNow();
        }

        private void PlaceNeighbour(ResidentView view, IResident r, int index, bool isNewGame)
        {
            Vector3 doorPoint, outward;
            bool hasHome = r.HomePosition.sqrMagnitude > 1e-6f;
            if (hasHome)
            {
                doorPoint = r.HomePosition;
                outward = OutwardNear(doorPoint);
                MarkDoorUsed(doorPoint);
            }
            else
            {
                AllocateDoor(r, out doorPoint, out outward);
                r.SetHomePosition(doorPoint);
            }
            NeighbourRoutine routine = view.Routine;
            if (routine != null) routine.SetHome(doorPoint, outward);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;

            if (!isNewGame && r.HasPosition)
            {
                view.SetVisible(!r.IsAway);
                view.Agent.PlaceAt(r.Position, r.Yaw, true);
                if (routine != null && r.IsAway) routine.HoldInside(0f);
                return;
            }

            // new game: everyone starts inside their building and comes out in a staggered stream during the first minutes
            view.Agent.PlaceAt(doorPoint, yaw);
            r.SetPosition(doorPoint, yaw);
            r.SetAway(true);
            view.SetVisible(false);
            if (routine != null) routine.HoldInside(index < 4 ? 0f : (index - 3) * 2.5f + ResidentAgent.Hash01(r.Id, 9) * 2f);
        }

        private Vector3 StreetFallbackPoint(int index)
        {
            if (svc.World != null && svc.World.SelectedHouse != null)
            {
                BuildingInfo house = svc.World.SelectedHouse;
                return house.DoorPosition + house.DoorOutward * (1.5f + index * 0.8f);
            }
            return new Vector3(index, 0f, 0f);
        }

        private void DespawnAll()
        {
            if (all.Count == 0) return;
            marker.SetTarget(null);
            for (int i = 0; i < all.Count; i++)
            {
                var view = all[i] as ResidentView;
                if (view == null) continue;
                int id = view.ResidentId;
                if (view.Agent != null) view.Agent.SetHidden(true);
                Destroy(view.gameObject);
                Services.Events.Publish(new ResidentViewRemoved(id));
            }
            all.Clear();
            byId.Clear();
            for (int i = 0; i < doorUse.Count; i++) doorUse[i] = 0;
        }

        // ------------------------------------------------------------------ doors and tram stops

        private void CacheWorldPoints()
        {
            doors.Clear();
            tramStops.Clear();
            reachableDoors.Clear();
            doorUse.Clear();
            hasStreetNavPoint = false;
            if (svc.World == null) return;
            var allStops = new List<PoiInfo>();
            svc.World.GetPois(PoiKind.TramStop, allStops);

            var allDoors = new List<PoiInfo>();
            svc.World.GetPois(PoiKind.BuildingDoor, allDoors);
            int selectedIndex = -1;
            BuildingInfo house = svc.World.SelectedHouse;
            IReadOnlyList<BuildingInfo> buildings = svc.World.Buildings;
            if (house != null && buildings != null)
            {
                for (int i = 0; i < buildings.Count; i++)
                    if (ReferenceEquals(buildings[i], house) || (buildings[i] != null && buildings[i].OsmId == house.OsmId)) { selectedIndex = i; break; }
                SidewalkPoint near = svc.World.NearestSidewalkPoint(house.DoorPosition);
                selectedHouseS = near != null ? near.S : -1f;
            }
            // Only doors a neighbour can walk from: many OSM doors open onto lawns, yards or outside the baked area
            // (no NavMesh within NavSnapDistance), and some NavMesh patches are islands cut off from the street; a
            // neighbour placed there could never move (every action failed with no_path).
            Vector3 streetPoint;
            bool hasStreetPoint = TryStreetNavPoint(house, out streetPoint);
            hasStreetNavPoint = hasStreetPoint;
            streetNavPoint = streetPoint;
            var unreachable = new List<PoiInfo>();
            for (int i = 0; i < allDoors.Count; i++)
            {
                PoiInfo d = allDoors[i];
                if (d == null || (selectedIndex >= 0 && d.BuildingIndex == selectedIndex)) continue;
                if (ConnectedToStreet(d.Position, hasStreetPoint, streetPoint)) doors.Add(d);
                else unreachable.Add(d);
            }
            if (doors.Count == 0) doors.AddRange(unreachable); // no NavMesh at all (tests without a bake): keep the old behaviour
            reachableDoors.AddRange(doors);
            for (int i = 0; i < allStops.Count; i++)
                if (allStops[i] != null && ConnectedToStreet(allStops[i].Position, hasStreetPoint, streetPoint)) tramStops.Add(allStops[i]);
            if (tramStops.Count == 0) { for (int i = 0; i < allStops.Count; i++) if (allStops[i] != null) tramStops.Add(allStops[i]); }
            float centre = selectedHouseS;
            if (centre >= 0f)
                doors.Sort((a, b) => Mathf.Abs(a.S - centre).CompareTo(Mathf.Abs(b.S - centre)));
            if (doors.Count > NearestDoorCandidates) doors.RemoveRange(NearestDoorCandidates, doors.Count - NearestDoorCandidates);
            for (int i = 0; i < doors.Count; i++) doorUse.Add(0);
            if (doors.Count == 0) HLLog.Warn("Residents: the world has no building doors; neighbours live at pavement points");
        }

        /// <summary>A NavMesh point on the pavement in front of the selected house (or of the first pavement point).</summary>
        private bool TryStreetNavPoint(BuildingInfo house, out Vector3 point)
        {
            point = Vector3.zero;
            IReadOnlyList<SidewalkPoint> points = svc.World.SidewalkPoints;
            SidewalkPoint p = house != null ? svc.World.NearestSidewalkPoint(house.DoorPosition) : null;
            if (p == null && points != null && points.Count > 0) p = points[points.Count / 2];
            if (p == null) return false;
            UnityEngine.AI.NavMeshHit hit;
            if (!UnityEngine.AI.NavMesh.SamplePosition(p.Position, out hit, GameConstants.NavSnapDistance, UnityEngine.AI.NavMesh.AllAreas)) return false;
            point = hit.position;
            return true;
        }

        /// <summary>True when there is NavMesh near <paramref name="position"/> and (if a street point is known) a complete path to it.</summary>
        private static bool ConnectedToStreet(Vector3 position, bool hasStreetPoint, Vector3 streetPoint)
        {
            if (!hasStreetPoint) return NavReach.TrySnap(position, out _);
            return NavReach.IsReachable(position, streetPoint, 0f);
        }

        private bool hasStreetNavPoint;
        private Vector3 streetNavPoint;

        /// <summary>The NavMesh point on the pavement in front of the selected house; every neighbour door and tram stop is
        /// connected to it, so a neighbour that cannot walk there stands on a cut-off NavMesh island.</summary>
        public bool TryStreetPoint(out Vector3 point)
        {
            point = streetNavPoint;
            return hasStreetNavPoint;
        }

        /// <summary>
        /// The pavement point nearest to <paramref name="near"/> (within <paramref name="range"/> metres) that is connected to
        /// the street: where a neighbour stranded on a NavMesh island is put back (it could never walk off the island).
        /// </summary>
        public bool TryRecoveryPoint(Vector3 near, float range, out Vector3 point)
        {
            point = near;
            IReadOnlyList<SidewalkPoint> points = svc.World != null ? svc.World.SidewalkPoints : null;
            if (points == null || !hasStreetNavPoint) return false;
            var order = new List<KeyValuePair<float, Vector3>>();
            float max = range * range;
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i] == null) continue;
                float d = (points[i].Position - near).sqrMagnitude;
                if (d <= max) order.Add(new KeyValuePair<float, Vector3>(d, points[i].Position));
            }
            order.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < order.Count && i < 24; i++)
            {
                Vector3 snapped;
                if (!NavReach.TrySnap(order[i].Value, out snapped)) continue;
                if (!NavReach.IsReachable(snapped, streetNavPoint, 0f)) continue;
                point = snapped;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The nearest door (other than the selected house) within <paramref name="range"/> metres that is connected to the
        /// street: an overheated neighbour far from home ducks into a cool stairwell or shop there (spec 5.1: indoors +1/min).
        /// </summary>
        public bool TryDoorNear(Vector3 near, float range, out Vector3 point)
        {
            point = near;
            float best = range * range;
            bool found = false;
            for (int i = 0; i < reachableDoors.Count; i++)
            {
                PoiInfo d = reachableDoors[i];
                float sq = (d.Position - near).sqrMagnitude;
                if (sq < best) { best = sq; point = d.Position; found = true; }
            }
            return found;
        }

        private void AllocateDoor(IResident r, out Vector3 point, out Vector3 outward)
        {
            if (doors.Count > 0)
            {
                int seed = svc.Simulation != null ? svc.Simulation.Seed : 12345;
                int start = unchecked(seed * 17 + r.Id * 101) % doors.Count;
                if (start < 0) start += doors.Count;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int k = 0; k < doors.Count; k++)
                    {
                        int i = (start + k * 7) % doors.Count;
                        if (doorUse[i] >= MaxNeighboursPerDoor + pass * 4) continue;
                        doorUse[i]++;
                        point = doors[i].Position;
                        outward = doors[i].Forward.sqrMagnitude > 0.0001f ? doors[i].Forward : Vector3.forward;
                        return;
                    }
                }
            }
            // no doors: a pavement point near the home
            outward = Vector3.forward;
            point = StreetFallbackPoint(3 + r.Id % 5);
            if (svc.World != null && svc.World.SidewalkPoints != null && svc.World.SidewalkPoints.Count > 0)
            {
                IReadOnlyList<SidewalkPoint> pts = svc.World.SidewalkPoints;
                point = pts[(r.Id * 37 % pts.Count + pts.Count) % pts.Count].Position;
            }
        }

        private void MarkDoorUsed(Vector3 point)
        {
            for (int i = 0; i < doors.Count; i++)
                if ((doors[i].Position - point).sqrMagnitude < 0.25f) { doorUse[i]++; return; }
        }

        private Vector3 OutwardNear(Vector3 point)
        {
            float best = 4f;
            Vector3 outward = Vector3.forward;
            for (int i = 0; i < doors.Count; i++)
            {
                float d = (doors[i].Position - point).sqrMagnitude;
                if (d < best && doors[i].Forward.sqrMagnitude > 0.0001f) { best = d; outward = doors[i].Forward; }
            }
            return outward;
        }

        /// <summary>Tram stops further than this from a neighbour's door are not used for arrivals: walking is ~1.3 m per game
        /// minute, so a stop 400 m away meant a five-hour walk home.</summary>
        private const float TramStopRange = 120f;

        /// <summary>A tram stop within <see cref="TramStopRange"/> of <paramref name="near"/> (picked by <paramref name="random01"/>), for neighbours arriving by tram.</summary>
        public bool TryTramStopNear(Vector3 near, double random01, out Vector3 point, out Vector3 forward)
        {
            point = near;
            forward = Vector3.forward;
            int count = 0;
            for (int i = 0; i < tramStops.Count; i++) if ((tramStops[i].Position - near).sqrMagnitude < TramStopRange * TramStopRange) count++;
            if (count == 0) return false;
            int pick = Mathf.Clamp((int)(random01 * count), 0, count - 1);
            for (int i = 0; i < tramStops.Count; i++)
            {
                if ((tramStops[i].Position - near).sqrMagnitude >= TramStopRange * TramStopRange) continue;
                if (pick-- > 0) continue;
                PoiInfo stop = tramStops[i];
                point = stop.Position;
                Vector3 f = stop.Forward.sqrMagnitude > 0.0001f ? stop.Forward : stop.Along;
                f.y = 0f;
                forward = f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
                return true;
            }
            return false;
        }
    }
}
