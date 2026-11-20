using System.Collections.Generic;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>World-space triangles (positions only) of one material of an imported model. Editor-only (M2).</summary>
    public sealed class TriangleSoup
    {
        /// <summary>Vertex positions in Unity world space (model instanced at the identity).</summary>
        public readonly List<Vector3> Vertices = new List<Vector3>();
        /// <summary>Triangle list into <see cref="Vertices"/>.</summary>
        public readonly List<int> Indices = new List<int>();

        /// <summary>Number of triangles.</summary>
        public int TriangleCount { get { return Indices.Count / 3; } }

        /// <summary>Appends another soup.</summary>
        public void Append(TriangleSoup other)
        {
            if (other == null) return;
            int b = Vertices.Count;
            Vertices.AddRange(other.Vertices);
            for (int i = 0; i < other.Indices.Count; i++) Indices.Add(other.Indices[i] + b);
        }

        /// <summary>Corner <paramref name="k"/> (0…2) of triangle <paramref name="t"/>.</summary>
        public Vector3 Corner(int t, int k) { return Vertices[Indices[t * 3 + k]]; }

        /// <summary>Centroid of triangle <paramref name="t"/>.</summary>
        public Vector3 Centroid(int t) { return (Corner(t, 0) + Corner(t, 1) + Corner(t, 2)) / 3f; }

        /// <summary>Unit normal of triangle <paramref name="t"/> (Unity winding: clockwise = front).</summary>
        public Vector3 Normal(int t)
        {
            Vector3 n = Vector3.Cross(Corner(t, 1) - Corner(t, 0), Corner(t, 2) - Corner(t, 0));
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.zero;
        }
    }

    /// <summary>Reads imported world meshes per material (editor time). Editor-only (M2).</summary>
    public static class SourceMeshes
    {
        /// <summary>Thrown when a mesh's CPU data is not accessible (Read/Write disabled and the editor refuses access).</summary>
        public sealed class UnreadableMeshException : System.Exception
        {
            public UnreadableMeshException(string message) : base(message) { }
        }

        /// <summary>
        /// Splits every mesh of the model (or only the objects named <paramref name="objectName"/>) by material name into
        /// world-space soups. Throws <see cref="UnreadableMeshException"/> when vertex data cannot be read.
        /// </summary>
        public static Dictionary<string, TriangleSoup> ByMaterial(string modelPath, string objectName)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (root == null) throw new System.InvalidOperationException("model not found: " + modelPath);
            var result = new Dictionary<string, TriangleSoup>();
            var verts = new List<Vector3>();
            var tris = new List<int>();
            // A model with a single mesh object is collapsed by the importer: the mesh sits on the root, which carries the
            // file name instead of the object name. That root is the requested object (world_ground / world_collision).
            bool collapsedSingle = root.GetComponent<MeshFilter>() != null;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (objectName != null && mf.gameObject.name != objectName && !(collapsedSingle && mf.transform == root.transform)) continue;
                Mesh mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                Material[] mats = mr != null ? mr.sharedMaterials : new Material[0];
                verts.Clear();
                mesh.GetVertices(verts);
                if (mesh.vertexCount > 0 && verts.Count == 0)
                    throw new UnreadableMeshException(modelPath + ": mesh " + mesh.name + " is not readable in the editor");
                Matrix4x4 toWorld = mf.transform.localToWorldMatrix;
                var map = new int[verts.Count];
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string matName = sub < mats.Length && mats[sub] != null ? WorldImportSettings.CleanName(mats[sub].name) : "submesh" + sub;
                    TriangleSoup soup;
                    if (!result.TryGetValue(matName, out soup)) { soup = new TriangleSoup(); result[matName] = soup; }
                    tris.Clear();
                    mesh.GetTriangles(tris, sub);
                    for (int i = 0; i < map.Length; i++) map[i] = -1;
                    for (int i = 0; i < tris.Count; i++)
                    {
                        int v = tris[i];
                        if (map[v] < 0)
                        {
                            map[v] = soup.Vertices.Count;
                            soup.Vertices.Add(toWorld.MultiplyPoint3x4(verts[v]));
                        }
                        soup.Indices.Add(map[v]);
                    }
                }
            }
            return result;
        }

        /// <summary>Joins the soups of the listed materials (missing names are skipped).</summary>
        public static TriangleSoup Merge(Dictionary<string, TriangleSoup> byMaterial, IEnumerable<string> names)
        {
            var merged = new TriangleSoup();
            foreach (string n in names)
            {
                TriangleSoup s;
                if (byMaterial.TryGetValue(n, out s)) merged.Append(s);
            }
            return merged;
        }

        /// <summary>Joins every soup whose material is not in <paramref name="exclude"/>.</summary>
        public static TriangleSoup MergeExcept(Dictionary<string, TriangleSoup> byMaterial, ICollection<string> exclude)
        {
            var merged = new TriangleSoup();
            foreach (KeyValuePair<string, TriangleSoup> kv in byMaterial)
            {
                if (!exclude.Contains(kv.Key)) merged.Append(kv.Value);
            }
            return merged;
        }

        /// <summary>
        /// Writes a soup into a mesh asset at <paramref name="path"/> (load-or-create keeps the GUID). The mesh stays
        /// readable because MeshColliders cook it. Returns null for an empty soup.
        /// </summary>
        public static Mesh SaveMesh(TriangleSoup soup, string path, string name)
        {
            if (soup == null || soup.TriangleCount == 0) return null;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = soup.Vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(soup.Vertices);
            mesh.SetTriangles(soup.Indices, 0, true);
            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }

    /// <summary>
    /// Uniform grid over the horizontal plane for "height of the top surface at (x, z)" queries against soups of upward-facing
    /// triangles (crossing strips, door POIs). Editor-only (M2).
    /// </summary>
    public sealed class TriangleGrid
    {
        private readonly float cell;
        private readonly List<Vector3> a = new List<Vector3>(), b = new List<Vector3>(), c = new List<Vector3>();
        private readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();

        /// <summary>Builds the grid from the upward-facing triangles (normal.y ≥ 0.3) of the soups.</summary>
        public TriangleGrid(IEnumerable<TriangleSoup> soups, float cellSize = 4f)
        {
            cell = cellSize;
            foreach (TriangleSoup s in soups)
            {
                if (s == null) continue;
                for (int t = 0; t < s.TriangleCount; t++)
                {
                    Vector3 n = s.Normal(t);
                    if (Mathf.Abs(n.y) < 0.3f) continue;
                    int id = a.Count;
                    Vector3 p0 = s.Corner(t, 0), p1 = s.Corner(t, 1), p2 = s.Corner(t, 2);
                    a.Add(p0); b.Add(p1); c.Add(p2);
                    int x0 = Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x)) / cell);
                    int x1 = Mathf.FloorToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x)) / cell);
                    int z0 = Mathf.FloorToInt(Mathf.Min(p0.z, Mathf.Min(p1.z, p2.z)) / cell);
                    int z1 = Mathf.FloorToInt(Mathf.Max(p0.z, Mathf.Max(p1.z, p2.z)) / cell);
                    for (int ix = x0; ix <= x1; ix++)
                    {
                        for (int iz = z0; iz <= z1; iz++)
                        {
                            long key = Key(ix, iz);
                            List<int> list;
                            if (!cells.TryGetValue(key, out list)) { list = new List<int>(); cells[key] = list; }
                            list.Add(id);
                        }
                    }
                }
            }
        }

        private static long Key(int ix, int iz) { return ((long)ix << 32) ^ (uint)iz; }

        /// <summary>Highest surface y at (x, z) not above <paramref name="maxY"/>; false when no triangle covers the point.</summary>
        public bool TopAt(float x, float z, float maxY, out float y)
        {
            y = float.NegativeInfinity;
            List<int> list;
            if (!cells.TryGetValue(Key(Mathf.FloorToInt(x / cell), Mathf.FloorToInt(z / cell)), out list)) return false;
            bool found = false;
            for (int i = 0; i < list.Count; i++)
            {
                int id = list[i];
                float h;
                if (HeightIn(a[id], b[id], c[id], x, z, out h) && h <= maxY && h > y) { y = h; found = true; }
            }
            return found;
        }

        private static bool HeightIn(Vector3 p0, Vector3 p1, Vector3 p2, float x, float z, out float h)
        {
            h = 0f;
            float d = (p1.z - p2.z) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.z - p2.z);
            if (Mathf.Abs(d) < 1e-9f) return false;
            float w0 = ((p1.z - p2.z) * (x - p2.x) + (p2.x - p1.x) * (z - p2.z)) / d;
            float w1 = ((p2.z - p0.z) * (x - p2.x) + (p0.x - p2.x) * (z - p2.z)) / d;
            float w2 = 1f - w0 - w1;
            const float eps = -1e-4f;
            if (w0 < eps || w1 < eps || w2 < eps) return false;
            h = w0 * p0.y + w1 * p1.y + w2 * p2.y;
            return true;
        }
    }

    /// <summary>Paths of the generated collider meshes.</summary>
    public static class ColliderPaths
    {
        /// <summary>Folder of the generated collider meshes.</summary>
        public const string Dir = GeneratedPaths.WorldDir + "/Colliders";
    }
}
