using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// Hover feedback in live mode: finds the <see cref="IClickTarget"/> under the pointer after the camera moved, tints
    /// its <see cref="IClickTarget.GetHighlightRenderers"/> through a <see cref="MaterialPropertyBlock"/> (base colour
    /// brightened per material slot, restored exactly afterwards), draws a footprint outline of
    /// <see cref="IClickTarget.HighlightBounds"/> for targets without renderers (objects baked into the street mesh), and
    /// publishes <see cref="HoverChanged"/> when the hovered thing changes. Ground is not highlighted (published as None).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // LateUpdate after GodCamera so the ray uses this frame's camera pose
    public sealed class HoverHighlighter : MonoBehaviour
    {
        private struct TintedSlot
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public int PropertyId;
            public bool HadSlotBlock;
            public bool HadValue;
            public Color Previous;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int GltfBaseColorId = Shader.PropertyToID("baseColorFactor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Color tint = new Color(1f, 0.93f, 0.72f, 1f);
        [Tooltip("How much the base colour is pushed towards the tint and brightened.")]
        [SerializeField, Range(0f, 1f)] private float strength = 0.35f;
        [SerializeField] private Color outlineColor = new Color(1f, 0.9f, 0.45f, 0.95f);
        [SerializeField] private float outlineWidth = 0.06f;

        private InputRouter input;
        private ClickResolver resolver;
        private ClickRaycaster raycaster;
        private ISpeciesService species;
        private Camera cam;

        private IClickTarget hovered;
        private ClickTargetKind hoveredKind;
        private int hoveredId;

        private readonly List<Renderer> rendererBuffer = new List<Renderer>(16);
        private readonly List<Material> materialBuffer = new List<Material>(8);
        private readonly List<TintedSlot> tinted = new List<TintedSlot>(32);
        private MaterialPropertyBlock block;

        private LineRenderer outline;
        private readonly Vector3[] outlinePoints = new Vector3[4];
        private bool outlineUnavailable;

        private Action<ResidentViewRemoved> onViewRemoved;
        private Action<BuildModeChanged> onBuildModeChanged;
        private Action<ResidentsReset> onResidentsReset;

        /// <summary>Called once by <see cref="CameraInputRoot"/> right after AddComponent.</summary>
        internal void Init(Camera camera, InputRouter router, ClickResolver clickResolver, ClickRaycaster sharedRaycaster)
        {
            cam = camera;
            input = router;
            resolver = clickResolver;
            raycaster = sharedRaycaster;
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        private void Start()
        {
            var hub = Services.Events;
            onViewRemoved = e => { if (hoveredKind == ClickTargetKind.Resident && hoveredId == e.ResidentId) SetHovered(null, default); };
            onBuildModeChanged = e => { if (e.Active) SetHovered(null, default); };
            onResidentsReset = e => SetHovered(null, default);
            hub.Subscribe(onViewRemoved);
            hub.Subscribe(onBuildModeChanged);
            hub.Subscribe(onResidentsReset);
        }

        private void OnDisable()
        {
            SetHovered(null, default);
        }

        private void OnDestroy()
        {
            var hub = Services.Events;
            if (onViewRemoved != null) hub.Unsubscribe(onViewRemoved);
            if (onBuildModeChanged != null) hub.Unsubscribe(onBuildModeChanged);
            if (onResidentsReset != null) hub.Unsubscribe(onResidentsReset);
            RestoreTint();
            if (outline != null)
            {
                if (outline.sharedMaterial != null) Destroy(outline.sharedMaterial);
                Destroy(outline.gameObject);
            }
        }

        private void LateUpdate()
        {
            if (cam == null || raycaster == null) return;

            bool active = input != null && !input.IsBlocked && !input.IsPointerOverUI && !input.IsCameraDragging
                          && (resolver == null || resolver.LiveModeActive);
            ClickHit hit = default;
            bool crown = false;
            Vector3 crownCentre = default;
            bool found = active && raycaster.Resolve(input.PointerRay, true, true, out hit, out crown, out crownCentre)
                         && hit.Target != null && hit.Kind != ClickTargetKind.Ground;
            // EDU-1: the same ray reports the nearest tree crown; residents and objects keep priority over the tree card
            if (species == null) Services.TryGet(out species);
            if (species != null) species.SetHoveredCrown(active && !found && crown, crownCentre);
            if (!found)
            {
                if (hovered != null || hoveredKind != ClickTargetKind.None) SetHovered(null, default);
                return;
            }

            if (!ReferenceEquals(hit.Target, hovered) || hit.Kind != hoveredKind || hit.Id != hoveredId) SetHovered(hit.Target, hit);
            else if (outline != null && outline.enabled && ClickRaycaster.IsAlive(hovered)) UpdateOutline(hovered.HighlightBounds); // moving targets
        }

        private void SetHovered(IClickTarget target, ClickHit hit)
        {
            RestoreTint();
            if (outline != null) outline.enabled = false;

            bool changed = !ReferenceEquals(target, hovered) || hit.Kind != hoveredKind || hit.Id != hoveredId;
            hovered = ClickRaycaster.IsAlive(target) ? target : null;
            hoveredKind = hovered != null ? hit.Kind : ClickTargetKind.None;
            hoveredId = hovered != null ? hit.Id : 0;

            if (hovered != null)
            {
                rendererBuffer.Clear();
                hovered.GetHighlightRenderers(rendererBuffer);
                ApplyTint();
                if (tinted.Count == 0) ShowOutline(hovered.HighlightBounds);
            }

            if (changed)
            {
                string name = hovered != null ? hovered.DisplayName : null;
                Services.Events.Publish(new HoverChanged(hoveredKind, hoveredId, name));
            }
        }

        // ------------------------------------------------------------------ tint

        private void ApplyTint()
        {
            for (int r = 0; r < rendererBuffer.Count; r++)
            {
                Renderer renderer = rendererBuffer[r];
                if (renderer == null || !renderer.enabled) continue;
                materialBuffer.Clear();
                renderer.GetSharedMaterials(materialBuffer);
                for (int m = 0; m < materialBuffer.Count; m++)
                {
                    Material mat = materialBuffer[m];
                    if (mat == null) continue;
                    int id = ColorPropertyOf(mat);
                    if (id == 0) continue;

                    // colour actually shown now: per-slot block, else renderer-wide block, else the material
                    renderer.GetPropertyBlock(block);
                    Color shown = block.HasColor(id) ? block.GetColor(id) : mat.GetColor(id);
                    renderer.GetPropertyBlock(block, m);
                    bool hadSlotBlock = !block.isEmpty;
                    bool hadValue = block.HasColor(id);
                    Color previous = hadValue ? block.GetColor(id) : shown;

                    block.SetColor(id, Highlight(previous));
                    renderer.SetPropertyBlock(block, m);

                    tinted.Add(new TintedSlot
                    {
                        Renderer = renderer, MaterialIndex = m, PropertyId = id,
                        HadSlotBlock = hadSlotBlock, HadValue = hadValue, Previous = previous
                    });
                }
            }
            rendererBuffer.Clear();
            materialBuffer.Clear();
        }

        private void RestoreTint()
        {
            for (int i = 0; i < tinted.Count; i++)
            {
                TintedSlot slot = tinted[i];
                if (slot.Renderer == null) continue; // destroyed meanwhile
                if (!slot.HadSlotBlock)
                {
                    // the slot had no block of its own: remove ours (renderer-wide blocks of other modules stay; SRP batching returns)
                    slot.Renderer.SetPropertyBlock(null, slot.MaterialIndex);
                    continue;
                }
                slot.Renderer.GetPropertyBlock(block, slot.MaterialIndex);
                if (slot.HadValue)
                {
                    block.SetColor(slot.PropertyId, slot.Previous);
                }
                else
                {
                    // another module owns this slot block without a colour: give back the material's own colour
                    materialBuffer.Clear();
                    slot.Renderer.GetSharedMaterials(materialBuffer);
                    Material mat = slot.MaterialIndex < materialBuffer.Count ? materialBuffer[slot.MaterialIndex] : null;
                    block.SetColor(slot.PropertyId, mat != null && mat.HasProperty(slot.PropertyId) ? mat.GetColor(slot.PropertyId) : slot.Previous);
                    materialBuffer.Clear();
                }
                slot.Renderer.SetPropertyBlock(block, slot.MaterialIndex);
            }
            tinted.Clear();
            block.Clear();
        }

        private static int ColorPropertyOf(Material mat)
        {
            if (mat.HasProperty(BaseColorId)) return BaseColorId;
            if (mat.HasProperty(GltfBaseColorId)) return GltfBaseColorId;
            if (mat.HasProperty(LegacyColorId)) return LegacyColorId;
            return 0;
        }

        private Color Highlight(Color c)
        {
            Color lifted = Color.Lerp(c, tint, strength);
            float boost = 1f + strength * 0.6f;
            return new Color(lifted.r * boost + 0.04f, lifted.g * boost + 0.04f, lifted.b * boost + 0.03f, c.a);
        }

        // ------------------------------------------------------------------ outline for renderer-less targets

        private void ShowOutline(Bounds b)
        {
            if (b.size.sqrMagnitude < 1e-4f) return;
            if (outline == null && !CreateOutline()) return;
            UpdateOutline(b);
            outline.enabled = true;
        }

        private void UpdateOutline(Bounds b)
        {
            float y = b.min.y + 0.05f;
            outlinePoints[0] = new Vector3(b.min.x, y, b.min.z);
            outlinePoints[1] = new Vector3(b.max.x, y, b.min.z);
            outlinePoints[2] = new Vector3(b.max.x, y, b.max.z);
            outlinePoints[3] = new Vector3(b.min.x, y, b.max.z);
            outline.SetPositions(outlinePoints);
        }

        private bool CreateOutline()
        {
            if (outlineUnavailable) return false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                HLLog.Warn("HoverHighlighter: no unlit shader found; renderer-less objects get no hover outline");
                outlineUnavailable = true;
                return false;
            }
            var go = new GameObject("HoverOutline");
            go.layer = Layers.Overlay;
            go.transform.SetParent(transform, false);
            outline = go.AddComponent<LineRenderer>();
            var mat = new Material(shader) { name = "HL_HoverOutline" };
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, outlineColor);
            if (mat.HasProperty(LegacyColorId)) mat.SetColor(LegacyColorId, Color.white);
            outline.sharedMaterial = mat;
            outline.useWorldSpace = true;
            outline.loop = true;
            outline.positionCount = 4;
            outline.widthMultiplier = outlineWidth;
            outline.startColor = outlineColor;
            outline.endColor = outlineColor;
            outline.numCornerVertices = 2;
            outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outline.enabled = false;
            return true;
        }
    }
}
