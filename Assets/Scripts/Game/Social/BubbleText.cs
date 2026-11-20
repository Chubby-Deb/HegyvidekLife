using HL.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Social
{
    /// <summary>
    /// Fonts the bubbles draw with, resolved once at start-up by <see cref="BubbleManager"/>. TextMeshPro is used when its
    /// project resources (the "TMP Settings" asset from TMP Essential Resources) and a font asset exist; otherwise the
    /// label falls back to a uGUI <see cref="Text"/> with Unity's built-in runtime font, so bubbles always have text.
    /// </summary>
    public sealed class BubbleFonts
    {
        /// <summary>TMP font asset, or null when TMP cannot be used.</summary>
        public readonly TMP_FontAsset TmpFont;
        /// <summary>Material for TMP labels (the font material, optionally drawn on top of the scene).</summary>
        public readonly Material TmpMaterial;
        /// <summary>Legacy font used when <see cref="TmpFont"/> is null.</summary>
        public readonly Font LegacyFont;
        /// <summary>Material for images and legacy labels (null = uGUI default).</summary>
        public readonly Material UiMaterial;

        /// <summary>True when labels use TextMeshPro.</summary>
        public bool UsesTmp { get { return TmpFont != null; } }

        private BubbleFonts(TMP_FontAsset tmpFont, Material tmpMaterial, Font legacyFont, Material uiMaterial)
        {
            TmpFont = tmpFont;
            TmpMaterial = tmpMaterial;
            LegacyFont = legacyFont;
            UiMaterial = uiMaterial;
        }

        /// <summary>
        /// Picks the font: <paramref name="preferred"/> (serialized by the builder), else TMP's default font asset; TMP is
        /// only used when the TMP Settings asset exists (TMP throws without it). <paramref name="drawOnTop"/> makes bubble
        /// materials ignore the depth buffer so trees and walls never hide them.
        /// </summary>
        public static BubbleFonts Resolve(TMP_FontAsset preferred, bool drawOnTop)
        {
            Material uiMaterial = null;
            if (drawOnTop)
            {
                Material defaultUi = Canvas.GetDefaultCanvasMaterial();
                if (defaultUi != null)
                {
                    uiMaterial = new Material(defaultUi) { name = "HL Bubble UI (on top)", hideFlags = HideFlags.DontSave };
                    MakeOnTop(uiMaterial);
                }
            }

            TMP_FontAsset font = null;
            bool tmpReady = Resources.Load<TMP_Settings>("TMP Settings") != null;
            if (tmpReady)
            {
                font = preferred != null ? preferred : TMP_Settings.defaultFontAsset;
                if (font == null) HLLog.Warn("Social: TMP is set up but no TMP font asset was found; bubbles use the built-in font");
            }
            else if (preferred != null)
            {
                HLLog.Warn("Social: TMP Essential Resources are not imported (no 'TMP Settings'); bubbles use the built-in font");
            }

            Material tmpMaterial = null;
            if (font != null && font.material != null)
            {
                if (drawOnTop)
                {
                    tmpMaterial = new Material(font.material) { name = "HL Bubble TMP (on top)", hideFlags = HideFlags.DontSave };
                    MakeOnTop(tmpMaterial);
                }
                else
                {
                    tmpMaterial = font.material;
                }
            }

            Font legacy = null;
            if (font == null)
            {
                legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (legacy == null) HLLog.Error("Social: neither a TMP font nor the built-in LegacyRuntime.ttf font is available; bubble text is invisible");
            }
            return new BubbleFonts(font, tmpMaterial, legacy, uiMaterial);
        }

        /// <summary>Destroys the materials this instance created.</summary>
        public void Dispose()
        {
            if (UiMaterial != null) Object.Destroy(UiMaterial);
            if (TmpMaterial != null && TmpFont != null && TmpMaterial != TmpFont.material) Object.Destroy(TmpMaterial);
        }

        private static void MakeOnTop(Material material)
        {
            // uGUI and TMP shaders read their depth test from the "unity_GUIZTestMode" property (ZTest [unity_GUIZTestMode]).
            material.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
        }
    }

    /// <summary>
    /// Text of one bubble: a TextMeshPro label or, when TMP is unavailable, a uGUI <see cref="Text"/>. Created at run time
    /// on the bubble's "Label" child by <see cref="Ensure"/> (prefabs carry no text component, so they never reference a
    /// font that might be missing). Measuring and setting happen only when a bubble is shown, never per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BubbleText : MonoBehaviour
    {
        private TextMeshProUGUI tmp;
        private Text legacy;
        private RectTransform rect;

        /// <summary>Adds (once) the text component that matches <paramref name="fonts"/> to <paramref name="holder"/>.</summary>
        public static BubbleText Ensure(RectTransform holder, BubbleFonts fonts, float fontSize, int maxLines)
        {
            var text = holder.GetComponent<BubbleText>();
            if (text == null) text = holder.gameObject.AddComponent<BubbleText>();
            text.Setup(holder, fonts, fontSize, maxLines);
            return text;
        }

        private void Setup(RectTransform holder, BubbleFonts fonts, float fontSize, int maxLines)
        {
            rect = holder;
            if (tmp != null || legacy != null) return;
            if (fonts != null && fonts.UsesTmp)
            {
                tmp = holder.gameObject.AddComponent<TextMeshProUGUI>();
                tmp.font = fonts.TmpFont;
                if (fonts.TmpMaterial != null) tmp.fontSharedMaterial = fonts.TmpMaterial;
                tmp.fontSize = fontSize;
                tmp.color = SocialStyle.Ink;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                tmp.maxVisibleLines = maxLines;
                tmp.raycastTarget = false;
                tmp.richText = false;
                tmp.margin = Vector4.zero;
            }
            else
            {
                legacy = holder.gameObject.AddComponent<Text>();
                legacy.font = fonts != null ? fonts.LegacyFont : null;
                if (fonts != null && fonts.UiMaterial != null) legacy.material = fonts.UiMaterial;
                legacy.fontSize = Mathf.RoundToInt(fontSize);
                legacy.color = SocialStyle.Ink;
                legacy.alignment = TextAnchor.MiddleLeft;
                legacy.horizontalOverflow = HorizontalWrapMode.Wrap;
                legacy.verticalOverflow = VerticalWrapMode.Truncate;
                legacy.supportRichText = false;
                legacy.raycastTarget = false;
                legacy.lineSpacing = 1f;
            }
        }

        /// <summary>
        /// Sets the text and sizes the label: one line up to <paramref name="maxWidth"/>, wrapping to at most
        /// <paramref name="maxHeight"/>. Returns the label size in canvas units.
        /// </summary>
        public Vector2 SetAndMeasure(string line, float maxWidth, float maxHeight)
        {
            if (line == null) line = string.Empty;
            float width;
            float height;
            if (tmp != null)
            {
                tmp.SetText(line);
                Vector2 single = tmp.GetPreferredValues(line);
                width = Mathf.Min(Mathf.Ceil(single.x) + 2f, maxWidth);
                rect.sizeDelta = new Vector2(width, maxHeight);
                Vector2 wrapped = tmp.GetPreferredValues(line, width, maxHeight);
                height = Mathf.Min(Mathf.Ceil(wrapped.y), maxHeight);
            }
            else if (legacy != null)
            {
                legacy.text = line;
                float single = legacy.preferredWidth;
                width = Mathf.Min(Mathf.Ceil(single) + 2f, maxWidth);
                rect.sizeDelta = new Vector2(width, maxHeight);
                height = Mathf.Min(Mathf.Ceil(legacy.preferredHeight), maxHeight);
            }
            else
            {
                width = 0f;
                height = 0f;
            }
            height = Mathf.Max(height, 1f);
            rect.sizeDelta = new Vector2(width, height);
            return rect.sizeDelta;
        }
    }
}
