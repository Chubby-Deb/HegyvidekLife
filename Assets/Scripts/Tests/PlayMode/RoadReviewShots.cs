using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// Fixed road-review screenshot set for the visual critic loop (docs/edu/PRIORITIES.md): a top-down view of the whole
    /// street, three street-level views (Alkotás u. end, the house at Ugocsa u., the upper end at Apor Vilmos tér) and two
    /// junction close-ups (Királyhágó tér, Beethoven u.). A dedicated camera copied from the game camera renders every
    /// shot, so GodCamera clamps and occlusion pull-in never move the views and before/after rounds match exactly.
    /// Output folder: environment variable HL_ROADSHOT_DIR (absolute), else Logs/roadshots. Writes index.txt there.
    /// Street stations: s = 0 at the upper (south-west, Apor Vilmos tér) end, s = length at the Alkotás u. end.
    /// Run: tools/unity.sh roadshots -runTests -testPlatform PlayMode -testCategory RoadReview -testResults "$PWD/Logs/roadshots.xml"
    /// </summary>
    [TestFixture]
    [Category("RoadReview")]
    public sealed class RoadReviewShots
    {
        private const float KiralyhagoTerS = 612f;
        private const float BeethovenS = 409f;

        private readonly List<string> failures = new List<string>();
        private readonly StringBuilder index = new StringBuilder();
        private GameObject shotCamera;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (shotCamera != null) UnityEngine.Object.Destroy(shotCamera);
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest]
        [Category("RoadReview")]
        [Timeout(600000)]
        public IEnumerator CaptureRoadReviewSet()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            failures.Clear();
            index.Length = 0;

            string dir = Environment.GetEnvironmentVariable("HL_ROADSHOT_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(GameTestUtil.LogsDirectory, "roadshots");
            Directory.CreateDirectory(dir);

            IWorldData world = GameTestUtil.Get<IWorldData>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            home.SetHomeView(false);
            GameTestUtil.AdvanceClockTo(11f); // high, even daylight
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);

            shotCamera = new GameObject("RoadReviewCamera");
            Camera cam = shotCamera.AddComponent<Camera>();
            cam.CopyFrom(rig.Camera);
            cam.enabled = false;
            float L = world.StreetLength;

            // 1. Top-down, whole street, orthographic; the street runs left to right.
            {
                Vector3 a = world.PointOnStreet(0f), b = world.PointOnStreet(L);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 along = b - a; along.y = 0f;
                float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg - 90f; // screen-up is perpendicular to the street
                cam.orthographic = true;
                cam.orthographicSize = (along.magnitude * 0.54f) / (1440f / 900f);
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 3000f;
                cam.transform.SetPositionAndRotation(mid + Vector3.up * 900f, Quaternion.Euler(90f, yaw, 0f));
                yield return Shot(cam, dir, "01_topdown_whole_street.png", "Top-down, whole Böszörményi út (orthographic, Alkotás u. end on the right)");
                cam.orthographic = false;
                cam.farClipPlane = 2000f;
                cam.nearClipPlane = 0.2f;
            }

            // 2. Street level at the Alkotás u. end, looking down the street towards the junction.
            yield return StreetLevel(cam, world, dir, "02_street_alkotas_end.png", "Street level, Alkotás u. end", L - 70f, -4f, L, 0f);

            // 3. Street level at the house (Böszörményi út 16-16/a, Ugocsa u. corner).
            {
                BuildingInfo house = world.SelectedHouse;
                Vector3 door = house != null && house.HasDoor ? house.DoorPosition : home.EntryOutside;
                float s = NearestS(world, door);
                yield return StreetLevel(cam, world, dir, "03_street_house_ugocsa.png", "Street level, the house at Ugocsa u. (s " + s.ToString("0") + ")",
                    s - 45f, 3f, s + 10f, 0f);
            }

            // 4. Street level at the upper end (Apor Vilmos tér), looking up the street to its end.
            yield return StreetLevel(cam, world, dir, "04_street_upper_end.png", "Street level, upper end (Apor Vilmos tér)", 70f, 4f, 0f, 0f);

            // 5-6. Junction close-ups: oblique from above.
            yield return Junction(cam, world, dir, "05_junction_kiralyhago_ter.png", "Junction close-up, Királyhágó tér", KiralyhagoTerS);
            yield return Junction(cam, world, dir, "06_junction_beethoven.png", "Junction close-up, Beethoven u.", BeethovenS);

            File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
            Assert.IsEmpty(failures, "road shots failed:\n" + string.Join("\n", failures.ToArray()));
        }

        private IEnumerator StreetLevel(Camera cam, IWorldData world, string dir, string file, string what, float s0, float off0, float s1, float off1)
        {
            Vector3 eye = Offset(world, s0, off0) + Vector3.up * 2.2f;
            Vector3 at = Offset(world, s1, off1) + Vector3.up * 1.0f;
            cam.fieldOfView = 60f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye, Vector3.up));
            yield return Shot(cam, dir, file, what);
        }

        private IEnumerator Junction(Camera cam, IWorldData world, string dir, string file, string what, float s)
        {
            Vector3 c = world.PointOnStreet(s);
            Vector3 t = Tangent(world, s);
            Vector3 back = Quaternion.AngleAxis(35f, Vector3.up) * -t;
            Vector3 eye = c + back * 32f + Vector3.up * 30f;
            cam.fieldOfView = 55f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(c - eye, Vector3.up));
            yield return Shot(cam, dir, file, what + " (s " + s.ToString("0") + ")");
        }

        private IEnumerator Shot(Camera cam, string dir, string file, string what)
        {
            yield return GameTestUtil.Frames(2);
            yield return ScreenshotUtil.Capture(cam, Path.Combine(dir, file), false);
            string path = ScreenshotUtil.LastPath;
            if (path == null) { failures.Add(file + ": " + (ScreenshotUtil.LastError ?? "capture failed")); yield break; }
            float brightness = ScreenshotUtil.MeanBrightness(path);
            if (brightness < 0.02f) failures.Add(file + ": image is black");
            Vector3 p = cam.transform.position;
            index.Append(file).Append("  ").Append(what).Append("  [camera ").Append(p.x.ToString("0.0")).Append(' ')
                .Append(p.y.ToString("0.0")).Append(' ').Append(p.z.ToString("0.0")).Append(", brightness ")
                .Append(brightness.ToString("0.00")).Append("]\n");
        }

        private static Vector3 Tangent(IWorldData world, float s)
        {
            Vector3 d = world.PointOnStreet(Mathf.Min(world.StreetLength, s + 5f)) - world.PointOnStreet(Mathf.Max(0f, s - 5f));
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }

        /// <summary>Street point at <paramref name="s"/> moved <paramref name="off"/> metres sideways (positive = right of the direction of increasing s).</summary>
        private static Vector3 Offset(IWorldData world, float s, float off)
        {
            s = Mathf.Clamp(s, 0f, world.StreetLength);
            Vector3 t = Tangent(world, s);
            Vector3 right = new Vector3(t.z, 0f, -t.x);
            return world.PointOnStreet(s) + right * off;
        }

        private static float NearestS(IWorldData world, Vector3 p)
        {
            float best = 0f, bestD = float.MaxValue;
            for (float s = 0f; s <= world.StreetLength; s += 2f)
            {
                Vector3 q = world.PointOnStreet(s);
                float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }
    }
}
