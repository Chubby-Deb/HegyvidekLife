using System.Collections.Generic;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>Collision soups derived from the world models (all in Unity world space). Editor-only (M2).</summary>
    public sealed class WorldSoups
    {
        /// <summary>Upward faces of pavements, kerbs, plaza paving and steps: NavMesh walkable sources (layer Walkable).</summary>
        public TriangleSoup Walkable = new TriangleSoup();
        /// <summary>Terrain, carriageway, tram slab, side-road asphalt: click/camera ground, not walkable (layer Ground).</summary>
        public TriangleSoup Ground = new TriangleSoup();
        /// <summary>Building prisms except the selected house (layer Buildings).</summary>
        public TriangleSoup Buildings = new TriangleSoup();
        /// <summary>The prism of the selected house (layer Shade; also the home-shell click collider).</summary>
        public TriangleSoup SelectedPrism = new TriangleSoup();
        /// <summary>Wooden parts of the street props (café chairs) for the converter.</summary>
        public TriangleSoup PropsWood = new TriangleSoup();
        /// <summary>Lamp lenses of the street props for the converter.</summary>
        public TriangleSoup PropsLens = new TriangleSoup();
        /// <summary>Height queries against <see cref="Walkable"/>.</summary>
        public TriangleGrid WalkGrid;
    }

    /// <summary>
    /// Reads the world models by material and sorts their triangles into collider soups (spec 4, ARCHITECTURE section 2):
    /// pavements → Walkable, everything else under foot → Ground, col_buildings → Buildings / the selected prism → Shade.
    /// Meshes stay non-readable on disk; when the editor refuses CPU access the model is made readable for the extraction
    /// only and restored afterwards. Editor-only (M2).
    /// </summary>
    public static class WorldColliders
    {
        private const string StreetFile = "world_street.fbx";
        private const string GroundFile = "world_ground.fbx";
        private const string CollisionFile = "world_collision.fbx";

        /// <summary>Materials of the main street object whose upward faces are pavement.</summary>
        public static readonly string[] StreetWalkable = { "paving", "kerb", "curb", "tactile" };
        /// <summary>Materials of the side-road object whose upward faces are pavement or steps.</summary>
        public static readonly string[] RoadsWalkable = { "paving", "kerb", "curb", "steps", "tactile" };
        /// <summary>Materials of the ground object that are plaza paving (walkable).</summary>
        public static readonly string[] GroundWalkable = { "paving" };
        /// <summary>Street/road materials that are ground but not walkable (carriageway, tram bed, markings, cycle lane).</summary>
        public static readonly string[] StreetGround = { "asphalt", "gravel", "bed", "joint", "slab", "paint_white", "paint_yellow", "bike_red", "bike_symbol" };

        /// <summary>Minimum y of a unit face normal for a walkable top surface.</summary>
        public const float WalkableNormalY = 0.6f;
        /// <summary>Minimum y of a unit face normal for a ground surface taken from the street models.</summary>
        public const float GroundNormalY = 0.3f;

        /// <summary>Extracts the surface soups (walkable, ground, props) and the raw building soup.</summary>
        public static WorldSoups Extract(List<string> warnings)
        {
            var result = new WorldSoups();
            Dictionary<string, Dictionary<string, TriangleSoup>> street = ReadObjects(StreetFile, "street", "roads", "props");
            Dictionary<string, Dictionary<string, TriangleSoup>> ground = ReadObjects(GroundFile, "ground");
            Dictionary<string, Dictionary<string, TriangleSoup>> collision = ReadObjects(CollisionFile, "col_buildings");

            Dictionary<string, TriangleSoup> mainStreet = Get(street, "street", warnings, StreetFile);
            Dictionary<string, TriangleSoup> roads = Get(street, "roads", warnings, StreetFile);
            Dictionary<string, TriangleSoup> props = Get(street, "props", warnings, StreetFile);
            Dictionary<string, TriangleSoup> groundObj = Get(ground, "ground", warnings, GroundFile);
            Dictionary<string, TriangleSoup> col = Get(collision, "col_buildings", warnings, CollisionFile);

            result.Walkable.Append(Filter(SourceMeshes.Merge(mainStreet, StreetWalkable), WalkableNormalY));
            result.Walkable.Append(Filter(SourceMeshes.Merge(roads, RoadsWalkable), WalkableNormalY));
            result.Walkable.Append(Filter(SourceMeshes.Merge(groundObj, GroundWalkable), WalkableNormalY));

            result.Ground.Append(SourceMeshes.MergeExcept(groundObj, GroundWalkable));
            result.Ground.Append(Filter(SourceMeshes.Merge(mainStreet, StreetGround), GroundNormalY));
            result.Ground.Append(Filter(SourceMeshes.Merge(roads, StreetGround), GroundNormalY));

            result.Buildings = SourceMeshes.MergeExcept(col, new string[0]);

            TriangleSoup soup;
            if (props.TryGetValue("wood", out soup)) result.PropsWood = soup;
            else warnings.Add("props have no 'wood' material: café seats fall back to two seats per table");
            if (props.TryGetValue(WorldMaterials.LensName, out soup)) result.PropsLens = soup;
            else warnings.Add("props have no 'lens' material: lamp heads fall back to the pole tops");

            if (result.Walkable.TriangleCount == 0) warnings.Add("no walkable pavement triangles were found: the NavMesh will be empty");
            result.WalkGrid = new TriangleGrid(new[] { result.Walkable });
            return result;
        }

        private static Dictionary<string, TriangleSoup> Get(Dictionary<string, Dictionary<string, TriangleSoup>> objects, string name, List<string> warnings, string file)
        {
            Dictionary<string, TriangleSoup> found;
            if (objects.TryGetValue(name, out found) && found.Count > 0) return found;
            warnings.Add(file + " has no object '" + name + "' (or it is empty)");
            return new Dictionary<string, TriangleSoup>();
        }

        /// <summary>
        /// Reads the named objects of a world model, split by material. When the editor refuses CPU access to the
        /// meshes, the importer is switched to readable for this read and restored afterwards.
        /// </summary>
        public static Dictionary<string, Dictionary<string, TriangleSoup>> ReadObjects(string file, params string[] objects)
        {
            string path = WorldImportSettings.PathOf(file);
            try
            {
                return ReadAll(path, objects);
            }
            catch (SourceMeshes.UnreadableMeshException)
            {
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) throw;
                HLLog.Info("WorldBuilder: " + file + " is temporarily made readable to extract collision surfaces");
                bool wasReadable = imp.isReadable;
                imp.isReadable = true;
                imp.SaveAndReimport();
                try
                {
                    return ReadAll(path, objects);
                }
                finally
                {
                    imp.isReadable = wasReadable;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Dictionary<string, Dictionary<string, TriangleSoup>> ReadAll(string path, string[] objects)
        {
            var result = new Dictionary<string, Dictionary<string, TriangleSoup>>();
            foreach (string name in objects) result[name] = SourceMeshes.ByMaterial(path, name);
            return result;
        }

        /// <summary>A new soup with the triangles of <paramref name="source"/> whose unit normal has y ≥ <paramref name="minNormalY"/>.</summary>
        public static TriangleSoup Filter(TriangleSoup source, float minNormalY)
        {
            var result = new TriangleSoup();
            if (source == null) return result;
            var map = new Dictionary<int, int>();
            for (int t = 0; t < source.TriangleCount; t++)
            {
                if (source.Normal(t).y < minNormalY) continue;
                for (int k = 0; k < 3; k++)
                {
                    int v = source.Indices[t * 3 + k];
                    int mapped;
                    if (!map.TryGetValue(v, out mapped))
                    {
                        mapped = result.Vertices.Count;
                        result.Vertices.Add(source.Vertices[v]);
                        map[v] = mapped;
                    }
                    result.Indices.Add(mapped);
                }
            }
            return result;
        }

        /// <summary>
        /// Moves the triangles of the selected house's prism (centroid inside its footprint or within 0.25 m of its
        /// outline) from <see cref="WorldSoups.Buildings"/> into <see cref="WorldSoups.SelectedPrism"/>.
        /// Returns the number of triangles moved.
        /// </summary>
        public static int SplitSelected(WorldSoups soups, Vector3[] footprint)
        {
            if (footprint == null || footprint.Length < 3) return 0;
            TriangleSoup all = soups.Buildings;
            var keep = new TriangleSoup();
            var selected = new TriangleSoup();
            var keepMap = new Dictionary<int, int>();
            var selMap = new Dictionary<int, int>();
            int moved = 0;
            for (int t = 0; t < all.TriangleCount; t++)
            {
                Vector3 c = all.Centroid(t);
                bool inside = Inside(footprint, c.x, c.z) || DistanceToOutline(footprint, c.x, c.z) < 0.25f;
                TriangleSoup into = inside ? selected : keep;
                Dictionary<int, int> map = inside ? selMap : keepMap;
                if (inside) moved++;
                for (int k = 0; k < 3; k++)
                {
                    int v = all.Indices[t * 3 + k];
                    int mapped;
                    if (!map.TryGetValue(v, out mapped))
                    {
                        mapped = into.Vertices.Count;
                        into.Vertices.Add(all.Vertices[v]);
                        map[v] = mapped;
                    }
                    into.Indices.Add(mapped);
                }
            }
            soups.Buildings = keep;
            soups.SelectedPrism = selected;
            return moved;
        }

        /// <summary>Even-odd point-in-polygon test on the horizontal plane (x, z).</summary>
        public static bool Inside(Vector3[] polygon, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector3 a = polygon[i], b = polygon[j];
                if ((a.z > z) != (b.z > z) && x < (b.x - a.x) * (z - a.z) / (b.z - a.z) + a.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>Horizontal distance from (x, z) to the polygon outline.</summary>
        public static float DistanceToOutline(Vector3[] polygon, float x, float z)
        {
            float best = float.MaxValue;
            var p = new Vector2(x, z);
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = new Vector2(polygon[j].x, polygon[j].z);
                var b = new Vector2(polygon[i].x, polygon[i].z);
                Vector2 ab = b - a;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
                float d = (a + ab * t - p).magnitude;
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>Writes the collider meshes under <see cref="ColliderPaths.Dir"/>; missing soups give null meshes.</summary>
        public static Dictionary<string, Mesh> SaveMeshes(WorldSoups soups)
        {
            WorldFolders.Ensure(ColliderPaths.Dir);
            var result = new Dictionary<string, Mesh>
            {
                { "Walkable", SourceMeshes.SaveMesh(soups.Walkable, ColliderPaths.Dir + "/Walkable.asset", "col_walkable") },
                { "Ground", SourceMeshes.SaveMesh(soups.Ground, ColliderPaths.Dir + "/Ground.asset", "col_ground") },
                { "Buildings", SourceMeshes.SaveMesh(soups.Buildings, ColliderPaths.Dir + "/Buildings.asset", "col_buildings") },
                { "SelectedHouse", SourceMeshes.SaveMesh(soups.SelectedPrism, ColliderPaths.Dir + "/SelectedHouse.asset", "col_selected_house") }
            };
            return result;
        }
    }
}
