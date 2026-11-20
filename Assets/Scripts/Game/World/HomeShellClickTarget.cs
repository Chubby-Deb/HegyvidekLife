using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Click collider of the exported shell of the selected house (Böszörményi út 16-16/a) on <see cref="Layers.Interactable"/>.
    /// Clicking it with a household member selected offers "Go home" (M1's menu). Disabled together with the shell's
    /// renderers by <see cref="WorldRoot.SetHomeShellVisible"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HomeShellClickTarget : MonoBehaviour, IClickTarget
    {
        [SerializeField] private string displayName = "Home";
        [SerializeField] private Collider clickCollider;
        [SerializeField] private Renderer[] shellRenderers = new Renderer[0];

        /// <inheritdoc/>
        public ClickTargetKind TargetKind { get { return ClickTargetKind.HomeShell; } }
        /// <inheritdoc/>
        public int TargetId { get { return 0; } }
        /// <inheritdoc/>
        public string DisplayName { get { return displayName; } }
        /// <inheritdoc/>
        public Bounds HighlightBounds
        {
            get { return clickCollider != null ? clickCollider.bounds : new Bounds(transform.position, Vector3.one * 4f); }
        }

        /// <summary>The click collider (toggled with the shell).</summary>
        public Collider ClickCollider { get { return clickCollider; } }

        /// <inheritdoc/>
        public void GetHighlightRenderers(List<Renderer> into)
        {
            if (into == null) return;
            for (int i = 0; i < shellRenderers.Length; i++)
            {
                Renderer r = shellRenderers[i];
                if (r != null && r.enabled) into.Add(r);
            }
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(string name, Collider collider, Renderer[] renderers)
        {
            displayName = string.IsNullOrEmpty(name) ? "Home" : name;
            clickCollider = collider;
            shellRenderers = renderers ?? new Renderer[0];
        }
    }
}
