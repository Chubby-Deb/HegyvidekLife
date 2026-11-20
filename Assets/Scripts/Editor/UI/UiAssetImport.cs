using System;
using System.IO;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.UI
{
    /// <summary>
    /// Import settings of the files M8's <see cref="HL.EditorTools.UIBuilder"/> copies into <c>Assets/Generated/UI</c>:
    /// UI sprites (single, uncompressed, no mipmaps, bilinear, clamped, full-rect, 9-slice borders by file name) and audio
    /// (UI clips decompressed on load; the ambience loop Vorbis, compressed in memory, mono). Applied before the first
    /// import by <see cref="UiAssetPostprocessor"/> and re-checked by the builder. The originals in
    /// <c>Assets/ThirdParty</c> are never touched.
    /// </summary>
    public static class UiAssetImport
    {
        /// <summary>Folder of the copied UI sprites.</summary>
        public const string SpritesDir = GeneratedPaths.UIDir + "/Sprites";
        /// <summary>Folder of the copied sounds.</summary>
        public const string AudioDir = GeneratedPaths.UIDir + "/Audio";
        /// <summary>File name (without folder) of the copied ambience loop.</summary>
        public const string AmbienceFile = "ambience_park_birds_loop.wav";

        /// <summary>True for a sprite this module imports.</summary>
        public static bool OwnsSprite(string path)
        {
            return path != null && path.StartsWith(SpritesDir + "/", StringComparison.Ordinal)
                && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True for a sound this module imports.</summary>
        public static bool OwnsAudio(string path)
        {
            return path != null && path.StartsWith(AudioDir + "/", StringComparison.Ordinal);
        }

        /// <summary>9-slice border (left, bottom, right, top) in source pixels for a copied UI pack sprite.</summary>
        public static Vector4 BorderFor(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.Contains("button_square") || name.Contains("button_rectangle") || name.Contains("input_"))
                return name.Contains("depth") ? new Vector4(12f, 16f, 12f, 12f) : new Vector4(12f, 12f, 12f, 12f);
            if (name.Contains("slide_horizontal")) return new Vector4(8f, 0f, 8f, 0f);
            return Vector4.zero;
        }

        /// <summary>Brings a sprite importer to the wanted settings; returns true when something changed.</summary>
        public static bool ConfigureSprite(TextureImporter importer, string path)
        {
            if (importer == null) return false;
            bool changed = false;
            Vector4 border = BorderFor(path);
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f)) { importer.spritePixelsPerUnit = 100f; changed = true; }
            if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
            if (importer.isReadable) { importer.isReadable = false; changed = true; }
            if (importer.maxTextureSize != 256) { importer.maxTextureSize = 256; changed = true; }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool settingsChanged = false;
            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; settingsChanged = true; }
            if (settings.spriteGenerateFallbackPhysicsShape) { settings.spriteGenerateFallbackPhysicsShape = false; settingsChanged = true; }
            if (settings.spriteAlignment != (int)SpriteAlignment.Center) { settings.spriteAlignment = (int)SpriteAlignment.Center; settingsChanged = true; }
            if (settingsChanged)
            {
                importer.SetTextureSettings(settings);
                changed = true;
            }
            return changed;
        }

        /// <summary>Brings an audio importer to the wanted settings; returns true when something changed.</summary>
        public static bool ConfigureAudio(AudioImporter importer, string path)
        {
            if (importer == null) return false;
            bool ambience = Path.GetFileName(path) == AmbienceFile;
            bool changed = false;
            if (importer.forceToMono != ambience) { importer.forceToMono = ambience; changed = true; }
            if (importer.loadInBackground != ambience) { importer.loadInBackground = ambience; changed = true; }
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            AudioClipLoadType load = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            float quality = ambience ? 0.5f : 0.7f;
            if (s.loadType != load || s.compressionFormat != AudioCompressionFormat.Vorbis || !Mathf.Approximately(s.quality, quality) || !s.preloadAudioData)
            {
                s.loadType = load;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = quality;
                s.preloadAudioData = true;
                importer.defaultSampleSettings = s;
                changed = true;
            }
            return changed;
        }
    }

    /// <summary>Applies <see cref="UiAssetImport"/> settings to M8's copied sprites and sounds before Unity imports them.</summary>
    public sealed class UiAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (UiAssetImport.OwnsSprite(assetPath)) UiAssetImport.ConfigureSprite(assetImporter as TextureImporter, assetPath);
        }

        private void OnPreprocessAudio()
        {
            if (UiAssetImport.OwnsAudio(assetPath)) UiAssetImport.ConfigureAudio(assetImporter as AudioImporter, assetPath);
        }
    }
}
