using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Street view ↔ home view switching (spec 5.5, architecture 8.5). Handles the hotkeys ToggleHomeView (F1/Home) and
    /// CycleWallMode (V) and switches home view on automatically when the camera zooms onto the house and off when it
    /// pulls far away (never while build mode is on). A manual "off" near the house is respected until the camera has
    /// left the house once; a manual (or build-mode) "on" from far away is not undone while the camera glides in.
    /// Lives on the HomeRoot prefab next to <see cref="HomeRoot"/>.
    /// </summary>
    public sealed class HomeViewSwitch : MonoBehaviour
    {
        [SerializeField] private HomeRoot home;
        [SerializeField] private bool autoSwitch = true;
        [Tooltip("Camera distance (zoom) at or below which home view turns on when the pivot is over the flat.")]
        [SerializeField] private float enterDistance = 26f;
        [Tooltip("Camera distance above which home view turns off again.")]
        [SerializeField] private float leaveDistance = 55f;
        [Tooltip("Extra radius around the flat in which the pivot counts as over the house (enter).")]
        [SerializeField] private float enterMargin = 4f;
        [Tooltip("Extra radius around the flat beyond which the pivot counts as away from the house (leave).")]
        [SerializeField] private float leaveMargin = 16f;

        private ICameraRig rig;
        private IBuildService build;
        private bool subscribed;
        private bool switching;
        private bool suppressAutoEnter;
        private bool holdUntilClose;

        /// <summary>Editor set-up. Called by HL.EditorTools.HomeBuilder only.</summary>
        public void Configure(HomeRoot owner) { home = owner; }

        private void Awake()
        {
            if (home == null) home = GetComponent<HomeRoot>();
        }

        private void Start()
        {
            if (home == null) { HLLog.Error("HomeViewSwitch has no HomeRoot"); enabled = false; return; }
            Services.Events.Subscribe<HotkeyPressed>(OnHotkey);
            Services.Events.Subscribe<HomeViewChanged>(OnHomeViewChanged);
            subscribed = true;
            if (!Services.TryGet(out rig)) HLLog.Warn("ICameraRig not registered at Start; automatic home view waits for it");
        }

        private void OnDestroy()
        {
            if (!subscribed) return;
            Services.Events.Unsubscribe<HotkeyPressed>(OnHotkey);
            Services.Events.Unsubscribe<HomeViewChanged>(OnHomeViewChanged);
        }

        private bool BuildActive()
        {
            if (build == null) Services.TryGet(out build);
            return build != null && build.IsActive;
        }

        private void OnHotkey(HotkeyPressed e)
        {
            if (e.Key == Hotkey.ToggleHomeView)
            {
                if (home.IsHomeView)
                {
                    if (BuildActive()) return; // build mode needs home view; leave build mode first
                    Switch(false);
                    suppressAutoEnter = true;
                }
                else
                {
                    Switch(true);
                    holdUntilClose = true;
                    if (rig != null || Services.TryGet(out rig)) rig.FocusHome();
                }
            }
            else if (e.Key == Hotkey.CycleWallMode)
            {
                WallViewMode next = home.WallMode == WallViewMode.Up ? WallViewMode.CutAway
                                  : home.WallMode == WallViewMode.CutAway ? WallViewMode.Down : WallViewMode.Up;
                home.SetWallMode(next);
            }
        }

        private void OnHomeViewChanged(HomeViewChanged e)
        {
            if (switching) return;
            // switched by someone else (build mode, HUD button)
            if (e.Active) holdUntilClose = true;
            else suppressAutoEnter = true;
        }

        private void Switch(bool on)
        {
            switching = true;
            try { home.SetHomeView(on); }
            finally { switching = false; }
        }

        private void Update()
        {
            if (!autoSwitch || home == null) return;
            if (rig == null && !Services.TryGet(out rig)) return;

            Vector3 pivot = rig.Pivot;
            Vector3 focus = home.FocusPoint;
            float dx = pivot.x - focus.x, dz = pivot.z - focus.z;
            float planar = Mathf.Sqrt(dx * dx + dz * dz);
            Vector2 size = home.LocalSize;
            float radius = 0.5f * Mathf.Max(size.x, size.y);
            float zoom = rig.Distance;
            bool close = planar <= radius + enterMargin && zoom <= enterDistance;
            bool far = planar > radius + leaveMargin || zoom > leaveDistance;

            if (close) holdUntilClose = false;
            if (!home.IsHomeView)
            {
                if (close && !suppressAutoEnter) Switch(true);
            }
            else if (far && !holdUntilClose && !BuildActive())
            {
                Switch(false);
            }
            if (!close) suppressAutoEnter = suppressAutoEnter && !far;
        }
    }
}
