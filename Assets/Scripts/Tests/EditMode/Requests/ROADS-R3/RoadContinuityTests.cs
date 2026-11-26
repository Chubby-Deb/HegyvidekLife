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

        // ------------------------------------------------------------------ cycle lane: smooth lateral movement (mesh)

        private const string StreetFile = "world_street.fbx";
        private const float RowStep = 0.5f;        // m along the street between rows
        private const float CellStep = 0.25f;      // m across the street between cells
        private const float MaxLaneShiftPerRow = 0.35f; // 0.7 m of sideways shift per metre of length (about 35 degrees); a 10 m taper of 3 m is 0.3 m/m
        private const float CrossingMargin = 3.5f; // red crossings span the street; rows near one are skipped
        private const float LaneSearchLo = 2.5f, LaneSearchHi = 8.0f; // |offset| window of the cycle lanes (round-3 shots 07-11: lanes at 4-5 m)

        [Test, Category("RoadsMesh")]
        public void CycleLane_NeverStepsSidewaysInABlockyJog()
        {
            Street st = ReadStreet();
            Dictionary<string, TriangleSoup> byMat;
            try { byMat = SourceMeshes.ByMaterial(WorldImportSettings.PathOf(StreetFile), "street"); }
            catch (SourceMeshes.UnreadableMeshException)
            {
                // WorldColliders.ReadObjects makes the model readable for the extraction and restores it afterwards (same path as BuildAll)
                byMat = WorldColliders.ReadObjects(StreetFile, "street")["street"];
            }
            TriangleSoup red = null;
            foreach (var kv in byMat) if (kv.Key.Contains("bike_red")) { red = kv.Value; break; }
            Assert.IsNotNull(red, "no bike_red material in the street model; materials: " + string.Join(", ", byMat.Keys.ToArray()));
            Assert.Greater(red.TriangleCount, 0);

            CoordinateMapping map = CoordinateMapping.FromMarkers(CoordinateMapping.MarkersPath);
            Vector2[] centre = st.stations.Select(s => { Vector3 p = map.Point(s.x, s.y, s.z); return new Vector2(p.x, p.z); }).ToArray();
            float[] stationS = st.stations.Select(s => s.s).ToArray();

            // Rasterise the red triangles into (s, offset) cells; offset is positive to the right of increasing s (east).
            var cells = new Dictionary<int, SortedSet<int>>(); // row -> cell columns
            for (int t = 0; t < red.TriangleCount; t++)
            {
                if (red.Normal(t).y < 0.5f) continue; // only upward faces
                Vector2[] q = new Vector2[3];
                bool ok = true;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = red.Corner(t, k);
                    float s, off;
                    ToStreetFrame(new Vector2(v.x, v.z), centre, stationS, out s, out off);
                    if (Mathf.Abs(off) < LaneSearchLo - 1.5f || Mathf.Abs(off) > LaneSearchHi + 1.5f) ok = false;
                    q[k] = new Vector2(s, off);
                }
                if (!ok) continue;
                RasteriseTriangle(q, cells);
            }
            Assert.Greater(cells.Count, 20, "the cycle lane produced almost no red cells: the test cannot see the lane");

            // For every row, split the red cells of one side into runs; follow each run's centre from row to row.
            var crossings = st.crossings;
            var failures = new List<string>();
            foreach (int side in new[] { -1, 1 })
            {
                float prevCentre = float.NaN; int prevRow = int.MinValue;
                foreach (int row in cells.Keys.OrderBy(r => r))
                {
                    float s = row * RowStep;
                    if (crossings.Any(c => Mathf.Abs(c - s) < CrossingMargin)) { prevCentre = float.NaN; continue; }
                    var cols = cells[row].Where(cc => Mathf.Sign(cc) == side && Mathf.Abs(cc * CellStep) >= LaneSearchLo && Mathf.Abs(cc * CellStep) <= LaneSearchHi).ToList();
                    if (cols.Count == 0) { prevCentre = float.NaN; continue; }
                    float c = (float)cols.Average() * CellStep;
                    if (row == prevRow + 1 && !float.IsNaN(prevCentre) && Mathf.Abs(c - prevCentre) > MaxLaneShiftPerRow)
                        failures.Add("s = " + s.ToString("0.0") + " m: the " + (side < 0 ? "west" : "east") + " cycle lane moves " + (c - prevCentre).ToString("0.00")
                            + " m sideways within " + RowStep + " m of length (blocky jog, not a taper)");
                    prevCentre = c; prevRow = row;
                }
            }
            Assert.IsEmpty(failures, "Roads round-3 known defect (critique item 4, shot 09); expected red until round 4 is built:\n" + string.Join("\n", failures.Take(15).ToArray()));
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

        private static void RasteriseTriangle(Vector2[] q, Dictionary<int, SortedSet<int>> cells)
        {
            float minS = Mathf.Min(q[0].x, Mathf.Min(q[1].x, q[2].x)), maxS = Mathf.Max(q[0].x, Mathf.Max(q[1].x, q[2].x));
            float minO = Mathf.Min(q[0].y, Mathf.Min(q[1].y, q[2].y)), maxO = Mathf.Max(q[0].y, Mathf.Max(q[1].y, q[2].y));
            if (maxS - minS > 80f) return; // projection artefact across a bend, not a lane triangle
            for (int r = Mathf.CeilToInt(minS / RowStep); r <= Mathf.FloorToInt(maxS / RowStep); r++)
                for (int c = Mathf.CeilToInt(minO / CellStep); c <= Mathf.FloorToInt(maxO / CellStep); c++)
                    if (Inside(new Vector2(r * RowStep, c * CellStep), q[0], q[1], q[2]))
                    {
                        SortedSet<int> set;
                        if (!cells.TryGetValue(r, out set)) { set = new SortedSet<int>(); cells[r] = set; }
                        set.Add(c);
                    }
        }

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b) { return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y); }
    }
}
