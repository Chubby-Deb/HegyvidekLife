using System;
using HL.Contracts;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Builds uGUI elements in code from the <see cref="UiSkin"/>: rectangles, sliced panels, icons, labels, buttons with
    /// click sounds and tooltips, bars, toggles, sliders and scroll lists. Every object is put on <see cref="Layers.UI"/>.
    /// One instance is created by <see cref="UIRoot"/> and handed to every panel.
    /// </summary>
    public sealed class UiKit
    {
        /// <summary>Sprites, clips, font.</summary>
        public readonly UiSkin Skin;
        /// <summary>Resolved fonts.</summary>
        public readonly UiFonts Fonts;
        /// <summary>UI sounds (never null).</summary>
        public readonly IAudioService Audio;
        /// <summary>Tooltip view (set by UIRoot once the tooltip canvas exists).</summary>
        public UiTooltip Tooltip;

        private readonly UnityAction clickListener;

        /// <summary>Creates the kit.</summary>
        public UiKit(UiSkin skin, UiFonts fonts, IAudioService audio)
        {
            Skin = skin;
            Fonts = fonts;
            Audio = audio;
            clickListener = PlayClick;
        }

        private void PlayClick() { if (Audio != null) Audio.Play(UiSound.Click); }

        /// <summary>Sprite of the skin by key, or null.</summary>
        public Sprite Sprite(string key) { return Skin != null ? Skin.Get(key) : null; }

        // ------------------------------------------------------------------ rectangles

        /// <summary>New empty RectTransform child on the UI layer.</summary>
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = Layers.UI;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Sets anchors, pivot, position and size in one call; returns the transform.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Places a rectangle by its top-left corner, measured from the parent's top-left corner (y grows downwards).</summary>
        public static RectTransform At(Component c, float x, float y, float width, float height)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        /// <summary>Stretches the rectangle over its parent with an inset on every side.</summary>
        public static RectTransform Fill(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>Stretches the rectangle over its parent with separate insets (left, bottom, right, top).</summary>
        public static RectTransform Fill(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Adds (or returns) a LayoutElement with preferred sizes (negative = unset) and flexible sizes.</summary>
        public static LayoutElement Size(Component c, float preferredWidth, float preferredHeight, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = preferredWidth;
            le.preferredHeight = preferredHeight;
            if (preferredWidth >= 0f) le.minWidth = preferredWidth;
            if (preferredHeight >= 0f) le.minHeight = preferredHeight;
            le.flexibleWidth = flexibleWidth;
            le.flexibleHeight = flexibleHeight;
            return le;
        }

        /// <summary>Horizontal layout group on the rectangle (children not stretched beyond their preferred sizes).</summary>
        public static HorizontalLayoutGroup Row(RectTransform rt, float spacing, TextAnchor align, int padding = 0)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.childAlignment = align;
            g.padding = new RectOffset(padding, padding, padding, padding);
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            return g;
        }

        /// <summary>Vertical layout group on the rectangle.</summary>
        public static VerticalLayoutGroup Column(RectTransform rt, float spacing, TextAnchor align, int padding = 0)
        {
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing;
            g.childAlignment = align;
            g.padding = new RectOffset(padding, padding, padding, padding);
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return g;
        }

        // ------------------------------------------------------------------ graphics

        /// <summary>Image from a skin sprite; 9-sliced when the sprite has borders. Not a raycast target unless asked.</summary>
        public Image Image(Transform parent, string name, string spriteKey, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            Sprite s = Sprite(spriteKey);
            img.sprite = s;
            img.type = s != null && s.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Square icon image of the given size (aspect preserved); hidden while the sprite is null.</summary>
        public Image Icon(Transform parent, string name, Sprite sprite, Color color, float size)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = color;
            SetIcon(img, sprite);
            Size(img, size, size);
            return img;
        }

        /// <summary>Sets an icon sprite and hides the image when it is null.</summary>
        public static void SetIcon(Image img, Sprite sprite)
        {
            if (img == null) return;
            if (img.sprite != sprite) img.sprite = sprite;
            bool show = sprite != null;
            if (img.enabled != show) img.enabled = show;
        }

        /// <summary>Text label (TMP, or uGUI Text fallback).</summary>
        public UiLabel Label(Transform parent, string name, string text, float size, Color color, UiAlign align = UiAlign.Left, bool wrap = false)
        {
            var rt = Rect(name, parent);
            return UiLabel.Create(rt.gameObject, Fonts, text, size, color, align, wrap);
        }

        // ------------------------------------------------------------------ controls

        /// <summary>Button with a sliced skin sprite, tint and click sound. Add children for content.</summary>
        public Button Button(Transform parent, string name, string spriteKey, Color tint, UnityAction onClick, bool clickSound = true)
        {
            var img = Image(parent, name, spriteKey, tint, true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.15f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.80f, 0.85f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.58f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            if (clickSound) b.onClick.AddListener(clickListener);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        /// <summary>Button with a centred text label.</summary>
        public Button TextButton(Transform parent, string name, string text, string spriteKey, Color tint, Color textColor, float textSize, UnityAction onClick)
        {
            var b = Button(parent, name, spriteKey, tint, onClick);
            var label = Label(b.transform, "Label", text, textSize, textColor, UiAlign.Center);
            Fill((RectTransform)label.transform, 8f, 4f, 8f, 6f);
            return b;
        }

        /// <summary>Button showing an icon (inset inside the background).</summary>
        public Button IconButton(Transform parent, string name, string backgroundKey, Color tint, Sprite icon, Color iconColor, float inset, UnityAction onClick, bool clickSound = true)
        {
            var b = Button(parent, name, backgroundKey, tint, onClick, clickSound);
            var rt = Rect("Icon", b.transform);
            Fill(rt, inset);
            var img = rt.gameObject.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = iconColor;
            SetIcon(img, icon);
            return b;
        }

        /// <summary>Icon of an <see cref="IconButton"/> (its child "Icon"), or null.</summary>
        public static Image IconOf(Button button)
        {
            if (button == null) return null;
            var t = button.transform.Find("Icon");
            return t != null ? t.GetComponent<Image>() : null;
        }

        /// <summary>Label of a <see cref="TextButton"/> (its child "Label"), or null.</summary>
        public static UiLabel LabelOf(Button button)
        {
            if (button == null) return null;
            var t = button.transform.Find("Label");
            return t != null ? t.GetComponent<UiLabel>() : null;
        }

        /// <summary>Value bar (0…1, or −1…1 when <paramref name="centred"/>).</summary>
        public UiBar Bar(Transform parent, string name, bool centred)
        {
            var back = Image(parent, name, UiSprites.Bar, UiTheme.BarBack);
            var fill = Image(back.transform, "Fill", UiSprites.Bar, UiTheme.Good);
            Fill((RectTransform)fill.transform, 0f);
            if (centred)
            {
                var mid = Image(back.transform, "Centre", null, new Color(1f, 1f, 1f, 0.35f));
                Place((RectTransform)mid.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 0f));
            }
            var bar = back.gameObject.AddComponent<UiBar>();
            bar.Init((RectTransform)fill.transform, fill, centred);
            return bar;
        }

        /// <summary>Adds a fixed tooltip to an element (labels are made raycast targets for it).</summary>
        public UiTooltipTrigger Tip(Component target, string text)
        {
            var label = target as UiLabel;
            if (label != null && label.Graphic != null) label.Graphic.raycastTarget = true;
            var t = target.GetComponent<UiTooltipTrigger>();
            if (t == null) t = target.gameObject.AddComponent<UiTooltipTrigger>();
            t.Text = text;
            t.Provider = null;
            t.Tooltip = Tooltip;
            return t;
        }

        /// <summary>Adds a dynamic tooltip to an element.</summary>
        public UiTooltipTrigger Tip(Component target, Func<string> provider)
        {
            var t = Tip(target, (string)null);
            t.Provider = provider;
            return t;
        }

        /// <summary>Check box with a label to its right.</summary>
        public Toggle Toggle(Transform parent, string name, string text, bool value, UnityAction<bool> onChanged)
        {
            var root = Rect(name, parent);
            Size(root, -1f, 40f, 1f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var box = Image(root, "Box", UiSprites.CheckOff, Color.white, true);
            Place((RectTransform)box.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            var check = Image(box.transform, "Check", UiSprites.CheckOn, Color.white);
            Fill((RectTransform)check.transform, 0f);
            var label = Label(root, "Label", text, UiTheme.BodySize, UiTheme.Text);
            Fill((RectTransform)label.transform, 44f, 0f, 0f, 0f);
            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            var nav = toggle.navigation;
            nav.mode = Navigation.Mode.None;
            toggle.navigation = nav;
            toggle.SetIsOnWithoutNotify(value);
            toggle.onValueChanged.AddListener(OnToggleSound);
            if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        private void OnToggleSound(bool _) { PlayClick(); }

        /// <summary>Horizontal slider with the skin's bar and knob.</summary>
        public Slider Slider(Transform parent, string name, float min, float max, float value, UnityAction<float> onChanged)
        {
            var root = Rect(name, parent);
            Size(root, -1f, 32f, 1f);
            var back = Image(root, "Background", UiSprites.Bar, UiTheme.BarBack);
            Place((RectTransform)back.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fillArea = Rect("Fill Area", root);
            Place(fillArea, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(-12f, 0f));
            var fill = Image(fillArea, "Fill", UiSprites.Bar, UiTheme.Accent);
            ((RectTransform)fill.transform).sizeDelta = new Vector2(12f, 0f);
            var handleArea = Rect("Handle Slide Area", root);
            Fill(handleArea, 10f, 0f, 10f, 0f);
            var handle = Image(handleArea, "Handle", UiSprites.Knob, Color.white, true);
            ((RectTransform)handle.transform).sizeDelta = new Vector2(22f, 0f);
            handle.preserveAspect = true;
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = (RectTransform)handle.transform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            slider.SetValueWithoutNotify(value);
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        /// <summary>
        /// Scroll list: a viewport clipped with RectMask2D and a content rectangle that grows with its layout group (add the
        /// group to <paramref name="content"/>). Horizontal lists also scroll with the mouse wheel.
        /// </summary>
        public ScrollRect Scroll(Transform parent, string name, bool horizontal, out RectTransform content)
        {
            var root = Rect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var viewport = Rect("Viewport", root);
            Fill(viewport, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport);
            if (horizontal)
                Place(content, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            else
                Place(content, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = horizontal ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 36f;
            return scroll;
        }

        /// <summary>Destroys every child of a transform (used when a list is rebuilt).</summary>
        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
