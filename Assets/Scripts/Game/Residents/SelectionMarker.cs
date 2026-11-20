using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Residents
{
    /// <summary>
    /// A softly pulsing ring on the ground under the selected resident (world-space canvas lying flat, Bubbles layer).
    /// Created and driven by <see cref="ResidentsRoot"/> from <see cref="SelectionChanged"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionMarker : MonoBehaviour
    {
        private const float CanvasUnits = 100f;

        [SerializeField] private float diameter = 1.1f;
        [SerializeField] private Color householdColour = new Color(0.35f, 0.82f, 1f, 0.95f);
        [SerializeField] private Color neighbourColour = new Color(1f, 1f, 1f, 0.75f);

        private Canvas canvas;
        private RectTransform rect;
        private Image image;
        private ResidentView target;

        /// <summary>Builds the marker. Called once by <see cref="ResidentsRoot"/>.</summary>
        public void Initialize(Sprite ringSprite)
        {
            if (canvas != null) return;
            gameObject.layer = Layers.Bubbles;
            var go = new GameObject("SelectionRing", typeof(RectTransform));
            go.layer = Layers.Bubbles;
            go.transform.SetParent(transform, false);
            rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(CanvasUnits, CanvasUnits);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CanvasOrders.MoodRing - 1;
            var imageGo = new GameObject("Ring", typeof(RectTransform));
            imageGo.layer = Layers.Bubbles;
            var t = (RectTransform)imageGo.transform;
            t.SetParent(rect, false);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = Vector2.zero;
            t.offsetMax = Vector2.zero;
            image = imageGo.AddComponent<Image>();
            image.sprite = ringSprite != null ? ringSprite : RingSpriteFactory.RuntimeSprite();
            image.raycastTarget = false;
            canvas.enabled = false;
        }

        /// <summary>Follows a view (null hides the marker).</summary>
        public void SetTarget(ResidentView view)
        {
            target = view;
            if (image != null && view != null && view.Resident != null)
                image.color = view.Resident.IsHousehold ? householdColour : neighbourColour;
        }

        private void LateUpdate()
        {
            if (canvas == null) return;
            bool show = target != null && target.IsVisible;
            if (canvas.enabled != show) canvas.enabled = show;
            if (!show) return;
            float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f);
            float scale = diameter * pulse / CanvasUnits;
            rect.SetPositionAndRotation(target.Root.position + Vector3.up * 0.04f, Quaternion.Euler(90f, 0f, 0f));
            rect.localScale = new Vector3(scale, scale, scale);
        }
    }
}
