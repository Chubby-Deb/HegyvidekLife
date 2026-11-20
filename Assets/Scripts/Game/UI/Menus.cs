using System;
using System.Collections.Generic;
using System.Globalization;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Base of the modal windows on the Modal canvas: a click-blocking backdrop and a centred panel with a title. Opening
    /// registers the window with <see cref="UiModals"/> (input block reason, optional clock hold) and brings it to the front.
    /// </summary>
    public abstract class UiWindow : UiPanel
    {
        private GameObject rootGo;
        private string modalId;
        private string reason;
        private bool hold;

        /// <summary>The centred window panel.</summary>
        protected RectTransform Window { get; private set; }

        /// <summary>True while shown.</summary>
        public bool IsOpen { get { return rootGo != null && rootGo.activeSelf; } }

        /// <summary>Creates backdrop, window and title; returns the content rectangle below the title.</summary>
        protected RectTransform BuildWindow(RectTransform canvas, string id, string inputReason, bool holdClock, string title, float width, float height, float backdropAlpha)
        {
            modalId = id;
            reason = inputReason;
            hold = holdClock;
            var backdrop = Kit.Image(canvas, GetType().Name, null, new Color(UiTheme.Backdrop.r, UiTheme.Backdrop.g, UiTheme.Backdrop.b, backdropAlpha), true);
            UiKit.Fill((RectTransform)backdrop.transform, 0f);
            rootGo = backdrop.gameObject;
            var win = Kit.Image(backdrop.transform, "Window", UiSprites.Panel, new Color(0.11f, 0.13f, 0.17f, 0.98f), true);
            Window = UiKit.Place((RectTransform)win.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            var t = Kit.Label(Window, "Title", title, UiTheme.TitleSize, UiTheme.Text, UiAlign.Center);
            t.SetBold(true);
            UiKit.Place((RectTransform)t.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-40f, 50f));
            var content = UiKit.Rect("Content", Window);
            UiKit.Fill(content, 28f, 22f, 28f, 76f);
            rootGo.SetActive(false);
            return content;
        }

        /// <summary>Shows the window.</summary>
        public virtual void Open()
        {
            if (rootGo == null) return;
            bool was = rootGo.activeSelf;
            rootGo.SetActive(true);
            transform.SetAsLastSibling();
            Ctx.Modals.Set(modalId, true, reason, hold);
            if (!was) Ctx.Play(UiSound.Open);
        }

        /// <summary>Hides the window.</summary>
        public virtual void Close()
        {
            if (rootGo == null || !rootGo.activeSelf) return;
            rootGo.SetActive(false);
            Ctx.Modals.Set(modalId, false, reason, hold);
            Ctx.Play(UiSound.Close);
        }

        /// <summary>Adds a full-width button to a vertical content list.</summary>
        protected Button MenuButton(Transform parent, string text, string spriteKey, Color tint, UnityEngine.Events.UnityAction onClick)
        {
            var b = Kit.TextButton(parent, text, text, spriteKey, tint, UiTheme.Text, UiTheme.BodySize + 1f, onClick);
            UiKit.Size(b, -1f, 54f, 1f);
            return b;
        }
    }

    /// <summary>Yes/no question on top of every other window (new game, load, quit).</summary>
    public sealed class ConfirmDialog : UiWindow
    {
        private UiLabel message;
        private UiLabel yesLabel;
        private Action onYes;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "confirm", UiModals.MenuReason, true, "Are you sure?", 620f, 300f, 0.35f);
            message = Kit.Label(content, "Message", string.Empty, UiTheme.BodySize, UiTheme.Text, UiAlign.TopCenter, true);
            UiKit.Fill((RectTransform)message.transform, 0f, 70f, 0f, 0f);
            var yes = Kit.TextButton(content, "Yes", "Yes", UiSprites.ButtonBlue, Color.white, UiTheme.Text, UiTheme.BodySize, Confirm);
            UiKit.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 0f), new Vector2(240f, 56f));
            yesLabel = UiKit.LabelOf(yes);
            var no = Kit.TextButton(content, "Cancel", "Cancel", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, Close);
            UiKit.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(240f, 56f));
        }

        /// <summary>Asks a question; <paramref name="yes"/> runs after the dialog closed when the player confirms.</summary>
        public void Ask(string text, string confirmLabel, Action yes)
        {
            message.SetText(text);
            if (yesLabel != null) yesLabel.SetText(confirmLabel);
            onYes = yes;
            Open();
        }

        private void Confirm()
        {
            var action = onYes;
            Close();
            if (action == null) return;
            try { action(); }
            catch (Exception e) { HLLog.Exception("UI: confirmed action failed", e); }
        }

        /// <inheritdoc/>
        public override void Close()
        {
            onYes = null;
            base.Close();
        }
    }

    /// <summary>Pause menu (spec 5.6, Esc): resume, save, load, settings, help, new game, quit. Holds the clock while open.</summary>
    public sealed class PauseMenu : UiWindow
    {
        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "pause", UiModals.MenuReason, true, "Paused", 480f, 640f, 0.6f);
            UiKit.Column(content, 10f, TextAnchor.UpperCenter);
            MenuButton(content, "Resume", UiSprites.ButtonBlue, Color.white, Close);
            MenuButton(content, "Save game", UiSprites.ButtonGrey, UiTheme.Button, Save);
            MenuButton(content, "Load game…", UiSprites.ButtonGrey, UiTheme.Button, () => Ctx.Root.OpenLoad());
            MenuButton(content, "Settings…", UiSprites.ButtonGrey, UiTheme.Button, () => Ctx.Root.OpenSettings(false));
            MenuButton(content, "Help and controls", UiSprites.ButtonGrey, UiTheme.Button, () => Ctx.Root.ShowHelp(true));
            MenuButton(content, "New game", UiSprites.ButtonGrey, UiTheme.Button, AskNewGame);
            MenuButton(content, "Quit", UiSprites.ButtonRed, Color.white, AskQuit);
        }

        private void Save()
        {
            var saves = Ctx.Saves;
            if (saves == null) { Ctx.Play(UiSound.Error); Ctx.Notify("Saving is not available.", NotificationKind.Warning); return; }
            saves.Save(GameConstants.ManualSaveSlot); // GameSaved → notification feed
        }

        private void AskNewGame()
        {
            Ctx.Root.Confirm("Start a new game? Progress since your last save will be lost.", "New game", () =>
            {
                var flow = Ctx.Flow;
                if (flow == null) { Ctx.Play(UiSound.Error); return; }
                Ctx.Root.CloseAllMenus();
                flow.NewGame();
            });
        }

        private void AskQuit()
        {
            Ctx.Root.Confirm("Quit Hegyvidék Life? The game is saved automatically.", "Quit", () =>
            {
                var flow = Ctx.Flow;
                if (flow != null) flow.Quit();
                else Application.Quit();
            });
        }
    }

    /// <summary>List of save slots (autosave, manual save); loading asks for confirmation first.</summary>
    public sealed class LoadMenu : UiWindow
    {
        private readonly List<string> slots = new List<string>();
        private readonly List<Button> buttons = new List<Button>();
        private RectTransform list;
        private UiLabel emptyLabel;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "load", UiModals.MenuReason, true, "Load game", 520f, 520f, 0.35f);
            list = UiKit.Rect("Slots", content);
            UiKit.Fill(list, 0f, 70f, 0f, 0f);
            UiKit.Column(list, 10f, TextAnchor.UpperCenter);
            emptyLabel = Kit.Label(content, "Empty", "No saved games yet.", UiTheme.BodySize, UiTheme.TextDim, UiAlign.Center);
            UiKit.Fill((RectTransform)emptyLabel.transform, 0f, 70f, 0f, 0f);
            var back = Kit.TextButton(content, "Back", "Back", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, Close);
            UiKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 56f));
        }

        /// <inheritdoc/>
        public override void Open()
        {
            slots.Clear();
            var saves = Ctx.Saves;
            if (saves != null) saves.ListSlots(slots);
            while (buttons.Count < slots.Count)
            {
                int index = buttons.Count;
                var b = MenuButton(list, "Slot", UiSprites.ButtonGrey, UiTheme.Button, () => AskLoad(index));
                buttons.Add(b);
            }
            for (int i = 0; i < buttons.Count; i++)
            {
                bool show = i < slots.Count;
                buttons[i].gameObject.SetActive(show);
                if (show) UiKit.LabelOf(buttons[i]).SetText(SlotName(slots[i]));
            }
            emptyLabel.gameObject.SetActive(slots.Count == 0);
            base.Open();
        }

        private static string SlotName(string slot)
        {
            if (slot == GameConstants.AutoSaveSlot) return "Autosave";
            if (slot == GameConstants.ManualSaveSlot) return "Saved game";
            return slot;
        }

        private void AskLoad(int index)
        {
            if (index < 0 || index >= slots.Count) return;
            string slot = slots[index];
            Ctx.Root.Confirm("Load “" + SlotName(slot) + "”? Progress since your last save will be lost.", "Load", () =>
            {
                var saves = Ctx.Saves;
                if (saves == null) { Ctx.Play(UiSound.Error); return; }
                Ctx.Root.CloseAllMenus();
                if (!saves.Load(slot))
                {
                    Ctx.Play(UiSound.Error);
                    Ctx.Notify("Could not load “" + SlotName(slot) + "”.", NotificationKind.Warning);
                }
            });
        }
    }

    /// <summary>
    /// Settings (spec 5.6): master, UI and ambience volume, camera speed, household autonomy, speech blips, help at start.
    /// Game settings go through <see cref="ISettingsService.Apply"/> (throttled while a slider is dragged); UI and
    /// ambience volumes are M8's own preferences in <see cref="UiAudio"/>.
    /// </summary>
    public sealed class SettingsMenu : UiWindow
    {
        private const float ApplyDelay = 0.2f;

        private Slider master;
        private Slider uiVolume;
        private Slider ambience;
        private Slider cameraSpeed;
        private UiLabel masterValue;
        private UiLabel uiValue;
        private UiLabel ambienceValue;
        private UiLabel cameraValue;
        private Toggle autonomy;
        private Toggle blips;
        private Toggle helpAtStart;
        private GameSettings pending;
        private float applyTimer = -1f;
        private bool returnToStart;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "settings", UiModals.MenuReason, true, "Settings", 640f, 640f, 0.35f);
            var col = UiKit.Rect("Controls", content);
            UiKit.Fill(col, 0f, 76f, 0f, 0f);
            UiKit.Column(col, 8f, TextAnchor.UpperLeft);
            master = SliderRow(col, "Master volume", 0f, 1f, out masterValue, OnMaster);
            uiVolume = SliderRow(col, "UI sounds", 0f, 1f, out uiValue, OnUiVolume);
            ambience = SliderRow(col, "Ambience", 0f, 1f, out ambienceValue, OnAmbience);
            cameraSpeed = SliderRow(col, "Camera speed", 0.5f, 2f, out cameraValue, OnCamera);
            autonomy = Kit.Toggle(col, "Autonomy", "Household acts on its own when idle", true, OnAutonomy);
            blips = Kit.Toggle(col, "Blips", "Speech blips during conversations", true, OnBlips);
            helpAtStart = Kit.Toggle(col, "HelpAtStart", "Show the controls when a game starts", true, OnHelpAtStart);
            var back = Kit.TextButton(content, "Back", "Back", UiSprites.ButtonBlue, Color.white, UiTheme.Text, UiTheme.BodySize, Close);
            UiKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 56f));
        }

        private Slider SliderRow(Transform parent, string label, float min, float max, out UiLabel value, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var row = UiKit.Rect(label, parent);
            UiKit.Size(row, -1f, 50f, 1f);
            var name = Kit.Label(row, "Label", label, UiTheme.BodySize, UiTheme.Text);
            UiKit.At(name, 0f, 4f, 210f, 42f);
            var s = Kit.Slider(row, "Slider", min, max, min, onChanged);
            UiKit.At(s, 220f, 9f, 280f, 32f);
            value = Kit.Label(row, "Value", string.Empty, UiTheme.BodySize, UiTheme.TextDim, UiAlign.Right);
            UiKit.At(value, 504f, 4f, 80f, 42f);
            return s;
        }

        /// <summary>Opens the window; <paramref name="fromStartMenu"/> decides where Back returns to.</summary>
        public void OpenFrom(bool fromStartMenu)
        {
            returnToStart = fromStartMenu;
            var settings = Ctx.Settings;
            pending = settings != null && settings.Current != null ? settings.Current.Clone() : new GameSettings();
            master.SetValueWithoutNotify(pending.MasterVolume);
            cameraSpeed.SetValueWithoutNotify(pending.CameraSpeed);
            autonomy.SetIsOnWithoutNotify(pending.HouseholdAutonomy);
            blips.SetIsOnWithoutNotify(pending.SpeechBlips);
            helpAtStart.SetIsOnWithoutNotify(pending.ShowHelpOnStart);
            var audio = Ctx.Root.Audio;
            uiVolume.SetValueWithoutNotify(audio != null ? audio.UiVolume : 0.8f);
            ambience.SetValueWithoutNotify(audio != null ? audio.AmbienceVolume : 0.5f);
            ambience.interactable = audio != null && audio.HasAmbience;
            RefreshValues();
            if (settings == null) HLLog.Warn("UI: no ISettingsService; game settings cannot be changed");
            Open();
        }

        /// <inheritdoc/>
        public override void Close()
        {
            if (!IsOpen) return;
            ApplyNow();
            var audio = Ctx.Root.Audio;
            if (audio != null) audio.Flush();
            base.Close();
            if (returnToStart) Ctx.Root.RefreshStartMenu();
        }

        private void OnMaster(float v) { pending.MasterVolume = v; Changed(); }
        private void OnCamera(float v) { pending.CameraSpeed = v; Changed(); }
        private void OnAutonomy(bool on) { pending.HouseholdAutonomy = on; ApplyNow(); }
        private void OnBlips(bool on) { pending.SpeechBlips = on; ApplyNow(); }
        private void OnHelpAtStart(bool on) { pending.ShowHelpOnStart = on; ApplyNow(); }

        private void OnUiVolume(float v)
        {
            var audio = Ctx.Root.Audio;
            if (audio != null) audio.UiVolume = v;
            RefreshValues();
        }

        private void OnAmbience(float v)
        {
            var audio = Ctx.Root.Audio;
            if (audio != null) audio.AmbienceVolume = v;
            RefreshValues();
        }

        private void Changed()
        {
            RefreshValues();
            if (applyTimer < 0f) applyTimer = ApplyDelay;
        }

        private void RefreshValues()
        {
            masterValue.SetText(Percent(master.value));
            uiValue.SetText(Percent(uiVolume.value));
            ambienceValue.SetText(Percent(ambience.value));
            cameraValue.SetText(cameraSpeed.value.ToString("0.0", CultureInfo.InvariantCulture) + "×");
        }

        private static string Percent(float v) { return Mathf.RoundToInt(v * 100f).ToString(CultureInfo.InvariantCulture) + " %"; }

        private void ApplyNow()
        {
            applyTimer = -1f;
            var settings = Ctx.Settings;
            if (settings == null || pending == null) return;
            settings.Apply(pending.Clone());
        }

        private void Update()
        {
            if (applyTimer < 0f) return;
            applyTimer -= Time.unscaledDeltaTime;
            if (applyTimer <= 0f) ApplyNow();
        }
    }

    /// <summary>
    /// Start screen (ARCHITECTURE section 5: phase StartMenu): Continue (when <see cref="IGameFlow.CanContinue"/>), New game,
    /// Settings, Help, Quit. Blocks world input ("start"); M9 holds the clock.
    /// </summary>
    public sealed class StartMenu : UiWindow
    {
        private Button continueButton;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "start", UiModals.StartReason, false, "Hegyvidék Life", 560f, 600f, 0.82f);
            var sub = Kit.Label(content, "Subtitle", "A hot July day on Böszörményi út, Budapest XII.\nKeep your household cool, fed and friendly.",
                UiTheme.BodySize - 1f, UiTheme.TextDim, UiAlign.TopCenter, true);
            UiKit.Place((RectTransform)sub.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 64f));
            var col = UiKit.Rect("Buttons", content);
            UiKit.Fill(col, 30f, 0f, 30f, 84f);
            UiKit.Column(col, 12f, TextAnchor.UpperCenter);
            continueButton = MenuButton(col, "Continue", UiSprites.ButtonBlue, Color.white, Continue);
            MenuButton(col, "New game", UiSprites.ButtonGreen, Color.white, NewGame);
            MenuButton(col, "Settings…", UiSprites.ButtonGrey, UiTheme.Button, () => Ctx.Root.OpenSettings(true));
            MenuButton(col, "Help and controls", UiSprites.ButtonGrey, UiTheme.Button, () => Ctx.Root.ShowHelp(true));
            MenuButton(col, "Quit", UiSprites.ButtonRed, Color.white, Quit);
        }

        /// <inheritdoc/>
        public override void Open()
        {
            Refresh();
            base.Open();
        }

        /// <summary>Updates the Continue button.</summary>
        public void Refresh()
        {
            var flow = Ctx.Flow;
            continueButton.interactable = flow != null && flow.CanContinue;
        }

        private void Continue()
        {
            var flow = Ctx.Flow;
            if (flow == null || !flow.CanContinue) { Ctx.Play(UiSound.Error); return; }
            flow.Continue();
        }

        private void NewGame()
        {
            var flow = Ctx.Flow;
            if (flow == null) { Ctx.Play(UiSound.Error); return; }
            flow.NewGame();
        }

        private void Quit()
        {
            var flow = Ctx.Flow;
            if (flow != null) flow.Quit();
            else Application.Quit();
        }
    }
}
