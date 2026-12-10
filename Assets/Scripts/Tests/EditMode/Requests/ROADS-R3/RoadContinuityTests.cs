using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HL.EditorTools.World;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.RoadsR3
{
    /// <summary>
    /// Roads round 3/4 (docs/edu/visual/round-1/critique_round3.md, PM_DECISION_round2.md): the parts of the critique that can
    /// be measured. (1) The street centreline in world.json has no gaps or jumps, so the generated carriageway cannot have
    /// them. (2) The red cycle-lane surface moves sideways smoothly (item 4 of round 3 / round-4 item 1: "no right angles, a
    /// smooth taper"). Tolerances are test tolerances for "smooth", not facts from a card.
    /// </summary>
    public sealed class RoadContinuityTests
    {
        // ------------------------------------------------------------------ world.json street (DTO of the fields used)

        [Serializable] private sealed class Station { public float s, x, y, z, tx, ty; }
        [Serializable] private sealed class Street
        {
            public float length;
            public float tramSlabHalfWidth;
            public Station[] stations;
            public float[] crossings;
        }
        [Serializable] private sealed class WorldJson { public Street street; }

        private static string WorldJsonPath
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Assets/World/world.json"); }
        }

        private static Street ReadStreet()
        {
            WorldJson w = JsonUtility.FromJson<WorldJson>(File.ReadAllText(WorldJsonPath));
            Assert.IsNotNull(w, "world.json not readable");
            Assert.IsNotNull(w.street, "world.json has no street");
            Assert.Greater(w.street.stations.Length, 10, "world.json street has too few stations");
            return w.street;
        }

        [Test]
        public void Centreline_StationsRunFromZeroToTheStreetLengthWithoutGaps()
        {
            Street st = ReadStreet();
            Assert.AreEqual(0f, st.stations[0].s, 0.01f, "first station is at s = 0");
            Assert.AreEqual(st.length, st.stations[st.stations.Length - 1].s, 0.01f, "last station is at s = length");
            for (int i = 1; i < st.stations.Length; i++)
            {
                float ds = st.stations[i].s - st.stations[i - 1].s;
                Assert.Greater(ds, 0f, "stations must increase (station " + i + ")");
                Assert.LessOrEqual(ds, 4.5f, "gap in the centreline before station " + i + " (the export samples every 4 m)");
            }
        }

        [Test]
        public void Centreline_NoJumpsInPositionHeightOrDirection()
        {
            Street st = ReadStreet();
            for (int i = 1; i < st.stations.Length; i++)
            {
                Station a = st.stations[i - 1], b = st.stations[i];
                float ds = b.s - a.s;
                float chord = Vector3.Distance(new Vector3(a.x, a.y, a.z), new Vector3(b.x, b.y, b.z));
                Assert.AreEqual(ds, chord, ds * 0.05f, "station " + i + ": the centreline jumps (chord differs from the arc step)");
                Assert.LessOrEqual(Mathf.Abs(b.z - a.z) / ds, 0.06f, "station " + i + ": height step is steeper than 6 % (a ramp, not a surface break)");
                float turn = Vector2.Angle(new Vector2(a.tx, a.ty), new Vector2(b.tx, b.ty));
                Assert.LessOrEqual(turn, 8f, "station " + i + ": the street turns by " + turn.ToString("0.0") + " degrees in one step (a kink)");
            }
        }

        [Test]
        public void Crossings_AreInsideTheStreetAndApartFromEachOther()
        {
            Street st = ReadStreet();
            Assert.IsNotEmpty(st.crossings, "no crossings in world.json");
            float[] c = st.crossings.OrderBy(x => x).ToArray();
            Assert.GreaterOrEqual(c[0], 0f);
            Assert.LessOrEqual(c[c.Length - 1], st.length);
            for (int i = 1; i < c.Length; i++)
                Assert.GreaterOrEqual(c[i] - c[i - 1], 4f, "two crossings overlap at s = " + c[i].ToString("0.0"));
        }

        // ------------------------------------------------------------------ lane edge lines: no sideways step (mesh)

        private const string StreetFile = "world_street.fbx";
        private const float BinLength = 1.5f;          // m along the street
        private const float MaxLaneEdgeSlope = 0.5f;   // m sideways per m along (27 degrees). A 9 m taper of 2.5 m is 0.28 and the measured worst is 0.33, so every 9-12 m taper passes; a right-angle corner is far above.
        private const float FlatShift = 0.05f;          // m: a bin that moves less than this sideways is flat
        private const int MaxStairFlatBins = 3;         // flat bins (4.5 m) between two same-direction moves still count as one staircase
        private const float LaneSearchLo = 2.5f, LaneSearchHi = 8.0f; // |offset| window of the cycle lane and its edge lines

        /// <summary>
        /// Round-3 finding: the lane edge swings out behind the tram-stop platforms (shot 09). Measured on the exported mesh
        /// (Blender, 2026-11-26): the yellow lane edge line moves 2.5 m sideways over about 12 m (worst 0.25 m/m), the car-lane
        /// asphalt edge 2.3 m over about 9 m (worst 0.33 m/m), in segments of 3 m. So the geometry is a taper, not a right-angle
        /// step. This test therefore proves "no step", not "smooth": whether that taper looks smooth enough is Art QA's call
        /// (round-4 item 1). It reads the paint_yellow lane edge line because the cycle lane is NOT drawn in bike_red outside
        /// the crossings (bike_red exists only at 3 stretches, s 454-466, 566-584, 602-616).
        /// </summary>
        [Test, Category("RoadsMesh")]
        public void LaneEdgeLines_NeverStepSidewaysInARightAngleJog()
        {
            Street st = ReadStreet();
            Dictionary<string, TriangleSoup> byMat;
            try { byMat = SourceMeshes.ByMaterial(WorldImportSettings.PathOf(StreetFile), "street"); }
            catch (SourceMeshes.UnreadableMeshException)
            {
                // WorldColliders.ReadObjects makes the model readable for the extraction and restores it afterwards (same path as BuildAll)
                byMat = WorldColliders.ReadObjects(StreetFile, "street")["street"];
            }
            TriangleSoup line = null;
            foreach (var kv in byMat) if (kv.Key.Contains("paint_yellow")) { line = kv.Value; break; }
            Assert.IsNotNull(line, "no paint_yellow material in the street model; materials: " + string.Join(", ", byMat.Keys.ToArray()));

            CoordinateMapping map = CoordinateMapping.FromMarkers(CoordinateMapping.MarkersPath);
            Vector2[] centre = st.stations.Select(s => { Vector3 p = map.Point(s.x, s.y, s.z); return new Vector2(p.x, p.z); }).ToArray();
            float[] stationS = st.stations.Select(s => s.s).ToArray();

            // centroid of every upward line triangle in (s, offset); offset is positive to the right of increasing s
            var bins = new SortedDictionary<int, List<float>>();
            for (int t = 0; t < line.TriangleCount; t++)
            {
                if (line.Normal(t).y < 0.5f) continue;
                Vector3 c3 = line.Centroid(t);
                float s, off, smin = float.MaxValue, smax = float.MinValue;
                ToStreetFrame(new Vector2(c3.x, c3.z), centre, stationS, out s, out off);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = line.Corner(t, k);
                    float sk, ok;
                    ToStreetFrame(new Vector2(v.x, v.z), centre, stationS, out sk, out ok);
                    smin = Mathf.Min(smin, sk); smax = Mathf.Max(smax, sk);
                }
                if (smax - smin > 10f) continue; // a crossing bar or projection artefact, not a lane line
                if (Mathf.Abs(off) < LaneSearchLo || Mathf.Abs(off) > LaneSearchHi) continue;
                int bin = Mathf.FloorToInt(s / BinLength);
                List<float> list;
                if (!bins.TryGetValue(bin, out list)) { list = new List<float>(); bins[bin] = list; }
                list.Add(off);
            }
            Assert.Greater(bins.Count, 100, "the lane edge lines produced too few samples; the test cannot see the lanes");

            List<string> failures = JogFailures(bins);
            Assert.IsEmpty(failures, "lane edge line steps sideways:\n" + string.Join("\n", failures.Take(15).ToArray()));
        }


        // ------------------------------------------------------------------ the detector (also self-tested below)

        /// <summary>
        /// Two signatures of a blocky jog on lane edge lines binned along the street (bin -> sideways offsets):
        /// (1) a single step steeper than MaxLaneEdgeSlope; (2) a staircase: the line moves sideways, stays flat for 1-3 bins, then
        /// moves the same way again (right-angle corners). A smooth taper of 9-12 m, however long, shows neither.
        /// </summary>
        private static List<string> JogFailures(SortedDictionary<int, List<float>> bins)
        {
            var failures = new List<string>();
            var tracks = new List<List<KeyValuePair<int, float>>>();   // one list of (bin, offset) per physical line
            var open = new Dictionary<int, int>();                      // offset index in the previous bin -> track
            int prevBin = int.MinValue;
            List<float> prev = null;
            foreach (var kv in bins)
            {
                var nextOpen = new Dictionary<int, int>();
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    float o = kv.Value[i];
                    int track = -1;
                    if (prev != null && kv.Key - prevBin <= 2 && prev.Count > 0)
                    {
                        int ni = 0;
                        for (int j = 1; j < prev.Count; j++) if (Mathf.Abs(prev[j] - o) < Mathf.Abs(prev[ni] - o)) ni = j;
                        float dist = (kv.Key - prevBin) * BinLength;
                        float slope = Mathf.Abs(o - prev[ni]) / dist;
                        if (slope > MaxLaneEdgeSlope)
                            failures.Add("s = " + (kv.Key * BinLength).ToString("0.0") + " m: lane edge line moves " + (o - prev[ni]).ToString("0.00") + " m sideways in " + dist.ToString("0.0") + " m (slope " + slope.ToString("0.00") + ")");
                        else if (open.ContainsKey(ni) && !nextOpen.ContainsValue(open[ni])) track = open[ni];
                    }
                    if (track < 0) { tracks.Add(new List<KeyValuePair<int, float>>()); track = tracks.Count - 1; }
                    tracks[track].Add(new KeyValuePair<int, float>(kv.Key, o));
                    nextOpen[i] = track;
                }
                open = nextOpen; prev = kv.Value; prevBin = kv.Key;
            }
            foreach (var t in tracks)
            {
                int lastMoveBin = int.MinValue; int lastSign = 0;
                for (int i = 1; i < t.Count; i++)
                {
                    float d = t[i].Value - t[i - 1].Value;
                    if (Mathf.Abs(d) < FlatShift || t[i].Key - t[i - 1].Key != 1) continue;
                    int sign = d > 0 ? 1 : -1;
                    int flat = t[i - 1].Key - lastMoveBin;   // bins between the previous move and this one, counted from the bin the previous move ended on
                    if (lastSign == sign && flat >= 1 && flat <= MaxStairFlatBins)
                        failures.Add("s = " + (t[i].Key * BinLength).ToString("0.0") + " m: lane edge line moves, stays flat for " + (flat * BinLength).ToString("0.0") + " m, then moves the same way again (a staircase, not a taper)");
                    lastMoveBin = t[i].Key; lastSign = sign;
                }
            }
            return failures;
        }

        private static SortedDictionary<int, List<float>> Synthetic(float totalShift, float taperLength)
        {
            var bins = new SortedDictionary<int, List<float>>();
            for (int b = 0; b < 80; b++)
            {
                float along = (b - 20) * BinLength;
                float off = along <= 0 ? 0f : along >= taperLength ? totalShift : totalShift * along / taperLength;
                bins[b] = new List<float> { 4f + off };
            }
            return bins;
        }

        [Test]
        public void Detector_AcceptsA9MAnd12MTaper_AndALongOne()
        {
            Assert.IsEmpty(JogFailures(Synthetic(2.5f, 9f)), "2.5 m over 9 m");
            Assert.IsEmpty(JogFailures(Synthetic(2.5f, 12f)), "2.5 m over 12 m");
            Assert.IsEmpty(JogFailures(Synthetic(2.3f, 9f)), "2.3 m over 9 m (the car-lane edge measured on the export)");
        }

        [Test]
        public void Detector_RejectsARightAngleStep()
        {
            var bins = Synthetic(2.5f, 0.1f);   // 2.5 m in one bin
            Assert.IsNotEmpty(JogFailures(bins), "a one-bin step must fail");
        }

        [Test]
        public void Detector_RejectsAStaircaseOfStepsWithFlatsBetween()
        {
            // 2.4 m in six 0.4 m steps, each one bin (slope 0.27, so the slope check alone passes), 3 bins of flat between:
            // right-angle corners spread over about 25 m
            var bins = new SortedDictionary<int, List<float>>();
            for (int b = 0; b < 60; b++)
                bins[b] = new List<float> { 4f + 0.4f * Mathf.Clamp(Mathf.Floor((b - 6) / 4f) + 1f, 0f, 6f) };
            Assert.IsNotEmpty(JogFailures(bins), "steps with flats between must fail even when each step is small");
        }

        // ------------------------------------------------------------------ helpers

        private static void ToStreetFrame(Vector2 p, Vector2[] centre, float[] stationS, out float s, out float offset)
        {
            float best = float.MaxValue; s = 0f; offset = 0f;
            for (int i = 1; i < centre.Length; i++)
            {
                Vector2 a = centre[i - 1], b = centre[i], ab = b - a;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
                Vector2 foot = a + ab * t;
                float d = (p - foot).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                s = Mathf.Lerp(stationS[i - 1], stationS[i], t);
                Vector2 right = new Vector2(ab.y, -ab.x).normalized; // right of the direction of increasing s
                offset = Vector2.Dot(p - foot, right);
            }
        }
    }
}
