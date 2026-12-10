using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Neighbours
{
    /// <summary>
    /// Expected tropical nights per year for each episode's 30-year window (CLIM-2, card SSP-004), read from
    /// team/mechanics-episodes/episodes.json (imported to Resources). A future episode has one value per climate path; the
    /// path is not chosen yet (CLIM-3 weights open), so the file's default path is used. Fixed for the episode, not a roll.
    /// </summary>
    public sealed class EpisodeClimate
    {
        /// <summary>Resources path of the imported copy.</summary>
        public const string ResourcePath = "HL/episodes";

        private readonly List<int> nights = new List<int>();

        /// <summary>The climate path used for future episodes (episodes.json pathRule.default).</summary>
        public string Path { get; private set; }

        /// <summary>Number of episodes with a value (0 = no data).</summary>
        public int Count { get { return nights.Count; } }

        /// <summary>Tropical nights for an episode index (0 = present); the last episode's value past the end; -1 = no data.</summary>
        public int TropicalNights(int episode)
        {
            if (nights.Count == 0) return -1;
            return nights[Mathf.Clamp(episode, 0, nights.Count - 1)];
        }

        /// <summary>Parses the episodes.json text; an empty result when nothing is found.</summary>
        public static EpisodeClimate Parse(string json)
        {
            var c = new EpisodeClimate { Path = "SSP2-4.5" };
            if (string.IsNullOrEmpty(json)) return c;
            Match def = Regex.Match(json, "\"pathRule\"\\s*:\\s*\\{[^}]*\"default\"\\s*:\\s*\"([^\"]+)\"");
            if (def.Success) c.Path = def.Groups[1].Value;
            string[] blocks = Regex.Split(json, "\"climate\"\\s*:");
            for (int i = 1; i < blocks.Length; i++)
            {
                string b = blocks[i];
                int at = 0;
                if (b.Contains("\"byPath\""))
                {
                    at = b.IndexOf("\"" + c.Path + "\"", System.StringComparison.Ordinal);
                    if (at < 0) continue;
                }
                Match m = Regex.Match(b.Substring(at), "\"tropicalNights\"\\s*:\\s*([0-9]+)");
                int v;
                if (m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) c.nights.Add(v);
            }
            return c;
        }

        /// <summary>Loads the imported copy; empty when missing.</summary>
        public static EpisodeClimate Load()
        {
            TextAsset text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { HLLog.Warn("EDU-2: " + ResourcePath + ".json missing (run BuildAll); no tropical-night readout"); return Parse(null); }
            return Parse(text.text);
        }
    }
}
