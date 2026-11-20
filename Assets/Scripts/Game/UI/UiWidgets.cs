using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Horizontal value bar (need, relationship, progress): a rounded background and a fill whose right anchor follows the
    /// value. <see cref="Set"/> only touches the RectTransform/colour when the value changed noticeably.
    /// </summary>
    public sealed class UiBar : MonoBehaviour
    {
        private RectTransform fill;
        private Image fillImage;
        private bool centred;
        private float shown = float.NaN;
        private Color shownColor;

        /// <summary>Wires the bar (called by <see cref="UiKit.Bar"/>).</summary>
        public void Init(RectTransform fillRect, Image fillImg, bool fromCentre)
        {
            fill = fillRect;
            fillImage = fillImg;
            centred = fromCentre;
        }

        /// <summary>
        /// Shows a value 0…1 (or −1…1 for a centred bar, growing left or right from the middle) in a colour.
        /// </summary>
        public void Set(float value, Color color)
        {
            if (fill == null) return;
            value = centred ? Mathf.Clamp(value, -1f, 1f) : Mathf.Clamp01(value);
            if (float.IsNaN(shown) || Mathf.Abs(value - shown) > 0.002f)
            {
                shown = value;
                if (centred)
                {
                    float a = value < 0f ? 0.5f + value * 0.5f : 0.5f;
                    float b = value < 0f ? 0.5f : 0.5f + value * 0.5f;
                    fill.anchorMin = new Vector2(a, 0f);
                    fill.anchorMax = new Vector2(b, 1f);
                }
                else
                {
                    fill.anchorMin = Vector2.zero;
                    fill.anchorMax = new Vector2(value, 1f);
                }
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
                fillImage.enabled = Mathf.Abs(value) > 0.01f;
            }
            if (shownColor != color)
            {
                shownColor = color;
                fillImage.color = color;
            }
        }
    }

    /// <summary>
    /// Shows a tooltip while the pointer is over this UI element. Text is either fixed (<see cref="Text"/>) or produced on
    /// demand by <see cref="Provider"/> (re-read while shown, at the tooltip's refresh rate).
    /// </summary>
    public sealed class UiTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>Fixed text (used when <see cref="Provider"/> is null).</summary>
        public string Text;
        /// <summary>Dynamic text, or null.</summary>
        public Func<string> Provider;
        /// <summary>The tooltip view (set by <see cref="UiKit"/>).</summary>
        public UiTooltip Tooltip;

        /// <summary>The text to show now, or null for none.</summary>
        public string Current
        {
            get
            {
                if (Provider != null)
                {
                    try { return Provider(); }
                    catch (Exception e) { HL.Contracts.HLLog.Exception("UI tooltip provider", e); return null; }
                }
                return Text;
            }
        }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData) { if (Tooltip != null) Tooltip.ShowFor(this); }

        /// <inheritdoc/>
        public void OnPointerExit(PointerEventData eventData) { if (Tooltip != null) Tooltip.HideFor(this); }

        private void OnDisable() { if (Tooltip != null) Tooltip.HideFor(this); }
    }

    /// <summary>Blocks clicks and reports a click anywhere on it (modal backdrops, the context-menu catcher).</summary>
    public sealed class UiClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Called with the button that was clicked.</summary>
        public Action<PointerEventData.InputButton> Clicked;

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (Clicked != null) Clicked(eventData.button);
        }
    }

    /// <summary>Reports right clicks on a UI element (used to cancel queue items with either button).</summary>
    public sealed class UiRightClick : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Called on a secondary click.</summary>
        public Action Clicked;

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right && Clicked != null) Clicked();
        }
    }
}
