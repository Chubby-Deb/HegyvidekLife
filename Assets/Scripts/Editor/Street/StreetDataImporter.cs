using System.IO;
using HL.Contracts;
using HL.Game.Street;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.Street
{
    /// <summary>EDU-3: copies team/mechanics-street/street_interactions.json into Resources so the player can read it.</summary>
    public static class StreetDataImporter
    {
        /// <summary>Source file (owned by HL · Mechanics).</summary>
        public const string SourcePath = "team/mechanics-street/street_interactions.json";
        /// <summary>Imported copy.</summary>
        public const string TargetPath = "Assets/Resources/" + StreetData.ResourcePath + ".json";

        [MenuItem("Hegyvidek/Import Street Interactions (EDU-3)", false, 41)]
        public static void ImportMenu() { Import(); }

        /// <summary>Copies and checks the file; a missing source is a warning only (the street stays without EDU-3).</summary>
        public static bool Import()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            string src = Path.Combine(root, SourcePath);
            if (!File.Exists(src)) { HLLog.Warn("EDU-3: " + SourcePath + " missing; street interactions off"); return true; }
            string json = File.ReadAllText(src);
            StreetData data = StreetData.Parse(json);
            if (data == null || data.interactions == null || data.interactions.Length == 0) { HLLog.Error("EDU-3: " + SourcePath + " has no interactions"); return false; }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, TargetPath)));
            File.WriteAllText(Path.Combine(root, TargetPath), json);
            AssetDatabase.ImportAsset(TargetPath);
            HLLog.Info("EDU-3: street interactions imported (" + data.interactions.Length + " interactions, version " + data.version + ")");
            return true;
        }
    }
}
