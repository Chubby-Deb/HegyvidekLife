using System.Collections.Generic;
using HL.Contracts;
using HL.Game.World;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>A box in world space (click collider or shade caster) produced by the converter for the prefab builder.</summary>
    public struct WorldBox
    {
        public Vector3 Centre;
        public Vector3 Size;
        public float Yaw;

        public WorldBox(Vector3 centre, Vector3 size, float yaw) { Centre = centre; Size = size; Yaw = yaw; }
    }

    /// <summary>A pedestrian crossing across the carriageway at one station, from the west to the east pavement.</summary>
    public struct CrossingSpan
    {
        public float S;
        public Vector3 West;
        public Vector3 East;
    }

    /// <summary>Scene-only results of the conversion (not stored in WorldData.asset).</summary>
    public sealed class WorldBuildExtras
    {
        /// <summary>Click box per entry of <see cref="WorldDataContents.StreetObjects"/>, same order.</summary>
        public readonly List<WorldBox> ClickBoxes = new List<WorldBox>();
        /// <summary>Shade boxes of the tram-shelter roofs.</summary>
        public readonly List<WorldBox> ShelterRoofs = new List<WorldBox>();
        /// <summary>Crossings, for the walkable strips.</summary>
        public readonly List<CrossingSpan> Crossings = new List<CrossingSpan>();
    }

    /// <summary>
    /// Converts world.json (Blender coordinates) into <see cref="WorldDataContents"/> in Unity coordinates through the
    /// marker-derived <see cref="CoordinateMapping"/>, and derives the POIs, street smart objects (slots from world.json
    /// facings and, for café chairs and lamp heads, from the props mesh) and lamp heads. Editor-only (M2).
    /// </summary>
    public sealed class WorldDataConverter
    {
        private readonly CoordinateMapping map;
        private readonly TriangleGrid walkGrid;
        private readonly TriangleSoup propsWood;
        private readonly TriangleSoup propsLens;
        private readonly WorldDataContents c = new WorldDataContents();
        private readonly WorldBuildExtras extras = new WorldBuildExtras();
        private int nextPoiId = 1;
        private float eastSign = 1f;

        /// <summary>Warnings collected while converting (logged by the builder).</summary>
        public readonly List<string> Warnings = new List<string>();

        public WorldDataConverter(CoordinateMapping mapping, TriangleGrid walkableTops, TriangleSoup woodOfProps, TriangleSoup lensOfProps)
        {
            map = mapping;
            walkGrid = walkableTops;
            propsWood = woodOfProps ?? new TriangleSoup();
            propsLens = lensOfProps ?? new TriangleSoup();
        }

        /// <summary>The converted data.</summary>
        public WorldDataContents Contents { get { return c; } }
        /// <summary>Scene-only extras.</summary>
        public WorldBuildExtras Extras { get { return extras; } }

        private static float Yaw(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.zero;
        }

        /// <summary>Runs the whole conversion.</summary>
        public void Convert(Dictionary<string, object> world)
        {
            c.BlenderToUnity = map.Matrix;
            c.East = map.East; c.North = map.North; c.Up = map.Up;
            List<object> sun = world.Arr("sunDirectionTowardsSun");
            c.DirectionToSunAtPeak = sun.Count >= 3 ? map.Direction(F(sun[0]), F(sun[1]), F(sun[2])) : (Vector3.up - map.North).normalized;

            ConvertStreet(world.Obj("street"));
            ConvertSidewalks(world.Arr("sidewalkPoints"));
            ConvertBuildings(world.Arr("buildings"), world.Obj("selectedHouse"));
            ConvertTrees(world.Arr("trees"));

            ConvertBenches(world.Arr("benches"));
            ConvertSimple(world.Arr("bins"), PoiKind.LitterBin, "Litter bin");
            ConvertLamps(world.Arr("lamps"));
            ConvertShelters(world.Arr("shelters"));
            ConvertCafeTables(world.Arr("cafeTables"));
            Dictionary<string, object> street = world.Obj("street");
            ConvertTramStops(street != null ? street.Arr("tramStops") : new List<object>());
            ConvertCrossings(street != null ? street.Arr("crossings") : new List<object>());
            ConvertSigns(world.Arr("signs"));
            ConvertDoors();
            ComputeBounds();
        }

        private static float F(object o) { return o is double ? (float)(double)o : 0f; }

        // ---------------------------------------------------------------- street, sidewalks
        private void ConvertStreet(Dictionary<string, object> street)
        {
            if (street == null) { Warnings.Add("world.json has no street"); return; }
            c.StreetLength = street.Num("length", 0f) * map.Scale;
            foreach (object o in street.Arr("stations"))
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                float x = d.Num("x"), y = d.Num("y"), z = d.Num("z");
                c.Stations.Add(new StreetStation
                {
                    S = d.Num("s") * map.Scale,
                    Position = map.Point(x, y, z),
                    Tangent = map.Horizontal(d.Num("tx"), d.Num("ty")),
                    WestEdgeY = map.Height(x, y, d.Num("westEdge", z)),
                    EastEdgeY = map.Height(x, y, d.Num("eastEdge", z))
                });
            }
            c.Stations.Sort((a, b) => a.S.CompareTo(b.S));
            if (c.Stations.Count < 2) { Warnings.Add("street has fewer than two stations"); return; }
            if (c.StreetLength <= 0f) c.StreetLength = c.Stations[c.Stations.Count - 1].S;
            Vector3 right = Vector3.Cross(map.Up, c.Stations[0].Tangent);
            eastSign = Vector3.Dot(right, map.East) >= 0f ? 1f : -1f;
        }

        /// <summary>Distance along the street and signed lateral offset (east positive) of a point.</summary>
        private void Project(Vector3 p, out float s, out float lateralEast)
        {
            s = 0f; lateralEast = 0f;
            if (c.Stations.Count < 2) return;
            float best = float.MaxValue;
            for (int i = 0; i < c.Stations.Count - 1; i++)
            {
                Vector3 a = c.Stations[i].Position, b = c.Stations[i + 1].Position;
                Vector3 ab = b - a; ab.y = 0f;
                Vector3 ap = p - a; ap.y = 0f;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / len2) : 0f;
                Vector3 q = a + ab * t; q.y = p.y;
                float d2 = (p - q).sqrMagnitude;
                if (d2 < best)
                {
                    best = d2;
                    s = Mathf.Lerp(c.Stations[i].S, c.Stations[i + 1].S, t);
                    Vector3 tangent = Flat(ab);
                    Vector3 right = Vector3.Cross(map.Up, tangent);
                    lateralEast = Vector3.Dot(p - q, right) * eastSign;
                }
            }
        }

        private Vector3 StationPoint(float s)
        {
            var asset = ScriptableObject.CreateInstance<WorldDataAsset>();
            try
            {
                asset.Populate(new WorldDataContents { Stations = c.Stations });
                return asset.PointOnStreet(s);
            }
            finally { Object.DestroyImmediate(asset); }
        }

        private Vector3 TangentAt(float s)
        {
            var asset = ScriptableObject.CreateInstance<WorldDataAsset>();
            try
            {
                asset.Populate(new WorldDataContents { Stations = c.Stations, North = map.North });
                return asset.TangentOnStreet(s);
            }
            finally { Object.DestroyImmediate(asset); }
        }

        private Vector3 EastRight(Vector3 tangent) { return Vector3.Cross(map.Up, tangent).normalized * eastSign; }

        private void ConvertSidewalks(List<object> points)
        {
            int mismatches = 0;
            foreach (object o in points)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                var side = d.Str("side") == "east" ? StreetSide.East : StreetSide.West;
                Vector3 p = map.Point(d.Num("x"), d.Num("y"), d.Num("z"));
                float s, lat;
                Project(p, out s, out lat);
                if ((lat >= 0f ? StreetSide.East : StreetSide.West) != side) mismatches++;
                c.SidewalkPoints.Add(new SidewalkPoint { S = d.Num("s") * map.Scale, Side = side, Position = p });
            }
            if (mismatches > 0)
                Warnings.Add(mismatches + " of " + c.SidewalkPoints.Count + " sidewalk points disagree with the computed street side");
        }

        private SidewalkPoint NearestOnSide(float s, StreetSide side)
        {
            SidewalkPoint best = null;
            float bestD = float.MaxValue;
            foreach (SidewalkPoint p in c.SidewalkPoints)
            {
                if (p.Side != side) continue;
                float d = Mathf.Abs(p.S - s);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        // ---------------------------------------------------------------- buildings, trees
        private BuildingInfo ToBuilding(Dictionary<string, object> d)
        {
            float z0 = d.Num("z0");
            List<object> outer = d.Arr("outer");
            var footprint = new List<Vector3>();
            float cx = 0f, cy = 0f;
            foreach (object o in outer)
            {
                var xy = o as List<object>;
                if (xy == null || xy.Count < 2) continue;
                float x = F(xy[0]), y = F(xy[1]);
                cx += x; cy += y;
                footprint.Add(map.Point(x, y, z0));
            }
            if (footprint.Count > 0) { cx /= footprint.Count; cy /= footprint.Count; }
            var b = new BuildingInfo
            {
                OsmId = (long)d.Dbl("id"),
                Address = d.Str("addr"),
                Style = d.Str("style"),
                Colour = d.Str("colour"),
                Levels = Mathf.RoundToInt(d.Num("levels")),
                GroundY = map.Height(cx, cy, z0),
                FloorY = map.Height(cx, cy, d.Num("floor", z0)),
                TopY = map.Height(cx, cy, d.Num("ztop", z0)),
                Front = d.Bool("front"),
                Footprint = footprint.ToArray()
            };
            Dictionary<string, object> door = d.Obj("door");
            if (door != null)
            {
                b.HasDoor = true;
                b.DoorPosition = map.Point(door.Num("x"), door.Num("y"), z0);
                b.DoorOutward = map.Horizontal(door.Num("nx"), door.Num("ny"));
            }
            return b;
        }

        private void ConvertBuildings(List<object> list, Dictionary<string, object> selected)
        {
            long selectedId = selected != null ? (long)selected.Dbl("id") : -1;
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                BuildingInfo b = ToBuilding(d);
                if (b.OsmId == selectedId) c.SelectedHouseIndex = c.Buildings.Count;
                c.Buildings.Add(b);
            }
            if (c.SelectedHouseIndex < 0 && selected != null)
            {
                c.SelectedHouseIndex = c.Buildings.Count;
                c.Buildings.Add(ToBuilding(selected));
                Warnings.Add("selected house was not in buildings[]; appended from selectedHouse");
            }
            if (c.SelectedHouseIndex < 0) Warnings.Add("world.json has no selectedHouse");
        }

        private void ConvertTrees(List<object> list)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                c.Trees.Add(new TreeInfo
                {
                    Position = map.Point(d.Num("x"), d.Num("y"), d.Num("z")),
                    Height = d.Num("h") * map.Scale,
                    CrownRadius = d.Num("r") * map.Scale,
                    Backdrop = d.Bool("backdrop")
                });
            }
        }

        // ---------------------------------------------------------------- POIs and street objects
        private PoiInfo AddPoi(PoiKind kind, Vector3 position, Vector3 forward, Vector3 along, string label)
        {
            float s, lat;
            Project(position, out s, out lat);
            var poi = new PoiInfo
            {
                Id = nextPoiId++,
                Kind = kind,
                Position = position,
                Forward = forward,
                Along = along,
                S = c.Stations.Count >= 2 ? s : -1f,
                Side = lat >= 0f ? StreetSide.East : StreetSide.West,
                BuildingIndex = -1,
                Label = label ?? ""
            };
            c.Pois.Add(poi);
            return poi;
        }

        private void ConvertSimple(List<object> list, PoiKind kind, string label)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                AddPoi(kind, map.Point(d.Num("x"), d.Num("y"), d.Num("z")), Vector3.zero, Vector3.zero, label);
            }
        }

        private void ConvertBenches(List<object> list)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                Vector3 p = map.Point(d.Num("x"), d.Num("y"), d.Num("z"));
                Vector3 fwd = map.Horizontal(d.Num("fx"), d.Num("fy"));
                if (fwd == Vector3.zero) fwd = map.North;
                Vector3 along = Vector3.Cross(Vector3.up, fwd).normalized;
                PoiInfo poi = AddPoi(PoiKind.Bench, p, fwd, along, "Bench");
                var def = new StreetObjectDef { PoiId = poi.Id, Kind = SmartObjectKind.Bench, DisplayName = "Bench", Position = p, SampleHeight = 1.0f };
                float yaw = Yaw(fwd);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 seat = p + along * (0.45f * k);
                    def.Slots.Add(new StreetSlotDef { Use = seat + fwd * 0.1f, Approach = seat + fwd * 0.85f, Yaw = yaw, Posture = Posture.Sitting });
                }
                c.StreetObjects.Add(def);
                extras.ClickBoxes.Add(new WorldBox(p + Vector3.up * 0.5f, new Vector3(2.0f, 1.0f, 0.9f), Yaw(along) - 90f));
            }
        }

        private void ConvertLamps(List<object> list)
        {
            var lensCentres = new List<Vector3>();
            for (int t = 0; t < propsLens.TriangleCount; t++) lensCentres.Add(propsLens.Centroid(t));
            int fromMesh = 0;
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                Vector3 p = map.Point(d.Num("x"), d.Num("y"), d.Num("z"));
                float h = d.Num("h", 8f) * map.Scale;
                PoiInfo poi = AddPoi(PoiKind.Lamp, p, Vector3.zero, Vector3.zero, "Street lamp");
                poi.Height = h;
                Vector3 head = p + Vector3.up * (h - 0.5f);
                int nearest = -1;
                float bestD = 3.5f * 3.5f;
                for (int i = 0; i < lensCentres.Count; i++)
                {
                    Vector3 q = lensCentres[i];
                    if (q.y < p.y + h * 0.6f || q.y > p.y + h + 1f) continue;
                    float dx = q.x - p.x, dz = q.z - p.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bestD) { bestD = d2; nearest = i; }
                }
                if (nearest >= 0)
                {
                    Vector3 sum = Vector3.zero;
                    int n = 0;
                    for (int i = 0; i < lensCentres.Count; i++)
                    {
                        if ((lensCentres[i] - lensCentres[nearest]).sqrMagnitude < 0.8f * 0.8f) { sum += lensCentres[i]; n++; }
                    }
                    head = sum / n - Vector3.up * 0.25f;
                    fromMesh++;
                }
                c.Lamps.Add(new LampDef { PoiId = poi.Id, Head = head });
            }
            if (fromMesh < c.Lamps.Count)
                Warnings.Add((c.Lamps.Count - fromMesh) + " of " + c.Lamps.Count + " lamp heads were not found in the props mesh (lens); used the pole top");
        }

        private void ConvertShelters(List<object> list)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                Vector3 p = map.Point(d.Num("x"), d.Num("y"), d.Num("z"));
                Vector3 along = map.Horizontal(d.Num("tx"), d.Num("ty"));
                Vector3 open = map.Horizontal(d.Num("ox"), d.Num("oy"));
                if (along == Vector3.zero) along = map.North;
                if (open == Vector3.zero) open = Vector3.Cross(Vector3.up, along).normalized;
                PoiInfo poi = AddPoi(PoiKind.Shelter, p, open, along, "Tram shelter");
                var def = new StreetObjectDef { PoiId = poi.Id, Kind = SmartObjectKind.TramShelter, DisplayName = "Tram shelter", Position = p, SampleHeight = 1.2f };
                Vector3 toStreet = Flat(StationPoint(poi.S) - p);
                if (toStreet == Vector3.zero) toStreet = open;
                float yaw = Yaw(toStreet);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 spot = p + along * (2.4f * k) - open * 0.35f;
                    def.Slots.Add(new StreetSlotDef { Use = spot, Approach = spot, Yaw = yaw, Posture = Posture.Standing });
                }
                c.StreetObjects.Add(def);
                float alongYaw = Yaw(along);
                extras.ClickBoxes.Add(new WorldBox(p + Vector3.up * 1.4f, new Vector3(2.2f, 2.8f, 7.4f), alongYaw));
                extras.ShelterRoofs.Add(new WorldBox(p + Vector3.up * 3.0f, new Vector3(2.6f, 0.6f, 7.6f), alongYaw));
            }
        }

        private void ConvertCafeTables(List<object> list)
        {
            var tables = new List<Vector3>();
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d != null) tables.Add(map.Point(d.Num("x"), d.Num("y"), d.Num("z")));
            }
            // Seat slabs of the café chairs: upward wooden faces 0.40–0.52 m above the table base, near one table.
            var seatTris = new List<Vector3>();
            for (int t = 0; t < propsWood.TriangleCount; t++)
            {
                if (propsWood.Normal(t).y > 0.7f) seatTris.Add(propsWood.Centroid(t));
            }
            int fallback = 0;
            for (int ti = 0; ti < tables.Count; ti++)
            {
                Vector3 p = tables[ti];
                var clusters = new List<Vector3>();
                var counts = new List<int>();
                foreach (Vector3 q in seatTris)
                {
                    float dy = q.y - p.y;
                    if (dy < 0.40f || dy > 0.52f) continue;
                    float dh = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                    if (dh < 0.25f || dh > 1.0f) continue;
                    if (NearestTable(tables, q) != ti) continue;
                    int found = -1;
                    for (int k = 0; k < clusters.Count; k++)
                    {
                        if (new Vector2(clusters[k].x / counts[k] - q.x, clusters[k].z / counts[k] - q.z).magnitude < 0.35f) { found = k; break; }
                    }
                    if (found < 0) { clusters.Add(q); counts.Add(1); }
                    else { clusters[found] += q; counts[found]++; }
                }
                var seats = new List<Vector3>();
                for (int k = 0; k < clusters.Count && seats.Count < 4; k++) seats.Add(clusters[k] / counts[k]);
                if (seats.Count == 0)
                {
                    float s0, lat0;
                    Project(p, out s0, out lat0);
                    Vector3 tan = TangentAt(s0);
                    seats.Add(p + tan * 0.65f);
                    seats.Add(p - tan * 0.65f);
                    fallback++;
                }
                PoiInfo poi = AddPoi(PoiKind.CafeTable, p, Vector3.zero, Vector3.zero, "Café table");
                var def = new StreetObjectDef { PoiId = poi.Id, Kind = SmartObjectKind.CafeTable, DisplayName = "Café table", Position = p, SampleHeight = 1.0f };
                foreach (Vector3 seat in seats)
                {
                    Vector3 toTable = Flat(p - seat);
                    if (toTable == Vector3.zero) toTable = map.North;
                    Vector3 side = Vector3.Cross(Vector3.up, toTable).normalized;
                    Vector3 use = new Vector3(seat.x, p.y, seat.z);
                    def.Slots.Add(new StreetSlotDef { Use = use, Approach = use + side * 0.6f - toTable * 0.15f, Yaw = Yaw(toTable), Posture = Posture.Sitting });
                }
                c.StreetObjects.Add(def);
                extras.ClickBoxes.Add(new WorldBox(p + Vector3.up * 0.45f, new Vector3(1.2f, 0.9f, 1.2f), 0f));
            }
            if (fallback > 0) Warnings.Add(fallback + " café tables had no chairs in the props mesh; used two seats along the street");
        }

        private static int NearestTable(List<Vector3> tables, Vector3 q)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < tables.Count; i++)
            {
                float dx = tables[i].x - q.x, dz = tables[i].z - q.z;
                float d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private void ConvertTramStops(List<object> list)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                float s = d.Num("s") * map.Scale;
                var side = d.Str("side") == "east" ? StreetSide.East : StreetSide.West;
                SidewalkPoint sp = NearestOnSide(s, side);
                if (sp == null) { Warnings.Add("tram stop at s=" + s + " has no sidewalk point on its side"); continue; }
                Vector3 toStreet = Flat(StationPoint(s) - sp.Position);
                PoiInfo poi = AddPoi(PoiKind.TramStop, sp.Position, toStreet, TangentAt(s), "Tram stop");
                poi.S = s;
                poi.Side = side;
            }
        }

        private void ConvertCrossings(List<object> list)
        {
            foreach (object o in list)
            {
                float s = F(o) * map.Scale;
                SidewalkPoint w = NearestOnSide(s, StreetSide.West), e = NearestOnSide(s, StreetSide.East);
                if (w == null || e == null) { Warnings.Add("crossing at s=" + s + " lacks a pavement point"); continue; }
                Vector3 centre = StationPoint(s);
                Vector3 right = EastRight(TangentAt(s));
                float s0, latW, latE;
                Project(w.Position, out s0, out latW);
                Project(e.Position, out s0, out latE);
                Vector3 west = centre + right * latW;
                Vector3 east = centre + right * latE;
                west.y = SurfaceY(west, w.Position.y);
                east.y = SurfaceY(east, e.Position.y);
                extras.Crossings.Add(new CrossingSpan { S = s, West = west, East = east });
                PoiInfo pw = AddPoi(PoiKind.Crossing, west, Flat(east - west), TangentAt(s), "Crossing");
                pw.S = s; pw.Side = StreetSide.West;
                PoiInfo pe = AddPoi(PoiKind.Crossing, east, Flat(west - east), TangentAt(s), "Crossing");
                pe.S = s; pe.Side = StreetSide.East;
            }
        }

        private float SurfaceY(Vector3 p, float fallback)
        {
            float y;
            if (walkGrid != null && walkGrid.TopAt(p.x, p.z, fallback + 1.5f, out y) && Mathf.Abs(y - fallback) < 2f) return y;
            return fallback;
        }

        private void ConvertSigns(List<object> list)
        {
            foreach (object o in list)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                AddPoi(PoiKind.Sign, map.Point(d.Num("x"), d.Num("y"), d.Num("z")), Vector3.zero, Vector3.zero, d.Str("sign", "sign"));
            }
        }

        private void ConvertDoors()
        {
            int offPavement = 0;
            for (int i = 0; i < c.Buildings.Count; i++)
            {
                BuildingInfo b = c.Buildings[i];
                if (!b.HasDoor || b.DoorOutward == Vector3.zero) continue;
                Vector3 p = b.DoorPosition + b.DoorOutward * 1.5f;
                float y;
                if (walkGrid != null && walkGrid.TopAt(p.x, p.z, b.GroundY + 2f, out y) && Mathf.Abs(y - b.GroundY) < 2.5f) p.y = y;
                else { p.y = b.GroundY; offPavement++; }
                string label = string.IsNullOrEmpty(b.Address) ? "Building " + b.OsmId : b.Address;
                PoiInfo poi = AddPoi(PoiKind.BuildingDoor, p, b.DoorOutward, Vector3.Cross(Vector3.up, b.DoorOutward).normalized, label);
                poi.BuildingIndex = i;
            }
            if (offPavement > 0) Warnings.Add(offPavement + " building doors have no pavement collider in front of them (ground height used)");
        }

        private void ComputeBounds()
        {
            bool any = false;
            var bounds = new Bounds();
            foreach (StreetStation st in c.Stations)
            {
                if (!any) { bounds = new Bounds(st.Position, Vector3.zero); any = true; }
                else bounds.Encapsulate(st.Position);
            }
            foreach (SidewalkPoint sp in c.SidewalkPoints)
            {
                if (!any) { bounds = new Bounds(sp.Position, Vector3.zero); any = true; }
                else bounds.Encapsulate(sp.Position);
            }
            if (!any) bounds = new Bounds(Vector3.zero, new Vector3(100f, 10f, 100f));
            Vector3 min = bounds.min - new Vector3(30f, 5f, 30f);
            Vector3 max = bounds.max + new Vector3(30f, 40f, 30f);
            bounds.SetMinMax(min, max);
            c.PlayBounds = bounds;
        }
    }
}
