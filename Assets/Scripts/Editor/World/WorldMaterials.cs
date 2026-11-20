using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;

namespace HL.EditorTools.World
{
    /// <summary>
    /// URP Lit materials generated from Assets/World/materials.json (spec 4) into Assets/Generated/World/Materials/<name>.mat,
    /// plus the procedural sky and the heat-overlay material. Roughness maps are reduced to a constant smoothness
    /// (1 − mean roughness) because URP Lit reads smoothness from an alpha channel, not from a roughness map.
    /// Load-or-create, so GUIDs survive rebuilds. Editor-only (M2).
    /// </summary>
    public static class WorldMaterials
    {
        /// <summary>Folder of the generated world materials.</summary>
        public const string MaterialDir = GeneratedPaths.WorldDir + "/Materials";
        /// <summary>Procedural sky material.</summary>
        public const string SkyPath = MaterialDir + "/HL_Sky.mat";
        /// <summary>Transparent vertex-colour material of the heat overlay.</summary>
        public const string OverlayPath = MaterialDir + "/HL_HeatOverlay.mat";
        /// <summary>Name of the lamp-lens material that glows at night.</summary>
        public const string LensName = "lens";

        private static readonly HashSet<string> DoubleSided = new HashSet<string> { "leaves", "flowers", "bike_symbol" };
        private static readonly Dictionary<string, float> meanRoughnessCache = new Dictionary<string, float>();

        /// <summary>Configures the textures materials.json refers to; returns the number reimported.</summary>
        public static int ConfigureTextures(Dictionary<string, object> json)
        {
            int count = 0;
            var done = new HashSet<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (KeyValuePair<string, object> kv in json)
                {
                    var m = kv.Value as Dictionary<string, object>;
                    if (m == null) continue;
                    string color = m.Str("color", null);
                    string normal = m.Str("normal", null);
                    string rough = m.Str("roughnessMap", null);
                    if (color != null && done.Add(color) && WorldImportSettings.TextureExists(color) && WorldImportSettings.ConfigureTexture(WorldImportSettings.TexturePath(color), false, false)) count++;
                    if (normal != null && done.Add(normal) && WorldImportSettings.TextureExists(normal) && WorldImportSettings.ConfigureTexture(WorldImportSettings.TexturePath(normal), true, true)) count++;
                    if (rough != null && done.Add(rough) && WorldImportSettings.TextureExists(rough) && WorldImportSettings.ConfigureTexture(WorldImportSettings.TexturePath(rough), false, true)) count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return count;
        }

        /// <summary>Creates or updates every material of materials.json; returns name → material.</summary>
        public static Dictionary<string, Material> BuildAll(Dictionary<string, object> json)
        {
            WorldFolders.Ensure(MaterialDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new System.InvalidOperationException("URP Lit shader not found; is URP installed and active?");
            var result = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, object> kv in json)
            {
                var m = kv.Value as Dictionary<string, object>;
                if (m == null) continue;
                Material mat = LoadOrCreate(MaterialDir + "/" + kv.Key + ".mat", lit);
                Fill(mat, kv.Key, m);
                EditorUtility.SetDirty(mat);
                result[kv.Key] = mat;
            }
            return result;
        }

        private static Material LoadOrCreate(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }

        private static void Fill(Material mat, string name, Dictionary<string, object> m)
        {
            mat.name = name;
            Texture2D baseMap = null, normalMap = null;
            Color baseColor = Color.white;
            object colorValue = m.Get("color");
            if (colorValue is string)
            {
                string file = (string)colorValue;
                baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(WorldImportSettings.TexturePath(file));
                if (baseMap == null) HLLog.Warn("WorldMaterials: colour texture missing for '" + name + "': " + file);
            }
            else if (colorValue is List<object>)
            {
                var c = (List<object>)colorValue;
                if (c.Count >= 3) baseColor = new Color(ToF(c[0]), ToF(c[1]), ToF(c[2]), c.Count > 3 ? ToF(c[3]) : 1f);
            }
            string normal = m.Str("normal", null);
            if (normal != null)
            {
                normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(WorldImportSettings.TexturePath(normal));
                if (normalMap == null) HLLog.Warn("WorldMaterials: normal map missing for '" + name + "': " + normal);
            }

            float roughness = m.Num("roughness", -1f);
            string roughMap = m.Str("roughnessMap", null);
            if (roughness < 0f) roughness = roughMap != null ? MeanRoughness(roughMap) : 0.7f;
            float metallic = Mathf.Clamp01(m.Num("metallic", 0f));
            bool alphaClip = m.Bool("alphaClip", false);

            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BumpMap", normalMap);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetFloat("_Metallic", metallic);
            mat.SetTexture("_MetallicGlossMap", null);
            mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - roughness));
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_WorkflowMode", 1f); // metallic
            mat.SetFloat("_Surface", 0f);      // opaque
            mat.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", DoubleSided.Contains(name) || alphaClip ? 0f : 2f);
            mat.SetFloat("_ReceiveShadows", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.enableInstancing = false; // SRP Batcher handles the big static meshes

            bool lens = name == LensName;
            mat.SetColor("_EmissionColor", lens ? new Color(0.001f, 0.001f, 0.001f) : Color.black);
            mat.globalIlluminationFlags = lens ? MaterialGlobalIlluminationFlags.None : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

            BaseShaderGUI.SetMaterialKeywords(mat, LitGUI.SetMaterialKeywords);
            if (lens)
            {
                // Keep the emission variant: StreetLampPool raises the colour at night without changing keywords.
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
        }

        private static float ToF(object o) { return o is double ? (float)(double)o : 0f; }

        /// <summary>Mean of a roughness map (red channel), read from the file so the importer can stay non-readable.</summary>
        public static float MeanRoughness(string file)
        {
            float cached;
            if (meanRoughnessCache.TryGetValue(file, out cached)) return cached;
            float value = 0.7f;
            string path = WorldImportSettings.TexturePath(file);
            if (File.Exists(path))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    if (tex.LoadImage(File.ReadAllBytes(path), false))
                    {
                        Color32[] px = tex.GetPixels32();
                        double sum = 0;
                        int step = px.Length > 262144 ? 4 : 1;
                        int n = 0;
                        for (int i = 0; i < px.Length; i += step) { sum += px[i].r; n++; }
                        if (n > 0) value = (float)(sum / n / 255.0);
                    }
                    else HLLog.Warn("WorldMaterials: could not decode roughness map " + file);
                }
                finally
                {
                    Object.DestroyImmediate(tex);
                }
            }
            else HLLog.Warn("WorldMaterials: roughness map missing " + file);
            meanRoughnessCache[file] = value;
            return value;
        }

        /// <summary>Creates or updates the procedural sky material.</summary>
        public static Material BuildSky()
        {
            WorldFolders.Ensure(MaterialDir);
            Shader shader = Shader.Find("Skybox/Procedural");
            if (shader == null) { HLLog.Error("WorldMaterials: Skybox/Procedural shader not found"); return null; }
            Material sky = LoadOrCreate(SkyPath, shader);
            sky.name = "HL_Sky";
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 1f);
            sky.SetColor("_SkyTint", new Color(0.48f, 0.52f, 0.58f));
            sky.SetColor("_GroundColor", new Color(0.36f, 0.35f, 0.33f));
            sky.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(sky);
            return sky;
        }

        /// <summary>Creates or updates the transparent vertex-coloured overlay material (URP Particles/Unlit).</summary>
        public static Material BuildOverlay()
        {
            WorldFolders.Ensure(MaterialDir);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) { HLLog.Error("WorldMaterials: URP Particles/Unlit shader not found"); return null; }
            Material mat = LoadOrCreate(OverlayPath, shader);
            mat.name = "HL_HeatOverlay";
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", null);
            mat.SetFloat("_Surface", 1f); // transparent
            mat.SetFloat("_Blend", 0f);   // alpha
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_ColorMode", 0f); // multiply by vertex colour
            mat.SetFloat("_SoftParticlesEnabled", 0f);
            mat.SetFloat("_CameraFadingEnabled", 0f);
            mat.SetFloat("_DistortionEnabled", 0f);
            BaseShaderGUI.SetMaterialKeywords(mat, null, ParticleGUI.SetMaterialKeywords);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
