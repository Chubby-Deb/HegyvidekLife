using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Night lighting of the street (spec 5.1, performance budget 6): a fixed pool of real point lights (no shadows) is moved
    /// every half second to the lamps nearest the camera, and every lamp lens glows through a runtime copy of the shared
    /// emissive <c>lens</c> material. Switched by <see cref="DayNightCycle"/> through <see cref="SetLit"/>; fades in and out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreetLampPool : MonoBehaviour
    {
        [SerializeField] private StreetLamp[] lamps = new StreetLamp[0];
        [SerializeField] private Light[] lights = new Light[0];
        [Tooltip("Renderers that use the lens material (the street props mesh).")]
        [SerializeField] private Renderer[] lensRenderers = new Renderer[0];
        [SerializeField] private Material lensMaterial;
        [SerializeField] private Color lightColour = new Color(1f, 0.82f, 0.58f);
        [SerializeField] private float lightIntensity = 3.2f;
        [SerializeField] private float lightRange = 16f;
        [SerializeField] private Color lensGlow = new Color(1f, 0.8f, 0.55f);
        [SerializeField] private float lensGlowIntensity = 6f;
        [Tooltip("Lamps farther than this from the camera never get a real light.")]
        [SerializeField] private float maxLightDistance = 140f;
        [SerializeField] private float reassignSeconds = 0.5f;
        [SerializeField] private float fadeSeconds = 2f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color DayLens = new Color(0.001f, 0.001f, 0.001f);

        private readonly ViewPoint view = new ViewPoint();
        private Material lensInstance;
        private float[] distances = new float[0];
        private int[] order = new int[0];
        private bool lit;
        private float amount;
        private float lastAppliedAmount = -1f;
        private float nextAssign;

        /// <summary>True while the lamps are switched on (they may still be fading in).</summary>
        public bool IsLit { get { return lit; } }

        /// <summary>Number of lamps in the pool's list.</summary>
        public int LampCount { get { return lamps.Length; } }

        private void Awake()
        {
            distances = new float[lamps.Length];
            order = new int[lamps.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lights[i].enabled = false;
                lights[i].shadows = LightShadows.None;
                lights[i].color = lightColour;
                lights[i].range = lightRange;
            }
            if (lensMaterial != null)
            {
                lensInstance = new Material(lensMaterial) { name = lensMaterial.name + " (night)" };
                lensInstance.EnableKeyword("_EMISSION");
                lensInstance.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                lensInstance.SetColor(EmissionColorId, DayLens);
                for (int r = 0; r < lensRenderers.Length; r++)
                {
                    Renderer renderer = lensRenderers[r];
                    if (renderer == null) continue;
                    Material[] mats = renderer.sharedMaterials;
                    bool changed = false;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == lensMaterial) { mats[m] = lensInstance; changed = true; }
                    }
                    if (changed) renderer.sharedMaterials = mats;
                }
            }
            else HLLog.Warn("StreetLampPool: no lens material; lamp heads will not glow at night");
        }

        private void OnDestroy()
        {
            if (lensInstance != null) Destroy(lensInstance);
        }

        /// <summary>Switches the lamps on or off (they fade over a couple of seconds). Called by DayNightCycle.</summary>
        public void SetLit(bool on)
        {
            if (lit == on) return;
            lit = on;
            nextAssign = 0f;
        }

        /// <summary>Switches instantly, without fading (used when the clock jumps, e.g. after loading).</summary>
        public void SnapTo(bool on)
        {
            lit = on;
            amount = on ? 1f : 0f;
            nextAssign = 0f;
        }

        private void Update()
        {
            float target = lit ? 1f : 0f;
            if (!Mathf.Approximately(amount, target))
            {
                float step = fadeSeconds > 0.01f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
                amount = Mathf.MoveTowards(amount, target, step);
            }
            if (!Mathf.Approximately(amount, lastAppliedAmount))
            {
                lastAppliedAmount = amount;
                if (lensInstance != null)
                {
                    Color glow = amount > 0.001f ? lensGlow * (lensGlowIntensity * amount) : DayLens;
                    lensInstance.SetColor(EmissionColorId, glow);
                }
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null) lights[i].intensity = lightIntensity * amount;
                }
                if (amount <= 0.001f)
                {
                    for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].enabled = false;
                }
            }
            if (amount > 0.001f && Time.unscaledTime >= nextAssign)
            {
                nextAssign = Time.unscaledTime + reassignSeconds;
                AssignLights();
            }
        }

        private void AssignLights()
        {
            int n = lamps.Length;
            if (n == 0 || lights.Length == 0) return;
            Vector3 eye = view.FocusPosition(transform.position);
            for (int i = 0; i < n; i++)
            {
                order[i] = i;
                distances[i] = lamps[i] != null ? (lamps[i].HeadPosition - eye).sqrMagnitude : float.MaxValue;
            }
            int count = Mathf.Min(lights.Length, n);
            float maxSq = maxLightDistance * maxLightDistance;
            // Partial selection sort: only the first `count` entries need to be the nearest.
            for (int k = 0; k < count; k++)
            {
                int best = k;
                for (int j = k + 1; j < n; j++) if (distances[order[j]] < distances[order[best]]) best = j;
                int tmp = order[k]; order[k] = order[best]; order[best] = tmp;
            }
            for (int k = 0; k < lights.Length; k++)
            {
                Light light = lights[k];
                if (light == null) continue;
                bool use = k < count && distances[order[k]] <= maxSq;
                if (use) light.transform.position = lamps[order[k]].HeadPosition;
                light.enabled = use;
            }
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(StreetLamp[] lampList, Light[] pool, Renderer[] lensUsers, Material lens)
        {
            lamps = lampList ?? new StreetLamp[0];
            lights = pool ?? new Light[0];
            lensRenderers = lensUsers ?? new Renderer[0];
            lensMaterial = lens;
        }
    }
}
