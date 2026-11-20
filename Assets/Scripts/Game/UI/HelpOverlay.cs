using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Help overlay with the goal and every control (spec 5.6). Toggled with F2 (<see cref="Hotkey.ToggleHelp"/>), from the
    /// top bar and the menus; shown automatically when a game starts while <see cref="GameSettings.ShowHelpOnStart"/> is on
    /// (then the setting is cleared, so it is a first-run overlay; the check box turns it back on). Holds the clock.
    /// </summary>
    public sealed class HelpOverlay : UiWindow
    {
        private static readonly string[] CameraKeys =
        {
            "WASD / arrows", "Pan along the street",
            "Right-drag", "Pan",
            "Q / E, middle-drag", "Orbit",
            "Mouse wheel", "Zoom (street ↔ close-up)",
            "F", "Follow the selected resident",
            "Tab", "Next household member",
            "F1 / Home", "Home view (inside the flat)",
            "V", "Walls up / cut away / down",
            "H", "Sun and shade overlay",
        };

        private static readonly string[] PlayKeys =
        {
            "Left-click resident", "Select (neighbours: view only)",
            "Left-click place/object/person", "Action menu for the selected member",
            "Right-click / Esc", "Close the action menu",
            "Queue icon", "Click to cancel that action",
            "Space", "Pause / resume",
            "1 / 2 / 3", "Normal, fast, ultra speed",
            "F5", "Quick save",
            "Esc", "Pause menu: save, load, settings",
            "F2", "This help",
        };

        private static readonly string[] BuildKeys =
        {
            "B", "Build mode (time stops)",
            "Catalogue tile", "Pick an item, then click in the flat",
            "R", "Rotate",
            "Shift + click", "Place several",
            "Ctrl/Cmd + Z", "Undo (Shift: redo)",
            "Delete", "Sell the item under the pointer",
        };

        private Toggle showAtStart;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "help", UiModals.HelpReason, true, "How to play", 1240f, 800f, 0.55f);
            var goal = Kit.Label(content, "Goal",
                "It is a heatwave on Böszörményi út. Keep your two residents happy: watch their seven needs, especially heat comfort " +
                "(sun hurts, tree shade, tram shelters and home cool). Let them chat with neighbours, and furnish the flat at No. 16 in build mode.",
                UiTheme.BodySize, UiTheme.Text, UiAlign.TopCenter, true);
            UiKit.Place((RectTransform)goal.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 64f));

            float colWidth = (1240f - 56f - 40f) / 3f;
            Column(content, "Camera", CameraKeys, 0f, colWidth);
            Column(content, "Play", PlayKeys, colWidth + 20f, colWidth);
            Column(content, "Build", BuildKeys, 2f * (colWidth + 20f), colWidth);

            showAtStart = Kit.Toggle(content, "ShowAtStart", "Show this when a game starts", true, OnShowAtStart);
            UiKit.Place((RectTransform)showAtStart.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 8f), new Vector2(440f, 40f));
            var close = Kit.TextButton(content, "Close", "Got it (F2)", UiSprites.ButtonBlue, Color.white, UiTheme.Text, UiTheme.BodySize, Close);
            UiKit.Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(240f, 56f));
        }

        private void Column(RectTransform parent, string title, string[] pairs, float x, float width)
        {
            var col = UiKit.Rect(title, parent);
            UiKit.Place(col, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -80f), new Vector2(width, 520f));
            var head = Kit.Label(col, "Title", title, UiTheme.HeaderSize, UiTheme.Accent);
            head.SetBold(true);
            UiKit.At(head, 0f, 0f, width, 34f);
            var bg = Kit.Image(col, "Bg", UiSprites.Panel, UiTheme.PanelInner);
            UiKit.At(bg, 0f, 40f, width, 480f);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                float y = 48f + (i / 2) * 50f;
                var key = Kit.Label(col, "Key", pairs[i], UiTheme.SmallSize, UiTheme.Warn, UiAlign.TopLeft, true);
                UiKit.At(key, 12f, y, width * 0.42f, 46f);
                key.SetBold(true);
                var what = Kit.Label(col, "What", pairs[i + 1], UiTheme.SmallSize, UiTheme.Text, UiAlign.TopLeft, true);
                UiKit.At(what, 12f + width * 0.44f, y, width * 0.56f - 22f, 46f);
            }
        }

        /// <inheritdoc/>
        public override void Open()
        {
            var settings = Ctx.Settings;
            showAtStart.SetIsOnWithoutNotify(settings != null && settings.Current != null && settings.Current.ShowHelpOnStart);
            base.Open();
        }

        private void OnShowAtStart(bool on)
        {
            var settings = Ctx.Settings;
            if (settings == null || settings.Current == null) return;
            var copy = settings.Current.Clone();
            copy.ShowHelpOnStart = on;
            settings.Apply(copy);
        }

        /// <summary>
        /// Shows the overlay for a starting game when the setting asks for it, and clears the setting so it appears only
        /// on the first start (the player can turn it back on).
        /// </summary>
        public void ShowIfFirstRun()
        {
            var settings = Ctx.Settings;
            if (settings == null || settings.Current == null || !settings.Current.ShowHelpOnStart) return;
            Open();
            var copy = settings.Current.Clone();
            copy.ShowHelpOnStart = false;
            settings.Apply(copy);
            showAtStart.SetIsOnWithoutNotify(false);
        }
    }
}
