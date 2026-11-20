using System;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>
    /// Importer settings for the Blender world export in Assets/World (spec 4 and 6): 32-bit indices, no mesh compression,
    /// imported normals and MikkTSpace tangents (normal maps), no animation/cameras/lights, Read/Write only for the
    /// collision model; textures max 2048 with mipmaps, NormalGL maps as normal maps, PNG alpha for the cut-out cards.
    /// Only writes and reimports when a value differs, so repeated builds are cheap. Editor-only (M2).
    /// </summary>
    public static class WorldImportSettings
    {
        /// <summary>Every world model file name in Assets/World.</summary>
        public static readonly string[] ModelFiles =
        {
            "world_street.fbx", "world_ground.fbx", "world_buildings.fbx", "world_house_selected.fbx", "world_trees.fbx",
            "world_backdrop.fbx", "world_collision.fbx", "world_markers.fbx"
        };

        /// <summary>Full asset path of a world source file.</summary>
        public static string PathOf(string file) { return GeneratedPaths.WorldSourceDir + "/" + file; }

        private static void Apply<T>(T current, T wanted, Action<T> set, ref bool changed)
        {
            if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
            set(wanted);
            changed = true;
        }

        /// <summary>
        /// Applies the model settings to every world FBX with <paramref name="globalScale"/>; returns how many were reimported.
        /// </summary>
        public static int ConfigureModels(float globalScale)
        {
            int reimported = 0;
            foreach (string file in ModelFiles)
            {
                string path = PathOf(file);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) { HLLog.Error("WorldImportSettings: missing model " + path); continue; }
                bool collision = file == "world_collision.fbx";
                bool markers = file == "world_markers.fbx";
                bool changed = false;
                Apply(imp.globalScale, globalScale, v => imp.globalScale = v, ref changed);
                Apply(imp.useFileScale, true, v => imp.useFileScale = v, ref changed);
                Apply(imp.bakeAxisConversion, false, v => imp.bakeAxisConversion = v, ref changed);
                Apply(imp.isReadable, collision, v => imp.isReadable = v, ref changed);
                Apply(imp.meshCompression, ModelImporterMeshCompression.Off, v => imp.meshCompression = v, ref changed);
                Apply(imp.indexFormat, ModelImporterIndexFormat.UInt32, v => imp.indexFormat = v, ref changed);
                Apply(imp.importNormals, ModelImporterNormals.Import, v => imp.importNormals = v, ref changed);
                Apply(imp.importTangents, collision || markers ? ModelImporterTangents.None : ModelImporterTangents.CalculateMikk, v => imp.importTangents = v, ref changed);
                Apply(imp.importBlendShapes, false, v => imp.importBlendShapes = v, ref changed);
                Apply(imp.importVisibility, false, v => imp.importVisibility = v, ref changed);
                Apply(imp.importCameras, false, v => imp.importCameras = v, ref changed);
                Apply(imp.importLights, false, v => imp.importLights = v, ref changed);
                Apply(imp.importAnimation, false, v => imp.importAnimation = v, ref changed);
                Apply(imp.animationType, ModelImporterAnimationType.None, v => imp.animationType = v, ref changed);
                Apply(imp.addCollider, false, v => imp.addCollider = v, ref changed);
                Apply(imp.generateSecondaryUV, false, v => imp.generateSecondaryUV = v, ref changed);
                Apply(imp.weldVertices, true, v => imp.weldVertices = v, ref changed);
                Apply(imp.meshOptimizationFlags, MeshOptimizationFlags.Everything, v => imp.meshOptimizationFlags = v, ref changed);
                Apply(imp.materialImportMode, ModelImporterMaterialImportMode.ImportViaMaterialDescription, v => imp.materialImportMode = v, ref changed);
                Apply(imp.materialLocation, ModelImporterMaterialLocation.InPrefab, v => imp.materialLocation = v, ref changed);
                if (changed)
                {
                    imp.SaveAndReimport();
                    reimported++;
                }
            }
            return reimported;
        }

        /// <summary>Remaps every FBX material slot whose name is a key of <paramref name="materials"/>; returns reimport count.</summary>
        public static int RemapMaterials(Dictionary<string, Material> materials)
        {
            int reimported = 0;
            foreach (string file in ModelFiles)
            {
                if (file == "world_collision.fbx" || file == "world_markers.fbx") continue;
                string path = PathOf(file);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                var names = new HashSet<string>();
                CollectMaterialNames(path, names);
                Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> existing = imp.GetExternalObjectMap();
                bool changed = false;
                foreach (string name in names)
                {
                    Material mat;
                    if (!materials.TryGetValue(name, out mat))
                    {
                        HLLog.Warn("WorldImportSettings: " + file + " uses material '" + name + "' that materials.json does not define");
                        continue;
                    }
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                    UnityEngine.Object current;
                    if (existing.TryGetValue(id, out current) && current == mat) continue;
                    imp.AddRemap(id, mat);
                    changed = true;
                }
                if (changed)
                {
                    imp.SaveAndReimport();
                    reimported++;
                }
            }
            return reimported;
        }

        /// <summary>Names of the materials on the renderers of an imported model (embedded or remapped, same names).</summary>
        public static void CollectMaterialNames(string modelPath, HashSet<string> into)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (root == null) return;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null) into.Add(CleanName(m.name));
                }
            }
        }

        /// <summary>Material name without Unity's instance suffixes.</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int k = name.IndexOf(" (Instance)", StringComparison.Ordinal);
            return (k >= 0 ? name.Substring(0, k) : name).Trim();
        }

        /// <summary>Configures one texture; returns true when it was reimported.</summary>
        public static bool ConfigureTexture(string assetPath, bool normalMap, bool linearData)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) { HLLog.Warn("WorldImportSettings: texture not found " + assetPath); return false; }
            bool png = assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
            bool changed = false;
            Apply(imp.textureType, normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default, v => imp.textureType = v, ref changed);
            Apply(imp.sRGBTexture, !normalMap && !linearData, v => imp.sRGBTexture = v, ref changed);
            Apply(imp.mipmapEnabled, true, v => imp.mipmapEnabled = v, ref changed);
            Apply(imp.maxTextureSize, 2048, v => imp.maxTextureSize = v, ref changed);
            Apply(imp.isReadable, false, v => imp.isReadable = v, ref changed);
            Apply(imp.wrapMode, TextureWrapMode.Repeat, v => imp.wrapMode = v, ref changed);
            Apply(imp.anisoLevel, 4, v => imp.anisoLevel = v, ref changed);
            Apply(imp.textureCompression, TextureImporterCompression.Compressed, v => imp.textureCompression = v, ref changed);
            if (!normalMap)
            {
                Apply(imp.alphaSource, png ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None, v => imp.alphaSource = v, ref changed);
                Apply(imp.alphaIsTransparency, png, v => imp.alphaIsTransparency = v, ref changed);
                Apply(imp.mipMapsPreserveCoverage, png, v => imp.mipMapsPreserveCoverage = v, ref changed);
                if (png) Apply(imp.alphaTestReferenceValue, 0.5f, v => imp.alphaTestReferenceValue = v, ref changed);
            }
            if (changed) imp.SaveAndReimport();
            return changed;
        }

        /// <summary>True when the file exists under Assets/World/Textures.</summary>
        public static bool TextureExists(string file)
        {
            return !string.IsNullOrEmpty(file) && File.Exists(TexturePath(file));
        }

        /// <summary>Asset path of a world texture.</summary>
        public static string TexturePath(string file) { return GeneratedPaths.WorldSourceDir + "/Textures/" + file; }
    }
}
