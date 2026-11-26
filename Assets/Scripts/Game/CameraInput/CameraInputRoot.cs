using System;
using HL.Contracts;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// Module root of M5 (camera and input), on the "CameraRig" scene object (added by M9's SceneBuilder through
    /// <c>ModuleBuildRunner.AddGameComponent(go, GeneratedPaths.CameraInputRootType)</c>; M5 has no prefab or builder).
    /// In Awake it creates the child "Main Camera" (tag MainCamera, Camera + UniversalAdditionalCameraData + AudioListener),
    /// adds <see cref="InputRouter"/>, <see cref="GodCamera"/>, <see cref="SelectionService"/>, <see cref="ClickResolver"/>
    /// and <see cref="HoverHighlighter"/>, and registers <see cref="ICameraRig"/>, <see cref="IInputService"/> and
    /// <see cref="ISelectionService"/>. It handles the hotkeys M5 owns (FollowSelected, CycleHousehold) and, on
    /// <see cref="GameStarted"/>, selects the first household member and focuses the flat.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    [DisallowMultipleComponent]
    public sealed class CameraInputRoot : MonoBehaviour
    {
        /// <summary>Name of the camera child object.</summary>
        public const string CameraObjectName = "Main Camera";

        [SerializeField] private float fieldOfView = 50f;
        [SerializeField] private float nearClip = 0.1f;
        [Tooltip("Spec 6: far plane 450–600 m, hidden by M2's fog.")]
        [SerializeField] private float farClip = 600f;

        private Camera cam;
        private InputRouter router;
        private GodCamera godCamera;
        private SelectionService selection;
        private ClickResolver clickResolver;
        private HoverHighlighter hover;

        private IResidentRegistry residents;
        private IResidentViews views;

        private Action<GameStarted> onGameStarted;
        private Action<HotkeyPressed> onHotkey;
        private Action<ResidentViewRemoved> onViewRemoved;
        private Action<ResidentsReset> onResidentsReset;

        /// <summary>The created main camera.</summary>
        public Camera MainCamera => cam;

        private void Awake()
        {
            cam = CreateCamera();

            router = GetOrAdd<InputRouter>();
            godCamera = GetOrAdd<GodCamera>();
            selection = GetOrAdd<SelectionService>();
            clickResolver = GetOrAdd<ClickResolver>();
            hover = GetOrAdd<HoverHighlighter>();

            var raycaster = new ClickRaycaster();
            router.Init(cam);
            godCamera.Init(cam, router);
            clickResolver.Init(cam, router, selection, raycaster);
            hover.Init(cam, router, clickResolver, raycaster);

            Services.Register<ICameraRig>(godCamera);
            Services.Register<IInputService>(router);
            Services.Register<ISelectionService>(selection);
        }

        private void Start()
        {
            Services.TryGet(out residents);
            if (!Services.TryGet(out views)) HLLog.Warn("CameraInputRoot: IResidentViews is not registered; follow and focus on residents are unavailable");

            var hub = Services.Events;
            onGameStarted = OnGameStarted;
            onHotkey = OnHotkey;
            onViewRemoved = e => { if (godCamera != null && godCamera.FollowedResidentId == e.ResidentId) godCamera.StopFollowing(); };
            onResidentsReset = e => { if (godCamera != null) godCamera.StopFollowing(); };
            hub.Subscribe(onGameStarted);
            hub.Subscribe(onHotkey);
            hub.Subscribe(onViewRemoved);
            hub.Subscribe(onResidentsReset);
        }

        private void OnDestroy()
        {
            var hub = Services.Events;
            if (onGameStarted != null) hub.Unsubscribe(onGameStarted);
            if (onHotkey != null) hub.Unsubscribe(onHotkey);
            if (onViewRemoved != null) hub.Unsubscribe(onViewRemoved);
            if (onResidentsReset != null) hub.Unsubscribe(onResidentsReset);
            // the components unregister their own services in their OnDestroy
        }

        private Camera CreateCamera()
        {
            Camera existingMain = Camera.main;
            Transform child = transform.Find(CameraObjectName);
            GameObject go = child != null ? child.gameObject : new GameObject(CameraObjectName);
            if (child == null) go.transform.SetParent(transform, false);
            if (existingMain != null && existingMain.gameObject != go)
            {
                HLLog.Warn("CameraInputRoot: another camera tagged MainCamera exists (" + existingMain.name + "); the scene should contain only the CameraRig camera");
            }

            go.tag = "MainCamera";
            var camera = go.GetComponent<Camera>();
            if (camera == null) camera = go.AddComponent<Camera>();
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = nearClip;
            camera.farClipPlane = farClip;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            camera.depth = 0f;

            var urp = camera.GetUniversalAdditionalCameraData(); // adds the component when missing
            urp.renderType = CameraRenderType.Base;
            urp.renderShadows = true;
            // review round 1 (CROSS #8): no Volume exists, so post-processing only ran FXAA on top of the URP asset's MSAA 2x
            // (an extra HDR target and full-screen pass on the 8 GB M1). MSAA alone (alpha-to-coverage on the leaves) is
            // enough; switch post-processing back on together with a Volume if grading or bloom is ever added.
            urp.renderPostProcessing = false;
            urp.antialiasing = AntialiasingMode.None;
            urp.requiresDepthTexture = false;
            urp.requiresColorTexture = false;

            if (go.GetComponent<AudioListener>() == null) go.AddComponent<AudioListener>();
            return camera;
        }

        private T GetOrAdd<T>() where T : Component
        {
            var c = GetComponent<T>();
            return c != null ? c : gameObject.AddComponent<T>();
        }

        // ------------------------------------------------------------------ events

        private void OnGameStarted(GameStarted e)
        {
            if (residents == null) Services.TryGet(out residents);
            godCamera.StopFollowing();
            if (residents != null)
            {
                var household = residents.Household;
                for (int i = 0; household != null && i < household.Count; i++)
                {
                    var r = household[i];
                    if (r == null || r.IsAway) continue;
                    selection.SelectInternal(r.Id, false);
                    break;
                }
            }
            else
            {
                HLLog.Error("CameraInputRoot: IResidentRegistry is not registered at GameStarted; nothing selected");
            }
            godCamera.FocusHome();
        }

        private void OnHotkey(HotkeyPressed e)
        {
            switch (e.Key)
            {
                case Hotkey.FollowSelected:
                    ToggleFollow();
                    break;
                case Hotkey.CycleHousehold:
                    CycleHousehold();
                    break;
            }
        }

        private void ToggleFollow()
        {
            int id = selection.SelectedId;
            if (id == 0)
            {
                godCamera.StopFollowing();
                return;
            }
            if (godCamera.FollowedResidentId == id) godCamera.StopFollowing();
            else godCamera.Follow(id);
        }

        private void CycleHousehold()
        {
            int before = selection.SelectedId;
            selection.CycleHousehold();
            int id = selection.SelectedId;
            if (id == 0 || id == before) return;

            if (godCamera.FollowedResidentId != 0)
            {
                godCamera.Follow(id);
                return;
            }
            if (views == null) Services.TryGet(out views);
            IResidentView view = views != null ? views.Get(id) : null;
            if (view != null && view.IsVisible && view.Root != null)
            {
                godCamera.FocusOn(view.Root.position, -1f, false);
                return;
            }
            if (residents == null) Services.TryGet(out residents);
            IResident r = residents != null ? residents.Get(id) : null;
            if (r != null && r.HasPosition) godCamera.FocusOn(r.Position, -1f, false);
        }
    }
}
