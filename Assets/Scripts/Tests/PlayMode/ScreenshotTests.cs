using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// Review screenshots (spec 3, category Screenshots): ten 1440×900 PNGs in Logs/screens/ rendered through the game
    /// camera into a render texture, so the run works in batch mode. One test walks through every scene in a fixed order
    /// (day shots first, the heat overlay in the afternoon, night last); a failing shot is recorded and the others still
    /// run. Logs/screens/index.txt lists every file with what it shows.
    /// </summary>
    [TestFixture]
    [Category("Screenshots")]
    public sealed class ScreenshotTests
    {
        private readonly List<string> failures = new List<string>();
        private readonly List<string> notes = new List<string>();
        private readonly StringBuilder index = new StringBuilder();
        private Mouse addedMouse;
        /// <summary>Real seconds for M8's build hint (polled every BuildCataloguePanel.HintSeconds) to show the ghost's issue.</summary>
        private const float HintRefreshWait = 0.5f;
        private bool inputSettingsChanged;
        private InputSettings.BackgroundBehavior savedBackground;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehaviour;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (addedMouse != null)
            {
                InputSystem.RemoveDevice(addedMouse);
                addedMouse = null;
            }
            if (inputSettingsChanged)
            {
                InputSystem.settings.backgroundBehavior = savedBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehaviour;
                inputSettingsChanged = false;
            }
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest]
        [Category("Screenshots")]
        [Timeout(900000)]
        public IEnumerator CaptureReviewScreenshots()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            failures.Clear();
            notes.Clear();
            index.Length = 0;
            Directory.CreateDirectory(ScreenshotUtil.ScreensDirectory);

            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            IClock clock = GameTestUtil.Get<IClock>();

            // Let the street come alive: neighbours leave their doors, the household starts its day.
            yield return GameTestUtil.RunGameMinutes(40f, GameSpeed.Ultra, 30f);
            clock.SetSpeed(GameSpeed.Normal);

            // 1. Street overview.
            {
                float s = world.StreetLength * 0.55f;
                Vector3 pivot = world.PointOnStreet(s);
                // Mostly along the street and steep enough that the camera line clears the facades: a pose across the
                // houses makes GodCamera's occlusion avoidance pull the camera in front of a facade (balconies fill the shot).
                float yaw = YawAlongStreet(world, s) + 20f;
                rig.SetPose(pivot, yaw, 55f, 220f);
                yield return Shot("01_street_overview.png", "Street overview of Böszörményi út", false);
            }

            // 2. Sidewalk close-up with residents.
            {
                Vector3 crowd;
                if (FindCrowd(registry, home, out crowd)) rig.FocusOn(crowd, 10f, true);
                else
                {
                    notes.Add("02: no residents found outdoors; close-up at the house door");
                    rig.FocusOn(home.EntryOutside, 10f, true);
                }
                yield return Shot("02_sidewalk_closeup.png", "Sidewalk close-up with residents", false);
            }

            // 3. A conversation with bubbles.
            yield return ConversationShot(rig, home, registry, clock);

            // 4. A tram stop.
            {
                var stops = new List<PoiInfo>();
                world.GetPois(PoiKind.TramStop, stops);
                if (stops.Count == 0) world.GetPois(PoiKind.Shelter, stops);
                if (stops.Count > 0)
                {
                    PoiInfo stop = stops[0];
                    float yaw = Mathf.Atan2(-stop.Forward.x, -stop.Forward.z) * Mathf.Rad2Deg;
                    rig.SetPose(stop.Position, yaw, 30f, 18f);
                    yield return Shot("04_tram_stop.png", "Tram stop " + stop.Label, false);
                }
                else failures.Add("04_tram_stop.png: the world has no TramStop or Shelter POI");
            }

            // 5. The home shell from the street.
            {
                home.SetHomeView(false);
                BuildingInfo house = world.SelectedHouse;
                Vector3 outward = house != null && house.HasDoor ? house.DoorOutward : Vector3.forward;
                Vector3 door = house != null && house.HasDoor ? house.DoorPosition : home.EntryOutside;
                float yaw = Mathf.Atan2(-outward.x, -outward.z) * Mathf.Rad2Deg;
                // review round 1 (CROSS #4): pitch 18 / 38 m put the camera inside the building across the ~30 m street;
                // 35 deg / 18 m keeps it above the near half of the street
                rig.SetPose(door + Vector3.up * 6f, yaw, 35f, 18f);
                yield return Shot("05_home_shell.png", "Böszörményi út 16 (selected house) from the street", false);
            }

            // 6. Home view, cut-away walls.
            {
                home.SetHomeView(true);
                home.SetWallMode(WallViewMode.CutAway);
                rig.FocusHome();
                yield return Settle(1.5f);
                yield return Shot("06_home_cutaway.png", "Home view with cut-away walls", false);
            }

            // 7. Build mode: catalogue open and a placement ghost.
            yield return BuildModeShot(rig, home);

            // 8. HUD with a household resident selected.
            {
                IResident member = registry.Household[0];
                GameTestUtil.Get<ISelectionService>().Select(member.Id);
                bool inside = home.IsInside(member.Position);
                home.SetHomeView(inside);
                rig.FocusOn(member.Position, inside ? 9f : 12f, true);
                yield return Settle(0.5f);
                yield return Shot("08_hud_selected.png", "HUD with " + member.FullName + " selected", true);
            }

            // 9. Heat overlay on a hot afternoon.
            {
                home.SetHomeView(false);
                GameTestUtil.AdvanceClockTo(15f);
                IHeatService heat = GameTestUtil.Get<IHeatService>();
                heat.SetOverlayVisible(true);
                Vector3 pivot = home.EntryOutside;
                rig.SetPose(pivot, YawAlongStreet(world, NearestS(world, pivot)) + 40f, 55f, 110f);
                yield return Settle(1f);
                yield return Shot("09_heat_overlay.png", "Sun/shade heat overlay at 15:00", true);
                heat.SetOverlayVisible(false);
            }

            // 10. Night.
            {
                GameTestUtil.AdvanceClockTo(22.5f);
                Vector3 pivot = home.EntryOutside;
                rig.SetPose(pivot, YawAlongStreet(world, NearestS(world, pivot)) + 70f, 40f, 22f); // CROSS #4: was 22 deg / 45 m (inside the opposite block)
                yield return Settle(1f);
                yield return Shot("10_night.png", "Night with street lamps (22:30)", false, 0.004f);
            }

            File.WriteAllText(Path.Combine(ScreenshotUtil.ScreensDirectory, "index.txt"), index.ToString());
            for (int i = 0; i < notes.Count; i++) HLLog.Warn("screenshots: " + notes[i]);
            Assert.IsEmpty(failures, "screenshots failed:\n" + string.Join("\n", failures.ToArray()));
        }

        private IEnumerator ConversationShot(ICameraRig rig, IHomeService home, IResidentRegistry registry, IClock clock)
        {
            int speakerId = 0;
            Action<SpeechSpoken> onSpeech = e => speakerId = e.SpeakerId;
            Services.Events.Subscribe(onSpeech);
            IResident a = registry.Household[0];
            IResident b = registry.Household[1];
            a.Enqueue(ActionRequest.Talk(b.Id, SocialKind.Chat));
            yield return GameTestUtil.RunUntil(() => speakerId != 0 && GameTestUtil.CountVisibleBubbles() > 0, GameSpeed.Ultra, 150f);
            Services.Events.Unsubscribe(onSpeech);
            if (!GameTestUtil.WaitResult)
            {
                failures.Add("03_conversation.png: no conversation with a visible bubble within 150 s at speed 4");
                clock.SetSpeed(GameSpeed.Normal);
                yield break;
            }
            clock.SetSpeed(GameSpeed.Paused); // bubbles stay up while time stands still
            IResident speaker = registry.Get(speakerId);
            Vector3 at = speaker != null ? speaker.Position : a.Position;
            bool inside = home.IsInside(at);
            home.SetHomeView(inside);
            if (inside) home.SetWallMode(WallViewMode.CutAway);
            rig.FocusOn(at + Vector3.up * 1.2f, 6f, true);
            // Look slightly down on the pair from a little further away so the bubbles above their heads are in frame
            // (a near-horizontal close-up cut them off at the top edge).
            rig.SetPose(at + Vector3.up * 1.7f, rig.Yaw, 32f, 8.5f);
            yield return GameTestUtil.Frames(3);
            // bubbles fade/pop in over 0.15 s of REAL time; at ~1500 fps three frames are ~2 ms, so the shot caught them at
            // alpha ~0.02 (an empty, see-through box). Wait for the fade-in; game time is paused so they do not expire.
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("03_conversation.png", "Conversation with speech/reaction bubbles", false);
            clock.SetSpeed(GameSpeed.Normal);
            home.SetHomeView(false);
        }

        private IEnumerator BuildModeShot(ICameraRig rig, IHomeService home)
        {
            IBuildService build = GameTestUtil.Get<IBuildService>();
            IInputService input = GameTestUtil.Get<IInputService>();
            build.SetActive(true);
            yield return Settle(1f);
            build.BeginPlacement(CatalogIds.Armchair);
            yield return GameTestUtil.Frames(2);

            // Review round 1 (M9 finding 2): the pointer is given in LIVE screen pixels (the camera's own aspect and pixel
            // rect, exactly as a player's mouse), and the ghost must really show and follow it.
            Camera cam = rig.Camera;
            Vector3 valid, invalid;
            if (!FindPlacementSpot(build, home, cam, true, out valid))
            {
                failures.Add("07: no valid armchair spot visible above the build panel; the ghost cannot be shown");
                build.SetTool(BuildTool.Select);
                build.SetActive(false);
                yield break;
            }
            yield return MovePointer(LiveScreenPoint(cam, valid));
            yield return GameTestUtil.Frames(3);
            yield return new WaitForSecondsRealtime(HintRefreshWait); // the build panel's hint polls in real time
            if (!GhostShown())
                failures.Add("07: armchair ghost not shown at the pointer (live, pointer " + LiveScreenPoint(cam, valid)
                    + ", screen " + Screen.width + "x" + Screen.height + ", over UI " + input.IsPointerOverUI + ")");
            else if (build.CurrentIssue != PlacementIssue.None)
                failures.Add("07: ghost at a free spot shows the invalid tint (" + build.CurrentIssue + "; pointer " + input.PointerPosition
                    + ", wanted " + LiveScreenPoint(cam, valid) + ", cam rect " + cam.pixelRect + "; " + InputDiagnostics() + ")");

            // The screenshot: the capture retargets the camera to 1440×900, so the pointer is moved to the same world
            // spot in capture pixels for the capture frames, and the ghost state is recorded just before the render.
            bool shownInShot = false;
            PlacementIssue issueInShot = PlacementIssue.None;
            yield return Shot("07_build_mode.png", "Build mode: catalogue and armchair ghost (valid tint)", true, 0.02f,
                () => QueuePointer(LiveScreenPoint(cam, valid)),
                () => { shownInShot = GhostShown(); issueInShot = build.CurrentIssue; HLLog.Info("07 ghost: " + GhostWhere(cam) + "; pointer " + input.PointerPosition + ", over UI " + input.IsPointerOverUI + ", wanted " + LiveScreenPoint(cam, valid)); });
            if (!shownInShot) failures.Add("07: armchair ghost not visible in the screenshot");
            else if (issueInShot != PlacementIssue.None) failures.Add("07: screenshot ghost is tinted invalid (" + issueInShot + ")");

            // Invalid tint: the same ghost over an occupied spot (or outside the rooms) must stay visible and report an issue.
            if (FindPlacementSpot(build, home, cam, false, out invalid))
            {
                yield return MovePointer(LiveScreenPoint(cam, invalid));
                yield return GameTestUtil.Frames(3);
                yield return new WaitForSecondsRealtime(HintRefreshWait); // the build panel's hint polls in real time
                if (!GhostShown()) failures.Add("07b: ghost not shown over an occupied spot");
                else if (build.CurrentIssue == PlacementIssue.None) failures.Add("07b: ghost over an occupied spot is tinted valid");
                bool shownInvalid = false;
                PlacementIssue invalidIssue = PlacementIssue.None;
                yield return Shot("07b_build_invalid.png", "Build mode: armchair ghost over an occupied spot (invalid tint)", true, 0.02f,
                    () => QueuePointer(LiveScreenPoint(cam, invalid)),
                    () => { shownInvalid = GhostShown(); invalidIssue = build.CurrentIssue; });
                if (!shownInvalid || invalidIssue == PlacementIssue.None)
                    failures.Add("07b: screenshot does not show an invalid ghost (shown " + shownInvalid + ", issue " + invalidIssue + ")");
            }
            else notes.Add("07b: no occupied spot in view; invalid tint not captured");

            build.SetTool(BuildTool.Select);
            build.SetActive(false);
            yield return GameTestUtil.Frames(2);
        }

        /// <summary>World point → pixels of whatever the camera currently renders to (Screen live, the RT during capture).</summary>
        private static Vector2 LiveScreenPoint(Camera cam, Vector3 world)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x, sp.y);
        }

        private static string GhostWhere(Camera cam)
        {
            var ghost = UnityEngine.Object.FindAnyObjectByType<HL.Game.BuildMode.GhostPreview>();
            if (ghost == null) return "no ghost";
            var sb = new StringBuilder();
            foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Vector3 v = cam.WorldToViewportPoint(r.bounds.center);
                sb.Append(r.name).Append(" layer ").Append(r.gameObject.layer).Append(" at ").Append(r.bounds.center.ToString("F2"))
                  .Append(" size ").Append(r.bounds.size.ToString("F2")).Append(" vp ").Append(v.ToString("F2"))
                  .Append(" mat ").Append(r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "null").Append("; ");
            }
            return sb.Length > 0 ? sb.ToString() : "no visible renderer";
        }

        /// <summary>True when M7's ghost preview has a visible item model or plate (build mode, Place tool).</summary>
        private static bool GhostShown()
        {
            var ghost = UnityEngine.Object.FindAnyObjectByType<HL.Game.BuildMode.GhostPreview>();
            if (ghost == null) return false;
            foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>(false))
                if (r.enabled && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        private static string InputDiagnostics()
        {
            int mice = 0;
            foreach (InputDevice d in InputSystem.devices) if (d is Mouse) mice++;
            Mouse m = Mouse.current;
            return "mice " + mice + ", current " + (m != null ? m.name + " #" + m.deviceId + " at " + m.position.ReadValue() + (m.added ? "" : " (not added)") + (m.enabled ? "" : " (disabled)") : "none")
                + ", focused " + Application.isFocused + ", runInBackground " + Application.runInBackground
                + ", editor behaviour " + InputSystem.settings.editorInputBehaviorInPlayMode + ", update mode " + InputSystem.settings.updateMode;
        }

        private Mouse PointerMouse()
        {
            // The test runner's Game view has no focus, so the Input System routes queued device events to the editor and the
            // game's pointer action stays at (0, 0). Route all device input to the game while this test drives the pointer.
            if (!inputSettingsChanged)
            {
                savedBackground = InputSystem.settings.backgroundBehavior;
                savedEditorBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                inputSettingsChanged = true;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                mouse = InputSystem.AddDevice<Mouse>();
                addedMouse = mouse;
            }
            // an unfocused editor has already disabled the native mouse (BackgroundBehavior.ResetAndDisableNonBackgroundDevices),
            // and a disabled device drops every queued event
            if (!mouse.enabled) InputSystem.EnableDevice(mouse);
            mouse.MakeCurrent();
            return mouse;
        }

        private void QueuePointer(Vector2 screen)
        {
            InputSystem.QueueStateEvent(PointerMouse(), new MouseState { position = screen });
        }

        private IEnumerator MovePointer(Vector2 screen)
        {
            Mouse mouse = PointerMouse();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen + new Vector2(1f, 0f) });
            yield return GameTestUtil.Frames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return GameTestUtil.Frames(2);
        }

        /// <summary>
        /// A floor point inside the flat, on screen with the camera's live aspect and above the bottom build panel, where
        /// an armchair is valid (<paramref name="wantValid"/>) or robustly invalid (occupied at every neighbouring snap).
        /// </summary>
        private static bool FindPlacementSpot(IBuildService build, IHomeService home, Camera cam, bool wantValid, out Vector3 spot)
        {
            IReadOnlyList<RoomInfo> rooms = home.Rooms;
            float bestCentre = float.MaxValue;
            spot = Vector3.zero;
            bool found = false;
            var centre = new Vector2(0.5f, 0.6f);
            for (int r = 0; r < rooms.Count; r++)
            {
                Rect rect = rooms[r].LocalRect;
                for (float x = rect.xMin + 0.5f; x < rect.xMax - 0.4f; x += 0.5f)
                {
                    for (float z = rect.yMin + 0.5f; z < rect.yMax - 0.4f; z += 0.5f)
                    {
                        if (wantValid ? !IsValidAt(build, x, z) : !IsInvalidAround(build, x, z)) continue;
                        Vector3 world = home.LocalToWorld(new Vector3(x, 0f, z));
                        Vector3 viewport = cam.WorldToViewportPoint(world);
                        if (viewport.z <= 0f || viewport.x < 0.2f || viewport.x > 0.8f || viewport.y < 0.38f || viewport.y > 0.85f) continue;
                        if (!VisibleFloorPoint(cam, home, world)) continue; // e.g. behind a full-height interior wall
                        float d = (new Vector2(viewport.x, viewport.y) - centre).sqrMagnitude;
                        if (d < bestCentre) { bestCentre = d; spot = world; found = true; }
                    }
                }
            }
            return found;
        }

        /// <summary>
        /// True when the camera sees the floor at <paramref name="world"/> (and an armchair standing there): no visible wall part
        /// in between. Lowered walls keep full-height colliders, so only their stub counts (as in BuildService).
        /// </summary>
        private static bool VisibleFloorPoint(Camera cam, IHomeService home, Vector3 world)
        {
            Vector3 from = cam.transform.position;
            foreach (float h in new[] { 0.05f, 0.6f })
            {
                Vector3 to = world + Vector3.up * h;
                Vector3 d = to - from;
                foreach (RaycastHit hit in Physics.RaycastAll(from, d.normalized, d.magnitude - 0.05f, 1 << Layers.HomeWall, QueryTriggerInteraction.Ignore))
                {
                    var seg = hit.collider.GetComponentInParent<HL.Game.Home.WallSegment>();
                    if (seg == null || !seg.IsLowered || hit.point.y - home.FloorY <= HL.Game.Home.HomeLayoutGenerator.StubHeight + 0.01f) return false;
                }
            }
            return true;
        }

        private static bool IsValidAt(IBuildService build, float x, float z)
        {
            return build.Validate(new PlacementQuery { ItemId = CatalogIds.Armchair, X = x, Z = z, Rot = 0 }).IsValid;
        }

        private static bool IsInvalidAround(IBuildService build, float x, float z)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (IsValidAt(build, x + dx * 0.25f, z + dz * 0.25f)) return false;
            return true;
        }

        /// <summary>
        /// Review round 1 (CROSS #4): a shot whose camera sits inside a building other than the player's house shows
        /// back-face-culled walls with floating balcony slabs, railings and glass; record it as a failure.
        /// </summary>
        private void CheckCameraOutsideBuildings(string file)
        {
            Camera cam = GameTestUtil.Get<ICameraRig>().Camera;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            IWorldData world = GameTestUtil.Get<IWorldData>();
            Vector3[] homeFootprint = world != null && world.SelectedHouse != null ? world.SelectedHouse.Footprint : null;
            if (HL.Game.CameraInput.HomeOcclusion.IsOnFootprint(p, homeFootprint, HL.Game.CameraInput.HomeOcclusion.WallMargin)) return;
            if (!HL.Game.CameraInput.CameraClearance.IsInsideBuilding(p, 0.5f)) return;
            Collider[] near = Physics.OverlapSphere(p, 0.5f, 1 << Layers.Buildings, QueryTriggerInteraction.Ignore);
            string name = near.Length > 0 && near[0] != null ? near[0].name : "(building above the camera)";
            failures.Add(file + ": camera inside building " + name + " at " + p.ToString("F1"));
        }

        private IEnumerator Shot(string file, string description, bool includeUi, float minBrightness = 0.02f,
            Action onRetargeted = null, Action beforeRender = null)
        {
            yield return GameTestUtil.Frames(3);
            CheckCameraOutsideBuildings(file);
            yield return ScreenshotUtil.Capture(GameTestUtil.Get<ICameraRig>().Camera, file, includeUi, onRetargeted, beforeRender);
            string path = ScreenshotUtil.LastPath;
            if (path == null) failures.Add(file + ": " + (ScreenshotUtil.LastError ?? "capture failed"));
            if (path == null) yield break;
            float brightness = ScreenshotUtil.MeanBrightness(path);
            if (brightness < minBrightness) failures.Add(file + ": image is black (mean brightness " + brightness.ToString("0.000") + ")");
            IClock clock = GameTestUtil.Get<IClock>();
            index.Append(file).Append("  ").Append(description)
                .Append("  [day ").Append(clock.Day).Append(' ').Append(GameConstants.FormatClock(clock.MinuteOfDay))
                .Append(", brightness ").Append(brightness.ToString("0.00")).Append("]\n");
        }

        private static IEnumerator Settle(float realSeconds)
        {
            float t = 0f;
            while (t < realSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static bool FindCrowd(IResidentRegistry registry, IHomeService home, out Vector3 centre)
        {
            IReadOnlyList<IResident> all = registry.All;
            int bestCount = 0;
            centre = Vector3.zero;
            for (int i = 0; i < all.Count; i++)
            {
                IResident r = all[i];
                if (r.IsAway || !r.HasPosition || home.IsInside(r.Position)) continue;
                int count = 0;
                for (int j = 0; j < all.Count; j++)
                {
                    IResident o = all[j];
                    if (o.IsAway || !o.HasPosition) continue;
                    if ((o.Position - r.Position).sqrMagnitude < 12f * 12f) count++;
                }
                if (count > bestCount) { bestCount = count; centre = r.Position; }
            }
            return bestCount > 0;
        }

        private static float NearestS(IWorldData world, Vector3 p)
        {
            IReadOnlyList<StreetStation> stations = world.Stations;
            float best = float.MaxValue, s = world.StreetLength * 0.5f;
            for (int i = 0; i < stations.Count; i++)
            {
                float d = (stations[i].Position - p).sqrMagnitude;
                if (d < best) { best = d; s = stations[i].S; }
            }
            return s;
        }

        private static float YawAlongStreet(IWorldData world, float s)
        {
            Vector3 a = world.PointOnStreet(Mathf.Max(0f, s - 5f));
            Vector3 b = world.PointOnStreet(Mathf.Min(world.StreetLength, s + 5f));
            Vector3 d = b - a;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
    }
}
