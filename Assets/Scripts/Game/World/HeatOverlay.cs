using HL.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace HL.Game.World
{
    /// <summary>
    /// Optional sun/shade overlay (spec 5.1, key H): a grid of translucent tiles laid on the ground around the camera focus,
    /// orange where a standing person would be in direct sun (stronger the hotter it is), blue in the shade. Uses
    /// <see cref="HeatService.SampleOutdoor"/> at chest height, refreshed a slice per frame; heights come from rays on
    /// <see cref="Layers.CameraGroundMask"/>. Renders on <see cref="Layers.Overlay"/>, casts no shadows and has no collider.
    /// Toggled only through <see cref="IHeatService.SetOverlayVisible"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class HeatOverlay : MonoBehaviour
    {
        [SerializeField] private HeatService heat;
        [SerializeField] private int cellsPerSide = 40;
        [SerializeField] private float cellSize = 3f;
        [SerializeField] private float liftAboveGround = 0.08f;
        [SerializeField] private int samplesPerFrame = 400;
        [SerializeField] private Color shadeColour = new Color(0.20f, 0.62f, 1f, 0.38f);
        [SerializeField] private Color sunColour = new Color(1f, 0.42f, 0.08f, 0.30f);
        [SerializeField] private Color hotSunColour = new Color(1f, 0.20f, 0.05f, 0.55f);

        private readonly ViewPoint view = new ViewPoint();
        private MeshRenderer meshRenderer;
        private Mesh mesh;
        private Vector3[] vertices;
        private Color32[] colours;
        private float[] heights;
        private bool[] hasGround;
        private int cellCount;
        private int originX = int.MinValue, originZ = int.MinValue;
        private int cursor;
        private bool visible;
        private bool dirtyVertices, dirtyColours;

        /// <summary>True while shown.</summary>
        public bool Visible { get { return visible; } }

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            gameObject.layer = Layers.Overlay;
            if (heat == null) heat = GetComponentInParent<HeatService>();
            cellsPerSide = Mathf.Clamp(cellsPerSide, 4, 90);
            cellCount = cellsPerSide * cellsPerSide;
            vertices = new Vector3[cellCount * 4];
            colours = new Color32[cellCount * 4];
            heights = new float[cellCount];
            hasGround = new bool[cellCount];
            var triangles = new int[cellCount * 6];
            for (int c = 0; c < cellCount; c++)
            {
                int v = c * 4, t = c * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "HeatOverlay" };
            mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0, false);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        /// <summary>Shows or hides the overlay. Called by HeatService.SetOverlayVisible.</summary>
        public void SetVisible(bool show)
        {
            visible = show;
            if (meshRenderer != null) meshRenderer.enabled = show;
            if (show) { originX = int.MinValue; cursor = 0; }
        }

        private void LateUpdate()
        {
            if (!visible || heat == null) return;
            Vector3 focus = view.FocusPosition(transform.position);
            int ox = Mathf.FloorToInt(focus.x / cellSize) - cellsPerSide / 2;
            int oz = Mathf.FloorToInt(focus.z / cellSize) - cellsPerSide / 2;
            if (ox != originX || oz != originZ)
            {
                originX = ox; originZ = oz;
                RebuildHeights(focus.y);
                cursor = 0;
                RefreshSun(cellCount);
            }
            else RefreshSun(samplesPerFrame);

            if (dirtyVertices)
            {
                dirtyVertices = false;
                mesh.SetVertices(vertices);
                float half = cellsPerSide * cellSize * 0.5f;
                Vector3 centre = new Vector3((originX * cellSize) + half, focus.y, (originZ * cellSize) + half);
                mesh.bounds = new Bounds(centre, new Vector3(half * 2f, 400f, half * 2f));
            }
            if (dirtyColours)
            {
                dirtyColours = false;
                mesh.SetColors(colours);
            }
        }

        private void RebuildHeights(float focusY)
        {
            float top = focusY + 80f;
            for (int iz = 0; iz < cellsPerSide; iz++)
            {
                for (int ix = 0; ix < cellsPerSide; ix++)
                {
                    int c = iz * cellsPerSide + ix;
                    float x0 = (originX + ix) * cellSize, z0 = (originZ + iz) * cellSize;
                    float cx = x0 + cellSize * 0.5f, cz = z0 + cellSize * 0.5f;
                    RaycastHit hit;
                    bool ok = Physics.Raycast(new Vector3(cx, top, cz), Vector3.down, out hit, 200f, Layers.CameraGroundMask, QueryTriggerInteraction.Ignore);
                    hasGround[c] = ok;
                    float y = ok ? hit.point.y + liftAboveGround : focusY;
                    heights[c] = y;
                    int v = c * 4;
                    float inset = cellSize * 0.04f;
                    vertices[v] = new Vector3(x0 + inset, y, z0 + inset);
                    vertices[v + 1] = new Vector3(x0 + inset, y, z0 + cellSize - inset);
                    vertices[v + 2] = new Vector3(x0 + cellSize - inset, y, z0 + cellSize - inset);
                    vertices[v + 3] = new Vector3(x0 + cellSize - inset, y, z0 + inset);
                }
            }
            dirtyVertices = true;
        }

        private void RefreshSun(int budget)
        {
            float t = Mathf.InverseLerp(26f, 35f, heat.TemperatureC);
            Color hot = Color.Lerp(sunColour, hotSunColour, t);
            Color32 sunC = hot, shadeC = shadeColour, none = new Color32(0, 0, 0, 0);
            int n = Mathf.Min(budget, cellCount);
            for (int k = 0; k < n; k++)
            {
                int c = cursor;
                cursor = (cursor + 1) % cellCount;
                Color32 colour;
                if (!hasGround[c]) colour = none;
                else
                {
                    int ix = c % cellsPerSide, iz = c / cellsPerSide;
                    Vector3 chest = new Vector3((originX + ix + 0.5f) * cellSize, heights[c] + GameConstants.ChestHeight, (originZ + iz + 0.5f) * cellSize);
                    colour = heat.SampleOutdoor(chest) == SunExposure.Sun ? sunC : shadeC;
                }
                int v = c * 4;
                if (colours[v].r == colour.r && colours[v].g == colour.g && colours[v].b == colour.b && colours[v].a == colour.a) continue;
                colours[v] = colour; colours[v + 1] = colour; colours[v + 2] = colour; colours[v + 3] = colour;
                dirtyColours = true;
            }
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(HeatService heatService)
        {
            heat = heatService;
        }
    }
}
