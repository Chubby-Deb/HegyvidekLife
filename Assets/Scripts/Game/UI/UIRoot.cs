using System;
using HL.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// M8 module root (ARCHITECTURE section 7, on <c>Assets/Generated/UI/UIRoot.prefab</c>). In Awake it registers
    /// <see cref="IAudioService"/> (<see cref="UiAudio"/>), creates the EventSystem with
    /// <see cref="InputSystemUIInputModule"/>, one Screen Space Overlay canvas per row of <see cref="CanvasOrders"/>
    /// (CanvasScaler 1920×1080, match 0.5) and builds every panel in code from the <see cref="UiSkin"/>. It shows the start
    /// screen or the HUD by <see cref="GamePhase"/> and routes Escape (outside build mode) and F2.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    [DisallowMultipleComponent]
    public sealed class UIRoot : MonoBehaviour
    {
        [SerializeField] private UiSkin skin;

        private UiAudio audioService;
        private UiContext ctx;
        private readonly UiModals modals = new UiModals();
        private Canvas hudCanvas;
        private Canvas buildCanvas;

        private ContextMenuView contextMenu;
        private StartMenu startMenu;
        private PauseMenu pauseMenu;
        private SettingsMenu settingsMenu;
        private LoadMenu loadMenu;
        private HelpOverlay help;
        private SpeciesJournalWindow journal;
        private ConfirmDialog confirm;

        private bool subscribed;
        private float serviceTimer;
        private GamePhase phase = GamePhase.Playing;

        /// <summary>The UI sound service (also registered as <see cref="IAudioService"/>).</summary>
        public UiAudio Audio { get { return audioService; } }

        /// <summary>The radial context menu (its <see cref="ContextMenuView.Chosen"/> event reports choices).</summary>
        public ContextMenuView ContextMenu { get { return contextMenu; } }

        /// <summary>Top bar (for tests).</summary>
        public TopBar TopBar { get; private set; }
        /// <summary>Resident panel (for tests).</summary>
        public ResidentPanel ResidentPanel { get; private set; }
        /// <summary>Relationships/household tabs (for tests).</summary>
        public SideTabs SideTabs { get; private set; }
        /// <summary>Live/Build/home/wall buttons (for tests).</summary>
        public ModeButtons ModeButtons { get; private set; }
        /// <summary>Build catalogue panel (for tests).</summary>
        public BuildCataloguePanel BuildPanel { get; private set; }
        /// <summary>Notification feed (for tests).</summary>
        public NotificationFeed Feed { get; private set; }
        /// <summary>True while any modal window (start, pause, settings, load, help, confirm) is open.</summary>
        public bool IsModalOpen { get { return modals.AnyOpen; } }

        /// <summary>Skin used to build the HUD (set by the editor builder).</summary>
        public UiSkin Skin { get { return skin; } }

        /// <summary>Sets the skin. Called by HL.EditorTools.UIBuilder before saving the prefab.</summary>
        public void SetSkin(UiSkin value) { skin = value; }

        private void Awake()
        {
            gameObject.layer = Layers.UI;
            if (skin == null) HLLog.Error("UI: UIRoot has no UiSkin (run HL.EditorTools.UIBuilder.Build); the HUD draws plain shapes and is silent");

            audioService = gameObject.AddComponent<UiAudio>();
            audioService.Init(skin);
            Services.Register<IAudioService>(audioService);

            CreateEventSystem();

            var fonts = UiFonts.Resolve(skin != null ? skin.Font : null);
            var kit = new UiKit(skin, fonts, audioService);
            ctx = new UiContext(kit, modals, this);

            var tooltipCanvas = MakeCanvas("TooltipCanvas", CanvasOrders.Tooltip, false);
            var tooltip = tooltipCanvas.gameObject.AddComponent<UiTooltip>();
            tooltip.Build(kit, tooltipCanvas);
            kit.Tooltip = tooltip;

            var hud = MakeCanvas("HudCanvas", CanvasOrders.Hud, true);
            hudCanvas = hud.GetComponent<Canvas>();
            TopBar = AddPanel<TopBar>(hud);
            ResidentPanel = AddPanel<ResidentPanel>(hud);
            SideTabs = AddPanel<SideTabs>(hud);
            ModeButtons = AddPanel<ModeButtons>(hud);

            var build = MakeCanvas("BuildCanvas", CanvasOrders.BuildPanel, true);
            buildCanvas = build.GetComponent<Canvas>();
            BuildPanel = AddPanel<BuildCataloguePanel>(build);

            var notes = MakeCanvas("NotificationCanvas", CanvasOrders.Notifications, true);
            Feed = AddPanel<NotificationFeed>(notes);

            var menu = MakeCanvas("ContextMenuCanvas", CanvasOrders.ContextMenu, true);
            contextMenu = AddPanel<ContextMenuView>(menu);

            var modal = MakeCanvas("ModalCanvas", CanvasOrders.Modal, true);
            startMenu = AddPanel<StartMenu>(modal);
            pauseMenu = AddPanel<PauseMenu>(modal);
            settingsMenu = AddPanel<SettingsMenu>(modal);
            loadMenu = AddPanel<LoadMenu>(modal);
            help = AddPanel<HelpOverlay>(modal);
            journal = AddPanel<SpeciesJournalWindow>(modal);
            confirm = AddPanel<ConfirmDialog>(modal);
        }

        private void Start()
        {
            var hub = Services.Events;
            hub.Subscribe<HotkeyPressed>(OnHotkey);
            hub.Subscribe<GamePhaseChanged>(OnPhase);
            hub.Subscribe<GameStarted>(OnGameStarted);
            hub.Subscribe<BuildModeChanged>(OnBuildMode);
            subscribed = true;

            WarnMissing<IClock>("clock, speed buttons");
            WarnMissing<IResidentRegistry>("resident panel");
            WarnMissing<ISelectionService>("selection");
            WarnMissing<IInteractionMenu>("context menu");
            WarnMissing<IBuildService>("build mode");
            WarnMissing<ICatalogue>("catalogue");
            WarnMissing<IHomeService>("home view, wall modes");
            WarnMissing<ISettingsService>("settings");
            WarnMissing<ISaveService>("save/load");
            WarnMissing<IIconService>("icons");
            WarnMissing<IInputService>("input blocking, tooltips");

            IGameFlow flow;
            if (Services.TryGet(out flow)) ApplyPhase(flow.Phase);
            else
            {
                HLLog.Warn("UI: no IGameFlow registered; showing the HUD without a start screen");
                ApplyPhase(GamePhase.Playing);
            }
            modals.Apply(true);
        }

        private void OnDestroy()
        {
            if (subscribed)
            {
                var hub = Services.Events;
                hub.Unsubscribe<HotkeyPressed>(OnHotkey);
                hub.Unsubscribe<GamePhaseChanged>(OnPhase);
                hub.Unsubscribe<GameStarted>(OnGameStarted);
                hub.Unsubscribe<BuildModeChanged>(OnBuildMode);
            }
            if (audioService != null) Services.Unregister<IAudioService>(audioService);
        }

        private void Update()
        {
            serviceTimer -= Time.unscaledDeltaTime;
            if (serviceTimer > 0f) return;
            serviceTimer = 0.5f;
            modals.Apply(false); // picks up IInputService/IClock if they registered late
        }

        // ------------------------------------------------------------------ construction

        private void CreateEventSystem()
        {
            if (EventSystem.current != null)
            {
                HLLog.Warn("UI: an EventSystem already exists (" + EventSystem.current.name + "); M8 does not create a second one");
                return;
            }
            var go = new GameObject("EventSystem");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private RectTransform MakeCanvas(string name, int order, bool raycaster)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = Layers.UI;
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.pixelPerfect = false;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CanvasOrders.ReferenceWidth, CanvasOrders.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            if (raycaster) go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        private T AddPanel<T>(RectTransform canvas) where T : UiPanel
        {
            var holder = UiKit.Rect(typeof(T).Name, canvas);
            UiKit.Fill(holder, 0f);
            var panel = holder.gameObject.AddComponent<T>();
            panel.Init(ctx, holder);
            return panel;
        }

        private static void WarnMissing<T>(string feature) where T : class
        {
            if (!Services.Has<T>()) HLLog.Warn("UI: " + typeof(T).Name + " is not registered at Start; " + feature + " will work once it appears");
        }

        // ------------------------------------------------------------------ phase, events

        private void OnPhase(GamePhaseChanged e) { ApplyPhase(e.Phase); }

        private void ApplyPhase(GamePhase value)
        {
            phase = value;
            bool playing = phase == GamePhase.Playing;
            hudCanvas.enabled = playing;
            buildCanvas.enabled = playing;
            if (playing)
            {
                startMenu.Close();
            }
            else
            {
                contextMenu.Close(false);
                pauseMenu.Close();
                loadMenu.Close();
                startMenu.Open();
            }
        }

        private void OnGameStarted(GameStarted e)
        {
            CloseAllMenus();
            help.ShowIfFirstRun();
        }

        private void OnBuildMode(BuildModeChanged e)
        {
            if (e.Active) contextMenu.Close(false);
        }

        private void OnHotkey(HotkeyPressed e)
        {
            if (e.Key == Hotkey.ToggleHelp) { ToggleHelp(); return; }
            if (e.Key == Hotkey.ToggleJournal) { ToggleJournal(); return; }
            if (e.Key != Hotkey.Cancel) return;
            if (ctx.IsBuildMode && !modals.AnyOpen) return; // M7 handles Escape in build mode
            HandleCancel();
        }

        private void HandleCancel()
        {
            if (confirm.IsOpen) { confirm.Close(); return; }
            if (contextMenu.IsOpen) { contextMenu.Close(true); return; }
            if (loadMenu.IsOpen) { loadMenu.Close(); return; }
            if (settingsMenu.IsOpen) { settingsMenu.Close(); return; }
            if (help.IsOpen) { help.Close(); return; }
            if (journal.IsOpen) { journal.Close(); return; }
            if (pauseMenu.IsOpen) { pauseMenu.Close(); return; }
            if (phase == GamePhase.Playing && !ctx.IsBuildMode) OpenPauseMenu();
        }

        // ------------------------------------------------------------------ API for panels

        /// <summary>Opens or closes the seen-species journal (J, EDU-1 §5). Only while playing.</summary>
        public void ToggleJournal()
        {
            if (journal.IsOpen) { journal.Close(); return; }
            if (phase != GamePhase.Playing || ctx.IsBuildMode) return;
            contextMenu.Close(false);
            journal.Open();
        }

        /// <summary>The journal window (tests).</summary>
        public SpeciesJournalWindow Journal { get { return journal; } }

        /// <summary>Opens or closes the help overlay (F2).</summary>
        public void ToggleHelp()
        {
            if (help.IsOpen) help.Close();
            else ShowHelp(true);
        }

        /// <summary>Shows or hides the help overlay.</summary>
        public void ShowHelp(bool show)
        {
            if (show) { contextMenu.Close(false); help.Open(); }
            else help.Close();
        }

        /// <summary>Opens the pause menu (playing only).</summary>
        public void OpenPauseMenu()
        {
            if (phase != GamePhase.Playing) return;
            contextMenu.Close(false);
            pauseMenu.Open();
        }

        /// <summary>Opens the settings window; Back returns to the start screen or the pause menu.</summary>
        public void OpenSettings(bool fromStartMenu)
        {
            settingsMenu.OpenFrom(fromStartMenu);
        }

        /// <summary>Opens the list of saves.</summary>
        public void OpenLoad() { loadMenu.Open(); }

        /// <summary>Asks a yes/no question on top of everything.</summary>
        public void Confirm(string text, string confirmLabel, Action onYes) { confirm.Ask(text, confirmLabel, onYes); }

        /// <summary>Closes pause, load, settings and confirm windows and the context menu (the start screen and help stay).</summary>
        public void CloseAllMenus()
        {
            contextMenu.Close(false);
            confirm.Close();
            loadMenu.Close();
            settingsMenu.Close();
            pauseMenu.Close();
        }

        /// <summary>Re-reads whether Continue is possible (after settings or a save).</summary>
        public void RefreshStartMenu()
        {
            if (startMenu.IsOpen) startMenu.Refresh();
        }
    }
}
