using HL.Contracts;
using TMPro;
using UnityEditor;

namespace HL.EditorTools
{
    /// <summary>
    /// WIN-1: TMP's default font (LiberationSans SDF) is a static atlas without ő ű Ő Ű; those come from its dynamic
    /// fallback, which is emptied on build and refilled at runtime. This step bakes every Hungarian letter into the fallback
    /// and keeps it on build, so the player (Windows or Mac) never needs runtime glyph generation for Hungarian text.
    /// </summary>
    public static class HungarianFontPrep
    {
        /// <summary>Every Hungarian letter, both cases.</summary>
        public const string HungarianLetters = "áéíóöőúüűÁÉÍÓÖŐÚÜŰ";

        /// <summary>Adds the letters; returns false when the default font or its fallback is missing.</summary>
        public static bool Run()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null) { HLLog.Error("HungarianFontPrep: TextMeshPro has no default font asset"); return false; }
            uint[] missing;
            if (font.HasCharacters(HungarianLetters, out missing, false, false)) { HLLog.Info("HungarianFontPrep: default font already has every Hungarian letter"); return true; }
            foreach (TMP_FontAsset fallback in font.fallbackFontAssetTable)
            {
                if (fallback == null || fallback.atlasPopulationMode == AtlasPopulationMode.Static) continue;
                if (fallback.HasCharacters(HungarianLetters, out missing, false, false))
                {
                    HLLog.Info("HungarianFontPrep: '" + fallback.name + "' already has every Hungarian letter");
                    return true;
                }
                string notAdded;
                fallback.TryAddCharacters(HungarianLetters, out notAdded);
                var so = new SerializedObject(fallback);   // no public setter in this TMP version
                SerializedProperty keep = so.FindProperty("m_ClearDynamicDataOnBuild");
                if (keep != null) { keep.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                else HLLog.Warn("HungarianFontPrep: m_ClearDynamicDataOnBuild not found; the glyphs may be cleared on build");
                EditorUtility.SetDirty(fallback);
                foreach (var t in fallback.atlasTextures) if (t != null) EditorUtility.SetDirty(t);
                AssetDatabase.SaveAssets();
                if (!string.IsNullOrEmpty(notAdded)) { HLLog.Error("HungarianFontPrep: '" + fallback.name + "' cannot render: " + notAdded); return false; }
                HLLog.Info("HungarianFontPrep: Hungarian letters baked into '" + fallback.name + "'");
                return true;
            }
            HLLog.Error("HungarianFontPrep: the default font has no dynamic fallback to add ő/ű to");
            return false;
        }
    }
}
