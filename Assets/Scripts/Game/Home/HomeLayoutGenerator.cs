using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Generates the flat inside the selected house (spec 5.5) from world data. Plain C#, deterministic, editor and runtime
    /// safe (no scene access). Called by HL.EditorTools.HomeBuilder.
    ///
    /// Plan (home-local, z = 0 is the street façade side):
    /// <code>
    ///  z=D  +-----------+----+---------+
    ///       | Bedroom   |    | Bathroom|
    ///       |           |Hall+---------+
    ///       +-----------+    |         |
    ///       | Living    |    | Kitchen-|
    ///       |           |    | dining  |
    ///  z=0  +-----------+-[]-+---------+   [] = entrance (door of the house)
    /// </code>
    /// The hall is a corridor centred on the house door; the wider side gets living room + bedroom, the narrower side
    /// kitchen-dining + bathroom. Every room opens onto the hall.
    /// </summary>
    public static class HomeLayoutGenerator
    {
        /// <summary>Outer wall thickness.</summary>
        public const float ExteriorThickness = 0.25f;
        /// <summary>Partition thickness.</summary>
        public const float InteriorThickness = 0.12f;
        /// <summary>Gap between the façade of the shell and the outer face of the flat's front wall.</summary>
        public const float FacadeGap = 0.05f;
        /// <summary>Clear width of the hall corridor.</summary>
        public const float CorridorWidth = 1.4f;
        /// <summary>Clear width of the entrance opening.</summary>
        public const float EntranceWidth = 1.0f;
        /// <summary>Clear width of interior door openings.</summary>
        public const float InteriorDoorWidth = 0.9f;
        /// <summary>Door opening height.</summary>
        public const float DoorHeight = 2.1f;
        /// <summary>Lowered wall height.</summary>
        public const float StubHeight = 0.25f;
        /// <summary>Wanted flat area (m², inner).</summary>
        public const float TargetArea = 105f;
        /// <summary>Smallest accepted area on the first pass.</summary>
        public const float MinArea = 90f;
        /// <summary>Largest accepted area on the first pass.</summary>
        public const float MaxArea = 120f;

        private const float MinBigColumn = 3.6f;
        private const float MinSmallColumn = 2.6f;
        private const float MaxRampSlopeDegrees = 18f;

        private struct Candidate
        {
            public float W, D, DoorX, U0, Score;
            public bool Found;
        }

        /// <summary>
        /// Builds the flat for <paramref name="house"/>. <paramref name="doorPavement"/> is the pavement point in front of
        /// the door (from the BuildingDoor POI) or null. Returns null and sets <paramref name="error"/> when the footprint
        /// cannot hold a flat.
        /// </summary>
        public static HomeLayoutData Generate(BuildingInfo house, Vector3? doorPavement, out string error)
        {
            error = null;
            if (house == null) { error = "selected house is null"; return null; }
            if (house.Footprint == null || house.Footprint.Length < 3) { error = "selected house has no footprint"; return null; }

            // ---- footprint in the horizontal plane (x, z), without a duplicated closing point
            var poly = new List<Vector2>(house.Footprint.Length);
            for (int i = 0; i < house.Footprint.Length; i++)
            {
                var p = new Vector2(house.Footprint[i].x, house.Footprint[i].z);
                if (poly.Count > 0 && (poly[poly.Count - 1] - p).sqrMagnitude < 1e-6f) continue;
                poly.Add(p);
            }
            if (poly.Count > 3 && (poly[0] - poly[poly.Count - 1]).sqrMagnitude < 1e-6f) poly.RemoveAt(poly.Count - 1);
            if (poly.Count < 3) { error = "selected house footprint is degenerate"; return null; }
            Vector2 centroid = Vector2.zero;
            for (int i = 0; i < poly.Count; i++) centroid += poly[i];
            centroid /= poly.Count;

            // ---- door point and the façade edge it sits on
            Vector2 door2;
            Vector2 outward2;
            int edge;
            if (house.HasDoor)
            {
                door2 = new Vector2(house.DoorPosition.x, house.DoorPosition.z);
                outward2 = new Vector2(house.DoorOutward.x, house.DoorOutward.z);
                edge = NearestEdge(poly, door2);
            }
            else
            {
                edge = LongestEdge(poly);
                door2 = (poly[edge] + poly[(edge + 1) % poly.Count]) * 0.5f;
                outward2 = Vector2.zero;
            }
            Vector2 a = poly[edge];
            Vector2 b = poly[(edge + 1) % poly.Count];
            Vector2 e = b - a;
            if (e.sqrMagnitude < 1e-4f) { error = "door edge of the footprint is degenerate"; return null; }
            e.Normalize();
            Vector2 inward = new Vector2(-e.y, e.x);
            Vector2 reference = outward2.sqrMagnitude > 1e-4f ? -outward2 : centroid - door2;
            if (Vector2.Dot(inward, reference) < 0f) inward = -inward;

            // home frame: +Z = inward, +X = Euler(0, yaw, 0) * right
            float yaw = Mathf.Atan2(inward.x, inward.y) * Mathf.Rad2Deg;
            float yawRad = yaw * Mathf.Deg2Rad;
            Vector2 axisX = new Vector2(Mathf.Cos(yawRad), -Mathf.Sin(yawRad));
            Vector2 axisZ = new Vector2(Mathf.Sin(yawRad), Mathf.Cos(yawRad));

            // footprint in (u, v) = (along axisX, along axisZ) relative to the edge start; the façade edge lies on v = 0
            var uv = new List<Vector2>(poly.Count);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 d = poly[i] - a;
                uv.Add(new Vector2(Vector2.Dot(d, axisX), Vector2.Dot(d, axisZ)));
            }
            Vector2 doorRel = door2 - a;
            float doorU = Vector2.Dot(doorRel, axisX);

            // ---- choose the rectangle
            Candidate best = Search(uv, doorU, MinArea, MaxArea, MinBigColumn, MinSmallColumn);
            if (!best.Found) best = Search(uv, doorU, 60f, 150f, 3.0f, 2.2f);
            if (!best.Found)
            {
                error = "no rectangle of 60-150 m2 with the door in its front wall fits inside the footprint of " + house.Address;
                return null;
            }

            // ---- frame and heights
            float floorY = house.FloorY > house.GroundY + 0.01f ? house.FloorY : house.GroundY + 0.15f;
            float storey = house.Levels > 0 && house.TopY > house.GroundY + 2f ? (house.TopY - house.GroundY) / house.Levels : 3.1f;
            float wallHeight = Mathf.Clamp(storey - 0.3f, 2.6f, 3.0f);

            var data = new HomeLayoutData
            {
                Valid = true,
                Address = house.Address ?? "",
                OsmId = house.OsmId,
                Yaw = yaw,
                Size = new Vector2(best.W, best.D),
                FloorY = floorY,
                GroundY = house.GroundY,
                WallHeight = wallHeight,
                StubHeight = StubHeight,
                DoorHeight = DoorHeight,
                ExteriorThickness = ExteriorThickness,
                InteriorThickness = InteriorThickness,
            };
            Vector2 origin2 = a + axisX * best.U0 + axisZ * (FacadeGap + ExteriorThickness);
            data.Origin = new Vector3(origin2.x, floorY, origin2.y);

            BuildRooms(data, best.W, best.D, best.DoorX);

            // ---- entrance points and ramp
            float doorX = best.DoorX;
            data.EntryInside = data.LocalToWorld(new Vector3(doorX, 0f, 0.9f));
            Vector3 facadeDoorWorld = data.LocalToWorld(new Vector3(doorX, 0f, -(FacadeGap + ExteriorThickness)));
            Vector3 outside;
            if (doorPavement.HasValue && HorizontalDistance(doorPavement.Value, facadeDoorWorld) < 12f) outside = doorPavement.Value;
            else
            {
                Vector3 outDir = data.Rotation * Vector3.back;
                outside = facadeDoorWorld + outDir * 1.5f;
                outside.y = house.GroundY;
            }
            data.EntryOutside = outside;

            Vector3 outsideLocal = data.WorldToLocal(outside);
            float dh = -outsideLocal.y;                      // floor above the pavement (> 0 normally)
            float topZ = -ExteriorThickness;                  // outer face of the front wall, at floor level
            float reach = topZ - (outsideLocal.z - 0.3f);     // to 0.3 m beyond the pavement point
            float minLength = Mathf.Abs(dh) / Mathf.Tan(MaxRampSlopeDegrees * Mathf.Deg2Rad);
            float length = Mathf.Max(reach, Mathf.Max(minLength, 0.8f));
            data.RampTopLocal = new Vector3(doorX, 0f, topZ);
            data.RampBottomLocal = new Vector3(doorX, -dh, topZ - length);
            data.RampWidth = EntranceWidth;

            // ---- special points
            RoomInfo living = data.Rooms[(int)RoomKind.Living];
            data.VisitPoint = data.LocalToWorld2(living.LocalRect.center);
            data.FocusPoint = data.LocalToWorld(new Vector3(best.W * 0.5f, 0f, best.D * 0.5f));
            var spawns = new List<Vector3>(4);
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Min(1.9f + 0.9f * i, best.D - 0.5f);
                spawns.Add(data.LocalToWorld(new Vector3(doorX, 0f, z)));
            }
            data.SpawnPoints = spawns.ToArray();
            return data;
        }

        private static Candidate Search(List<Vector2> uv, float doorU, float minArea, float maxArea, float minBig, float minSmall)
        {
            var best = new Candidate { Score = float.MaxValue };
            float tExt = ExteriorThickness, tInt = InteriorThickness, c = CorridorWidth;
            for (float w = 7.5f; w <= 14.01f; w += 0.25f)
            {
                for (float d = 6.5f; d <= 14.01f; d += 0.25f)
                {
                    float area = w * d;
                    if (area < minArea || area > maxArea) continue;
                    float usable = w - c - 2f * tInt;
                    for (float doorX = minSmall + tInt + c * 0.5f; doorX <= w - minSmall - tInt - c * 0.5f + 0.001f; doorX += 0.125f)
                    {
                        float left = doorX - c * 0.5f - tInt;
                        float right = w - (doorX + c * 0.5f + tInt);
                        float big = Mathf.Max(left, right), small = Mathf.Min(left, right);
                        if (big < minBig || small < minSmall) continue;
                        float u0 = doorU - doorX;
                        if (!RectInside(uv, u0 - tExt, FacadeGap, u0 + w + tExt, FacadeGap + 2f * tExt + d)) continue;
                        float score = Mathf.Abs(area - TargetArea) * 0.15f
                                    + Mathf.Abs(w / d - 1.0f) * 2.0f
                                    + Mathf.Abs(big - 0.6f * usable) * 0.5f;
                        if (score < best.Score)
                        {
                            best = new Candidate { W = w, D = d, DoorX = doorX, U0 = u0, Score = score, Found = true };
                        }
                    }
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ rooms, walls, doors

        private static void BuildRooms(HomeLayoutData data, float w, float d, float doorX)
        {
            float tExt = ExteriorThickness, tInt = InteriorThickness, c = CorridorWidth;
            float cx0 = doorX - c * 0.5f, cx1 = doorX + c * 0.5f;
            float xl = cx0 - tInt * 0.5f, xr = cx1 + tInt * 0.5f;     // corridor wall centre lines
            float leftWidth = xl - tInt * 0.5f;
            float rightWidth = w - (xr + tInt * 0.5f);
            bool bigLeft = leftWidth >= rightWidth;

            // split lines (wall centres) of the big and the small column
            float zBig = Mathf.Clamp(d * 0.56f, 3.4f, d - 3.0f - tInt * 0.5f);
            float bathDepth = Mathf.Clamp(d * 0.34f, 2.4f, 3.4f);
            float zSmall = Mathf.Max(d - bathDepth - tInt * 0.5f, 2.8f);
            float zLeft = bigLeft ? zBig : zSmall;
            float zRight = bigLeft ? zSmall : zBig;

            Rect leftFront = Rect.MinMaxRect(0f, 0f, xl - tInt * 0.5f, zLeft - tInt * 0.5f);
            Rect leftBack = Rect.MinMaxRect(0f, zLeft + tInt * 0.5f, xl - tInt * 0.5f, d);
            Rect rightFront = Rect.MinMaxRect(xr + tInt * 0.5f, 0f, w, zRight - tInt * 0.5f);
            Rect rightBack = Rect.MinMaxRect(xr + tInt * 0.5f, zRight + tInt * 0.5f, w, d);
            Rect hall = Rect.MinMaxRect(cx0, 0f, cx1, d);

            // rooms indexed by RoomKind
            AddRoom(data, RoomKind.Hall, "Hall", hall);
            AddRoom(data, RoomKind.Living, "Living room", bigLeft ? leftFront : rightFront);
            AddRoom(data, RoomKind.KitchenDining, "Kitchen-dining room", bigLeft ? rightFront : leftFront);
            AddRoom(data, RoomKind.Bedroom, "Bedroom", bigLeft ? leftBack : rightBack);
            AddRoom(data, RoomKind.Bathroom, "Bathroom", bigLeft ? rightBack : leftBack);

            int hallId = (int)RoomKind.Hall;
            int lf = bigLeft ? (int)RoomKind.Living : (int)RoomKind.KitchenDining;
            int lb = bigLeft ? (int)RoomKind.Bedroom : (int)RoomKind.Bathroom;
            int rf = bigLeft ? (int)RoomKind.KitchenDining : (int)RoomKind.Living;
            int rb = bigLeft ? (int)RoomKind.Bathroom : (int)RoomKind.Bedroom;

            float zf = -tExt * 0.5f, zb = d + tExt * 0.5f, xw = -tExt * 0.5f, xe = w + tExt * 0.5f;

            // front outer wall (normal side +Z = inside)
            AddWall(data, new Vector2(0f, zf), new Vector2(xl, zf), lf, -1, tExt, tExt, 0f, true);
            int frontHall = AddWall(data, new Vector2(xl, zf), new Vector2(xr, zf), hallId, -1, tExt, 0f, 0f, true);
            AddWall(data, new Vector2(xr, zf), new Vector2(w, zf), rf, -1, tExt, 0f, tExt, true);
            // back outer wall, running −X (normal side −Z = inside)
            AddWall(data, new Vector2(w, zb), new Vector2(xr, zb), rb, -1, tExt, tExt, 0f, true);
            AddWall(data, new Vector2(xr, zb), new Vector2(xl, zb), hallId, -1, tExt, 0f, 0f, true);
            AddWall(data, new Vector2(xl, zb), new Vector2(0f, zb), lb, -1, tExt, 0f, tExt, true);
            // west outer wall, running −Z (normal side +X = inside)
            AddWall(data, new Vector2(xw, d), new Vector2(xw, zLeft), lb, -1, tExt, 0f, 0f, true);
            AddWall(data, new Vector2(xw, zLeft), new Vector2(xw, 0f), lf, -1, tExt, 0f, 0f, true);
            // east outer wall, running +Z (normal side −X = inside)
            AddWall(data, new Vector2(xe, 0f), new Vector2(xe, zRight), rf, -1, tExt, 0f, 0f, true);
            AddWall(data, new Vector2(xe, zRight), new Vector2(xe, d), rb, -1, tExt, 0f, 0f, true);
            // corridor walls, running +Z (normal side −X)
            int corrLeftFront = AddWall(data, new Vector2(xl, 0f), new Vector2(xl, zLeft), lf, hallId, tInt, 0f, 0f, false);
            int corrLeftBack = AddWall(data, new Vector2(xl, zLeft), new Vector2(xl, d), lb, hallId, tInt, 0f, 0f, false);
            int corrRightFront = AddWall(data, new Vector2(xr, 0f), new Vector2(xr, zRight), hallId, rf, tInt, 0f, 0f, false);
            int corrRightBack = AddWall(data, new Vector2(xr, zRight), new Vector2(xr, d), hallId, rb, tInt, 0f, 0f, false);
            // column dividers, running +X (normal side +Z = back room)
            AddWall(data, new Vector2(0f, zLeft), new Vector2(xl - tInt * 0.5f, zLeft), lb, lf, tInt, 0f, 0f, false);
            AddWall(data, new Vector2(xr + tInt * 0.5f, zRight), new Vector2(w, zRight), rb, rf, tInt, 0f, 0f, false);

            // doors: entrance first
            AddDoor(data, frontHall, new Vector2(doorX, zf), EntranceWidth, true);
            float dw = InteriorDoorWidth;
            float frontLeftZ = Mathf.Clamp(zLeft * 0.3f, 0.35f + dw * 0.5f, zLeft - tInt * 0.5f - 0.15f - dw * 0.5f);
            float frontRightZ = Mathf.Clamp(zRight * 0.3f, 0.35f + dw * 0.5f, zRight - tInt * 0.5f - 0.15f - dw * 0.5f);
            AddDoor(data, corrLeftFront, new Vector2(xl, frontLeftZ), dw, false);
            AddDoor(data, corrRightFront, new Vector2(xr, frontRightZ), dw, false);
            AddDoor(data, corrLeftBack, new Vector2(xl, Mathf.Min(zLeft + tInt * 0.5f + 0.2f + dw * 0.5f, d - 0.15f - dw * 0.5f)), dw, false);
            AddDoor(data, corrRightBack, new Vector2(xr, Mathf.Min(zRight + tInt * 0.5f + 0.2f + dw * 0.5f, d - 0.15f - dw * 0.5f)), dw, false);
        }

        private static void AddRoom(HomeLayoutData data, RoomKind kind, string name, Rect rect)
        {
            var room = new RoomInfo
            {
                Id = data.Rooms.Count,
                Kind = kind,
                Name = name,
                LocalRect = rect,
                WorldCentre = data.LocalToWorld2(rect.center),
                AreaM2 = rect.width * rect.height,
            };
            data.Rooms.Add(room);
        }

        /// <summary>Adds a wall; <paramref name="roomOnNormalSide"/> is on the side of (−d.z, d.x) for d = b − a.</summary>
        private static int AddWall(HomeLayoutData data, Vector2 a, Vector2 b, int roomOnNormalSide, int roomOther,
                                   float thickness, float extendA, float extendB, bool exterior)
        {
            int id = data.Walls.Count;
            data.Walls.Add(new WallInfo
            {
                Id = id,
                LocalA = a,
                LocalB = b,
                Thickness = thickness,
                Height = data.WallHeight,
                RoomA = roomOnNormalSide,
                RoomB = roomOther,
            });
            data.WallBuilds.Add(new WallBuildInfo { ExtendA = extendA, ExtendB = extendB, Exterior = exterior });
            return id;
        }

        private static void AddDoor(HomeLayoutData data, int wallId, Vector2 centre, float width, bool entrance)
        {
            WallInfo wall = data.Walls[wallId];
            Vector2 dir = (wall.LocalB - wall.LocalA).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x);
            float halfAlong = width * 0.5f + 0.1f;
            float halfAcross = wall.Thickness * 0.5f + 0.75f;
            Vector2 p0 = centre - dir * halfAlong - normal * halfAcross;
            Vector2 p1 = centre + dir * halfAlong + normal * halfAcross;
            data.Doors.Add(new DoorInfo
            {
                Id = data.Doors.Count,
                WallId = wallId,
                LocalCentre = centre,
                Width = width,
                IsEntrance = entrance,
                LocalClearance = Rect.MinMaxRect(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.y, p1.y), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.y, p1.y)),
            });
        }

        // ------------------------------------------------------------------ geometry helpers

        /// <summary>Normal of side A of a wall in home-local (x, z): (−d.z, d.x) of the unit direction.</summary>
        public static Vector2 SideANormal(WallInfo wall)
        {
            Vector2 dir = (wall.LocalB - wall.LocalA).normalized;
            return new Vector2(-dir.y, dir.x);
        }

        private static float HorizontalDistance(Vector3 p, Vector3 q)
        {
            float dx = p.x - q.x, dz = p.z - q.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static int NearestEdge(List<Vector2> poly, Vector2 p)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < poly.Count; i++)
            {
                float dist = DistanceToSegment(p, poly[i], poly[(i + 1) % poly.Count]);
                if (dist < bestD) { bestD = dist; best = i; }
            }
            return best;
        }

        private static int LongestEdge(List<Vector2> poly)
        {
            int best = 0;
            float bestL = -1f;
            for (int i = 0; i < poly.Count; i++)
            {
                float l = (poly[(i + 1) % poly.Count] - poly[i]).sqrMagnitude;
                if (l > bestL) { bestL = l; best = i; }
            }
            return best;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return (a + ab * t - p).magnitude;
        }

        /// <summary>True when the axis-aligned (u, v) rectangle lies inside the polygon (edges sampled every 0.5 m, no polygon vertex inside it).</summary>
        private static bool RectInside(List<Vector2> poly, float u0, float v0, float u1, float v1)
        {
            int nu = Mathf.Max(1, Mathf.CeilToInt((u1 - u0) / 0.5f));
            int nv = Mathf.Max(1, Mathf.CeilToInt((v1 - v0) / 0.5f));
            for (int i = 0; i <= nu; i++)
            {
                float u = Mathf.Lerp(u0, u1, i / (float)nu);
                if (!PointInPolygon(poly, new Vector2(u, v0)) || !PointInPolygon(poly, new Vector2(u, v1))) return false;
            }
            for (int j = 1; j < nv; j++)
            {
                float v = Mathf.Lerp(v0, v1, j / (float)nv);
                if (!PointInPolygon(poly, new Vector2(u0, v)) || !PointInPolygon(poly, new Vector2(u1, v))) return false;
            }
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 p = poly[k];
                if (p.x > u0 + 1e-3f && p.x < u1 - 1e-3f && p.y > v0 + 1e-3f && p.y < v1 - 1e-3f) return false;
            }
            return true;
        }

        private static bool PointInPolygon(List<Vector2> poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vector2 pi = poly[i], pj = poly[j];
                if ((pi.y > p.y) != (pj.y > p.y) && p.x < (pj.x - pi.x) * (p.y - pi.y) / (pj.y - pi.y) + pi.x) inside = !inside;
            }
            return inside;
        }
    }
}
