using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// Click collider of an EDU-3 target (grass strip, yard, gutter, attractants) on <see cref="Layers.Interactable"/>. Opens
    /// the usual radial menu through the smart-object id; the hover name carries the state words and card ids.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreetTarget : MonoBehaviour, IClickTarget
    {
        private StreetService service;
        private Collider clickCollider;
        private readonly List<Renderer> renderers = new List<Renderer>();

        /// <summary>Plot index.</summary>
        public int Plot { get; private set; }
        /// <summary>What the target is.</summary>
        public SmartObjectKind Kind { get; private set; }
        /// <summary>Registry id (0 = not clickable).</summary>
        public int SmartObjectId { get; private set; }

        /// <summary>Set-up by <see cref="StreetService"/>.</summary>
        public void Configure(StreetService owner, int plot, SmartObjectKind kind, int smartObjectId, Collider collider)
        {
            service = owner;
            Plot = plot;
            Kind = kind;
            SmartObjectId = smartObjectId;
            clickCollider = collider;
            renderers.Clear();
            GetComponentsInChildren(true, renderers);
        }

        /// <inheritdoc/>
        public ClickTargetKind TargetKind { get { return SmartObjectId != 0 ? ClickTargetKind.SmartObject : ClickTargetKind.None; } }
        /// <inheritdoc/>
        public int TargetId { get { return SmartObjectId; } }
        /// <inheritdoc/>
        public string DisplayName { get { return service != null ? service.Hover(Plot, Kind) : ""; } }
        /// <inheritdoc/>
        public Bounds HighlightBounds { get { return clickCollider != null ? clickCollider.bounds : new Bounds(transform.position, Vector3.one); } }

        /// <inheritdoc/>
        public void GetHighlightRenderers(List<Renderer> into)
        {
            if (into == null) return;
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null && renderers[i].enabled) into.Add(renderers[i]);
        }
    }
}
