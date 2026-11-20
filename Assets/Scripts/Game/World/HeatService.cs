using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Sun position and sun/shade queries (spec 5.1), implementing <see cref="IHeatService"/>. Lives on the WorldRoot prefab and
    /// is registered by <see cref="WorldRoot"/> in Awake. The sun follows <see cref="IClock.HourOfDay"/> along the arc of
    /// <see cref="SunPath"/>; <see cref="SampleOutdoor"/> casts a ray from the chest towards the sun against
    /// <see cref="Layers.ShadeMask"/> (building prisms, tree crowns, shelters, the selected house). Results are cached per
    /// 0.5 m cell for <see cref="GameConstants.ExposureSampleSeconds"/> so the resident samplers (M3), the street objects and
    /// the overlay share rays. Also the temperature hook for the world: <see cref="TemperatureC"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeatService : MonoBehaviour, IHeatService
    {
        [SerializeField] private WorldDataAsset data;
        [SerializeField] private HeatOverlay overlay;
        [Tooltip("Hour used for the sun while no IClock is registered (editor previews, isolated tests).")]
        [SerializeField] private float fallbackHour = 13f;
        [Tooltip("Game minutes between exposure updates of the street smart objects.")]
        [SerializeField] private float streetExposureIntervalMinutes = 10f;
        [Tooltip("Sine of the lowest sun elevation that still counts as direct sun (≈ 2°).")]
        [SerializeField] private float minSunSine = 0.035f;
        [Tooltip("Maximum length of the sun ray in metres.")]
        [SerializeField] private float rayLength = 500f;

        private const int CacheSize = 256;
        private const float CacheCell = 0.5f;

        private IClock clock;
        private IWeatherService weather;
        private bool warnedNoClock;
        private bool warnedNoWeather;

        private Vector3 east = Vector3.right, north = Vector3.forward, up = Vector3.up;
        private Vector3 peak = new Vector3(0f, 0.64f, -0.77f);
        private Vector3 directionToSun;
        private float sinElevation;
        private float hour;

        private readonly int[] cacheX = new int[CacheSize];
        private readonly int[] cacheY = new int[CacheSize];
        private readonly int[] cacheZ = new int[CacheSize];
        private readonly float[] cacheTime = new float[CacheSize];
        private readonly SunExposure[] cacheValue = new SunExposure[CacheSize];

        private readonly List<SmartObject> streetObjects = new List<SmartObject>();
        private readonly List<float> streetSampleHeights = new List<float>();
        private double nextStreetUpdate = double.NegativeInfinity;
        private float nextStreetUpdateReal;
        private bool lastSunUp;

        /// <inheritdoc/>
        public Vector3 DirectionToSun { get { return directionToSun; } }
        /// <summary>Sine of the sun's elevation (negative at night).</summary>
        public float SunSine { get { return sinElevation; } }
        /// <summary>Hour of day the sun is computed for.</summary>
        public float HourOfDay { get { return hour; } }
        /// <summary>True between sunrise and sunset (from <see cref="IWeatherService.IsSunUp"/> when available).</summary>
        public bool IsSunUp { get { return weather != null ? weather.IsSunUp && sinElevation > 0f : sinElevation > 0f; } }
        /// <summary>0 at night … 1 in full daylight (from <see cref="IWeatherService.Daylight01"/> when available).</summary>
        public float Daylight01 { get { return weather != null ? weather.Daylight01 : SunPath.FallbackDaylight(sinElevation); } }
        /// <summary>Air temperature in °C: <see cref="IWeatherService.TemperatureC"/>, or the spec curve when M1 is missing.</summary>
        public float TemperatureC { get { return weather != null ? weather.TemperatureC : SunPath.FallbackTemperature(hour); } }
        /// <inheritdoc/>
        public bool OverlayVisible { get { return overlay != null && overlay.Visible; } }

        private void Awake()
        {
            if (data == null) HLLog.Error("HeatService has no WorldDataAsset; the sun uses default axes");
            else
            {
                east = data.East; north = data.North; up = data.Up;
                peak = data.DirectionToSunAtPeak;
            }
            for (int i = 0; i < CacheSize; i++) cacheTime[i] = float.NegativeInfinity;
            RecomputeSun();
        }

        private void Start()
        {
            ResolveServices();
            Services.Events.Subscribe<HotkeyPressed>(OnHotkey);
            RecomputeSun();
        }

        private void OnDestroy()
        {
            Services.Events.Unsubscribe<HotkeyPressed>(OnHotkey);
        }

        private void ResolveServices()
        {
            if (clock == null && !Services.TryGet(out clock) && !warnedNoClock)
            {
                warnedNoClock = true;
                HLLog.Warn("HeatService: IClock is not registered; the sun stays at " + fallbackHour.ToString("0.0") + " h");
            }
            if (weather == null && !Services.TryGet(out weather) && !warnedNoWeather)
            {
                warnedNoWeather = true;
                HLLog.Warn("HeatService: IWeatherService is not registered; using the built-in sunrise/sunset and temperature curve");
            }
        }

        private void Update()
        {
            if (clock == null || weather == null) ResolveServicesThrottled();
            RecomputeSun();
            UpdateStreetExposure();
        }

        private void RecomputeSun()
        {
            hour = clock != null ? clock.HourOfDay : fallbackHour;
            float sunrise = weather != null ? weather.SunriseHour : SunPath.DefaultSunrise;
            float sunset = weather != null ? weather.SunsetHour : SunPath.DefaultSunset;
            directionToSun = SunPath.Direction(hour, sunrise, sunset, peak, up, north, east);
            sinElevation = Vector3.Dot(directionToSun, up);
        }

        /// <inheritdoc/>
        public SunExposure SampleOutdoor(Vector3 chestPosition)
        {
            if (!IsSunUp || sinElevation < minSunSine) return SunExposure.Shade;

            int ix = Mathf.FloorToInt(chestPosition.x / CacheCell);
            int iy = Mathf.FloorToInt(chestPosition.y / CacheCell);
            int iz = Mathf.FloorToInt(chestPosition.z / CacheCell);
            int slot = ((ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791)) & (CacheSize - 1);
            float now = Time.time;
            if (cacheX[slot] == ix && cacheY[slot] == iy && cacheZ[slot] == iz && now - cacheTime[slot] < GameConstants.ExposureSampleSeconds && now >= cacheTime[slot])
                return cacheValue[slot];

            SunExposure result = CastSunRay(chestPosition);
            cacheX[slot] = ix; cacheY[slot] = iy; cacheZ[slot] = iz;
            cacheTime[slot] = now;
            cacheValue[slot] = result;
            return result;
        }

        /// <summary>Uncached sun test for an outdoor point (true = direct sun). Used by tools and tests.</summary>
        public bool IsInSun(Vector3 chestPosition)
        {
            if (!IsSunUp || sinElevation < minSunSine) return false;
            return CastSunRay(chestPosition) == SunExposure.Sun;
        }

        private SunExposure CastSunRay(Vector3 origin)
        {
            // A ray that starts inside a crown sphere would not report it, so test containment first.
            if (Physics.CheckSphere(origin, 0.05f, Layers.ShadeMask, QueryTriggerInteraction.Ignore)) return SunExposure.Shade;
            bool blocked = Physics.Raycast(origin, directionToSun, rayLength, Layers.ShadeMask, QueryTriggerInteraction.Ignore);
            return blocked ? SunExposure.Shade : SunExposure.Sun;
        }

        /// <inheritdoc/>
        public void SetOverlayVisible(bool visible)
        {
            if (overlay == null)
            {
                HLLog.Warn("HeatService: no HeatOverlay on the world prefab; overlay request ignored");
                return;
            }
            if (overlay.Visible == visible) return;
            overlay.SetVisible(visible);
            Services.Events.Publish(new HeatOverlayChanged(visible));
        }

        private void OnHotkey(HotkeyPressed evt)
        {
            if (evt.Key == Hotkey.ToggleHeatOverlay) SetOverlayVisible(!OverlayVisible);
        }

        /// <summary>
        /// Hands over the registered street smart objects whose <see cref="SmartObject.Exposure"/> this service keeps current
        /// (every <c>streetExposureIntervalMinutes</c> game minutes and whenever the sun rises or sets). Called by WorldRoot.Start.
        /// </summary>
        public void TrackStreetObject(SmartObject smartObject, float sampleHeight)
        {
            if (smartObject == null) return;
            streetObjects.Add(smartObject);
            streetSampleHeights.Add(sampleHeight);
            nextStreetUpdate = double.NegativeInfinity;
            nextStreetUpdateReal = 0f;
        }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(WorldDataAsset worldData, HeatOverlay heatOverlay)
        {
            data = worldData;
            overlay = heatOverlay;
        }

        /// <summary>Stops tracking every street object (WorldRoot teardown).</summary>
        public void ClearStreetObjects()
        {
            streetObjects.Clear();
            streetSampleHeights.Clear();
        }

        private void UpdateStreetExposure()
        {
            if (streetObjects.Count == 0) return;
            bool sunUp = IsSunUp;
            bool due;
            if (clock != null)
            {
                due = clock.TotalMinutes >= nextStreetUpdate || sunUp != lastSunUp;
                if (due) nextStreetUpdate = clock.TotalMinutes + streetExposureIntervalMinutes;
            }
            else
            {
                due = Time.unscaledTime >= nextStreetUpdateReal || sunUp != lastSunUp;
                if (due) nextStreetUpdateReal = Time.unscaledTime + streetExposureIntervalMinutes;
            }
            lastSunUp = sunUp;
            if (!due) return;
            for (int i = 0; i < streetObjects.Count; i++)
            {
                SmartObject so = streetObjects[i];
                so.Exposure = SampleOutdoor(so.Position + up * streetSampleHeights[i]);
            }
        }

        private float nextResolve;

        private void ResolveServicesThrottled()
        {
            if (Time.unscaledTime < nextResolve) return;
            nextResolve = Time.unscaledTime + 1f;
            if (clock == null) Services.TryGet(out clock);
            if (weather == null) Services.TryGet(out weather);
        }
    }
}
