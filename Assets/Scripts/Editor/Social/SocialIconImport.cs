using System;
using HL.Contracts;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.Social
{
    /// <summary>
    /// Import settings for every picture under <see cref="IconsFolder"/> (the copies of the CC0 emote/icon packs that the
    /// <see cref="HL.EditorTools.SocialBuilder"/> makes): single uncompressed sprites, no mipmaps, bilinear, clamped,
    /// full-rect meshes, alpha is transparency. The two speech-balloon frames get their own pixels-per-unit and 9-slice
    /// borders. Applied on first import by <see cref="SocialIconPostprocessor"/> and re-checked by the builder.
    /// </summary>
    public static class SocialIconImport
    {
        /// <summary>Folder that holds the copied icon pictures.</summary>
        public const string IconsFolder = GeneratedPaths.SocialDir + "/Icons";

        /// <summary>Folder for the speech-balloon frames cut from the empty Kenney balloon.</summary>
        public const string FramesFolder = IconsFolder + "/Frames";

        /// <summary>9-sliced speech balloon body (top 32×32 of the empty balloon).</summary>
        public const string SpeechBodyPath = FramesFolder + "/speech_body.png";

        /// <summary>Speech balloon tail (bottom 12×8 of the empty balloon).</summary>
        public const string SpeechTailPath = FramesFolder + "/speech_tail.png";

        /// <summary>Pixels per unit of ordinary icons (uGUI sizes them by RectTransform, so this only matters for borders).</summary>
        public const float IconPixelsPerUnit = 100f;

        /// <summary>
        /// Pixels per unit of the frames: with the bubble canvas' reference 100 px/unit one source pixel covers two canvas
        /// units, close to the reaction balloons (32 px shown at 72 units).
        /// </summary>
        public const float FramePixelsPerUnit = 50f;

        /// <summary>9-slice border of the body in source pixels (the balloon is a 32 px circle: 14 px corners, 4 px middle).</summary>
        public const int BodyBorderPixels = 14;

        /// <summary>True when the path is one of the pictures this module imports.</summary>
        public static bool Owns(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.StartsWith(IconsFolder + "/", StringComparison.Ordinal)
                && assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Brings the importer to the wanted settings. Returns true when anything changed (the caller then reimports, unless
        /// it is the postprocessor, which runs before the import anyway).
        /// </summary>
        public static bool Configure(TextureImporter importer, string assetPath)
        {
            if (importer == null) return false;
            bool frame = assetPath == SpeechBodyPath || assetPath == SpeechTailPath;
            float ppu = frame ? FramePixelsPerUnit : IconPixelsPerUnit;
            Vector4 border = assetPath == SpeechBodyPath
                ? new Vector4(BodyBorderPixels, BodyBorderPixels, BodyBorderPixels, BodyBorderPixels)
                : Vector4.zero;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu)) { importer.spritePixelsPerUnit = ppu; changed = true; }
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
    }

    /// <summary>
    /// Applies <see cref="SocialIconImport.Configure"/> to every picture copied into
    /// <see cref="SocialIconImport.IconsFolder"/> before Unity imports it, so the first import already yields sprites.
    /// </summary>
    public sealed class SocialIconPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!SocialIconImport.Owns(assetPath)) return;
            SocialIconImport.Configure(assetImporter as TextureImporter, assetPath);
        }
    }
}
