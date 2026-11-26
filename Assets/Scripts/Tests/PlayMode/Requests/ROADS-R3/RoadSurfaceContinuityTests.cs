using System.Collections;
using System.Collections.Generic;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.RoadsR3
{
    /// <summary>
    /// Roads round 3 (critique_round3.md): continuity of the road surface in the running scene, measured with downward rays on
    /// the camera ground mask (carriageway, tram slab, side-road asphalt and pavement colliders). No holes along the street
    /// and across the two junction mouths the critic looked at (Beethoven u., Királyhágó tér), no vertical breaks between
    /// neighbouring samples. The step limits are test tolerances for "no break", not facts from a card: a kerb is 0.30 m
    /// (BUILD_REPLY_r3), a street slope is below 6 % (world.json), so 1 m neighbours may differ by at most 0.45 m.
    /// </summary>
    [TestFixture]
    [Category("RoadsSurface")]
    public sealed class RoadSurfaceContinuityTests
    {
        private const float BeethovenS = 409f;      // docs/edu/visual/round-1/critique_round3.md, shot 06 (world.json crossing 409.34)
        private const float KiralyhagoTerS = 612f;  // shot 05
        private const float MaxStepBetweenNeighbours = 0.45f;
        private const float CentrelineStep = 1f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Street_CentrelineHasGroundEverywhereAndNoVerticalBreak()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            var holes = new List<string>();
            var breaks = new List<string>();
            float prevY = float.NaN;
            for (float s = 0f; s <= world.StreetLength; s += CentrelineStep)
            {
                float y;
                if (!GroundAt(world.PointOnStreet(s), out y)) { holes.Add("s=" + s.ToString("0")); prevY = float.NaN; continue; }
                if (!float.IsNaN(prevY) && Mathf.Abs(y - prevY) > MaxStepBetweenNeighbours)
                    breaks.Add("s=" + s.ToString("0") + " (" + (y - prevY).ToString("0.00") + " m)");
                prevY = y;
            }
            Assert.IsEmpty(holes, "no ground under the street centreline at: " + string.Join(", ", holes.ToArray()));
            Assert.IsEmpty(breaks, "vertical break between 1 m neighbours along the centreline: " + string.Join(", ", breaks.ToArray()));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Junctions_HaveNoHolesAndNoVerticalBreaksAcrossTheMouth()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            var problems = new List<string>();
            foreach (float junction in new[] { BeethovenS, KiralyhagoTerS })
            {
                const int rows = 21, cols = 19; // 20 m along x 18 m across, 1 m grid
                var y = new float[rows, cols];
                for (int r = 0; r < rows; r++)
                {
                    float s = junction + (r - 10);
                    Vector3 c = world.PointOnStreet(s);
                    Vector3 t = Tangent(world, s);
                    Vector3 right = new Vector3(t.z, 0f, -t.x);
                    for (int k = 0; k < cols; k++)
                    {
                        float off = k - 9;
                        float h;
                        if (!GroundAt(c + right * off, out h))
                        {
                            problems.Add("junction s=" + junction.ToString("0") + ": hole at s+" + (r - 10) + " m, offset " + off + " m");
                            y[r, k] = float.NaN;
                        }
                        else y[r, k] = h;
                    }
                }
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < cols; k++)
                    {
                        if (float.IsNaN(y[r, k])) continue;
                        if (k + 1 < cols && !float.IsNaN(y[r, k + 1]) && Mathf.Abs(y[r, k + 1] - y[r, k]) > MaxStepBetweenNeighbours)
                            problems.Add("junction s=" + junction.ToString("0") + ": vertical break across the street at s+" + (r - 10) + " m, offset " + (k - 9) + " m");
                        if (r + 1 < rows && !float.IsNaN(y[r + 1, k]) && Mathf.Abs(y[r + 1, k] - y[r, k]) > MaxStepBetweenNeighbours)
                            problems.Add("junction s=" + junction.ToString("0") + ": vertical break along the street at s+" + (r - 10) + " m, offset " + (k - 9) + " m");
                    }
            }
            Assert.IsEmpty(problems, "junction surface problems (first 20):\n" + string.Join("\n", problems.GetRange(0, Mathf.Min(20, problems.Count)).ToArray()));
        }

        private static bool GroundAt(Vector3 p, out float y)
        {
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(p.x, p.y + 60f, p.z), Vector3.down, out hit, 200f, Layers.CameraGroundMask, QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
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
