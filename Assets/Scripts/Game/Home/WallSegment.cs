using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// One wall of the flat. Holds a full-height renderer and a 0.25 m stub renderer and shows one of them according to
    /// <see cref="IHomeService.WallMode"/>: Up = full, Down = stub, CutAway = stub when the wall stands between the camera
    /// and the part of the flat being looked at (re-evaluated each LateUpdate while home view is on). Renderer-only: the
    /// colliders on this object always stay full height and active. Created by HL.EditorTools.HomeBuilder.
    /// </summary>
    public sealed class WallSegment : MonoBehaviour
    {
        [SerializeField] private HomeRoot owner;
        [SerializeField] private int wallId;
        [SerializeField] private MeshRenderer fullRenderer;
        [SerializeField] private MeshRenderer stubRenderer;
        [SerializeField] private int roomA = -1;
        [SerializeField] private int roomB = -1;
        [SerializeField] private bool exterior;
        [SerializeField] private Vector2 localMid;
        [SerializeField] private Vector2 localNormalA;

        private readonly Material[] materials = new Material[HomeMeshBuilder.WallSubmeshCount];
        private bool lowered;
        private bool shown;

        /// <summary>Wall id (index in <see cref="IHomeService.Walls"/>).</summary>
        public int WallId { get { return wallId; } }
        /// <summary>Room on side A, −1 = outside.</summary>
        public int RoomA { get { return roomA; } }
        /// <summary>Room on side B, −1 = outside.</summary>
        public int RoomB { get { return roomB; } }
        /// <summary>True while the stub is shown instead of the full wall.</summary>
        public bool IsLowered { get { return lowered; } }

        /// <summary>Editor set-up. Called by HL.EditorTools.HomeBuilder only.</summary>
        public void Configure(HomeRoot home, WallInfo wall, bool isExterior, MeshRenderer full, MeshRenderer stub)
        {
            owner = home;
            wallId = wall.Id;
            roomA = wall.RoomA;
            roomB = wall.RoomB;
            exterior = isExterior;
            localMid = (wall.LocalA + wall.LocalB) * 0.5f;
            localNormalA = HomeLayoutGenerator.SideANormal(wall);
            fullRenderer = full;
            stubRenderer = stub;
        }

        /// <summary>Links the wall to its owner at runtime (HomeRoot calls it in Awake).</summary>
        internal void Bind(HomeRoot home)
        {
            owner = home;
            if (fullRenderer != null)
            {
                Material[] current = fullRenderer.sharedMaterials;
                for (int i = 0; i < materials.Length && i < current.Length; i++) materials[i] = current[i];
            }
        }

        /// <summary>Sets the material of side A (0), side B (1) or the cap (2) on both renderers.</summary>
        internal void SetMaterial(int submesh, Material material)
        {
            if (submesh < 0 || submesh >= materials.Length || material == null || materials[submesh] == material) return;
            materials[submesh] = material;
            if (fullRenderer != null) fullRenderer.sharedMaterials = materials;
            if (stubRenderer != null) stubRenderer.sharedMaterials = materials;
        }

        /// <summary>Shows or hides the wall (home view) and applies the current mode immediately.</summary>
        internal void SetShown(bool visible)
        {
            shown = visible;
            Evaluate(true);
        }

        private void LateUpdate()
        {
            if (shown) Evaluate(false);
        }

        private void Evaluate(bool force)
        {
            bool low = lowered;
            if (owner != null && shown)
            {
                switch (owner.WallMode)
                {
                    case WallViewMode.Up: low = false; break;
                    case WallViewMode.Down: low = true; break;
                    default: low = ShouldCut(); break;
                }
            }
            if (!force && low == lowered) return;
            lowered = low;
            if (fullRenderer != null) fullRenderer.enabled = shown && !lowered;
            if (stubRenderer != null) stubRenderer.enabled = shown && lowered;
        }

        private bool ShouldCut()
        {
            Vector2 cam, focus;
            if (!owner.TryGetViewLocal(out cam, out focus)) return lowered;
            if (exterior)
            {
                Vector2 outward = roomA < 0 ? localNormalA : -localNormalA;
                float s = Vector2.Dot(cam - localMid, outward);
                return lowered ? s > -0.5f : s > 0.5f;
            }
            float sc = Vector2.Dot(cam - localMid, localNormalA);
            if (Mathf.Abs(sc) < 0.05f) return lowered;
            float sf = Vector2.Dot(focus - localMid, localNormalA) * Mathf.Sign(sc);
            // cut when the focus is not clearly on the camera's side of this wall (hysteresis 0.2 m)
            return lowered ? sf < 0.6f : sf < 0.4f;
        }
    }
}
