using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Click collider of a street smart object (bench, tram shelter, café table) on <see cref="Layers.Interactable"/>.
    /// Created by M2's WorldBuilder with a BoxCollider; <see cref="WorldRoot"/> binds the registry id in Start. Until it is
    /// bound (or when the simulation is missing) the kind is <see cref="ClickTargetKind.None"/>, so M5 falls through to the ground.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreetObjectClickTarget : MonoBehaviour, IClickTarget
    {
        [SerializeField] private int definitionIndex = -1;
        [SerializeField] private string displayName = "";
        [SerializeField] private Collider clickCollider;

        private int smartObjectId;

        /// <summary>Index into <see cref="WorldDataAsset.StreetObjects"/> this collider belongs to.</summary>
        public int DefinitionIndex { get { return definitionIndex; } }

        /// <inheritdoc/>
        public ClickTargetKind TargetKind { get { return smartObjectId != 0 ? ClickTargetKind.SmartObject : ClickTargetKind.None; } }
        /// <inheritdoc/>
        public int TargetId { get { return smartObjectId; } }
        /// <inheritdoc/>
        public string DisplayName { get { return displayName; } }
        /// <inheritdoc/>
        public Bounds HighlightBounds
        {
            get { return clickCollider != null ? clickCollider.bounds : new Bounds(transform.position, Vector3.one); }
        }

        /// <inheritdoc/>
        public void GetHighlightRenderers(List<Renderer> into)
        {
            // The object is part of the merged street props mesh: no own renderer, M5 uses HighlightBounds.
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(int index, string name, Collider collider)
        {
            definitionIndex = index;
            displayName = name ?? "";
            clickCollider = collider;
        }

        /// <summary>Binds the smart-object registry id (0 = unbound). Called by WorldRoot.Start.</summary>
        public void Bind(int id)
        {
            smartObjectId = id;
        }
    }
}
