using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// The god camera of spec 5.6: a pivot on the ground with yaw, pitch and distance. Pans (keys, screen edge, right-drag),
    /// orbits (Q/E, middle-drag), zooms (scroll) with the pitch following the zoom, glides with exponential damping in
    /// unscaled time, keeps the pivot inside the modelled street corridor, follows the terrain height under the pivot
    /// (ground rays; the flat's floor inside the home), and can follow a resident. Implements <see cref="ICameraRig"/>;
    /// lives on the CameraRig object and drives the child "Main Camera" created by <see cref="CameraInputRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GodCamera : MonoBehaviour, ICameraRig
    {
        private const float MinPitch = 5f;
        private const float MaxPitch = 85f;
        private const float ServiceRetrySeconds = 2f;

        [Header("Zoom (metres from the pivot)")]
        [SerializeField] private float streetMinDistance = 6f;
        [SerializeField] private float streetMaxDistance = 320f;
        [SerializeField] private float homeMinDistance = 4f;
        [Tooltip("Must stay above HomeViewSwitch.leaveDistance (55 m) so that zooming out can leave home view.")]
        [SerializeField] private float homeMaxDistance = 70f;
        [Tooltip("Fraction of the distance removed per scroll notch.")]
        [SerializeField] private float zoomStep = 0.14f;
        [SerializeField] private float homeFocusDistance = 16f;

        [Header("Pitch follows zoom (degrees above the horizon)")]
        [SerializeField] private float streetPitchClose = 20f;
        [SerializeField] private float streetPitchFar = 62f;
        [SerializeField] private float homePitchClose = 40f;
        [SerializeField] private float homePitchFar = 68f;
        [Tooltip("How far middle-drag may tilt the pitch away from the zoom curve.")]
        [SerializeField] private float pitchOffsetRange = 20f;

        [Header("Speeds (multiplied by GameSettings.CameraSpeed)")]
        [Tooltip("Keyboard / edge pan speed as a fraction of the distance per second.")]
        [SerializeField] private float panSpeedPerDistance = 1.1f;
        [SerializeField] private float panSpeedMin = 6f;
        [SerializeField] private float orbitKeyDegreesPerSecond = 100f;
        [SerializeField] private float orbitDragDegreesPerPixel = 0.25f;
        [SerializeField] private float pitchDragDegreesPerPixel = 0.15f;

        [Header("Damping (1/s, higher = snappier)")]
        [SerializeField] private float pivotSharpness = 10f;
        [SerializeField] private float zoomSharpness = 10f;
        [SerializeField] private float rotationSharpness = 12f;
        [SerializeField] private float heightSharpness = 8f;

        [Header("Limits")]
        [Tooltip("Pivot stays within this many metres of the street centre line.")]
        [SerializeField] private float corridorHalfWidth = 75f;
        [Tooltip("Lowest camera height above the ground under it.")]
        [SerializeField] private float groundClearance = 1.2f;
        [Tooltip("Pull the camera in front of the player's own house when it hides the pivot (street view only). Other buildings never pull the camera in.")]
        [SerializeField] private bool avoidBuildingOcclusion = true;

        private Camera cam;
        private Transform camTransform;
        private InputRouter input;

        private IWorldData world;
        private IHomeService home;
        private IResidentViews views;
        private IResidentRegistry residents;
        private ISettingsService settings;
        private StreetCorridor corridor;
        private float nextServiceRetry;
        private bool warnedNoWorld;
        private bool warnedNoHome;

        private Vector3 targetPivot;
        private float targetYaw;
        private float targetDistance = 60f;
        private float pitchOffset;

        private Vector3 pivot;
        private float yaw;
        private float distance = 60f;
        private float pitch = 40f;
        private float occlusionDistance = float.PositiveInfinity;

        private int followId;
        private bool homeView;
        private float speedMultiplier = 1f;
        private bool poseInitialised;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        // USER-001: the player's house prism is not on the Buildings layer (WorldColliders.SplitSelected moves it to the
        // shade layer and the shell's click collider), so the occlusion cast also looks for the shell's own collider.
        private Collider homeOccluder;
        private float nextHomeOccluderSearch;
        private System.Action<SettingsChanged> onSettingsChanged;
        private System.Action<HomeViewChanged> onHomeViewChanged;

        // ------------------------------------------------------------------ ICameraRig

        /// <inheritdoc/>
        public Camera Camera => cam;
        /// <inheritdoc/>
        public Vector3 Pivot => pivot;
        /// <inheritdoc/>
        public float Distance => distance;
        /// <inheritdoc/>
        public float Yaw => Mathf.Repeat(yaw, 360f);
        /// <inheritdoc/>
        public float Pitch => pitch;
        /// <inheritdoc/>
        public int FollowedResidentId => followId;

        /// <inheritdoc/>
        public void FocusOn(Vector3 worldPoint, float newDistance, bool instant)
        {
            StopFollowing();
            targetPivot = worldPoint;
            if (newDistance > 0f) targetDistance = ClampDistance(newDistance);
            ClampTarget();
            if (instant) SnapToTarget();
        }

        /// <inheritdoc/>
        public void FocusHome()
        {
            ResolveServices(true);
            if (home == null)
            {
                if (!warnedNoHome) { HLLog.Warn("GodCamera.FocusHome: IHomeService is not registered; staying put"); warnedNoHome = true; }
                return;
            }
            Vector3 focus = home.FocusPoint;
            Vector3 towardsHouse = home.EntryInside - home.EntryOutside;
            towardsHouse.y = 0f;
            if (towardsHouse.sqrMagnitude > 0.01f)
            {
                float heading = Mathf.Atan2(towardsHouse.x, towardsHouse.z) * Mathf.Rad2Deg;
                targetYaw = yaw + Mathf.DeltaAngle(yaw, heading); // shortest turn, keeps yaw continuous
            }
            pitchOffset = 0f;
            float d = homeView ? Mathf.Clamp(homeFocusDistance, homeMinDistance, homeMaxDistance) : homeFocusDistance;
            FocusOn(focus, d, !poseInitialised);
        }

        /// <inheritdoc/>
        public void Follow(int residentId)
        {
            if (residentId == 0) { StopFollowing(); return; }
            followId = residentId;
        }

        /// <inheritdoc/>
        public void StopFollowing()
        {
            followId = 0;
        }

        /// <inheritdoc/>
        public void SetPose(Vector3 newPivot, float newYaw, float newPitch, float newDistance)
        {
            StopFollowing();
            targetPivot = newPivot;
            targetYaw = newYaw;
            targetDistance = ClampDistance(newDistance > 0f ? newDistance : targetDistance);
            float wanted = Mathf.Clamp(newPitch, MinPitch, MaxPitch);
            pitchOffset = wanted - PitchCurve(targetDistance); // exact pitch, may exceed the drag range
            ClampTarget();
            SnapToTarget();
        }

        // ------------------------------------------------------------------ module-internal

        /// <summary>Called once by <see cref="CameraInputRoot"/> right after AddComponent.</summary>
        internal void Init(Camera camera, InputRouter router)
        {
            cam = camera;
            camTransform = camera != null ? camera.transform : null;
            input = router;
        }

        // ------------------------------------------------------------------ lifecycle

        private void Start()
        {
            ResolveServices(true);
            var hub = Services.Events;
            onSettingsChanged = e => ApplySettings(e.Settings);
            onHomeViewChanged = e => SetHomeViewLimits(e.Active);
            hub.Subscribe(onSettingsChanged);
            hub.Subscribe(onHomeViewChanged);
            if (home != null) SetHomeViewLimits(home.IsHomeView);

            if (!poseInitialised)
            {
                // a sensible first view before GameStarted: the house from the street, else the middle of the street
                if (home != null)
                {
                    pitchOffset = 0f;
                    FocusHome();
                    targetDistance = ClampDistance(45f);
                }
                else if (world != null)
                {
                    targetPivot = world.PointOnStreet(world.StreetLength * 0.5f);
                    targetDistance = ClampDistance(90f);
                }
                ClampTarget();
                SnapToTarget();
            }
        }

        private void OnDestroy()
        {
            var hub = Services.Events;
            if (onSettingsChanged != null) hub.Unsubscribe(onSettingsChanged);
            if (onHomeViewChanged != null) hub.Unsubscribe(onHomeViewChanged);
            Services.Unregister<ICameraRig>(this);
        }

        private void LateUpdate()
        {
            if (camTransform == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Time.unscaledTime >= nextServiceRetry) ResolveServices(false);

            ApplyInput(dt);
            UpdateFollow();
            ClampTarget();

            float kPivot = Damp(pivotSharpness, dt);
            float kZoom = Damp(zoomSharpness, dt);
            float kRot = Damp(rotationSharpness, dt);
            float kHeight = Damp(heightSharpness, dt);

            // horizontal and vertical pivot damping differ: height changes (kerbs, steps) are softened more
            Vector3 p = pivot;
            p.x = Mathf.Lerp(p.x, targetPivot.x, kPivot);
            p.z = Mathf.Lerp(p.z, targetPivot.z, kPivot);
            p.y = followId != 0 ? Mathf.Lerp(p.y, targetPivot.y, kPivot) : Mathf.Lerp(p.y, targetPivot.y, kHeight);
            pivot = p;

            distance = Mathf.Lerp(distance, targetDistance, kZoom);
            yaw = Mathf.Lerp(yaw, targetYaw, kRot);
            float targetPitch = TargetPitch();
            pitch = Mathf.Lerp(pitch, targetPitch, kRot);

            if (Mathf.Abs(targetYaw) > 720f)
            {
                float wrap = Mathf.Floor(targetYaw / 360f) * 360f;
                targetYaw -= wrap;
                yaw -= wrap;
            }

            PlaceCamera(dt);
        }

        // ------------------------------------------------------------------ input

        private void ApplyInput(float dt)
        {
            if (input == null) return;
            CameraInputFrame f = input.Frame;

            Quaternion heading = Quaternion.Euler(0f, targetYaw, 0f);
            Vector3 forward = heading * Vector3.forward;
            Vector3 right = heading * Vector3.right;

            Vector2 keyPan = f.KeyPan + f.EdgePan;
            if (keyPan.sqrMagnitude > 1e-4f)
            {
                keyPan = Vector2.ClampMagnitude(keyPan, 1f);
                StopFollowing();
                float speed = Mathf.Max(panSpeedMin, panSpeedPerDistance * distance) * speedMultiplier;
                targetPivot += (right * keyPan.x + forward * keyPan.y) * (speed * dt);
            }

            if (f.PanDragPixels.sqrMagnitude > 1e-4f && cam != null)
            {
                StopFollowing();
                float screenH = Mathf.Max(1f, Screen.height);
                float worldPerPixel = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / screenH;
                float foreshorten = 1f / Mathf.Max(0.35f, Mathf.Sin(pitch * Mathf.Deg2Rad));
                // grab the ground: dragging right moves the world right, i.e. the pivot left
                targetPivot -= (right * f.PanDragPixels.x + forward * (f.PanDragPixels.y * foreshorten)) * (worldPerPixel * speedMultiplier);
            }

            float orbit = f.KeyOrbit * orbitKeyDegreesPerSecond * speedMultiplier * dt + f.OrbitDragPixels.x * orbitDragDegreesPerPixel * speedMultiplier;
            if (orbit != 0f) targetYaw += orbit;

            if (f.OrbitDragPixels.y != 0f)
            {
                pitchOffset = Mathf.Clamp(pitchOffset + f.OrbitDragPixels.y * pitchDragDegreesPerPixel, -pitchOffsetRange, pitchOffsetRange);
            }

            if (f.ZoomNotches != 0f)
            {
                targetDistance = ClampDistance(targetDistance * Mathf.Pow(1f - zoomStep, f.ZoomNotches));
            }
        }

        private void UpdateFollow()
        {
            if (followId == 0) return;
            if (residents != null && residents.Get(followId) == null) { StopFollowing(); return; }
            IResidentView view = views != null ? views.Get(followId) : null;
            if (view == null) return; // not spawned yet: keep waiting (the player can pan away)
            if (!view.IsVisible || view.Root == null) { StopFollowing(); return; }
            targetPivot = view.Root.position;
        }

        // ------------------------------------------------------------------ geometry

        private void ClampTarget()
        {
            float streetY = targetPivot.y;
            if (corridor != null) targetPivot = corridor.Clamp(targetPivot, corridorHalfWidth, out streetY);
            if (followId == 0) targetPivot.y = GroundHeight(targetPivot, streetY);
            targetDistance = ClampDistance(targetDistance);
        }

        private float GroundHeight(Vector3 at, float fallbackY)
        {
            if (home != null)
            {
                float floorY = home.FloorY;
                if (home.IsInside(new Vector3(at.x, floorY, at.z))) return floorY;
            }
            float top = corridor != null ? corridor.TopY + 150f : at.y + 500f;
            if (Physics.Raycast(new Vector3(at.x, top, at.z), Vector3.down, out RaycastHit hit, top - fallbackY + 600f,
                    Layers.CameraGroundMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }
            return fallbackY;
        }

        private void PlaceCamera(float dt)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            float d = distance;

            if (avoidBuildingOcclusion && !homeView)
            {
                float wanted = float.PositiveInfinity;
                Vector3 origin = pivot + Vector3.up * 1.0f;
                // USER-001: a building that merely stands between the pivot and a camera out in the street does not pull the
                // camera in (only the player's house does). But when the camera's end point would lie INSIDE a building
                // (orbiting low across the street at 38-45 m), every hit counts and the nearest face wins, so the camera stops
                // in front of that building instead of sitting inside it with its back-face-culled walls gone.
                bool endInside = CameraClearance.IsInsideBuilding(pivot + back * distance, 0.5f);
                Collider homeCol = HomeOccluder();
                int mask = CameraClearance.BuildingMask | (homeCol != null ? 1 << homeCol.gameObject.layer : 0);
                int n = Physics.SphereCastNonAlloc(origin, 0.35f, back, hitBuffer, distance, mask, QueryTriggerInteraction.Ignore);
                Vector3[] homeFootprint = world != null && world.SelectedHouse != null ? world.SelectedHouse.Footprint : null;
                for (int i = 0; i < n; i++)
                {
                    float hd = hitBuffer[i].distance;
                    if (hd <= 0f || hd >= wanted) continue; // distance 0 = origin already inside: ignore
                    Collider c = hitBuffer[i].collider;
                    bool isHome = homeCol != null && c == homeCol;
                    if (!isHome && (c == null || c.gameObject.layer != Layers.Buildings)) continue; // other objects on the shell's layer
                    if (!endInside && !isHome && !HomeOcclusion.IsOnFootprint(hitBuffer[i].point, homeFootprint, HomeOcclusion.WallMargin)) continue;
                    wanted = hd;
                }
                bool occluded = !float.IsPositiveInfinity(wanted);
                float target = occluded ? Mathf.Min(distance, Mathf.Max(2f, wanted - 0.5f)) : distance;
                float current = Mathf.Min(occlusionDistance, distance);
                // move in quickly when a building gets in the way, out gently while still limited, at zoom speed when free
                float rate = target < current ? 14f : (occluded ? 4f : zoomSharpness);
                occlusionDistance = Mathf.Lerp(current, target, Damp(rate, dt));
                // never let the smoothing park the camera inside a building for a few frames (pulling in to a near face,
                // or easing out through a building that stands between the pivot and the street): jump to the target instead
                if (!Mathf.Approximately(occlusionDistance, target) && CameraClearance.IsInsideBuilding(pivot + back * occlusionDistance, 0.4f))
                {
                    occlusionDistance = target;
                }
                d = occlusionDistance;
            }
            else
            {
                occlusionDistance = distance;
            }

            Vector3 camPos = pivot + back * d;
            float groundY = GroundHeightAtCamera(camPos);
            if (camPos.y < groundY + groundClearance) camPos.y = groundY + groundClearance;
            // safety net (street view only; home view cuts the shell away itself): still inside a building, e.g. because the
            // 2 m minimum pull-in lies behind the near face, so rise over its roof
            if (avoidBuildingOcclusion && !homeView && CameraClearance.IsInsideBuilding(camPos, 0.4f)
                && CameraClearance.RoofAbove(camPos, out float roofY))
            {
                camPos.y = Mathf.Max(camPos.y, roofY + groundClearance);
            }

            camTransform.position = camPos;
            Vector3 look = pivot - camPos;
            if (look.sqrMagnitude > 1e-6f) camTransform.rotation = Quaternion.LookRotation(look, Vector3.up);
        }

        /// <summary>The enabled collider of the house shell (tag HomeShell), looked up again every 2 s while missing.</summary>
        private Collider HomeOccluder()
        {
            if (homeOccluder != null && homeOccluder.enabled && homeOccluder.gameObject.activeInHierarchy) return homeOccluder;
            homeOccluder = null;
            if (Time.unscaledTime < nextHomeOccluderSearch) return null;
            nextHomeOccluderSearch = Time.unscaledTime + 2f;
            GameObject shell;
            try { shell = GameObject.FindWithTag(Tags.HomeShell); }
            catch (UnityException) { return null; } // tag not defined (tests without project settings)
            if (shell == null) return null;
            foreach (Collider c in shell.GetComponentsInChildren<Collider>(false))
            {
                if (c.enabled && !c.isTrigger) { homeOccluder = c; break; }
            }
            return homeOccluder;
        }

        private float GroundHeightAtCamera(Vector3 camPos)
        {
            float top = Mathf.Max(camPos.y, corridor != null ? corridor.TopY : camPos.y) + 100f;
            if (Physics.Raycast(new Vector3(camPos.x, top, camPos.z), Vector3.down, out RaycastHit hit, top - camPos.y + 200f,
                    Layers.CameraGroundMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }
            return float.NegativeInfinity;
        }

        private void SnapToTarget()
        {
            pivot = targetPivot;
            distance = targetDistance;
            yaw = targetYaw;
            pitch = TargetPitch();
            occlusionDistance = distance;
            poseInitialised = true;
            if (camTransform != null) PlaceCamera(0f);
        }

        private float TargetPitch()
        {
            return Mathf.Clamp(PitchCurve(targetDistance) + pitchOffset, MinPitch, MaxPitch);
        }

        /// <summary>Pitch for a distance: low and close to the street when zoomed in, steep for the overview.</summary>
        private float PitchCurve(float d)
        {
            float min = homeView ? homeMinDistance : streetMinDistance;
            float max = homeView ? homeMaxDistance : streetMaxDistance;
            // logarithmic zoom feels uniform per scroll notch
            float t = Mathf.InverseLerp(Mathf.Log(Mathf.Max(0.1f, min)), Mathf.Log(Mathf.Max(0.2f, max)), Mathf.Log(Mathf.Max(0.1f, d)));
            t = t * t * (3f - 2f * t);
            return homeView ? Mathf.Lerp(homePitchClose, homePitchFar, t) : Mathf.Lerp(streetPitchClose, streetPitchFar, t);
        }

        private float ClampDistance(float d)
        {
            return homeView ? Mathf.Clamp(d, homeMinDistance, homeMaxDistance) : Mathf.Clamp(d, streetMinDistance, streetMaxDistance);
        }

        private static float Damp(float sharpness, float dt)
        {
            return dt <= 0f ? 1f : 1f - Mathf.Exp(-sharpness * dt);
        }

        // ------------------------------------------------------------------ services and events

        private void ResolveServices(bool logMissing)
        {
            nextServiceRetry = Time.unscaledTime + ServiceRetrySeconds;
            if (world == null && Services.TryGet(out world)) corridor = StreetCorridor.Create(world);
            if (home == null) Services.TryGet(out home);
            if (views == null) Services.TryGet(out views);
            if (residents == null) Services.TryGet(out residents);
            if (settings == null && Services.TryGet(out settings)) ApplySettings(settings.Current);

            if (logMissing && world == null && !warnedNoWorld)
            {
                HLLog.Warn("GodCamera: IWorldData is not registered; the camera is not clamped to the street until it is");
                warnedNoWorld = true;
            }
            if (world != null && corridor == null && !warnedNoWorld)
            {
                HLLog.Warn("GodCamera: world data has no stations or bounds; camera clamp disabled");
                warnedNoWorld = true;
            }
        }

        private void ApplySettings(GameSettings s)
        {
            speedMultiplier = s != null ? Mathf.Clamp(s.CameraSpeed, 0.5f, 2f) : 1f;
        }

        private void SetHomeViewLimits(bool active)
        {
            if (homeView == active) return;
            homeView = active;
            pitchOffset = Mathf.Clamp(pitchOffset, -pitchOffsetRange, pitchOffsetRange);
            targetDistance = ClampDistance(targetDistance);
        }
    }

    /// <summary>
    /// Keeps the street camera out of building volumes. Building colliders are non-convex MeshColliders, so an overlap test
    /// alone only sees points near a wall; a point deep inside a building is found by a downward ray from above that hits a
    /// roof (or slab, balcony, eave) above the point.
    /// </summary>
    public static class CameraClearance
    {
        public static int BuildingMask => 1 << Layers.Buildings;

        /// <summary>Height above the point that the roof probe starts from (taller than any building on the street).</summary>
        public const float ProbeHeight = 200f;

        /// <summary>True when a sphere of <paramref name="radius"/> at <paramref name="p"/> touches a building collider, or a building surface lies above <paramref name="p"/>.</summary>
        public static bool IsInsideBuilding(Vector3 p, float radius)
        {
            if (Physics.CheckSphere(p, radius, BuildingMask, QueryTriggerInteraction.Ignore)) return true;
            return RoofAbove(p, out float roofY) && roofY > p.y; // a roof just below p is the safety net's job, not a pull-in
        }

        /// <summary>Top-most building surface above <paramref name="p"/> (at most <see cref="ProbeHeight"/> m up, down to 0.5 m below it).</summary>
        public static bool RoofAbove(Vector3 p, out float roofY)
        {
            if (Physics.Raycast(new Vector3(p.x, p.y + ProbeHeight, p.z), Vector3.down, out RaycastHit hit, ProbeHeight + 0.5f,
                    BuildingMask, QueryTriggerInteraction.Ignore))
            {
                roofY = hit.point.y;
                return true;
            }
            roofY = p.y;
            return false;
        }
    }

    /// <summary>Decides which occlusion hits may pull the street camera in: only hits on the player's house (footprint in XZ, with a wall margin).</summary>
    public static class HomeOcclusion
    {
        /// <summary>Metres outside the footprint polygon that still count as the house (wall thickness, eaves, sphere-cast radius).</summary>
        public const float WallMargin = 1.0f;

        /// <summary>True when <paramref name="p"/> lies inside the XZ footprint or within <paramref name="margin"/> of its edges. Null/short footprint = false.</summary>
        public static bool IsOnFootprint(Vector3 p, Vector3[] footprint, float margin)
        {
            if (footprint == null || footprint.Length < 3) return false;
            bool inside = false;
            float m2 = margin * margin;
            for (int i = 0, j = footprint.Length - 1; i < footprint.Length; j = i++)
            {
                Vector3 a = footprint[i], b = footprint[j];
                if ((a.z > p.z) != (b.z > p.z) && p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x) inside = !inside;
                float abx = b.x - a.x, abz = b.z - a.z;
                float len2 = abx * abx + abz * abz;
                float t = len2 > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * abx + (p.z - a.z) * abz) / len2) : 0f;
                float dx = a.x + abx * t - p.x, dz = a.z + abz * t - p.z;
                if (dx * dx + dz * dz <= m2) return true;
            }
            return inside;
        }
    }
}
