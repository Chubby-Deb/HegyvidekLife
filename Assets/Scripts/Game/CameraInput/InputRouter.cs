using System.Collections.Generic;
using HL.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// Camera-relevant input of one frame, filled by <see cref="InputRouter"/> in Update and read by <see cref="GodCamera"/>
    /// in LateUpdate. Plain values; no allocation.
    /// </summary>
    internal struct CameraInputFrame
    {
        /// <summary>Keyboard pan axis (x = right, y = forward), each −1…1.</summary>
        public Vector2 KeyPan;
        /// <summary>Screen-edge pan axis (x = right, y = forward), each −1…1.</summary>
        public Vector2 EdgePan;
        /// <summary>Keyboard orbit axis: +1 = E (orbit clockwise), −1 = Q.</summary>
        public float KeyOrbit;
        /// <summary>Scroll wheel notches this frame (+ = zoom in).</summary>
        public float ZoomNotches;
        /// <summary>Pointer movement in pixels this frame while dragging with the right button (pan).</summary>
        public Vector2 PanDragPixels;
        /// <summary>Pointer movement in pixels this frame while dragging with the middle button (orbit).</summary>
        public Vector2 OrbitDragPixels;
    }

    /// <summary>
    /// The only reader of keyboard and mouse devices (ARCHITECTURE 8.7). Builds an <see cref="InputActionMap"/> in code,
    /// publishes <see cref="HotkeyPressed"/> and <see cref="PointerClicked"/>, and hands camera input to <see cref="GodCamera"/>.
    /// Implements <see cref="IInputService"/>; registered by <see cref="CameraInputRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputRouter : MonoBehaviour, IInputService
    {
        private struct HotkeyBinding
        {
            public InputAction Action;
            public Hotkey Key;
        }

        private enum DragButton { Primary = 0, Secondary = 1, Middle = 2 }

        private struct ButtonTrack
        {
            public bool Down;
            public bool StartedOverUI;
            public bool Dragging;
            public Vector2 PressPosition;
        }

        [Tooltip("Pixels the pointer may move between press and release and still count as a click.")]
        [SerializeField] private float clickDragThresholdPixels = 6f;
        [Tooltip("Pan when the pointer rests at the screen edge (standalone player only unless enabled for the editor).")]
        [SerializeField] private bool edgePan = true;
        [SerializeField] private bool edgePanInEditor = false;
        [Tooltip("Width of the screen-edge pan band in pixels.")]
        [SerializeField] private float edgePanMarginPixels = 10f;

        private Camera cam;
        private IEventHub hub;

        private InputActionMap map;
        private InputAction pointAction;
        private InputAction scrollAction;
        private InputAction panAction;
        private InputAction orbitAction;
        private InputAction shiftAction;
        private InputAction commandAction;
        private InputAction undoAction;
        private readonly InputAction[] buttonActions = new InputAction[3];
        private HotkeyBinding[] hotkeys;

        private readonly ButtonTrack[] buttons = new ButtonTrack[3];
        private readonly HashSet<string> blockReasons = new HashSet<string>();

        private Vector2 pointer;
        private Vector2 lastPointer;
        private bool pointerOverUI;
        private bool initialised;
        private bool scrollUniform = true;
        private CameraInputFrame frame;

        // ------------------------------------------------------------------ IInputService

        /// <inheritdoc/>
        public Vector2 PointerPosition => pointer;

        /// <inheritdoc/>
        public Ray PointerRay => cam != null ? cam.ScreenPointToRay(new Vector3(pointer.x, pointer.y, 0f)) : new Ray(Vector3.zero, Vector3.forward);

        /// <inheritdoc/>
        public bool IsPointerOverUI => pointerOverUI;

        /// <inheritdoc/>
        public bool IsShiftHeld => shiftAction != null && shiftAction.IsPressed();

        /// <inheritdoc/>
        public void SetBlocked(string reason, bool blocked)
        {
            if (string.IsNullOrEmpty(reason)) reason = "unnamed";
            bool changed = blocked ? blockReasons.Add(reason) : blockReasons.Remove(reason);
            if (changed && blocked)
            {
                // a modal panel opened: end drags in progress and turn held buttons into UI presses (no click, no drag)
                for (int i = 0; i < buttons.Length; i++)
                {
                    buttons[i].Dragging = false;
                    if (buttons[i].Down) buttons[i].StartedOverUI = true;
                }
            }
        }

        // ------------------------------------------------------------------ module-internal

        /// <summary>True while any reason blocks camera keys, world clicks and most hotkeys.</summary>
        internal bool IsBlocked => blockReasons.Count > 0;

        /// <summary>Camera input of the current frame (zero while blocked).</summary>
        internal CameraInputFrame Frame => frame;

        /// <summary>True while the right or middle button drags the camera (hover is suppressed then).</summary>
        internal bool IsCameraDragging => buttons[(int)DragButton.Secondary].Dragging || buttons[(int)DragButton.Middle].Dragging;

        /// <summary>Called once by <see cref="CameraInputRoot"/> right after AddComponent.</summary>
        internal void Init(Camera camera)
        {
            cam = camera;
            if (initialised) return;
            BuildActions();
            initialised = true;
            if (isActiveAndEnabled) map.Enable();
        }

        // ------------------------------------------------------------------ lifecycle

        private void OnEnable()
        {
            if (map != null) map.Enable();
        }

        private void OnDisable()
        {
            if (map != null) map.Disable();
            for (int i = 0; i < buttons.Length; i++) buttons[i] = default;
            frame = default;
        }

        private void Start()
        {
            hub = Services.Events;
            var settings = InputSystem.settings;
            scrollUniform = settings == null || settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms;
            if (cam == null) HLLog.Error("InputRouter has no camera (CameraInputRoot.Init was not called)");
        }

        private void OnDestroy()
        {
            if (map != null)
            {
                map.Disable();
                map.Dispose();
                map = null;
            }
            Services.Unregister<IInputService>(this);
        }

        private void BuildActions()
        {
            map = new InputActionMap("HL.CameraInput");

            pointAction = map.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position");
            scrollAction = map.AddAction("Zoom", InputActionType.PassThrough, "<Mouse>/scroll");
            buttonActions[(int)DragButton.Primary] = map.AddAction("Primary", InputActionType.Button, "<Mouse>/leftButton");
            buttonActions[(int)DragButton.Secondary] = map.AddAction("Secondary", InputActionType.Button, "<Mouse>/rightButton");
            buttonActions[(int)DragButton.Middle] = map.AddAction("Middle", InputActionType.Button, "<Mouse>/middleButton");

            panAction = map.AddAction("Pan", InputActionType.Value);
            panAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            panAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            orbitAction = map.AddAction("Orbit", InputActionType.Value);
            orbitAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/q").With("Positive", "<Keyboard>/e");

            shiftAction = map.AddAction("Shift", InputActionType.PassThrough, "<Keyboard>/shift");
            commandAction = map.AddAction("Command", InputActionType.PassThrough, "<Keyboard>/ctrl");
            commandAction.AddBinding("<Keyboard>/leftMeta");
            commandAction.AddBinding("<Keyboard>/rightMeta");
            undoAction = map.AddAction("UndoRedo", InputActionType.Button, "<Keyboard>/z");

            var list = new List<HotkeyBinding>(20);
            AddHotkey(list, Hotkey.TogglePause, "<Keyboard>/space");
            AddHotkey(list, Hotkey.SpeedNormal, "<Keyboard>/1", "<Keyboard>/numpad1");
            AddHotkey(list, Hotkey.SpeedFast, "<Keyboard>/2", "<Keyboard>/numpad2");
            AddHotkey(list, Hotkey.SpeedUltra, "<Keyboard>/3", "<Keyboard>/numpad3");
            AddHotkey(list, Hotkey.ToggleBuildMode, "<Keyboard>/b");
            AddHotkey(list, Hotkey.ToggleHomeView, "<Keyboard>/f1", "<Keyboard>/home");
            AddHotkey(list, Hotkey.CycleWallMode, "<Keyboard>/v");
            AddHotkey(list, Hotkey.ToggleHeatOverlay, "<Keyboard>/h");
            AddHotkey(list, Hotkey.FollowSelected, "<Keyboard>/f");
            AddHotkey(list, Hotkey.CycleHousehold, "<Keyboard>/tab");
            AddHotkey(list, Hotkey.Rotate, "<Keyboard>/r");
            AddHotkey(list, Hotkey.SellOrDelete, "<Keyboard>/delete", "<Keyboard>/backspace");
            AddHotkey(list, Hotkey.Cancel, "<Keyboard>/escape");
            AddHotkey(list, Hotkey.ToggleHelp, "<Keyboard>/f2");
            AddHotkey(list, Hotkey.QuickSave, "<Keyboard>/f5");
            AddHotkey(list, Hotkey.ToggleJournal, "<Keyboard>/j");
            hotkeys = list.ToArray();
        }

        private void AddHotkey(List<HotkeyBinding> list, Hotkey key, string binding, string extraBinding = null)
        {
            var action = map.AddAction("Hotkey." + key, InputActionType.Button, binding);
            if (extraBinding != null) action.AddBinding(extraBinding);
            list.Add(new HotkeyBinding { Action = action, Key = key });
        }

        // ------------------------------------------------------------------ per frame

        private void Update()
        {
            if (!initialised) return;
            if (hub == null) hub = Services.Events;

            lastPointer = pointer;
            pointer = pointAction.ReadValue<Vector2>();
            pointerOverUI = QueryPointerOverUI();

            bool typing = IsTextFieldFocused();
            bool blocked = IsBlocked;

            frame = default;
            UpdateButtons(blocked);
            DispatchHotkeys(typing, blocked);

            if (blocked) return;

            if (!typing)
            {
                frame.KeyPan = Vector2.ClampMagnitude(panAction.ReadValue<Vector2>(), 1f);
                frame.KeyOrbit = Mathf.Clamp(orbitAction.ReadValue<float>(), -1f, 1f);
            }

            if (!pointerOverUI)
            {
                float scrollY = scrollAction.ReadValue<Vector2>().y;
                if (!scrollUniform) scrollY /= 120f;
                frame.ZoomNotches = Mathf.Clamp(scrollY, -10f, 10f);
            }

            Vector2 delta = pointer - lastPointer;
            if (buttons[(int)DragButton.Secondary].Dragging) frame.PanDragPixels = delta;
            if (buttons[(int)DragButton.Middle].Dragging) frame.OrbitDragPixels = delta;

            frame.EdgePan = ComputeEdgePan();
        }

        private void UpdateButtons(bool blocked)
        {
            float thresholdSq = clickDragThresholdPixels * clickDragThresholdPixels;
            for (int i = 0; i < buttons.Length; i++)
            {
                var action = buttonActions[i];
                ref ButtonTrack b = ref buttons[i];

                if (action.WasPressedThisFrame())
                {
                    b.Down = true;
                    b.Dragging = false;
                    b.StartedOverUI = pointerOverUI || blocked;
                    b.PressPosition = pointer;
                }

                if (b.Down && !b.Dragging && !b.StartedOverUI && (pointer - b.PressPosition).sqrMagnitude > thresholdSq)
                {
                    b.Dragging = true;
                }

                if (b.Down && (action.WasReleasedThisFrame() || !action.IsPressed()))
                {
                    bool click = !b.Dragging && !b.StartedOverUI && !blocked && !pointerOverUI;
                    b.Down = false;
                    b.Dragging = false;
                    if (click) hub.Publish(new PointerClicked((PointerButton)i, pointer));
                }
            }
        }

        private void DispatchHotkeys(bool typing, bool blocked)
        {
            if (typing) return; // text fields own the keyboard

            for (int i = 0; i < hotkeys.Length; i++)
            {
                if (!hotkeys[i].Action.WasPressedThisFrame()) continue;
                Hotkey key = hotkeys[i].Key;
                if (blocked && key != Hotkey.Cancel && key != Hotkey.ToggleHelp) continue;
                hub.Publish(new HotkeyPressed(key));
            }

            if (!blocked && undoAction.WasPressedThisFrame() && commandAction.IsPressed())
            {
                hub.Publish(new HotkeyPressed(shiftAction.IsPressed() ? Hotkey.Redo : Hotkey.Undo));
            }
        }

        private Vector2 ComputeEdgePan()
        {
            if (!edgePan) return Vector2.zero;
            if (Application.isEditor && !edgePanInEditor) return Vector2.zero;
            if (!Application.isFocused || pointerOverUI) return Vector2.zero;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i].Down) return Vector2.zero;

            float w = Screen.width, h = Screen.height;
            // only while the pointer is really inside the window (the last position stays put when it leaves)
            if (pointer.x < 0.5f || pointer.y < 0.5f || pointer.x > w - 1.5f || pointer.y > h - 1.5f) return Vector2.zero;

            float m = Mathf.Max(1f, edgePanMarginPixels);
            Vector2 v = Vector2.zero;
            if (pointer.x < m) v.x = -1f + pointer.x / m;
            else if (pointer.x > w - m) v.x = 1f - (w - pointer.x) / m;
            if (pointer.y < m) v.y = -1f + pointer.y / m;
            else if (pointer.y > h - m) v.y = 1f - (h - pointer.y) / m;
            return Vector2.ClampMagnitude(v, 1f);
        }

        private static bool QueryPointerOverUI()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        private static bool IsTextFieldFocused()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var selected = es.currentSelectedGameObject;
            if (selected == null) return false;
            if (selected.TryGetComponent(out TMP_InputField tmp) && tmp.isFocused) return true;
            if (selected.TryGetComponent(out UnityEngine.UI.InputField legacy) && legacy.isFocused) return true;
            return false;
        }
    }
}
