using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HL.Game.Boot
{
    /// <summary>
    /// Self-check of a built player (M9, playable milestone). Off unless the player is started with
    /// <c>-smoke &lt;folder&gt;</c> (usually together with <c>-autostart</c>). It waits for a running game, then checks
    /// residents, HUD and the camera by queueing real Input System events (pan D, orbit E, zoom wheel, Tab cycles the
    /// household), writes screenshots into the folder and logs one line <c>[HL] SMOKE RESULT OK|FAILED …</c>.
    /// <c>-smokequit N</c> quits the player N seconds after start (default: stays open).
    /// No effect on normal play.
    /// </summary>
    public sealed class PlayerSmokeCheck : MonoBehaviour
    {
        private string folder;
        private float quitAfter = -1f;
        private int errorCount;
        private string firstError;
        private int failures;
        private string report = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MaybeStart()
        {
            string dir = null;
            float quit = -1f;
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception) { return; }
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-smoke", StringComparison.OrdinalIgnoreCase)) dir = args[i + 1];
                else if (string.Equals(args[i], "-smokequit", StringComparison.OrdinalIgnoreCase))
                    float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out quit);
            }
            if (string.IsNullOrEmpty(dir)) return;
            // Queued events must reach the game even when another app has the focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var go = new GameObject("PlayerSmokeCheck");
            DontDestroyOnLoad(go);
            var check = go.AddComponent<PlayerSmokeCheck>();
            check.folder = dir;
            check.quitAfter = quit;
        }

        private void OnEnable() { Application.logMessageReceivedThreaded += OnLog; }
        private void OnDisable() { Application.logMessageReceivedThreaded -= OnLog; }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errorCount++;
            if (firstError == null) firstError = message;
        }

        private void Start()
        {
            try { Directory.CreateDirectory(folder); }
            catch (Exception e) { HLLog.Exception("SMOKE cannot create " + folder, e); }
            HLLog.Info("SMOKE start, screenshots in " + folder);
            StartCoroutine(Run());
        }

        private void Check(bool ok, string what)
        {
            report += (ok ? " ok:" : " FAIL:") + what + ";";
            if (!ok) failures++;
            HLLog.Info("SMOKE " + (ok ? "ok   " : "FAIL ") + what);
        }

        private IEnumerator Run()
        {
            float start = Time.realtimeSinceStartup;
            IGameFlow flow = null;
            IResidentViews views = null;
            while (Time.realtimeSinceStartup - start < 60f)
            {
                if (flow == null) Services.TryGet(out flow);
                if (views == null) Services.TryGet(out views);
                if (flow != null && flow.Phase == GamePhase.Playing && views != null && views.All.Count > 0) break;
                yield return null;
            }
            Check(flow != null && flow.Phase == GamePhase.Playing, "game is playing (phase " + (flow != null ? flow.Phase.ToString() : "none") + ")");
            yield return new WaitForSecondsRealtime(3f);

            // Close the first-run help window so the HUD and the camera get the input.
            HelpOverlay help = FindAnyObjectByType<HelpOverlay>(FindObjectsInactive.Include);
            if (help != null && help.IsOpen) { help.Close(); HLLog.Info("SMOKE closed the first-run help window"); }
            yield return new WaitForSecondsRealtime(1f);

            int household = 0, total = 0, visible = 0;
            IResidentRegistry registry;
            if (views != null)
            {
                Services.TryGet(out registry);
                for (int i = 0; i < views.All.Count; i++)
                {
                    IResidentView v = views.All[i];
                    total++;
                    if (v.IsVisible) visible++;
                    IResident r = registry != null ? registry.Get(v.ResidentId) : null;
                    if (r != null && r.IsHousehold) household++;
                }
            }
            Check(household == 2 && total >= 12, "residents spawned: " + total + " (" + household + " household, " + visible + " visible)");

            GameObject hud = GameObject.Find("HudCanvas");
            Canvas hudCanvas = hud != null ? hud.GetComponent<Canvas>() : null;
            Check(hudCanvas != null && hudCanvas.isActiveAndEnabled, "HUD canvas active");

            IClock clock;
            Services.TryGet(out clock);
            float clockStart = clock != null ? (float)clock.TotalMinutes : -1f;

            Shot("smoke_01_start");
            yield return new WaitForSecondsRealtime(0.5f);

            ICameraRig rig;
            Services.TryGet(out rig);
            Check(rig != null && rig.Camera != null, "camera rig present");
            if (rig != null)
            {
                // Own virtual devices: the real ones are disabled while another app has the focus.
                Keyboard kb = InputSystem.AddDevice<Keyboard>("SmokeKeyboard");
                Mouse mouse = InputSystem.AddDevice<Mouse>("SmokeMouse");
                yield return null;
                HLLog.Info("SMOKE input devices added (app focused " + Application.isFocused + ", kb enabled " + kb.enabled + ")");
                Vector2 centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);

                // Pan: hold D.
                Vector3 p0 = rig.Pivot;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
                yield return new WaitForSecondsRealtime(1.2f);
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                float moved = Vector3.Distance(p0, rig.Pivot);
                Check(moved > 1f, "pan with D moved the pivot " + moved.ToString("0.0") + " m");

                // Orbit: hold E.
                float y0 = rig.Yaw;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(1f);
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                float turned = Mathf.Abs(Mathf.DeltaAngle(y0, rig.Yaw));
                Check(turned > 5f, "orbit with E turned " + turned.ToString("0") + " deg");

                // Zoom: wheel steps over the middle of the screen.
                float d0 = rig.Distance;
                for (int i = 0; i < 4; i++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre, scroll = new Vector2(0f, 120f) });
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre });
                    yield return new WaitForSecondsRealtime(0.15f);
                }
                yield return new WaitForSecondsRealtime(1.2f);
                float zoomed = Mathf.Abs(d0 - rig.Distance);
                Check(zoomed > 0.5f, "zoom with the wheel changed the distance " + d0.ToString("0") + " -> " + rig.Distance.ToString("0") + " m");
                Shot("smoke_02_camera_moved");

                // Tab selects a household member; F follows it.
                ISelectionService selection;
                Services.TryGet(out selection);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Tab));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.5f);
                Check(selection != null && selection.SelectedId != 0 && selection.CanControlSelected,
                    "Tab selected a household member (id " + (selection != null ? selection.SelectedId : 0) + ")");
                int hotkeys = 0;
                Action<HotkeyPressed> onHotkey = e => { hotkeys++; HLLog.Info("SMOKE hotkey " + e.Key); };
                Services.Events.Subscribe(onHotkey);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));
                int followedAt = -1;
                for (int i = 0; i < 30; i++)
                {
                    yield return null;
                    if (i == 2) InputSystem.QueueStateEvent(kb, new KeyboardState());
                    if (followedAt < 0 && rig.FollowedResidentId != 0) followedAt = i;
                }
                Services.Events.Unsubscribe(onHotkey);
                IResidentView sel = views != null && selection != null ? views.Get(selection.SelectedId) : null;
                HLLog.Info("SMOKE follow diag: hotkeys " + hotkeys + ", followed at frame " + followedAt + ", now " + rig.FollowedResidentId
                    + ", selected view visible " + (sel != null && sel.IsVisible) + ", focused " + Application.isFocused);
                yield return new WaitForSecondsRealtime(2.5f);
                Check(followedAt >= 0, "F follows the selected resident (" + rig.FollowedResidentId + " after 2.5 s)");
                Shot("smoke_03_selected_follow");
                yield return new WaitForSecondsRealtime(0.5f);

                // Zoom back out with the wheel to the street overview (F again stops following).
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                for (int i = 0; i < 12; i++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre, scroll = new Vector2(0f, -120f) });
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = centre });
                    yield return new WaitForSecondsRealtime(0.1f);
                }
                yield return new WaitForSecondsRealtime(2f);
                Check(rig.Distance > 60f, "zoom out to the street overview (" + rig.Distance.ToString("0") + " m)");
                Shot("smoke_05_street_overview");
                yield return new WaitForSecondsRealtime(0.5f);
                InputSystem.RemoveDevice(kb);
                InputSystem.RemoveDevice(mouse);
            }

            yield return new WaitForSecondsRealtime(20f);
            float clockNow = clock != null ? (float)clock.TotalMinutes : -1f;
            Check(clock != null && clockNow > clockStart, "clock advances (" + clockStart.ToString("0") + " -> " + clockNow.ToString("0") + " game min)");
            Shot("smoke_04_later");
            yield return new WaitForSecondsRealtime(0.5f);

            // USER-001: only the player's own house pulls the street camera in, other buildings do not.
            yield return OcclusionProbe();

            // Rendered frame rate (spec 6 / AC2): the batch-mode playtest cannot measure it, the built player can.
            yield return PerfProbe();

            Check(errorCount == 0, "no errors or exceptions logged (" + errorCount + (firstError != null ? ", first: " + firstError : "") + ")");
            HLLog.Info("SMOKE RESULT " + (failures == 0 ? "OK" : "FAILED (" + failures + ")") + ":" + report);

            if (quitAfter > 0f)
            {
                float left = quitAfter - (Time.realtimeSinceStartup - start);
                if (left > 0f) yield return new WaitForSecondsRealtime(left);
                HLLog.Info("SMOKE quitting");
                Application.Quit();
            }
        }

        // ------------------------------------------------------------------ perf probe (spec 6, AC2)

        /// <summary>Street budget (spec 6): 30 fps at 1440×900.</summary>
        public const float StreetFpsTarget = 30f;
        /// <summary>Home-view budget (spec 6): 45 fps.</summary>
        public const float HomeFpsTarget = 45f;
        private const float PerfWarmUpSeconds = 2f;
        private const float PerfMeasureSeconds = 10f;

        /// <summary>One measured camera pose in perf.json.</summary>
        [Serializable]
        public sealed class PerfPose
        {
            public string Name;
            public float Distance;
            public float Pitch;
            public bool HomeView;
            public int Frames;
            public float Seconds;
            public float AvgFps;
            /// <summary>Mean of the slowest 1 % of frame times (ms).</summary>
            public float OnePercentLowMs;
            /// <summary>1000 / <see cref="OnePercentLowMs"/>.</summary>
            public float OnePercentLowFps;
            public float WorstFrameMs;
            /// <summary>Mean GPU frame time from FrameTimingManager (ms), -1 when the platform reports none.</summary>
            public float AvgGpuMs;
            /// <summary>Mean CPU main-thread frame time from FrameTimingManager (ms), -1 when unavailable.</summary>
            public float AvgCpuMs;
            public float TargetFps;
            public bool Pass;
        }

        /// <summary>Root object of perf.json.</summary>
        [Serializable]
        public sealed class PerfReport
        {
            public string MeasuredAt;
            public int ScreenWidth;
            public int ScreenHeight;
            public string GraphicsDevice;
            public string QualityLevel;
            public bool BatchMode;
            /// <summary>True when frames were really drawn (not batch mode): only then are the numbers a frame rate.</summary>
            public bool RenderingIncluded;
            public bool FrameTimingEnabled;
            public PerfPose[] Poses;
        }

        /// <summary>
        /// Holds three camera poses (street 60 m, street at the maximum zoom, home view) for 10 s each after a 2 s warm-up
        /// with vSync and the frame cap off, writes perf.json into the smoke folder and checks the spec 6 budgets.
        /// </summary>
        /// <summary>
        /// USER-001 check in the built player: the camera stands in front of a building door looking out at the street, with
        /// the building between the pivot and the camera (camera end point outside every building). For other buildings the
        /// camera must keep its full distance; for the player's house it must pull in.
        /// </summary>
        private IEnumerator OcclusionProbe()
        {
            ICameraRig rig; IWorldData world; IHomeService home;
            Services.TryGet(out rig);
            Services.TryGet(out world);
            Services.TryGet(out home);
            if (rig == null || world == null || world.Buildings == null)
            {
                Check(false, "USER-001 probe needs ICameraRig and IWorldData");
                yield break;
            }
            bool savedHome = home != null && home.IsHomeView;
            if (home != null && home.IsHomeView) home.SetHomeView(false);
            rig.StopFollowing();
            Vector3 savedPivot = rig.Pivot; float savedYaw = rig.Yaw, savedPitch = rig.Pitch, savedDist = rig.Distance;

            const float pitchDeg = 25f;
            var hits = new RaycastHit[16];
            int tested = 0, kept = 0;
            string worst = "";
            float worstRatio = 2f;
            BuildingInfo selected = world.SelectedHouse;
            var candidates = new List<BuildingInfo>();
            foreach (var b in world.Buildings)
            {
                if (b == null || !b.HasDoor || b.Footprint == null) continue;
                if (selected != null && b.OsmId == selected.OsmId) continue;
                candidates.Add(b);
            }
            int stride = Mathf.Max(1, candidates.Count / 10);
            for (int i = 0; i < candidates.Count && tested < 8; i += stride)
            {
                var b = candidates[i];
                float ratio;
                bool done = false;
                foreach (float dist in new[] { 40f, 60f, 90f })
                {
                    if (!PoseBehind(b, dist, pitchDeg, hits, false, out Vector3 pivot, out float yaw)) continue;
                    rig.SetPose(pivot, yaw, pitchDeg, dist);
                    yield return new WaitForSecondsRealtime(0.6f);
                    ratio = HorizontalRatio(rig);
                    tested++;
                    if (ratio >= 0.9f) kept++;
                    if (ratio < worstRatio) { worstRatio = ratio; worst = (string.IsNullOrEmpty(b.Address) ? "osm " + b.OsmId : b.Address) + " at " + dist.ToString("0") + " m"; }
                    if (tested == 1) { Shot("smoke_06_user001_other_building"); yield return null; yield return null; } // capture this pose
                    done = true;
                    break;
                }
                if (!done) continue;
            }
            Check(tested >= 3 && kept == tested, "USER-001: other buildings do not pull the camera in (" + kept + "/" + tested
                + " kept full distance; worst " + worstRatio.ToString("0.00") + " " + worst + ")");

            if (selected != null && selected.HasDoor)
            {
                bool homeTested = false;
                var tries = new List<Vector2>(); // (distance, yaw offset)
                foreach (float off in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f })
                    foreach (float dd in new[] { 40f, 32f, 50f })
                        tries.Add(new Vector2(dd, off));
                foreach (var t in tries)
                {
                    float dist = t.x;
                    if (!PoseBehind(selected, dist, pitchDeg, hits, true, out Vector3 pivot, out float yaw, t.y)) continue;
                    rig.SetPose(pivot, yaw, pitchDeg, dist);
                    yield return new WaitForSecondsRealtime(0.8f);
                    float r = HorizontalRatio(rig);
                    bool inHome = home != null && home.IsHomeView;
                    Check(r < 0.8f || inHome, "USER-001: the player's house still pulls the camera in (ratio " + r.ToString("0.00")
                        + " at " + dist.ToString("0") + " m, yaw offset " + t.y.ToString("0") + ", home view " + inHome + ")");
                    Shot("smoke_07_user001_home_occludes"); yield return null; yield return null; // let the end-of-frame capture see this pose
                    homeTested = true;
                    break;
                }
                if (!homeTested) Check(false, "USER-001: no camera pose found behind the player's house");
            }
            else Check(false, "USER-001: no selected house with a door");

            if (home != null && home.IsHomeView != savedHome) home.SetHomeView(savedHome);
            rig.SetPose(savedPivot, savedYaw, savedPitch, savedDist);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>Pivot 4 m out of the door, camera behind the building; true when the camera end point is outside every
        /// building and the building itself (home or not, as asked) lies between pivot and camera.</summary>
        private static bool PoseBehind(BuildingInfo b, float dist, float pitchDeg, RaycastHit[] hits, bool wantHome,
            out Vector3 pivot, out float yaw, float yawOffset = 0f)
        {
            Vector3 outward = b.DoorOutward; outward.y = 0f;
            if (outward.sqrMagnitude < 1e-4f) outward = Vector3.forward;
            outward.Normalize();
            pivot = b.DoorPosition + outward * 4f;
            yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg + yawOffset;
            Vector3 back = Quaternion.Euler(pitchDeg, yaw, 0f) * Vector3.back;
            if (HL.Game.CameraInput.CameraClearance.IsInsideBuilding(pivot + back * dist, 1.5f)) return false;
            // the player's house prism is the shell's click collider (Interactable), not on the Buildings layer
            int mask = HL.Game.CameraInput.CameraClearance.BuildingMask | (wantHome ? 1 << Layers.Interactable : 0);
            if (wantHome && HL.Game.CameraInput.HomeOcclusion.IsOnFootprint(pivot + back * dist, b.Footprint, 1.5f)) return false;
            int n = Physics.SphereCastNonAlloc(pivot + Vector3.up, 0.35f, back, hits, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance <= 0f) continue;
                if (HL.Game.CameraInput.HomeOcclusion.IsOnFootprint(hits[i].point, b.Footprint, HL.Game.CameraInput.HomeOcclusion.WallMargin))
                    return true;
            }
            return false;
        }

        private static float HorizontalRatio(ICameraRig rig)
        {
            Vector3 d = rig.Camera.transform.position - rig.Pivot; d.y = 0f;
            float expected = rig.Distance * Mathf.Cos(rig.Pitch * Mathf.Deg2Rad);
            return expected > 0.01f ? d.magnitude / expected : 1f;
        }

        private IEnumerator PerfProbe()
        {
            ICameraRig rig; IWorldData world; IHomeService home;
            Services.TryGet(out rig);
            Services.TryGet(out world);
            Services.TryGet(out home);
            if (rig == null || world == null)
            {
                Check(false, "perf probe needs ICameraRig and IWorldData");
                yield break;
            }

            int savedVSync = QualitySettings.vSyncCount;
            int savedTarget = Application.targetFrameRate;
            bool savedHome = home != null && home.IsHomeView;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            var report = new PerfReport
            {
                MeasuredAt = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                ScreenWidth = Screen.width,
                ScreenHeight = Screen.height,
                GraphicsDevice = SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType,
                QualityLevel = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "",
                BatchMode = Application.isBatchMode,
                RenderingIncluded = !Application.isBatchMode,
                FrameTimingEnabled = FrameTimingManager.IsFeatureEnabled(),
            };
            var poses = new List<PerfPose>();

            float s = world.StreetLength * 0.55f;
            Vector3 pivot = world.PointOnStreet(s);
            Vector3 a = world.PointOnStreet(Mathf.Max(0f, s - 5f));
            Vector3 b = world.PointOnStreet(Mathf.Min(world.StreetLength, s + 5f));
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg + 20f;

            if (home != null && home.IsHomeView) home.SetHomeView(false);
            rig.SetPose(pivot, yaw, 35f, 60f);
            var street60 = new PerfPose { Name = "street_60m", TargetFps = StreetFpsTarget };
            yield return MeasurePose(rig, street60);
            poses.Add(street60);

            // Worst case: maximum street zoom (GodCamera streetMaxDistance) at the flattest pitch the player can drag to
            // there (far curve 62° - 20° drag range), so the most backdrop trees and facades are in view.
            rig.SetPose(pivot, yaw, 42f, 1000f); // SetPose clamps to the street maximum
            var streetFar = new PerfPose { Name = "street_max_distance", TargetFps = StreetFpsTarget };
            yield return MeasurePose(rig, streetFar);
            poses.Add(streetFar);

            if (home != null)
            {
                home.SetHomeView(true);
                rig.FocusHome();
                var homePose = new PerfPose { Name = "home_view", HomeView = true, TargetFps = HomeFpsTarget };
                yield return MeasurePose(rig, homePose);
                poses.Add(homePose);
                home.SetHomeView(savedHome);
            }
            else Check(false, "perf probe: no IHomeService, home view not measured");

            report.Poses = poses.ToArray();
            string path = Path.Combine(folder, "perf.json");
            try { File.WriteAllText(path, JsonUtility.ToJson(report, true)); HLLog.Info("SMOKE perf written to " + path); }
            catch (Exception e) { HLLog.Exception("SMOKE cannot write " + path, e); }

            QualitySettings.vSyncCount = savedVSync;
            Application.targetFrameRate = savedTarget;

            foreach (PerfPose p in poses)
            {
                Check(p.Pass, (p.HomeView ? "home perf " : "street perf ") + p.Name + ": avg " + p.AvgFps.ToString("0.0")
                    + " fps (target " + p.TargetFps.ToString("0") + "), 1% low " + p.OnePercentLowFps.ToString("0.0")
                    + " fps, gpu " + p.AvgGpuMs.ToString("0.0") + " ms at " + p.Distance.ToString("0") + " m, "
                    + report.ScreenWidth + "x" + report.ScreenHeight);
            }
        }

        private static IEnumerator MeasurePose(ICameraRig rig, PerfPose pose)
        {
            yield return new WaitForSecondsRealtime(PerfWarmUpSeconds);
            pose.Distance = rig.Distance;
            pose.Pitch = rig.Pitch;
            var frameTimes = new List<float>(4096);
            var timings = new FrameTiming[1];
            double gpuSum = 0, cpuSum = 0;
            int gpuN = 0, cpuN = 0;
            float total = 0f;
            while (total < PerfMeasureSeconds)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                frameTimes.Add(dt);
                total += dt;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    if (timings[0].gpuFrameTime > 0.0) { gpuSum += timings[0].gpuFrameTime; gpuN++; }
                    if (timings[0].cpuFrameTime > 0.0) { cpuSum += timings[0].cpuFrameTime; cpuN++; }
                }
            }
            Summarise(pose, frameTimes, total, gpuN > 0 ? (float)(gpuSum / gpuN) : -1f, cpuN > 0 ? (float)(cpuSum / cpuN) : -1f);
        }

        /// <summary>Fills the fps fields of <paramref name="pose"/> from frame times in seconds (pure, unit-tested).</summary>
        public static void Summarise(PerfPose pose, List<float> frameTimes, float totalSeconds, float gpuMs, float cpuMs)
        {
            int n = frameTimes != null ? frameTimes.Count : 0;
            pose.Frames = n;
            pose.Seconds = totalSeconds;
            pose.AvgGpuMs = gpuMs;
            pose.AvgCpuMs = cpuMs;
            if (n == 0 || totalSeconds <= 0f)
            {
                pose.AvgFps = 0f; pose.OnePercentLowMs = 0f; pose.OnePercentLowFps = 0f; pose.WorstFrameMs = 0f; pose.Pass = false;
                return;
            }
            var sorted = new List<float>(frameTimes);
            sorted.Sort((x, y) => y.CompareTo(x)); // slowest first
            int worst = Mathf.Max(1, Mathf.CeilToInt(n * 0.01f));
            float sum = 0f;
            for (int i = 0; i < worst; i++) sum += sorted[i];
            pose.AvgFps = n / totalSeconds;
            pose.OnePercentLowMs = sum / worst * 1000f;
            pose.OnePercentLowFps = pose.OnePercentLowMs > 0f ? 1000f / pose.OnePercentLowMs : 0f;
            pose.WorstFrameMs = sorted[0] * 1000f;
            pose.Pass = pose.AvgFps >= pose.TargetFps;
        }

        private void Shot(string name)
        {
            string path = Path.Combine(folder, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            HLLog.Info("SMOKE screenshot " + path);
        }
    }
}
