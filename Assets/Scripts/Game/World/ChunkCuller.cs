using UnityEngine;
using UnityEngine.Rendering;

namespace HL.Game.World
{
    /// <summary>
    /// Distance work for the 160 m chunks (performance budget, spec 6).
    /// Tree chunks: farther than <c>drawDistance</c> from the camera they are not rendered at all (fully fogged there),
    /// and only chunks within <c>shadowCasterDistance</c> cast shadows, so the alpha-tested leaves of far chunks never
    /// enter the shadow maps. Far chunks (building cells, backdrop trees): only the draw-distance test, their shadow mode
    /// is left as the builder set it (off for the backdrop).
    /// Runs four times a second on unscaled time; allocation-free.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChunkCuller : MonoBehaviour
    {
        [SerializeField] private Renderer[] treeChunks = new Renderer[0];
        [SerializeField] private Renderer[] farChunks = new Renderer[0];
        [Tooltip("Metres from the camera to the nearest point of a chunk beyond which it is not drawn (fog ends at 600 m).")]
        [SerializeField] private float drawDistance = 580f;
        [Tooltip("Metres from the camera to the nearest point of a tree chunk within which it casts shadows (shadow distance ≤ 80 m).")]
        [SerializeField] private float shadowCasterDistance = 60f;
        [SerializeField] private float intervalSeconds = 0.25f;

        private readonly ViewPoint view = new ViewPoint();
        private Bounds[] treeBounds = new Bounds[0];
        private Bounds[] farBounds = new Bounds[0];
        private float next;

        /// <summary>Number of tree chunks drawn after the last update.</summary>
        public int VisibleChunks { get; private set; }
        /// <summary>Number of far chunks (buildings, backdrop) drawn after the last update.</summary>
        public int VisibleFarChunks { get; private set; }

        private void Start()
        {
            treeBounds = CollectBounds(treeChunks);
            farBounds = CollectBounds(farChunks);
        }

        private static Bounds[] CollectBounds(Renderer[] renderers)
        {
            var result = new Bounds[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) result[i] = renderers[i].bounds;
            }
            return result;
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + intervalSeconds;
            if (!view.Valid) return;
            Vector3 eye = view.CameraPosition(transform.position);
            float drawSq = drawDistance * drawDistance;
            float shadowSq = shadowCasterDistance * shadowCasterDistance;

            int visibleCount = 0;
            for (int i = 0; i < treeChunks.Length; i++)
            {
                Renderer r = treeChunks[i];
                if (r == null) continue;
                float sq = treeBounds[i].SqrDistance(eye);
                bool draw = sq <= drawSq;
                if (r.enabled != draw) r.enabled = draw;
                if (!draw) continue;
                visibleCount++;
                ShadowCastingMode mode = sq <= shadowSq ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (r.shadowCastingMode != mode) r.shadowCastingMode = mode;
            }
            VisibleChunks = visibleCount;

            int farCount = 0;
            for (int i = 0; i < farChunks.Length; i++)
            {
                Renderer r = farChunks[i];
                if (r == null) continue;
                bool draw = farBounds[i].SqrDistance(eye) <= drawSq;
                if (r.enabled != draw) r.enabled = draw;
                if (draw) farCount++;
            }
            VisibleFarChunks = farCount;
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(Renderer[] trees, Renderer[] far)
        {
            treeChunks = trees ?? new Renderer[0];
            farChunks = far ?? new Renderer[0];
        }
    }
}
