using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Radial context menu (ARCHITECTURE 8.3). On <see cref="ContextMenuRequested"/> it asks
    /// <see cref="IInteractionMenu.BuildOptions"/> for the entries (for a resident target it prepends its own "Select"
    /// entry), shows them on a ring around the click point (disabled ones greyed with their reason as tooltip), and on a
    /// choice enqueues <see cref="MenuOption.Request"/> on the actor and raises <see cref="Chosen"/>. Closes on Escape
    /// (routed by <see cref="UIRoot"/>), right click, a click outside, build mode, selection change or when the target
    /// object disappears.
    /// </summary>
    public sealed class ContextMenuView : UiPanel
    {
        private const int MaxOptions = 12;
        private const float ButtonSize = 74f;
        private const float PopSeconds = 0.12f;

        private sealed class OptionView
        {
            public Button Button;
            public Image Icon;
            public UiLabel Label;
            public string Tip;
        }

        private readonly List<MenuOption> options = new List<MenuOption>(MaxOptions);
        private readonly OptionView[] views = new OptionView[MaxOptions];
        private RectTransform canvasRect;
        private GameObject catcher;
        private RectTransform ring;
        private UiLabel title;
        private RectTransform titleRect;
        private ContextMenuRequest request;
        private bool hasSelectEntry;
        private bool open;
        private float pop;

        /// <summary>Raised with the option the player picked (after it was enqueued).</summary>
        public event Action<MenuOption> Chosen;

        /// <summary>True while the menu is shown.</summary>
        public bool IsOpen { get { return open; } }

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            canvasRect = canvas;
            var c = Kit.Image(canvas, "ContextMenuCatcher", null, new Color(0f, 0f, 0f, 0.001f), true);
            UiKit.Fill((RectTransform)c.transform, 0f);
            var clicks = c.gameObject.AddComponent<UiClickCatcher>();
            clicks.Clicked = OnCatcherClicked;
            catcher = c.gameObject;

            ring = UiKit.Rect("Ring", canvas);
            UiKit.Place(ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));

            var centre = Kit.IconButton(ring, "Close", UiSprites.RoundRed, Color.white, Kit.Sprite(UiSprites.IconCross), Color.white, 14f, () => Close(true), false);
            UiKit.Place((RectTransform)centre.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            Kit.Tip(centre, "Close (Esc or right click)");

            var titleBg = Kit.Image(ring, "TitleBg", UiSprites.Panel, UiTheme.Panel);
            titleRect = UiKit.Place((RectTransform)titleBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(280f, 34f));
            title = Kit.Label(titleBg.transform, "Title", string.Empty, UiTheme.SmallSize + 1f, UiTheme.Text, UiAlign.Center);
            UiKit.Fill((RectTransform)title.transform, 8f, 2f, 8f, 2f);

            for (int i = 0; i < MaxOptions; i++)
            {
                int index = i;
                var v = new OptionView();
                v.Button = Kit.IconButton(ring, "Option" + i, UiSprites.RoundBlue, Color.white, null, Color.white, 16f, () => Choose(index), false);
                UiKit.Place((RectTransform)v.Button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ButtonSize, ButtonSize));
                v.Icon = UiKit.IconOf(v.Button);
                var labelBg = Kit.Image(v.Button.transform, "LabelBg", UiSprites.Panel, UiTheme.Panel);
                UiKit.Place((RectTransform)labelBg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(126f, 30f));
                v.Label = Kit.Label(labelBg.transform, "Label", string.Empty, UiTheme.SmallSize, UiTheme.Text, UiAlign.Center);
                UiKit.Fill((RectTransform)v.Label.transform, 6f, 1f, 6f, 1f);
                Kit.Tip(v.Button, () => v.Tip);
                v.Button.gameObject.SetActive(false);
                views[i] = v;
            }

            catcher.SetActive(false);
            ring.gameObject.SetActive(false);
        }

        private void Start()
        {
            On<ContextMenuRequested>(OnRequested);
            On<PointerClicked>(OnPointerClicked);
            On<BuildModeChanged>(OnBuildMode);
            On<SelectionChanged>(OnSelection);
            On<SmartObjectUnregistered>(OnObjectGone);
            On<ResidentsReset>(OnReset);
            On<GamePhaseChanged>(OnPhase);
        }

        private void OnRequested(ContextMenuRequested e) { Show(e.Request); }
        private void OnPointerClicked(PointerClicked e) { if (open && e.Button == PointerButton.Secondary) Close(true); }
        private void OnBuildMode(BuildModeChanged e) { if (e.Active) Close(false); }
        private void OnSelection(SelectionChanged e) { if (open && e.ResidentId != request.ActorId) Close(false); }
        private void OnReset(ResidentsReset e) { Close(false); }
        private void OnPhase(GamePhaseChanged e) { Close(false); }

        private void OnObjectGone(SmartObjectUnregistered e)
        {
            if (open && request.TargetKind == ClickTargetKind.SmartObject && request.TargetId == e.SmartObjectId) Close(false);
        }

        private void OnCatcherClicked(PointerEventData.InputButton button) { Close(true); }

        /// <summary>Opens the menu for a request (normally from <see cref="ContextMenuRequested"/>).</summary>
        public void Show(ContextMenuRequest req)
        {
            if (Ctx.IsBuildMode) return;
            var menu = Ctx.Menu;
            if (menu == null) { HLLog.Warn("UI: no IInteractionMenu; the context menu cannot open"); return; }
            request = req;
            options.Clear();
            try { menu.BuildOptions(req, options); }
            catch (Exception e) { HLLog.Exception("UI: IInteractionMenu.BuildOptions", e); options.Clear(); }

            hasSelectEntry = req.TargetKind == ClickTargetKind.Resident && req.TargetId != 0 && req.TargetId != req.ActorId;
            int total = options.Count + (hasSelectEntry ? 1 : 0);
            if (total == 0)
            {
                Close(false);
                return;
            }
            if (total > MaxOptions)
            {
                HLLog.Warn("UI: context menu has " + total + " entries; showing the first " + MaxOptions);
                total = MaxOptions;
            }

            title.SetText(TitleFor(req));
            float radius = total <= 4 ? 120f : total <= 6 ? 140f : total <= 9 ? 170f : 200f;
            titleRect.anchoredPosition = new Vector2(0f, radius + ButtonSize * 0.5f + 10f);
            for (int i = 0; i < MaxOptions; i++)
            {
                var v = views[i];
                bool show = i < total;
                v.Button.gameObject.SetActive(show);
                if (!show) continue;
                float angle = Mathf.PI * 0.5f - i * (2f * Mathf.PI / total);
                ((RectTransform)v.Button.transform).anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (hasSelectEntry && i == 0)
                {
                    SetView(v, "Select", Ctx.Icon(IconKeys.Person), true, "Select " + title.Text + " to see their needs.");
                    continue;
                }
                var o = options[i - (hasSelectEntry ? 1 : 0)];
                string tip = o.Enabled ? o.Label : o.Label + "\n" + (string.IsNullOrEmpty(o.DisabledReason) ? "Not possible now." : o.DisabledReason);
                SetView(v, o.Label, Ctx.Icon(o.IconKey), o.Enabled, tip);
            }

            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, req.ScreenPoint, null, out local);
            Rect area = canvasRect.rect;
            float reachX = radius + 70f;
            float reachUp = radius + ButtonSize * 0.5f + 50f;
            float reachDown = radius + ButtonSize * 0.5f + 36f;
            local.x = Mathf.Clamp(local.x, area.xMin + reachX, area.xMax - reachX);
            local.y = Mathf.Clamp(local.y, area.yMin + reachDown, area.yMax - reachUp);
            ring.anchoredPosition = local;

            catcher.SetActive(true);
            ring.gameObject.SetActive(true);
            pop = 0f;
            ring.localScale = Vector3.one * 0.6f;
            if (!open) Ctx.Play(UiSound.Open);
            open = true;
        }

        private void SetView(OptionView v, string label, Sprite icon, bool enabled, string tip)
        {
            v.Label.SetText(label);
            UiKit.SetIcon(v.Icon, icon);
            v.Icon.color = enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            v.Button.interactable = true; // disabled entries still show their reason on click
            ((Image)v.Button.targetGraphic).sprite = Kit.Sprite(enabled ? UiSprites.RoundBlue : UiSprites.RoundGrey);
            ((Image)v.Button.targetGraphic).color = enabled ? Color.white : new Color(0.55f, 0.57f, 0.62f, 1f);
            v.Label.SetColor(enabled ? UiTheme.Text : UiTheme.TextDim);
            v.Tip = tip;
        }

        /// <summary>Closes the menu; <paramref name="withSound"/> plays the close sound.</summary>
        public void Close(bool withSound)
        {
            if (!open) return;
            open = false;
            catcher.SetActive(false);
            ring.gameObject.SetActive(false);
            options.Clear();
            if (withSound) Ctx.Play(UiSound.Close);
        }

        private void Choose(int index)
        {
            if (!open) return;
            if (hasSelectEntry && index == 0)
            {
                var sel = Ctx.Selection;
                if (sel != null) sel.Select(request.TargetId);
                Ctx.Play(UiSound.Click);
                Close(false);
                return;
            }
            int i = index - (hasSelectEntry ? 1 : 0);
            if (i < 0 || i >= options.Count) return;
            var option = options[i];
            if (!option.Enabled)
            {
                Ctx.Play(UiSound.Error);
                Ctx.Notify(option.Label + ": " + (string.IsNullOrEmpty(option.DisabledReason) ? "not possible now." : option.DisabledReason),
                    NotificationKind.Warning, option.IconKey, request.ActorId);
                return;
            }
            var reg = Ctx.Residents;
            var actor = reg != null ? reg.Get(request.ActorId) : null;
            if (actor == null) { Close(false); return; }
            var item = actor.Enqueue(option.Request);
            if (item == null)
            {
                Ctx.Play(UiSound.Error);
                Ctx.Notify("Queue is full", NotificationKind.Warning, option.IconKey, request.ActorId);
            }
            else
            {
                Ctx.Play(UiSound.Click);
                if (Chosen != null)
                {
                    try { Chosen(option); }
                    catch (Exception e) { HLLog.Exception("UI: context menu Chosen handler", e); }
                }
            }
            Close(false);
        }

        private string TitleFor(ContextMenuRequest req)
        {
            switch (req.TargetKind)
            {
                case ClickTargetKind.Resident:
                    var reg = Ctx.Residents;
                    var r = reg != null ? reg.Get(req.TargetId) : null;
                    return r != null ? r.FullName : "Someone";
                case ClickTargetKind.SmartObject:
                    ISmartObjectRegistry objects;
                    if (Services.TryGet(out objects))
                    {
                        var so = objects.Get(req.TargetId);
                        if (so != null && !string.IsNullOrEmpty(so.DisplayName)) return so.DisplayName;
                    }
                    return "Object";
                case ClickTargetKind.HomeShell: return "Home";
                default: return "Here";
            }
        }

        private void Update()
        {
            if (!open || pop >= 1f) return;
            pop = Mathf.Min(1f, pop + Time.unscaledDeltaTime / PopSeconds);
            float s = Mathf.Lerp(0.6f, 1f, 1f - (1f - pop) * (1f - pop));
            ring.localScale = new Vector3(s, s, 1f);
        }
    }
}
