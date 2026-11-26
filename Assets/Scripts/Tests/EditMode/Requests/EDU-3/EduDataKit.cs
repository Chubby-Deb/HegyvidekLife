using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.EduShared
{
    /// <summary>Shared by the EDU-2 and EDU-3 data tests: repo-root paths, the set of real card ids, a number reader.</summary>
    internal static class EduDataKit
    {
        public static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }
        public static string Read(string repoRelative) { return File.ReadAllText(Path.Combine(Root, repoRelative)); }

        private static HashSet<string> cards;
        /// <summary>Every card id in research/cards/*.json and team/reality/species/street_species_cards.json.</summary>
        public static HashSet<string> CardIds()
        {
            if (cards != null) return cards;
            cards = new HashSet<string>();
            var rx = new Regex("\"id\"\\s*:\\s*\"([A-Z0-9]+-\\d+)\"");
            foreach (string f in Directory.GetFiles(Path.Combine(Root, "research/cards"), "*.json"))
                foreach (Match m in rx.Matches(File.ReadAllText(f))) cards.Add(m.Groups[1].Value);
            foreach (Match m in rx.Matches(Read("team/reality/species/street_species_cards.json"))) cards.Add(m.Groups[1].Value);
            return cards;
        }

        /// <summary>Value of "key": number inside the first object that follows "anchor" in the text (for the dictionaries JsonUtility cannot read).</summary>
        public static float NumberAfter(string text, string anchor, string key)
        {
            int a = text.IndexOf(anchor, System.StringComparison.Ordinal);
            if (a < 0) return float.NaN;
            Match m = Regex.Match(text.Substring(a), "\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?[0-9.]+)");
            return m.Success ? float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : float.NaN;
        }
    }
}
