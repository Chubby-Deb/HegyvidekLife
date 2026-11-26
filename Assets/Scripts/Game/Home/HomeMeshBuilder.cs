using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Builds the flat's floor and wall meshes and wall collider boxes from <see cref="HomeLayoutData"/>. UVs are in metres
    /// (u along the surface, v up or along z), so a finish material with 1 m texture tiling repeats every metre.
    /// Wall meshes are in the wall's own frame (see <see cref="WallPose"/>): +X along the wall from A to B, +Z towards
    /// side A (<see cref="WallInfo.RoomA"/>), y up from the floor. Submeshes: 0 = side A, 1 = side B, 2 = cut top (cap).
    /// Called by HL.EditorTools.HomeBuilder (assets) and usable at runtime.
    /// </summary>
    public static class HomeMeshBuilder
    {
        /// <summary>Submesh index of the faces towards <see cref="WallInfo.RoomA"/>.</summary>
        public const int SideA = 0;
        /// <summary>Submesh index of the faces towards <see cref="WallInfo.RoomB"/>.</summary>
        public const int SideB = 1;
        /// <summary>Submesh index of the wall tops.</summary>
        public const int Cap = 2;
        /// <summary>Number of wall submeshes.</summary>
        public const int WallSubmeshCount = 3;

        private static readonly List<Vector3> verts = new List<Vector3>(512);
        private static readonly List<Vector3> norms = new List<Vector3>(512);
        private static readonly List<Vector2> uvs = new List<Vector2>(512);
        private static readonly List<int>[] tris = { new List<int>(512), new List<int>(512), new List<int>(256) };
        private static readonly List<Vector2> spans = new List<Vector2>(8);
        private static readonly List<Vector2> openings = new List<Vector2>(4);

        /// <summary>Solid box of a wall in the wall frame.</summary>
        public struct WallBox
        {
            /// <summary>Centre in the wall frame.</summary>
            public Vector3 Center;
            /// <summary>Size in the wall frame.</summary>
            public Vector3 Size;
        }

        /// <summary>Home-local position (centre-line midpoint at floor) and rotation of a wall's frame.</summary>
        public static void WallPose(WallInfo wall, out Vector3 localPosition, out Quaternion localRotation)
        {
            Vector2 mid = (wall.LocalA + wall.LocalB) * 0.5f;
            Vector2 dir = wall.LocalB - wall.LocalA;
            if (dir.sqrMagnitude < 1e-8f) dir = Vector2.right;
            dir.Normalize();
            float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg; // Euler(0, yaw, 0) * right = (dir.x, 0, dir.y)
            localPosition = new Vector3(mid.x, 0f, mid.y);
            localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Floor quad of a room, home-local, y = 0, facing up. <paramref name="rect"/> is (x, z).</summary>
        public static void BuildFloor(Mesh mesh, Rect rect)
        {
            Begin();
            Vector3 p0 = new Vector3(rect.xMin, 0f, rect.yMin);
            Vector3 p1 = new Vector3(rect.xMin, 0f, rect.yMax);
            Vector3 p2 = new Vector3(rect.xMax, 0f, rect.yMax);
            Vector3 p3 = new Vector3(rect.xMax, 0f, rect.yMin);
            Quad(0, p0, p1, p2, p3, Vector3.up,
                 new Vector2(p0.x, p0.z), new Vector2(p1.x, p1.z), new Vector2(p2.x, p2.z), new Vector2(p3.x, p3.z));
            End(mesh, 1);
        }

        /// <summary>
        /// Flat upward-facing slab over a simple polygon (home-local x, z; any winding, closing duplicate allowed) at local height
        /// <paramref name="y"/>, ear-clipped so concave footprints work. UVs are metres. Used for the home-view plinth.
        /// </summary>
        public static void BuildPlinth(Mesh mesh, IList<Vector2> polygon, float y)
        {
            Begin();
            var pts = new List<Vector2>(polygon != null ? polygon.Count : 0);
            if (polygon != null)
            {
                for (int i = 0; i < polygon.Count; i++)
                    if (pts.Count == 0 || (polygon[i] - pts[pts.Count - 1]).sqrMagnitude > 1e-6f) pts.Add(polygon[i]);
                while (pts.Count > 1 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude <= 1e-6f) pts.RemoveAt(pts.Count - 1);
            }
            if (pts.Count >= 3)
            {
                float area = 0f;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                    area += a.x * b.y - b.x * a.y;
                }
                float sign = area >= 0f ? 1f : -1f;
                for (int i = 0; i < pts.Count; i++)
                {
                    verts.Add(new Vector3(pts[i].x, y, pts[i].y));
                    norms.Add(Vector3.up);
                    uvs.Add(pts[i]);
                }
                var idx = new List<int>(pts.Count);
                for (int i = 0; i < pts.Count; i++) idx.Add(i);
                int guard = pts.Count * pts.Count + 16;
                while (idx.Count > 3 && guard-- > 0)
                {
                    bool clipped = false;
                    for (int i = 0; i < idx.Count && !clipped; i++)
                    {
                        int n = idx.Count;
                        int ia = idx[(i + n - 1) % n], ib = idx[i], ic = idx[(i + 1) % n];
                        Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                        float cr = ((b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x)) * sign;
                        if (Mathf.Abs(cr) < 1e-7f) { idx.RemoveAt(i); clipped = true; break; }   // collinear: drop
                        if (cr < 0f) continue;                                                   // reflex
                        bool blocked = false;
                        for (int j = 0; j < n && !blocked; j++)
                        {
                            int k = idx[j];
                            if (k == ia || k == ib || k == ic) continue;
                            blocked = InTriangle(pts[k], a, b, c);
                        }
                        if (blocked) continue;
                        PlinthTriangle(ia, ib, ic);
                        idx.RemoveAt(i);
                        clipped = true;
                    }
                    if (!clipped) break;                                                         // self-intersecting: fan the rest
                }
                for (int i = 1; i + 1 < idx.Count; i++) PlinthTriangle(idx[0], idx[i], idx[i + 1]);
            }
            End(mesh, 1);
        }

        private static void PlinthTriangle(int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (n.y < 0f) { int t = b; b = c; c = t; }   // Unity front faces are clockwise seen from above
            tris[0].Add(a); tris[0].Add(b); tris[0].Add(c);
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        /// <summary>Render rectangle of a room's floor: the room grown under its walls (outer side to the outer wall face, inner sides to the partition centre).</summary>
        public static Rect FloorRenderRect(HomeLayoutData data, RoomInfo room)
        {
            Rect r = room.LocalRect;
            float tExt = data.ExteriorThickness, half = data.InteriorThickness * 0.5f;
            const float eps = 0.01f;
            float xMin = r.xMin <= eps ? r.xMin - tExt : r.xMin - half;
            float zMin = r.yMin <= eps ? r.yMin - tExt : r.yMin - half;
            float xMax = r.xMax >= data.Size.x - eps ? r.xMax + tExt : r.xMax + half;
            float zMax = r.yMax >= data.Size.y - eps ? r.yMax + tExt : r.yMax + half;
            return Rect.MinMaxRect(xMin, zMin, xMax, zMax);
        }

        /// <summary>
        /// Fills <paramref name="into"/> with the solid boxes of a wall (spans between openings at full height, lintels above
        /// openings) in the wall frame. <paramref name="height"/> ≤ door height gives stubs without lintels.
        /// </summary>
        public static void GetWallBoxes(HomeLayoutData data, int wallId, float height, List<WallBox> into)
        {
            into.Clear();
            WallInfo wall = data.Walls[wallId];
            WallBuildInfo build = wallId < data.WallBuilds.Count ? data.WallBuilds[wallId] : null;
            float half = (wall.LocalB - wall.LocalA).magnitude * 0.5f;
            float t0 = -half - (build != null ? build.ExtendA : 0f);
            float t1 = half + (build != null ? build.ExtendB : 0f);
            CollectOpenings(data, wallId, t0, t1);
            spans.Clear();
            float cursor = t0;
            for (int i = 0; i < openings.Count; i++)
            {
                if (openings[i].x > cursor + 0.005f) spans.Add(new Vector2(cursor, openings[i].x));
                cursor = Mathf.Max(cursor, openings[i].y);
            }
            if (t1 > cursor + 0.005f) spans.Add(new Vector2(cursor, t1));
            float th = wall.Thickness;
            for (int i = 0; i < spans.Count; i++)
            {
                float len = spans[i].y - spans[i].x;
                into.Add(new WallBox { Center = new Vector3(spans[i].x + len * 0.5f, height * 0.5f, 0f), Size = new Vector3(len, height, th) });
            }
            float door = data.DoorHeight;
            if (height > door + 0.01f)
            {
                for (int i = 0; i < openings.Count; i++)
                {
                    float len = openings[i].y - openings[i].x;
                    float h = height - door;
                    into.Add(new WallBox { Center = new Vector3(openings[i].x + len * 0.5f, door + h * 0.5f, 0f), Size = new Vector3(len, h, th) });
                }
            }
        }

        /// <summary>
        /// Wall mesh in the wall frame at <paramref name="height"/> (full height or stub), 3 submeshes (A, B, cap).
        /// UV u continues along the home-local axis so neighbouring segments line up.
        /// </summary>
        public static void BuildWall(Mesh mesh, HomeLayoutData data, int wallId, float height, List<WallBox> scratch)
        {
            GetWallBoxes(data, wallId, height, scratch);
            WallInfo wall = data.Walls[wallId];
            Vector2 mid = (wall.LocalA + wall.LocalB) * 0.5f;
            Vector2 dir = (wall.LocalB - wall.LocalA).normalized;
            float uOffset = Vector2.Dot(mid, dir);
            Begin();
            for (int i = 0; i < scratch.Count; i++) AddBox(scratch[i], uOffset);
            End(mesh, WallSubmeshCount);
        }

        // ------------------------------------------------------------------ internals

        private static void CollectOpenings(HomeLayoutData data, int wallId, float t0, float t1)
        {
            openings.Clear();
            WallInfo wall = data.Walls[wallId];
            Vector2 mid = (wall.LocalA + wall.LocalB) * 0.5f;
            Vector2 dir = (wall.LocalB - wall.LocalA).normalized;
            for (int i = 0; i < data.Doors.Count; i++)
            {
                DoorInfo door = data.Doors[i];
                if (door.WallId != wallId) continue;
                float c = Vector2.Dot(door.LocalCentre - mid, dir);
                float a = Mathf.Max(t0, c - door.Width * 0.5f);
                float b = Mathf.Min(t1, c + door.Width * 0.5f);
                if (b > a + 0.01f) openings.Add(new Vector2(a, b));
            }
            openings.Sort((p, q) => p.x.CompareTo(q.x));
        }

        private static void AddBox(WallBox box, float uOffset)
        {
            Vector3 c = box.Center, s = box.Size * 0.5f;
            float x0 = c.x - s.x, x1 = c.x + s.x, y0 = c.y - s.y, y1 = c.y + s.y, z0 = c.z - s.z, z1 = c.z + s.z;
            float u0 = x0 + uOffset, u1 = x1 + uOffset;
            // side A (+Z) and side B (−Z)
            Quad(SideA, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.forward,
                 new Vector2(u0, y0), new Vector2(u0, y1), new Vector2(u1, y1), new Vector2(u1, y0));
            Quad(SideB, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back,
                 new Vector2(u0, y0), new Vector2(u0, y1), new Vector2(u1, y1), new Vector2(u1, y0));
            // top
            Quad(Cap, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up,
                 new Vector2(u0, z0), new Vector2(u0, z1), new Vector2(u1, z1), new Vector2(u1, z0));
            // ends (jambs): each half takes the finish of its side
            EndFace(x0, y0, y1, z0, z1, Vector3.left);
            EndFace(x1, y0, y1, z0, z1, Vector3.right);
            // underside of lintels
            if (y0 > 0.01f)
            {
                Quad(SideA, new Vector3(x0, y0, 0f), new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, 0f), Vector3.down,
                     new Vector2(u0, 0f), new Vector2(u0, z1), new Vector2(u1, z1), new Vector2(u1, 0f));
                Quad(SideB, new Vector3(x0, y0, z0), new Vector3(x0, y0, 0f), new Vector3(x1, y0, 0f), new Vector3(x1, y0, z0), Vector3.down,
                     new Vector2(u0, z0), new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, z0));
            }
        }

        private static void EndFace(float x, float y0, float y1, float z0, float z1, Vector3 normal)
        {
            Quad(SideA, new Vector3(x, y0, 0f), new Vector3(x, y1, 0f), new Vector3(x, y1, z1), new Vector3(x, y0, z1), normal,
                 new Vector2(0f, y0), new Vector2(0f, y1), new Vector2(z1, y1), new Vector2(z1, y0));
            Quad(SideB, new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, 0f), new Vector3(x, y0, 0f), normal,
                 new Vector2(z0, y0), new Vector2(z0, y1), new Vector2(0f, y1), new Vector2(0f, y0));
        }

        private static void Begin()
        {
            verts.Clear(); norms.Clear(); uvs.Clear();
            for (int i = 0; i < tris.Length; i++) tris[i].Clear();
        }

        /// <summary>Adds a quad facing <paramref name="normal"/> (winding fixed automatically: Unity front faces are clockwise).</summary>
        private static void Quad(int submesh, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal,
                                 Vector2 t0, Vector2 t1, Vector2 t2, Vector2 t3)
        {
            int b = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
            norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
            uvs.Add(t0); uvs.Add(t1); uvs.Add(t2); uvs.Add(t3);
            List<int> list = tris[submesh];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) >= 0f)
            {
                list.Add(b); list.Add(b + 1); list.Add(b + 2);
                list.Add(b); list.Add(b + 2); list.Add(b + 3);
            }
            else
            {
                list.Add(b); list.Add(b + 2); list.Add(b + 1);
                list.Add(b); list.Add(b + 3); list.Add(b + 2);
            }
        }

        private static void End(Mesh mesh, int submeshCount)
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = submeshCount;
            for (int i = 0; i < submeshCount; i++) mesh.SetTriangles(tris[i], i, false);
            mesh.RecalculateBounds();
            if (verts.Count > 0) mesh.RecalculateTangents();
        }
    }
}
