using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// EDU-3 street interactions (docs/edu/requests/EDU-3-street-interactions.md). Owns the <see cref="StreetModel"/>, defines
    /// the street actions in the interaction library (never autonomous), places one <see cref="StreetPlotView"/> per plot in
    /// front of the home and its neighbours, registers the grass strip, yard, gutter and attractants as smart objects, applies
    /// completed actions, the nightly boar roll, the 17:00 summer storm and the autumn voucher, and saves through
    /// <see cref="IStreetService"/>.
    /// </summary>
    public sealed class StreetService : MonoBehaviour, IStreetService
    {
        /// <summary>Metres between plots when the world has too few neighbouring houses.</summary>
        public const float FallbackSpacing = 14f;

        private StreetModel model;
        private IEventHub hub;
        private IClock clock;
        private ISmartObjectRegistry registry;
        private readonly List<StreetPlotView> views = new List<StreetPlotView>();
        private readonly List<StreetTarget> targets = new List<StreetTarget>();
        private readonly Dictionary<int, StreetTarget> byObject = new Dictionary<int, StreetTarget>();
        private readonly List<int> registered = new List<int>();
        private bool built, subscribed, storming;
        private int stormDay;

        /// <summary>The state (tests).</summary>
        public StreetModel Model { get { EnsureModel(); return model; } }
        /// <summary>Plot views in plot order (tests).</summary>
        public IReadOnlyList<StreetPlotView> Views { get { return views; } }
        /// <summary>Click targets (tests).</summary>
        public IReadOnlyList<StreetTarget> Targets { get { return targets; } }
        /// <summary>True while the storm's water shows (17:00 to 18:00 of a summer day).</summary>
        public bool Storming { get { return storming; } }

        private void Awake() { EnsureModel(); }

        private void EnsureModel()
        {
            if (model != null) return;
            StreetData data = StreetData.Load();
            StreetPlots plots = StreetPlots.Load();
            model = new StreetModel(data, plots);
            if (data == null || plots == null) HLLog.Warn("EDU-3: street data or plots missing; the street interactions are off");
        }

        private void Start()
        {
            if (!Services.TryGet(out hub)) { HLLog.Error("StreetService: no event hub"); return; }
            ISimulation sim;
            if (Services.TryGet(out sim)) clock = sim.Clock;
            hub.Subscribe<ActionEnded>(OnActionEnded);
            hub.Subscribe<HourChanged>(OnHour);
            hub.Subscribe<DayChanged>(OnDay);
            hub.Subscribe<GameStarted>(OnGameStarted);
            subscribed = true;
            DefineInteractions();
            Build();
        }

        private void OnDestroy()
        {
            if (subscribed && hub != null)
            {
                hub.Unsubscribe<ActionEnded>(OnActionEnded);
                hub.Unsubscribe<HourChanged>(OnHour);
                hub.Unsubscribe<DayChanged>(OnDay);
                hub.Unsubscribe<GameStarted>(OnGameStarted);
            }
            if (registry != null) for (int i = 0; i < registered.Count; i++) registry.Unregister(registered[i]);
            registered.Clear();
        }

        private int Day { get { return clock != null ? clock.Day : 1; } }

        // ---------- set-up ----------

        private void DefineInteractions()
        {
            IInteractionLibrary lib;
            if (model.Data == null || !Services.TryGet(out lib)) return;
            var library = lib as InteractionLibrary;
            if (library == null) { HLLog.Error("StreetService: the interaction library cannot take data-driven actions"); return; }
            int home = Mathf.Max(0, model.HouseholdPlot);
            foreach (StreetData.Interaction it in model.Data.interactions)
            {
                if (it == null || it.actions == null) continue;
                foreach (StreetData.Action a in it.actions)
                {
                    library.Define(new InteractionDef
                    {
                        Id = StreetModel.Prefix + a.id,
                        Label = a.label_hu,
                        DurationMinutes = Mathf.Max(1f, a.hours * 60f),
                        Anim = ResidentAnim.Use,
                        IconKey = IconKeys.Interaction(InteractionIds.WaterPlant), // a gardening icon, not the unknown-id fallback (Art QA fix 8)
                        Gains = new NeedDelta[0],
                        Cost = model.Count > 0 ? model.Price(home, a) : 0,
                        AllowAutonomy = false
                    });
                }
            }
        }

        private void Build()
        {
            if (built || model.Count == 0) return;
            IWorldData world;
            if (!Services.TryGet(out world) || world.SelectedHouse == null) { HLLog.Warn("EDU-3: no world data; street plots not placed"); return; }
            Services.TryGet(out registry);
            built = true;

            Vector3 along = AlongStreet(world);
            List<BuildingInfo> houses = PlotHouses(world, along);
            var root = new GameObject("StreetPlots").transform;
            root.SetParent(transform, false);
            int home = model.HouseholdPlot;
            for (int i = 0; i < model.Count; i++)
            {
                Vector3 origin, forward;
                Frame(houses[i], world.SelectedHouse, along, i - home, out origin, out forward);
                var go = new GameObject("Plot_" + model.Area(i).id);
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(forward, Vector3.up));
                StreetPlotView view = go.AddComponent<StreetPlotView>();
                view.Build(i == home);
                views.Add(view);
                bool own = i == home;
                if (own)
                {
                    AddTarget(i, SmartObjectKind.GrassStrip, view.Grass, "mowing");
                    AddTarget(i, SmartObjectKind.YardSurface, view.Yard, "rainwater", "unseal_gravel", "unseal_grassgrid");
                    AddTarget(i, SmartObjectKind.Gutter, view.Gutter, "rainwater", "rain_barrel", "water_from_barrel");
                }
                else if (model.Area(i).situation == "paved_yard")
                    AddTarget(i, SmartObjectKind.Gutter, view.Gutter, "rainwater", "rain_barrel"); // EDU-2 Help on the neighbour's plot
                AddTarget(i, SmartObjectKind.Attractant, view.AttractantArea, "boar_attractants");
            }
            RefreshAll();
            HLLog.Info("EDU-3: " + model.Count + " street plots placed, " + registered.Count + " street targets registered");
        }

        private void AddTarget(int plot, SmartObjectKind kind, Transform t, string interaction, params string[] only)
        {
            var ids = new List<string>();
            StreetData.Interaction it = model.Data != null ? model.Data.Find(interaction) : null;
            if (it != null && it.actions != null)
                foreach (StreetData.Action a in it.actions)
                    if (only.Length == 0 || System.Array.IndexOf(only, a.id) >= 0) ids.Add(StreetModel.Prefix + a.id);
            Vector3 use = t.position + t.parent.forward * 0.9f;
            var so = new SmartObject
            {
                Kind = kind,
                DisplayName = kind.ToString(),
                Position = t.position,
                RoomId = -1,
                OwnerRef = plot,
                Slots = new[] // two: EDU-2 Help does the action with the neighbour
                {
                    new SmartSlot { ApproachPosition = use, UsePosition = use, UseYaw = Quaternion.LookRotation(-t.parent.forward).eulerAngles.y, Posture = Posture.Standing },
                    new SmartSlot { ApproachPosition = use + t.parent.right * 0.8f, UsePosition = use + t.parent.right * 0.8f, UseYaw = Quaternion.LookRotation(-t.parent.forward).eulerAngles.y, Posture = Posture.Standing }
                },
                Interactions = ids.ToArray()
            };
            int id = registry != null ? registry.Register(so) : 0;
            if (id != 0) registered.Add(id);
            StreetTarget target = t.gameObject.AddComponent<StreetTarget>();
            target.Configure(this, plot, kind, id, t.GetComponent<Collider>());
            targets.Add(target);
            if (id != 0) byObject[id] = target;
        }

        private static Vector3 AlongStreet(IWorldData world)
        {
            IReadOnlyList<StreetStation> st = world.Stations;
            if (st == null || st.Count < 2) return Vector3.forward;
            Vector3 d = st[st.Count - 1].Position - st[0].Position;
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }

        /// <summary>The house of each plot: the home for the household's plot, the nearest front houses south and north for the others.</summary>
        private List<BuildingInfo> PlotHouses(IWorldData world, Vector3 along)
        {
            BuildingInfo homeHouse = world.SelectedHouse;
            Vector3 h = homeHouse.HasDoor ? homeHouse.DoorPosition : Centroid(homeHouse);
            var south = new List<BuildingInfo>();
            var north = new List<BuildingInfo>();
            foreach (BuildingInfo b in world.Buildings)
            {
                if (b == null || b == homeHouse || !b.Front || !b.HasDoor || b.OsmId == homeHouse.OsmId) continue;
                if (Mathf.Abs(Vector3.Dot(b.DoorPosition - h, Vector3.Cross(Vector3.up, along))) > 8f) continue; // other side of the street
                float s = Vector3.Dot(b.DoorPosition - h, along);
                if (Mathf.Abs(s) < 4f || Mathf.Abs(s) > 120f) continue;
                (s < 0f ? south : north).Add(b);
            }
            south.Sort((a, b) => Vector3.Distance(a.DoorPosition, h).CompareTo(Vector3.Distance(b.DoorPosition, h)));
            north.Sort((a, b) => Vector3.Distance(a.DoorPosition, h).CompareTo(Vector3.Distance(b.DoorPosition, h)));
            var result = new List<BuildingInfo>();
            int home = model.HouseholdPlot;
            for (int i = 0; i < model.Count; i++)
            {
                int k = i - home;
                if (k == 0) result.Add(homeHouse);
                else if (k < 0) result.Add(-k - 1 < south.Count ? south[-k - 1] : null);
                else result.Add(k - 1 < north.Count ? north[k - 1] : null);
            }
            return result;
        }

        private static void Frame(BuildingInfo house, BuildingInfo homeHouse, Vector3 along, int offset, out Vector3 origin, out Vector3 forward)
        {
            BuildingInfo b = house ?? homeHouse;
            Vector3 door = b.HasDoor ? b.DoorPosition : Centroid(b);
            forward = door - Centroid(b);
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.Cross(along, Vector3.up);
            origin = door;
            origin.y = b.GroundY;
            if (house == null) origin += along * (offset * FallbackSpacing);
        }

        private static Vector3 Centroid(BuildingInfo b)
        {
            if (b.Footprint == null || b.Footprint.Length == 0) return b.DoorPosition;
            Vector3 c = Vector3.zero;
            foreach (Vector3 p in b.Footprint) c += p;
            return c / b.Footprint.Length;
        }

        // ---------- events ----------

        private void OnGameStarted(GameStarted e)
        {
            if (!e.IsNewGame) return;
            model.Reset();
            storming = false;
            RefreshAll();
        }

        private void OnActionEnded(ActionEnded e)
        {
            if (e.State != ActionState.Completed || e.Action == null) return;
            ActionRequest r = e.Action.Request;
            if (r.Kind != ActionKind.UseObject || r.InteractionId == null || !r.InteractionId.StartsWith(StreetModel.Prefix)) return;
            StreetTarget t;
            if (!byObject.TryGetValue(r.SmartObjectId, out t)) return;
            if (model.Apply(t.Plot, r.InteractionId.Substring(StreetModel.Prefix.Length))) Refresh(t.Plot);
        }

        private void OnHour(HourChanged e)
        {
            if (e.Hour == StreetModel.StormHour && StreetModel.IsStormDay(e.Day))
            {
                model.Storm(e.Day);
                storming = true;
                stormDay = e.Day;
                RefreshAll();
            }
            else if (storming && (e.Hour != StreetModel.StormHour || e.Day != stormDay))
            {
                storming = false;
                RefreshAll();
            }
            if (e.Hour == StreetModel.VoucherHour) GrantVoucher(e.Day);
        }

        private void OnDay(DayChanged e)
        {
            model.NewDay(e.Day);
            RefreshAll();
        }

        /// <summary>Decides the autumn voucher; the letter adds the money (EDU-3 §3, O3 = A).</summary>
        public int GrantVoucher(int day)
        {
            int criteria;
            int amount = model.DecideVoucher(day, out criteria);
            if (amount <= 0) return 0;
            IEconomy economy;
            if (Services.TryGet(out economy)) economy.Earn(amount, "Kertemben a természet utalvány");
            if (hub != null) hub.Publish(new StreetVoucherGranted(amount, criteria));
            HLLog.Info("EDU-3: voucher letter " + amount + " Ft (" + criteria + " criteria)");
            return amount;
        }

        // ---------- show ----------

        /// <summary>The click target of a plot and kind, or null (EDU-2 Help).</summary>
        public StreetTarget TargetOf(int plot, SmartObjectKind kind)
        {
            foreach (StreetTarget t in targets) if (t.Plot == plot && t.Kind == kind) return t;
            return null;
        }

        /// <summary>Re-shows a plot after an outside change to the model (EDU-2 schemes).</summary>
        public void RefreshPlot(int plot) { if (plot >= 0 && plot < model.Count) Refresh(plot); }

        /// <summary>Hover text of a target (state words and card ids).</summary>
        public string Hover(int plot, SmartObjectKind kind) { return model.Hover(plot, kind, Day); }

        /// <summary>Updates every plot's look and menu availability.</summary>
        public void RefreshAll() { for (int i = 0; i < model.Count; i++) Refresh(i); }

        private void Refresh(int plot)
        {
            if (plot < views.Count && views[plot] != null)
            {
                StreetPlotSave p = model.Plot(plot);
                views[plot].Show(p, model.Visitors(plot, Day), model.VisitorsShown(Day), storming, model.BarrelCapacity, StreetPlotView.SurfaceColour(p.Surface));
            }
            for (int i = 0; i < targets.Count; i++)
            {
                StreetTarget t = targets[i];
                if (t.Plot != plot || registry == null) continue;
                SmartObject so = registry.Get(t.SmartObjectId);
                if (so == null || so.Interactions == null) continue;
                foreach (string id in so.Interactions) so.SetAvailable(id, model.Available(plot, id.Substring(StreetModel.Prefix.Length)));
            }
            if (hub != null) hub.Publish(new StreetPlotChanged(plot));
        }

        // ---------- save ----------

        /// <inheritdoc/>
        public StreetStateSave Capture() { return model.Capture(); }

        /// <inheritdoc/>
        public void Restore(StreetStateSave save)
        {
            model.Restore(save);
            storming = false;
            RefreshAll();
        }
    }
}
