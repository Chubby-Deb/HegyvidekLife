using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Root component of Assets/Generated/World/WorldRoot.prefab (M2). In Awake registers <see cref="IWorldData"/> (its
    /// <see cref="WorldDataAsset"/>), <see cref="IWorldView"/> (itself) and <see cref="IHeatService"/> (its
    /// <see cref="HeatService"/>). In Start registers the street smart objects (benches, tram shelters, café tables) in
    /// <see cref="ISmartObjectRegistry"/> with <see cref="SmartObject.OwnerRef"/> = POI id, binds their click colliders and
    /// hands them to the heat service for exposure updates. Owns the visibility of the selected house's shell.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    [DisallowMultipleComponent]
    public sealed class WorldRoot : MonoBehaviour, IWorldView
    {
        [SerializeField] private WorldDataAsset data;
        [SerializeField] private HeatService heat;
        [SerializeField] private GameObject shell;
        [SerializeField] private HomeShellClickTarget shellClick;
        [SerializeField] private StreetObjectClickTarget[] streetClickTargets = new StreetObjectClickTarget[0];

        private Renderer[] shellRenderers = new Renderer[0];
        private bool shellVisible = true;
        private ISmartObjectRegistry registry;
        private readonly List<int> registeredIds = new List<int>();

        /// <summary>The world data asset (also registered as <see cref="IWorldData"/>).</summary>
        public WorldDataAsset Data { get { return data; } }
        /// <summary>The heat service on this prefab.</summary>
        public HeatService Heat { get { return heat; } }
        /// <summary>The selected house's exported shell (tag HomeShell).</summary>
        public GameObject Shell { get { return shell; } }

        /// <inheritdoc/>
        public bool HomeShellVisible { get { return shellVisible; } }

        private void Awake()
        {
            if (heat == null) heat = GetComponent<HeatService>();
            if (data != null) Services.Register<IWorldData>(data);
            else HLLog.Error("WorldRoot has no WorldDataAsset; IWorldData is not available (run HL.EditorTools.WorldBuilder.Build)");
            Services.Register<IWorldView>(this);
            if (heat != null) Services.Register<IHeatService>(heat);
            else HLLog.Error("WorldRoot has no HeatService; IHeatService is not available");

            if (shell != null) shellRenderers = shell.GetComponentsInChildren<Renderer>(true);
            else HLLog.Warn("WorldRoot: the selected house shell is missing; home view cannot hide it");
        }

        private void Start()
        {
            RegisterStreetObjects();
        }

        private void OnDestroy()
        {
            if (registry != null)
            {
                for (int i = 0; i < registeredIds.Count; i++) registry.Unregister(registeredIds[i]);
            }
            registeredIds.Clear();
            if (heat != null) heat.ClearStreetObjects();
            if (data != null) Services.Unregister<IWorldData>(data);
            Services.Unregister<IWorldView>(this);
            if (heat != null) Services.Unregister<IHeatService>(heat);
        }

        private void RegisterStreetObjects()
        {
            if (data == null) return;
            if (!Services.TryGet(out registry))
            {
                HLLog.Error("WorldRoot: ISmartObjectRegistry is not registered; benches, shelters and café tables are not usable");
                return;
            }
            IReadOnlyList<StreetObjectDef> defs = data.StreetObjects;
            var idByDefinition = new int[defs.Count];
            for (int i = 0; i < defs.Count; i++)
            {
                StreetObjectDef def = defs[i];
                var slots = new SmartSlot[def.Slots.Count];
                for (int k = 0; k < slots.Length; k++)
                {
                    StreetSlotDef s = def.Slots[k];
                    slots[k] = new SmartSlot { ApproachPosition = s.Approach, UsePosition = s.Use, UseYaw = s.Yaw, Posture = s.Posture, OccupantId = 0 };
                }
                var so = new SmartObject
                {
                    Kind = def.Kind,
                    DisplayName = def.DisplayName,
                    Position = def.Position,
                    Exposure = heat != null ? heat.SampleOutdoor(def.Position + Vector3.up * def.SampleHeight) : SunExposure.Shade,
                    RoomId = -1,
                    OwnerRef = def.PoiId,
                    Slots = slots,
                    Interactions = null
                };
                int id = registry.Register(so);
                idByDefinition[i] = id;
                if (id != 0)
                {
                    registeredIds.Add(id);
                    if (heat != null) heat.TrackStreetObject(so, def.SampleHeight);
                }
            }
            int bound = 0;
            for (int i = 0; i < streetClickTargets.Length; i++)
            {
                StreetObjectClickTarget target = streetClickTargets[i];
                if (target == null) continue;
                int index = target.DefinitionIndex;
                if (index >= 0 && index < idByDefinition.Length) { target.Bind(idByDefinition[index]); bound++; }
            }
            HLLog.Info("World: registered " + registeredIds.Count + " street smart objects, " + bound + " click targets bound");
        }

        /// <inheritdoc/>
        public void SetHomeShellVisible(bool visible)
        {
            shellVisible = visible;
            for (int i = 0; i < shellRenderers.Length; i++)
            {
                if (shellRenderers[i] != null) shellRenderers[i].enabled = visible;
            }
            if (shellClick != null && shellClick.ClickCollider != null) shellClick.ClickCollider.enabled = visible;
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(WorldDataAsset worldData, HeatService heatService, GameObject shellObject, HomeShellClickTarget shellTarget, StreetObjectClickTarget[] clickTargets)
        {
            data = worldData;
            heat = heatService;
            shell = shellObject;
            shellClick = shellTarget;
            streetClickTargets = clickTargets ?? new StreetObjectClickTarget[0];
        }
    }
}
