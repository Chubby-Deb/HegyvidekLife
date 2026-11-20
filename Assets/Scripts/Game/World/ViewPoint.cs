using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Where the player is looking from, for the world's distance-based work (lamp pool, chunk culling, heat overlay).
    /// Resolves M5's <see cref="ICameraRig"/> through Services (re-tried once a second while missing) and falls back to the
    /// camera tagged MainCamera. Plain helper object owned by one component; allocation-free after the first lookup.
    /// </summary>
    public sealed class ViewPoint
    {
        private ICameraRig rig;
        private Camera fallbackCamera;
        private float nextLookup;

        /// <summary>True when a camera or rig was found.</summary>
        public bool Valid { get { return Resolve(); } }

        /// <summary>Camera position (world), or <paramref name="fallback"/> when there is no camera yet.</summary>
        public Vector3 CameraPosition(Vector3 fallback)
        {
            if (!Resolve()) return fallback;
            Camera cam = rig != null && rig.Camera != null ? rig.Camera : fallbackCamera;
            return cam != null ? cam.transform.position : fallback;
        }

        /// <summary>Point the camera orbits (ground focus), or the camera position without a rig.</summary>
        public Vector3 FocusPosition(Vector3 fallback)
        {
            if (!Resolve()) return fallback;
            if (rig != null && rig.Camera != null) return rig.Pivot;
            return fallbackCamera != null ? fallbackCamera.transform.position : fallback;
        }

        private bool Resolve()
        {
            if (rig != null && rig.Camera != null) return true;
            if (Time.unscaledTime >= nextLookup)
            {
                nextLookup = Time.unscaledTime + 1f;
                if (rig == null) Services.TryGet(out rig);
                if (rig != null && rig.Camera != null) return true;
                if (fallbackCamera == null) fallbackCamera = Camera.main;
            }
            return fallbackCamera != null;
        }
    }
}
