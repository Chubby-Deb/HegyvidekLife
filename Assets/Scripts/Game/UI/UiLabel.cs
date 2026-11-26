using HL.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>Horizontal alignment of a <see cref="UiLabel"/> (vertically centred unless Top*).</summary>
    public enum UiAlign
    {
        /// <summary>Middle left.</summary>
        Left,
        /// <summary>Middle centre.</summary>
        Center,
        /// <summary>Middle right.</summary>
        Right,
        /// <summary>Top left (multi-line text).</summary>
        TopLeft,
        /// <summary>Top centre (multi-line text).</summary>
        TopCenter
    }

    /// <summary>
    /// Fonts the HUD uses, resolved once by <see cref="UIRoot"/>: the skin's TMP font, else TMP's default font asset; if
    /// TextMeshPro's resources are missing (TMP Essential Resources not imported), labels fall back to uGUI Text with the
    /// built-in font so the HUD still has readable text (an [HL] error says why).
    /// </summary>
    public sealed class UiFonts
    {
        /// <summary>TMP font, or null when TMP cannot be used.</summary>
        public readonly TMP_FontAsset Tmp;
        /// <summary>Built-in font used when <see cref="Tmp"/> is null.</summary>
        public readonly Font Legacy;

        private UiFonts(TMP_FontAsset tmp, Font legacy) { Tmp = tmp; Legacy = legacy; }

        /// <summary>Resolves the fonts (call once).</summary>
        public static UiFonts Resolve(TMP_FontAsset preferred)
        {
            TMP_FontAsset font = null;
            bool tmpReady = Resources.Load<TMP_Settings>("TMP Settings") != null;
            if (tmpReady) font = preferred != null ? preferred : TMP_Settings.defaultFontAsset;
            if (font != null) return new UiFonts(font, null);

            HLLog.Error(tmpReady
                ? "UI: TMP is set up but no TMP font asset was found; HUD text uses the built-in font"
                : "UI: TMP Essential Resources are not imported (no 'TMP Settings'); run UIBuilder. HUD text uses the built-in font");
            Font legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacy == null) HLLog.Error("UI: the built-in LegacyRuntime.ttf font is missing too; HUD text is invisible");
            return new UiFonts(null, legacy);
        }
    }

    /// <summary>
    /// A text label that is TextMeshPro when available (the normal case) and uGUI Text otherwise. Setting the same text
    /// again is free, so panels can call <see cref="SetText"/> from their refresh loops without allocating.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiLabel : MonoBehaviour
    {
        private TMP_Text tmp;
        private bool ellipsis;
        private Text legacy;
        private string current;

        /// <summary>The graphic (TMP or Text) for colour tweens and raycast settings.</summary>
        public Graphic Graphic { get { return tmp != null ? (Graphic)tmp : legacy; } }

        /// <summary>Current text.</summary>
        public string Text { get { return current; } }

        /// <summary>Creates the label component on <paramref name="go"/>.</summary>
        public static UiLabel Create(GameObject go, UiFonts fonts, string text, float size, Color color, UiAlign align, bool wrap)
        {
            var label = go.AddComponent<UiLabel>();
            if (fonts != null && fonts.Tmp != null)
            {
                var t = go.AddComponent<TextMeshProUGUI>();
                t.font = fonts.Tmp;
                t.fontSize = size;
                t.color = color;
                t.raycastTarget = false;
                t.richText = true;
                t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                t.overflowMode = wrap ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
                label.ellipsis = !wrap;
                t.alignment = ToTmp(align);
                t.margin = Vector4.zero;
                label.tmp = t;
            }
            else
            {
                var t = go.AddComponent<Text>();
                if (fonts != null) t.font = fonts.Legacy;
                t.fontSize = Mathf.RoundToInt(size);
                t.color = color;
                t.raycastTarget = false;
                t.supportRichText = true;
                t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                t.alignment = ToAnchor(align);
                label.legacy = t;
            }
            label.SetText(text);
            return label;
        }

        /// <summary>Sets the text when it differs from the current one.</summary>
        public void SetText(string value)
        {
            if (value == null) value = string.Empty;
            if (ReferenceEquals(value, current) || value == current) return;
            current = value;
            if (tmp != null) tmp.text = value;
            else if (legacy != null) legacy.text = value;
        }

        /// <summary>Sets the colour.</summary>
        public void SetColor(Color color)
        {
            if (tmp != null) { if (tmp.color != color) tmp.color = color; }
            else if (legacy != null && legacy.color != color) legacy.color = color;
        }

        /// <summary>Sets bold on or off.</summary>
        public void SetBold(bool bold)
        {
            if (tmp != null)
            {
                tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
                // TMP (ugui 2.0) looks the ellipsis U+2026 up at the label's weight, and for a non-regular weight it only
                // searches a matching bold typeface, never the regular glyph that LiberationSans SDF does have. A bold
                // label with Ellipsis overflow therefore logs "The character used for Ellipsis is not available" and
                // falls back to Truncate anyway; choose Truncate up front so the log stays clean.
                if (ellipsis) tmp.overflowMode = bold ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
            }
            else if (legacy != null) legacy.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        }

        /// <summary>
        /// Shrinks the text between <paramref name="minSize"/> and <paramref name="maxSize"/> so it fits its rect (for
        /// single-line labels whose content length varies, e.g. trait lists).
        /// </summary>
        public void SetAutoSize(float minSize, float maxSize)
        {
            if (tmp != null)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = minSize;
                tmp.fontSizeMax = maxSize;
            }
            else if (legacy != null)
            {
                legacy.resizeTextForBestFit = true;
                legacy.resizeTextMinSize = Mathf.RoundToInt(minSize);
                legacy.resizeTextMaxSize = Mathf.RoundToInt(maxSize);
                legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        /// <summary>Sets the font size.</summary>
        public void SetSize(float size)
        {
            if (tmp != null) tmp.fontSize = size;
            else if (legacy != null) legacy.fontSize = Mathf.RoundToInt(size);
        }

        /// <summary>Width the text wants at its current size (for layout).</summary>
        public float PreferredWidth
        {
            get
            {
                if (tmp != null) return tmp.preferredWidth;
                return legacy != null ? legacy.preferredWidth : 0f;
            }
        }

        private static TextAlignmentOptions ToTmp(UiAlign align)
        {
            switch (align)
            {
                case UiAlign.Center: return TextAlignmentOptions.Center;
                case UiAlign.Right: return TextAlignmentOptions.MidlineRight;
                case UiAlign.TopLeft: return TextAlignmentOptions.TopLeft;
                case UiAlign.TopCenter: return TextAlignmentOptions.Top;
                default: return TextAlignmentOptions.MidlineLeft;
            }
        }

        private static TextAnchor ToAnchor(UiAlign align)
        {
            switch (align)
            {
                case UiAlign.Center: return TextAnchor.MiddleCenter;
                case UiAlign.Right: return TextAnchor.MiddleRight;
                case UiAlign.TopLeft: return TextAnchor.UpperLeft;
                case UiAlign.TopCenter: return TextAnchor.UpperCenter;
                default: return TextAnchor.MiddleLeft;
            }
        }
    }
}
