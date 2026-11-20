using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// The one tooltip box (canvas <see cref="CanvasOrders.Tooltip"/>). Shows the text of the UI element under the pointer
    /// (<see cref="UiTooltipTrigger"/>) or, when the pointer is over the world, the name M5 reports in
    /// <see cref="HoverChanged"/>. Follows the pointer from <see cref="IInputService.PointerPosition"/> and stays on screen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiTooltip : MonoBehaviour
    {
        private const float MaxWidth = 440f;
        private const float RefreshSeconds = 0.25f;
        private static readonly Vector2 Offset = new Vector2(18f, -22f);

        private RectTransform canvasRect;
        private RectTransform box;
        private UiLabel label;
        private LayoutElement labelLayout;
        private UiTooltipTrigger owner;
        private string worldText;
        private string shownText;
        private float refreshTimer;
        private IInputService input;
        private IEventHub hub;
        private bool subscribed;

        /// <summary>Builds the box under the tooltip canvas.</summary>
        public void Build(UiKit kit, RectTransform canvas)
        {
            canvasRect = canvas;
            var bg = kit.Image(canvas, "Tooltip", UiSprites.Panel, new Color(0.06f, 0.07f, 0.09f, 0.96f));
            box = (RectTransform)bg.transform;
            box.anchorMin = box.anchorMax = Vector2.zero;
            box.pivot = new Vector2(0f, 1f);
            var group = UiKit.Column(box, 0f, TextAnchor.UpperLeft, 10);
            group.padding = new RectOffset(14, 14, 8, 10);
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            label = kit.Label(box, "Text", string.Empty, UiTheme.SmallSize + 1f, UiTheme.Text, UiAlign.TopLeft, true);
            labelLayout = label.gameObject.AddComponent<LayoutElement>();
            box.gameObject.SetActive(false);
        }

        /// <summary>Shows the tooltip of a UI element.</summary>
        public void ShowFor(UiTooltipTrigger trigger)
        {
            owner = trigger;
            refreshTimer = 0f;
        }

        /// <summary>Hides the tooltip if it belongs to the element.</summary>
        public void HideFor(UiTooltipTrigger trigger)
        {
            if (owner == trigger) owner = null;
        }

        private void Start()
        {
            hub = Services.Events;
            hub.Subscribe<HoverChanged>(OnHover);
            hub.Subscribe<BuildModeChanged>(OnBuildMode);
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (!subscribed) return;
            hub.Unsubscribe<HoverChanged>(OnHover);
            hub.Unsubscribe<BuildModeChanged>(OnBuildMode);
        }

        private void OnHover(HoverChanged e)
        {
            worldText = e.TargetKind == ClickTargetKind.None || e.TargetKind == ClickTargetKind.Ground ? null : e.DisplayName;
        }

        private void OnBuildMode(BuildModeChanged e) { worldText = null; }

        private void Update()
        {
            if (box == null) return;
            if (input == null) Services.TryGet(out input);

            if (owner != null && !owner.isActiveAndEnabled) owner = null;
            string text = null;
            if (owner != null)
            {
                refreshTimer -= Time.unscaledDeltaTime;
                if (refreshTimer <= 0f)
                {
                    refreshTimer = RefreshSeconds;
                    shownText = owner.Current;
                }
                text = shownText;
            }
            else if (worldText != null && input != null && !input.IsPointerOverUI)
            {
                text = worldText;
            }

            if (string.IsNullOrEmpty(text))
            {
                if (box.gameObject.activeSelf) box.gameObject.SetActive(false);
                return;
            }

            if (label.Text != text)
            {
                label.SetText(text);
                labelLayout.preferredWidth = Mathf.Min(label.PreferredWidth + 2f, MaxWidth);
            }
            if (!box.gameObject.activeSelf) box.gameObject.SetActive(true);
            Position();
        }

        private void Position()
        {
            if (input == null || canvasRect == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, input.PointerPosition, null, out local)) return;
            Rect area = canvasRect.rect;
            Vector2 p = local - area.min + Offset; // position from the canvas' bottom-left corner
            Vector2 size = box.rect.size;
            if (p.x + size.x > area.width - 4f) p.x = Mathf.Max(4f, local.x - area.min.x - size.x - 8f);
            if (p.y - size.y < 4f) p.y = Mathf.Min(area.height - 4f, local.y - area.min.y + size.y + 16f);
            box.anchoredPosition = p;
        }
    }
}
