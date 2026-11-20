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

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (addedMouse != null)
            {
                InputSystem.RemoveDevice(addedMouse);
                addedMouse = null;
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
                rig.SetPose(door + Vector3.up * 6f, yaw, 18f, 38f);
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
                rig.SetPose(pivot, YawAlongStreet(world, NearestS(world, pivot)) + 70f, 22f, 45f);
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
            build.SetActive(true);
            yield return Settle(1f);
            build.BeginPlacement(CatalogIds.Armchair);
            yield return GameTestUtil.Frames(2);

            Camera cam = rig.Camera;
            Vector3 spot;
            if (FindPlacementSpot(build, home, cam, out spot))
            {
                // The capture renders at 1440×900, so the pointer is given in those pixels: M7 casts its ray through the
                // capture camera while the screenshot frames run.
                cam.aspect = (float)ScreenshotUtil.Width / ScreenshotUtil.Height;
                Vector3 viewport = cam.WorldToViewportPoint(spot);
                cam.ResetAspect();
                yield return MovePointer(new Vector2(viewport.x * ScreenshotUtil.Width, viewport.y * ScreenshotUtil.Height));
            }
            else notes.Add("07: no valid armchair spot visible on screen; the ghost may be hidden");
            yield return GameTestUtil.Frames(4);
            yield return Shot("07_build_mode.png", "Build mode: catalogue and armchair ghost", true);
            build.SetTool(BuildTool.Select);
            build.SetActive(false);
            yield return GameTestUtil.Frames(2);
        }

        private IEnumerator MovePointer(Vector2 screen)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                mouse = InputSystem.AddDevice<Mouse>();
                addedMouse = mouse;
            }
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return GameTestUtil.Frames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen + new Vector2(1f, 0f) });
            yield return GameTestUtil.Frames(2);
        }

        private static bool FindPlacementSpot(IBuildService build, IHomeService home, Camera cam, out Vector3 spot)
        {
            IReadOnlyList<RoomInfo> rooms = home.Rooms;
            float bestCentre = float.MaxValue;
            spot = Vector3.zero;
            bool found = false;
            var centre = new Vector2(0.5f, 0.55f);
            cam.aspect = (float)ScreenshotUtil.Width / ScreenshotUtil.Height;
            for (int r = 0; r < rooms.Count; r++)
            {
                Rect rect = rooms[r].LocalRect;
                for (float x = rect.xMin + 0.5f; x < rect.xMax - 0.4f; x += 0.5f)
                {
                    for (float z = rect.yMin + 0.5f; z < rect.yMax - 0.4f; z += 0.5f)
                    {
                        var q = new PlacementQuery { ItemId = CatalogIds.Armchair, X = x, Z = z, Rot = 0 };
                        if (!build.Validate(q).IsValid) continue;
                        Vector3 world = home.LocalToWorld(new Vector3(x, 0f, z));
                        Vector3 viewport = cam.WorldToViewportPoint(world);
                        if (viewport.z <= 0f || viewport.x < 0.15f || viewport.x > 0.85f || viewport.y < 0.2f || viewport.y > 0.85f) continue;
                        float d = (new Vector2(viewport.x, viewport.y) - centre).sqrMagnitude;
                        if (d < bestCentre) { bestCentre = d; spot = world; found = true; }
                    }
                }
            }
            cam.ResetAspect();
            return found;
        }

        private IEnumerator Shot(string file, string description, bool includeUi, float minBrightness = 0.02f)
        {
            yield return GameTestUtil.Frames(3);
            yield return ScreenshotUtil.Capture(GameTestUtil.Get<ICameraRig>().Camera, file, includeUi);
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
