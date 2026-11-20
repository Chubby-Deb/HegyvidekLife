using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// Turns primary world clicks in live mode into selection or a context-menu request (ARCHITECTURE 8.3):
    /// a resident is selected when nothing is selected, when it is a household member, or when the current selection is a
    /// neighbour; otherwise, with a household member selected, <see cref="ContextMenuRequested"/> is published for the
    /// clicked ground point, smart object, resident or home shell. M8 builds the options with
    /// <see cref="IInteractionMenu.BuildOptions"/> and closes the menu on a secondary click or Escape.
    /// Ignores clicks over the UI (InputRouter does not publish them), while input is blocked, while build mode is active
    /// and outside <see cref="GamePhase.Playing"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClickResolver : MonoBehaviour
    {
        private InputRouter input;
        private SelectionService selection;
        private ClickRaycaster raycaster;
        private Camera cam;

        private IResidentRegistry residents;
        private IGameFlow flow;
        private IBuildService build;
        private bool buildActive;

        private Action<PointerClicked> onPointerClicked;
        private Action<BuildModeChanged> onBuildModeChanged;

        /// <summary>Called once by <see cref="CameraInputRoot"/> right after AddComponent.</summary>
        internal void Init(Camera camera, InputRouter router, SelectionService selectionService, ClickRaycaster sharedRaycaster)
        {
            cam = camera;
            input = router;
            selection = selectionService;
            raycaster = sharedRaycaster;
        }

        /// <summary>True while build mode is active (no selection or context clicks then).</summary>
        internal bool BuildActive => buildActive || (build != null && build.IsActive);

        /// <summary>True when world clicks and hover apply: playing (or no game flow registered) and not in build mode.</summary>
        internal bool LiveModeActive
        {
            get
            {
                if (BuildActive) return false;
                if (flow == null) Services.TryGet(out flow);
                return flow == null || flow.Phase == GamePhase.Playing;
            }
        }

        private void Start()
        {
            if (!Services.TryGet(out residents)) HLLog.Error("ClickResolver: IResidentRegistry is not registered; clicks on residents are ignored");
            Services.TryGet(out flow);
            Services.TryGet(out build);
            if (build != null) buildActive = build.IsActive;

            var hub = Services.Events;
            onPointerClicked = OnPointerClicked;
            onBuildModeChanged = e => buildActive = e.Active;
            hub.Subscribe(onPointerClicked);
            hub.Subscribe(onBuildModeChanged);
        }

        private void OnDestroy()
        {
            var hub = Services.Events;
            if (onPointerClicked != null) hub.Unsubscribe(onPointerClicked);
            if (onBuildModeChanged != null) hub.Unsubscribe(onBuildModeChanged);
        }

        private void OnPointerClicked(PointerClicked e)
        {
            if (e.Button != PointerButton.Primary) return;
            if (cam == null || raycaster == null || selection == null) return;
            if (input != null && (input.IsBlocked || input.IsPointerOverUI)) return;
            if (build == null) Services.TryGet(out build);
            if (!LiveModeActive) return;

            Ray ray = cam.ScreenPointToRay(new Vector3(e.ScreenPosition.x, e.ScreenPosition.y, 0f));
            raycaster.ClearCache(); // a click always resolves fresh
            if (!raycaster.Resolve(ray, false, out ClickHit hit)) return;

            if (hit.Kind == ClickTargetKind.Resident)
            {
                if (residents == null && !Services.TryGet(out residents)) return;
                IResident target = residents.Get(hit.Id);
                if (target == null || target.IsAway) return;

                bool select = selection.SelectedId == 0 || target.IsHousehold || !selection.CanControlSelected;
                if (select)
                {
                    selection.Select(hit.Id);
                    return;
                }
            }

            if (!selection.CanControlSelected) return; // neighbours are view-only; nothing to order

            var request = new ContextMenuRequest
            {
                ActorId = selection.SelectedId,
                TargetKind = hit.Kind,
                TargetId = hit.Kind == ClickTargetKind.Ground || hit.Kind == ClickTargetKind.HomeShell ? 0 : hit.Id,
                WorldPoint = hit.Point,
                ScreenPoint = e.ScreenPosition
            };
            Services.Events.Publish(new ContextMenuRequested(request));
        }
    }
}
