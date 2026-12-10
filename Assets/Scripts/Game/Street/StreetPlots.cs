using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// Plots of EDU-3 in street order (Resources/HL/street_plots.json). A game layout until the world data carries plot areas;
    /// neighbours of a plot are the plots next to it in this list.
    /// </summary>
    [Serializable]
    public sealed class StreetPlots
    {
        /// <summary>Resources path of the plot file.</summary>
        public const string ResourcePath = "HL/street_plots";

        /// <summary>One plot.</summary>
        [Serializable]
        public sealed class Plot
        {
            public string id, surface, regime, situation;
            public bool household, fenced, fruit, greenWaste, petBowl;
            public float yardM2, roofM2, naturalSoilM2;
        }

        public string source;
        public Plot[] plots = new Plot[0];

        /// <summary>Index of the household's plot, or -1.</summary>
        public int HouseholdIndex
        {
            get
            {
                for (int i = 0; i < plots.Length; i++) if (plots[i] != null && plots[i].household) return i;
                return -1;
            }
        }

        /// <summary>Index of the plot where the EDU-2 neighbour with this situation lives, or -1.</summary>
        public int PlotOfSituation(string situation)
        {
            if (string.IsNullOrEmpty(situation)) return -1;
            for (int i = 0; i < plots.Length; i++) if (plots[i] != null && plots[i].situation == situation) return i;
            return -1;
        }

        /// <summary>Parses the JSON text; null on error (logged).</summary>
        public static StreetPlots Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<StreetPlots>(json); }
            catch (Exception e) { HLLog.Exception("street_plots.json cannot be parsed", e); return null; }
        }

        /// <summary>Loads the file from Resources; null when missing.</summary>
        public static StreetPlots Load()
        {
            TextAsset text = Resources.Load<TextAsset>(ResourcePath);
            if (text == null) { HLLog.Warn("EDU-3: " + ResourcePath + ".json missing"); return null; }
            return Parse(text.text);
        }
    }
}
