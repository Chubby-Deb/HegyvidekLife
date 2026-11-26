using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.Residents
{
    /// <summary>
    /// The mood indicator above a resident (spec 5.2): a ring coloured by <see cref="MoodPalette.For"/> with the dominant
    /// feeling's icon inside, on a world-space canvas (Bubbles layer, order <see cref="CanvasOrders.MoodRing"/>) that faces
    /// the camera and keeps a readable size at any zoom. Hidden while the resident talks or shows a thought bubble, so it
    /// never competes with M4's bubbles above the same head.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // after ResidentView.LateUpdate has placed the head anchor
    public sealed class MoodRing : MonoBehaviour
    {
        private const float CanvasUnits = 100f;
        private const float RefreshSeconds = 0.25f;

        [SerializeField] private Sprite ringSprite;
        [Tooltip("World size of the ring at the camera (m).")]
        [SerializeField] private float baseSize = 0.3f;
        [Tooltip("Extra world size per metre of camera distance (keeps it readable when zoomed out).")]
        [SerializeField] private float sizePerMetre = 0.011f;
        [SerializeField] private float maxSize = 1.6f;
        [SerializeField] private float iconFraction = 0.62f;

        private IResident resident;
        private ResidentServices svc;
        private ResidentView view;
        private Canvas canvas;
        private RectTransform rect;
        private Image ring;
        private Image icon;
        private MoodState shownState = (MoodState)(-1);
        private Feeling shownFeeling = (Feeling)(-1);
        private float refreshTimer;
        private float thoughtUntil;

        /// <summary>Editor builder only.</summary>
        public void BuilderConfigure(Sprite ring) { ringSprite = ring; }

        /// <summary>Binds the ring and builds its canvas. Called by <see cref="ResidentView.Initialize"/>.</summary>
        public void Initialize(IResident target, ResidentServices services, ResidentView ownerView, Sprite fallbackRing)
        {
            resident = target;
            svc = services;
            view = ownerView;
            if (ringSprite == null) ringSprite = fallbackRing != null ? fallbackRing : RingSpriteFactory.RuntimeSprite();
            if (canvas == null) Build();
            Refresh();
        }

        private void Build()
        {
            var go = new GameObject("MoodRing", typeof(RectTransform));
            go.layer = Layers.Bubbles;
            go.transform.SetParent(transform, false);
            rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(CanvasUnits, CanvasUnits);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CanvasOrders.MoodRing;

            ring = CreateImage("Ring", rect, 1f);
            ring.sprite = ringSprite;
            icon = CreateImage("Feeling", rect, iconFraction);
            icon.preserveAspect = true;
            icon.enabled = false;
        }

        private static Image CreateImage(string name, RectTransform parent, float fraction)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = Layers.Bubbles;
            var t = (RectTransform)go.transform;
            t.SetParent(parent, false);
            t.anchorMin = new Vector2(0.5f - fraction * 0.5f, 0.5f - fraction * 0.5f);
            t.anchorMax = new Vector2(0.5f + fraction * 0.5f, 0.5f + fraction * 0.5f);
            t.offsetMin = Vector2.zero;
            t.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            Material overlay = OverlayMaterial();
            if (overlay != null) image.material = overlay;
            return image;
        }

        private static Material overlayMaterial;

        /// <summary>
        /// The default UI material with depth testing off: the ring floats just above the head, where a shelter roof or a
        /// balcony would otherwise cut it (review round 1, M3 #2). Draw order still follows the canvas sorting order.
        /// </summary>
        private static Material OverlayMaterial()
        {
            if (overlayMaterial != null) return overlayMaterial;
            Material source = Canvas.GetDefaultCanvasMaterial();
            if (source == null) return null;
            overlayMaterial = new Material(source) { name = "MoodRingOverlay" };
            overlayMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            return overlayMaterial;
        }

        /// <summary>Hides the ring while a thought bubble is up (game minutes = scaled seconds).</summary>
        public void ShowThought(float gameMinutes)
        {
            thoughtUntil = Mathf.Max(thoughtUntil, Time.time + Mathf.Max(0f, gameMinutes));
        }

        /// <summary>Re-reads mood state and feeling now (MoodChanged).</summary>
        public void Refresh()
        {
            refreshTimer = 0f;
            if (resident == null || ring == null) return;
            MoodState state = resident.MoodState;
            if (state != shownState)
            {
                shownState = state;
                ring.color = MoodPalette.For(state);
            }
            Feeling feeling = resident.Feeling;
            if (feeling != shownFeeling)
            {
                shownFeeling = feeling;
                Sprite sprite = svc != null && svc.Icons != null ? svc.Icons.GetSprite(IconKeys.ForFeeling(feeling)) : null;
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
        }

        private void LateUpdate()
        {
            if (canvas == null || resident == null) return;
            Camera cam = svc != null ? svc.Camera : null;
            bool show = cam != null && view != null && view.IsVisible && resident.ConversationId == 0 && Time.time >= thoughtUntil;
            if (canvas.enabled != show) canvas.enabled = show;
            if (!show) return;

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= RefreshSeconds) Refresh();

            Transform camT = cam.transform;
            Vector3 anchor = view.HeadAnchor.position;
            float distance = Vector3.Distance(camT.position, anchor);
            float size = Mathf.Min(maxSize, baseSize + distance * sizePerMetre);
            rect.SetPositionAndRotation(anchor + Vector3.up * (size * 0.5f), camT.rotation);
            float scale = size / CanvasUnits;
            Vector3 parentScale = transform.lossyScale;
            rect.localScale = new Vector3(scale / Mathf.Max(0.01f, parentScale.x), scale / Mathf.Max(0.01f, parentScale.y), scale / Mathf.Max(0.01f, parentScale.z));
        }
    }
}
