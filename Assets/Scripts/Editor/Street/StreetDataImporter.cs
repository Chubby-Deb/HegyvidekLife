using System.IO;
using HL.Contracts;
using HL.Game.Street;
using UnityEditor;
using UnityEngine;

namespace HL.EditorTools.Street
{
    /// <summary>EDU-3 and EDU-2: copies the street interactions and the neighbour situations into Resources so the player can read them.</summary>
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
            return ImportNeighbours(root);
        }

        /// <summary>EDU-2 source file (owned by HL · Mechanics).</summary>
        public const string NeighbourSourcePath = "team/mechanics-npc/neighbour_situations.json";
        /// <summary>EDU-2 imported copy.</summary>
        public const string NeighbourTargetPath = "Assets/Resources/" + HL.Game.Neighbours.NeighbourData.ResourcePath + ".json";

        /// <summary>EDU-2: copies the neighbour situations; a missing source is a warning only (neighbours behave as before).</summary>
        public static bool ImportNeighbours(string root)
        {
            string src = Path.Combine(root, NeighbourSourcePath);
            if (!File.Exists(src)) { HLLog.Warn("EDU-2: " + NeighbourSourcePath + " missing; neighbours have no situations"); return true; }
            string json = File.ReadAllText(src);
            HL.Game.Neighbours.NeighbourData data = HL.Game.Neighbours.NeighbourData.Parse(json);
            if (data == null || data.situations == null || data.situations.Length == 0) { HLLog.Error("EDU-2: " + NeighbourSourcePath + " has no situations"); return false; }
            File.WriteAllText(Path.Combine(root, NeighbourTargetPath), json);
            AssetDatabase.ImportAsset(NeighbourTargetPath);
            HLLog.Info("EDU-2: neighbour situations imported (" + data.situations.Length + ")");
            return ImportEpisodes(root);
        }

        /// <summary>Episode file (owned by HL · Mechanics): climate values per episode for the EDU-2 hover readout.</summary>
        public const string EpisodesSourcePath = "team/mechanics-episodes/episodes.json";
        /// <summary>Episode file imported copy.</summary>
        public const string EpisodesTargetPath = "Assets/Resources/" + HL.Game.Neighbours.EpisodeClimate.ResourcePath + ".json";

        /// <summary>Copies episodes.json; a missing source is a warning only (no tropical-night readout).</summary>
        public static bool ImportEpisodes(string root)
        {
            string src = Path.Combine(root, EpisodesSourcePath);
            if (!File.Exists(src)) { HLLog.Warn("EDU-2: " + EpisodesSourcePath + " missing; no tropical-night readout"); return true; }
            string json = File.ReadAllText(src);
            HL.Game.Neighbours.EpisodeClimate c = HL.Game.Neighbours.EpisodeClimate.Parse(json);
            if (c.Count == 0) HLLog.Warn("EDU-2: " + EpisodesSourcePath + " has no tropicalNights values");
            File.WriteAllText(Path.Combine(root, EpisodesTargetPath), json);
            AssetDatabase.ImportAsset(EpisodesTargetPath);
            HLLog.Info("EDU-2: episodes imported (tropical nights " + c.TropicalNights(0) + ".." + c.TropicalNights(c.Count - 1) + ", path " + c.Path + ", " + c.Count + " episodes)");
            return true;
        }
    }
}
