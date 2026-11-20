using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>
    /// The Blender→Unity mapping (spec 4): derived from where the empties MARK_ORIGIN, MARK_X100, MARK_Y100 and MARK_Z100 of
    /// world_markers.fbx land after import (never assumed). Points convert with <see cref="Point"/>, directions with
    /// <see cref="Direction"/>. Every world model is imported with the same settings and instanced at the identity, so
    /// the same mapping applies to their vertices. Editor-only (M2).
    /// </summary>
    public sealed class CoordinateMapping
    {
        /// <summary>Blender (x east, y north, z up) → Unity world.</summary>
        public Matrix4x4 Matrix { get; private set; }
        /// <summary>Unity vector of Blender +X (east), unit length.</summary>
        public Vector3 East { get; private set; }
        /// <summary>Unity vector of Blender +Y (north), unit length.</summary>
        public Vector3 North { get; private set; }
        /// <summary>Unity vector of Blender +Z (up), unit length.</summary>
        public Vector3 Up { get; private set; }
        /// <summary>Unity metres per Blender metre (1 when the importer scale is right).</summary>
        public float Scale { get; private set; }

        /// <summary>Converts a Blender point.</summary>
        public Vector3 Point(float x, float y, float z) { return Matrix.MultiplyPoint3x4(new Vector3(x, y, z)); }

        /// <summary>Converts a Blender direction and normalises it (zero stays zero).</summary>
        public Vector3 Direction(float x, float y, float z)
        {
            Vector3 v = Matrix.MultiplyVector(new Vector3(x, y, z));
            return v.sqrMagnitude > 1e-10f ? v.normalized : Vector3.zero;
        }

        /// <summary>Converts a horizontal Blender direction (z = 0) and normalises it.</summary>
        public Vector3 Horizontal(float x, float y) { return Direction(x, y, 0f); }

        /// <summary>Converts a Blender height at a Blender ground position into a Unity world y.</summary>
        public float Height(float x, float y, float z) { return Point(x, y, z).y; }

        /// <summary>
        /// Reads the markers from the imported world_markers.fbx. Throws when they are missing, and when the result is not a
        /// y-up mapping (the world must be y-up for NavMesh and physics).
        /// </summary>
        public static CoordinateMapping FromMarkers(string markersPath)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(markersPath);
            if (root == null) throw new System.InvalidOperationException("markers model not found at " + markersPath);
            Transform o = Find(root.transform, "MARK_ORIGIN");
            Transform x = Find(root.transform, "MARK_X100");
            Transform y = Find(root.transform, "MARK_Y100");
            Transform z = Find(root.transform, "MARK_Z100");
            if (o == null || x == null || y == null || z == null)
                throw new System.InvalidOperationException("world_markers.fbx lacks one of MARK_ORIGIN/MARK_X100/MARK_Y100/MARK_Z100");

            // The asset root sits at the origin like the instances in WorldRoot, so the asset's world positions are the
            // positions a scene instance at the identity gets.
            Vector3 po = o.position;
            Vector3 ex = (x.position - po) / 100f;
            Vector3 ey = (y.position - po) / 100f;
            Vector3 ez = (z.position - po) / 100f;
            var m = new Matrix4x4();
            m.SetColumn(0, new Vector4(ex.x, ex.y, ex.z, 0f));
            m.SetColumn(1, new Vector4(ey.x, ey.y, ey.z, 0f));
            m.SetColumn(2, new Vector4(ez.x, ez.y, ez.z, 0f));
            m.SetColumn(3, new Vector4(po.x, po.y, po.z, 1f));
            var map = new CoordinateMapping
            {
                Matrix = m,
                East = ex.normalized,
                North = ey.normalized,
                Up = ez.normalized,
                Scale = (ex.magnitude + ey.magnitude + ez.magnitude) / 3f
            };
            if (Vector3.Dot(map.Up, Vector3.up) < 0.999f)
                throw new System.InvalidOperationException("markers say Blender up maps to " + map.Up + ", not Unity +Y; check the FBX axis settings");
            if (Mathf.Abs(Vector3.Dot(map.East, map.North)) > 0.01f)
                throw new System.InvalidOperationException("marker axes are not orthogonal (east " + map.East + ", north " + map.North + ")");
            return map;
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform f = Find(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>One-line description for the build log.</summary>
        public override string ToString()
        {
            return "east→" + East.ToString("F3") + " north→" + North.ToString("F3") + " up→" + Up.ToString("F3") +
                   " origin→" + ((Vector3)Matrix.GetColumn(3)).ToString("F3") + " scale " + Scale.ToString("F4");
        }

        /// <summary>Path of the markers model.</summary>
        public static string MarkersPath { get { return GeneratedPaths.WorldSourceDir + "/world_markers.fbx"; } }
    }
}
