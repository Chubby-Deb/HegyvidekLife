using System.Collections;
using System.Collections.Generic;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.User001
{
    /// <summary>
    /// USER-001 (owner, 2026-11-18): "Remove zooming on every building and only zoom on the house the player possesses."
    /// In the running street scene: the street camera keeps its full distance behind other buildings, and pulls in
    /// only when the player's house is between the pivot and the camera. Complements the built-player OcclusionProbe
    /// (PlayerSmokeCheck) with a repeatable Play Mode test.
    /// </summary>
    [TestFixture]
    [Category("User001")]
    public sealed class CameraHomeOnlyZoomTests
    {
        // Test tolerances, not game facts: "kept its full distance" means at least this share of the requested distance.
        private const float FullDistanceShare = 0.9f;
        private const int SettleFrames = 60;
        private const float Distance = 30f;
        private const float Pitch = 12f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OtherBuildings_NeverPullTheStreetCameraIn()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);

            Vector3[] home = world.SelectedHouse.Footprint;
            var tested = new List<string>();
            var failures = new List<string>();
            for (float s = 20f; s < world.StreetLength - 20f; s += 25f)
            {
                Vector3 pivot = world.PointOnStreet(s);
                Vector3 t = Tangent(world, s);
                // look across the street: the camera sits in the building row on one side, buildings between it and the pivot
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 back = new Vector3(t.z, 0f, -t.x) * side;
                    float yaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;
                    Vector3 end = pivot + back * Distance;
                    if (NearHome(end, home, 25f) || NearHome(pivot, home, 25f)) continue; // the home is allowed to pull in
                    // an end point inside a building makes the camera stop in front of that face, by design (GodCamera endInside)
                    if (Physics.CheckSphere(end, 1f, 1 << Layers.Buildings, QueryTriggerInteraction.Ignore)) continue;
                    rig.SetPose(pivot, yaw, Pitch, Distance);
                    yield return GameTestUtil.Frames(SettleFrames);
                    float got = Vector3.Distance(rig.Camera.transform.position, rig.Pivot);
                    // same rule as GodCamera: the full-distance end point (with pitch) deep inside a building row counts as
                    // inside (a roof above it), and the camera then stops in front of that face by design
                    Vector3 dir = (rig.Camera.transform.position - rig.Pivot).normalized;
                    if (HL.Game.CameraInput.CameraClearance.IsInsideBuilding(rig.Pivot + dir * Distance, 0.5f)) continue;
                    tested.Add("s=" + s.ToString("0") + " side " + side);
                    if (got < Distance * FullDistanceShare)
                        failures.Add("s=" + s.ToString("0") + " side " + side + ": camera " + got.ToString("0.0") + " m from the pivot, wanted ~" + Distance);
                }
            }
            Assert.GreaterOrEqual(tested.Count, 10, "too few street positions were testable");
            Assert.IsEmpty(failures, "the camera pulled in away from the player's house:\n" + string.Join("\n", failures.ToArray()));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PlayersHouse_PullsTheStreetCameraIn()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);

            Vector3[] fp = world.SelectedHouse.Footprint;
            Vector3 centre = Vector3.zero;
            for (int i = 0; i < fp.Length; i++) centre += fp[i];
            centre /= fp.Length;

            // Pivot 12 m from the house centre; the camera is placed behind the pivot along the line THROUGH the house,
            // so the house stands between them. Eight directions: at least one must have the house in the way.
            float best = float.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 pivot = centre + dir * 12f;
                Vector3 back = -dir;
                float yaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;
                rig.SetPose(pivot, yaw, Pitch, Distance);
                yield return GameTestUtil.Frames(SettleFrames);
                float got = Vector3.Distance(rig.Camera.transform.position, rig.Pivot);
                best = Mathf.Min(best, got);
            }
            Assert.Less(best, Distance * FullDistanceShare,
                "with the player's house between the pivot and the camera the camera must pull in; closest was " + best.ToString("0.0") + " m of " + Distance);
        }

        private static bool NearHome(Vector3 p, Vector3[] footprint, float radius)
        {
            for (int i = 0; i < footprint.Length; i++)
            {
                float dx = footprint[i].x - p.x, dz = footprint[i].z - p.z;
                if (dx * dx + dz * dz <= radius * radius) return true;
            }
            return false;
        }

        private static Vector3 Tangent(IWorldData world, float s)
        {
            Vector3 d = world.PointOnStreet(Mathf.Min(world.StreetLength, s + 5f)) - world.PointOnStreet(Mathf.Max(0f, s - 5f));
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }
    }
}
