using HL.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace HL.Game.World
{
    /// <summary>
    /// Day/night lighting (spec 5.1): drives the directional Sun light along <see cref="HeatService.DirectionToSun"/>
    /// (warm low sun, white noon, dim blue moonlight at night), trilight ambient, linear fog (performance budget: hides
    /// the far plane at 450–600 m), a runtime copy of the procedural sky material, and the street lamps
    /// (<see cref="StreetLampPool"/>) between sunset and sunrise. Owns <c>RenderSettings</c> at runtime (architecture 3).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private HeatService heat;
        [SerializeField] private Light sun;
        [SerializeField] private StreetLampPool lamps;
        [SerializeField] private Material skyboxMaterial;

        [Header("Fog")]
        [SerializeField] private float fogStart = 450f;
        [SerializeField] private float fogEnd = 600f;
        [SerializeField] private Color fogDay = new Color(0.74f, 0.80f, 0.87f);
        [SerializeField] private Color fogDusk = new Color(0.78f, 0.62f, 0.52f);
        [SerializeField] private Color fogNight = new Color(0.05f, 0.06f, 0.10f);

        [Header("Sun and moon")]
        [SerializeField] private float sunIntensity = 1.45f;
        [SerializeField] private Color sunNoon = new Color(1f, 0.96f, 0.89f);
        [SerializeField] private Color sunLow = new Color(1f, 0.58f, 0.32f);
        [SerializeField] private float moonIntensity = 0.12f;
        [SerializeField] private Color moonColour = new Color(0.55f, 0.65f, 0.95f);

        [Header("Ambient (trilight)")]
        [SerializeField] private Color skyDay = new Color(0.56f, 0.66f, 0.82f);
        [SerializeField] private Color equatorDay = new Color(0.52f, 0.52f, 0.48f);
        [SerializeField] private Color groundDay = new Color(0.30f, 0.28f, 0.25f);
        [SerializeField] private Color skyDusk = new Color(0.52f, 0.42f, 0.48f);
        [SerializeField] private Color equatorDusk = new Color(0.50f, 0.38f, 0.32f);
        [SerializeField] private Color skyNight = new Color(0.07f, 0.09f, 0.16f);
        [SerializeField] private Color equatorNight = new Color(0.05f, 0.06f, 0.10f);
        [SerializeField] private Color groundNight = new Color(0.03f, 0.03f, 0.04f);

        [Header("Street lamps")]
        [Tooltip("Lamps switch on when daylight drops below this value (dusk) and off above it (dawn).")]
        [SerializeField] private float lampDaylightThreshold = 0.3f;

        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
        private Material skyInstance;
        private float lastEnvironmentDaylight = -1f;
        private bool lampsInitialised;

        private void Awake()
        {
            if (heat == null) heat = GetComponent<HeatService>();
            if (sun == null) HLLog.Error("DayNightCycle has no Sun light");
            if (skyboxMaterial != null)
            {
                skyInstance = new Material(skyboxMaterial) { name = skyboxMaterial.name + " (runtime)" };
                RenderSettings.skybox = skyInstance;
            }
            else HLLog.Warn("DayNightCycle: no skybox material; keeping the scene's sky");
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        private void OnDestroy()
        {
            if (skyInstance != null)
            {
                if (RenderSettings.skybox == skyInstance) RenderSettings.skybox = skyboxMaterial;
                Destroy(skyInstance);
            }
        }

        private void LateUpdate()
        {
            if (heat == null) return;
            Vector3 toSun = heat.DirectionToSun;
            float sinEl = heat.SunSine;
            float daylight = heat.Daylight01;
            float lowSun = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.45f, sinEl)); // 1 near the horizon
            float duskWeight = lowSun * Mathf.Clamp01(daylight * 2f);                               // warm only while light

            if (sun != null)
            {
                Vector3 toLight;
                float intensity;
                Color colour;
                if (sinEl > -0.02f)
                {
                    // Keep the light a little above the horizon so shadows never stretch to infinity.
                    toLight = toSun;
                    if (toLight.y < 0.05f) { toLight.y = 0.05f; toLight.Normalize(); }
                    intensity = sunIntensity * daylight + moonIntensity * (1f - daylight);
                    colour = Color.Lerp(Color.Lerp(moonColour, sunLow, Mathf.Clamp01(daylight * 3f)), sunNoon, 1f - lowSun);
                }
                else
                {
                    // Moon: opposite azimuth, fixed moderate height.
                    toLight = new Vector3(-toSun.x, 0f, -toSun.z);
                    if (toLight.sqrMagnitude < 1e-4f) toLight = Vector3.forward;
                    toLight = (toLight.normalized + Vector3.up * 0.9f).normalized;
                    intensity = moonIntensity;
                    colour = moonColour;
                }
                sun.transform.rotation = Quaternion.LookRotation(-toLight, Vector3.up);
                sun.intensity = intensity;
                sun.color = colour;
                sun.shadowStrength = Mathf.Lerp(0.45f, 0.85f, daylight);
            }

            Color sky = Color.Lerp(Color.Lerp(skyNight, skyDay, daylight), skyDusk, duskWeight * 0.6f);
            Color equator = Color.Lerp(Color.Lerp(equatorNight, equatorDay, daylight), equatorDusk, duskWeight * 0.6f);
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = Color.Lerp(groundNight, groundDay, daylight);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(fogNight, fogDay, daylight), fogDusk, duskWeight * 0.7f);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.15f, 1f, daylight);

            if (skyInstance != null)
            {
                skyInstance.SetFloat(ExposureId, Mathf.Lerp(0.08f, 1.3f, daylight));
                skyInstance.SetFloat(AtmosphereId, Mathf.Lerp(1f, 1.6f, duskWeight));
                // The reflection/ambient probe follows the sky in coarse steps only (it is not free).
                if (Mathf.Abs(daylight - lastEnvironmentDaylight) > 0.1f)
                {
                    lastEnvironmentDaylight = daylight;
                    DynamicGI.UpdateEnvironment();
                }
            }

            if (lamps != null)
            {
                bool wantLit = daylight < lampDaylightThreshold || !heat.IsSunUp;
                if (!lampsInitialised) { lamps.SnapTo(wantLit); lampsInitialised = true; }
                else lamps.SetLit(wantLit);
            }
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(HeatService heatService, Light sunLight, StreetLampPool lampPool, Material sky)
        {
            heat = heatService;
            sun = sunLight;
            lamps = lampPool;
            skyboxMaterial = sky;
        }
    }
}
