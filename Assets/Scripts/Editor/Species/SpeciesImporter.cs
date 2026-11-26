using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HL.Contracts;
using HL.EditorTools.World;
using HL.Game.Species;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace HL.EditorTools.Species
{
    /// <summary>
    /// EDU-1 importer (§4, §6): turns the team's JSON into game data, so species appear without code changes.
    /// <list type="bullet">
    /// <item>team/reality/species/hover_text_hu.json (A4) → one <see cref="SpeciesEntry"/> asset per species, a
    /// <see cref="SpeciesCatalogue"/> in Resources, and the com.unity.localization String Table "Species" (hu), one key per
    /// sentence. Nobody edits the table by hand.</item>
    /// <item>team/mechanics-hover/street_trees.json (positions, assignment), overlaid by
    /// team/reality/species/tree_positions.json when it exists (same row shape) → the street-tree rows, matched to
    /// Assets/World/world.json trees[] by x,y within 0.5 m.</item>
    /// <item>team/reality/species/street_fauna.json → keeps only linked ids backed by a medium/high link for exactly that plant.</item>
    /// </list>
    /// Runs inside BuildAll and from the menu Hegyvidek ▸ Import Species. A missing file logs one warning and leaves the
    /// previous data; nothing throws.
    /// </summary>
    public static class SpeciesImporter
    {
        /// <summary>Generated folder (under Resources so the game loads the catalogue by path).</summary>
        public const string Dir = "Assets/Generated/Resources/Species";
        /// <summary>Generated localization folder.</summary>
        public const string LocDir = "Assets/Generated/Localization";
        /// <summary>Match radius (Blender metres) between street_trees.json and world.json (EDU-1 §4.1).</summary>
        public const float MatchMetres = 0.5f;
        /// <summary>Word limit of status + sentences (EDU-1 §4.2).</summary>
        public const int MaxWords = 60;
        /// <summary>Instruction/judgement words that fail the data check unless allow-listed (EDU-1 test 4).</summary>
        public static readonly string[] ForbiddenWords = { "kell", "ne", "tilos", "ültess", "védd", "jó", "rossz", "káros", "hasznos", "kártevő" };

        /// <summary>Project root (parent of Assets).</summary>
        public static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }
        /// <summary>Card text file.</summary>
        public static string HoverTextPath { get { return Path.Combine(Root, "team/reality/species/hover_text_hu.json"); } }
        /// <summary>Street-tree positions file.</summary>
        public static string StreetTreesPath { get { return Path.Combine(Root, "team/mechanics-hover/street_trees.json"); } }
        /// <summary>Optional per-tree species file of Reality &amp; species (overlays street_trees.json).</summary>
        public static string TreePositionsPath { get { return Path.Combine(Root, "team/reality/species/tree_positions.json"); } }
        /// <summary>Fauna links file.</summary>
        public static string FaunaPath { get { return Path.Combine(Root, "team/reality/species/street_fauna.json"); } }
        /// <summary>Allow-list of sentences that may use a forbidden word as a technical term.</summary>
        public static string AllowPath { get { return Path.Combine(Root, "team/reality/species/hover_text_allow.json"); } }
        /// <summary>World export.</summary>
        public static string WorldJsonPath { get { return Path.Combine(Root, "Assets/World/world.json"); } }

        /// <summary>Menu entry.</summary>
        [MenuItem("Hegyvidek/Import Species (EDU-1)", false, 40)]
        public static void ImportMenu() { Import(); }

        // ------------------------------------------------------------------ parsed data (also used by the tests)

        /// <summary>One parsed species of hover_text_hu.json.</summary>
        public sealed class ParsedSpecies
        {
            public string Id, Scientific, Rank, Kind, NameHu, Status, Image;
            public string[] StatusCards = new string[0];
            public List<string> Sentences = new List<string>();
            public List<string[]> SentenceCards = new List<string[]>();
            public List<string> Linked = new List<string>();
        }

        /// <summary>Parsed hover_text_hu.json.</summary>
        public sealed class ParsedText
        {
            public List<ParsedSpecies> Species = new List<ParsedSpecies>();
            public string UnknownTitle = "Utcai sorfa";
            public List<string> UnknownSentences = new List<string>();
            public List<string> UnknownSources = new List<string>();
        }

        /// <summary>Reads hover_text_hu.json; null (with a warning) when missing or broken.</summary>
        public static ParsedText ReadText(string path)
        {
            var root = ReadObject(path);
            if (root == null) return null;
            var result = new ParsedText();
            foreach (object o in root.Arr("species") ?? new List<object>())
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                var s = new ParsedSpecies
                {
                    Id = d.Str("id"), Scientific = d.Str("scientific"), Rank = d.Str("rank"), Kind = d.Str("kind"),
                    NameHu = d.Str("name_hu"), Image = d.Str("image", null)
                };
                var status = d.Obj("status");
                if (status != null) { s.Status = status.Str("text"); s.StatusCards = Strings(status.Arr("cards")); }
                foreach (object so in d.Arr("sentences") ?? new List<object>())
                {
                    var sd = so as Dictionary<string, object>;
                    if (sd == null) continue;
                    s.Sentences.Add(sd.Str("text"));
                    s.SentenceCards.Add(Strings(sd.Arr("cards")));
                }
                s.Linked.AddRange(Strings(d.Arr("linked")));
                if (!string.IsNullOrEmpty(s.Id)) result.Species.Add(s);
            }
            var unknown = root.Obj("unknown_street_tree");
            if (unknown != null)
            {
                result.UnknownTitle = unknown.Str("title", "Utcai sorfa");
                foreach (object so in unknown.Arr("sentences") ?? new List<object>())
                {
                    var sd = so as Dictionary<string, object>;
                    if (sd == null) continue;
                    result.UnknownSentences.Add(sd.Str("text"));
                    result.UnknownSources.Add(string.Join("; ", Strings(sd.Arr("sources"))));
                }
            }
            return result;
        }

        /// <summary>Reads a street-tree file (street_trees.json shape); null when missing.</summary>
        public static List<StreetTreeRow> ReadTrees(string path, bool warnIfMissing = true)
        {
            var root = ReadObject(path, warnIfMissing);
            if (root == null) return null;
            var rows = new List<StreetTreeRow>();
            foreach (object o in root.Arr("trees") ?? new List<object>())
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                object species = d.Get("species");
                var row = new StreetTreeRow
                {
                    X = d.Num("x"), Y = d.Num("y"),
                    Address = d.Str("nearest_address"),
                    Assignment = d.Str("assignment", "unknown"),
                    Species = species as string,
                    SourceUrl = d.Str("source_url", null),
                    SourceDate = d.Str("source_date", null)
                };
                // tree_positions.json shape (Reality & species): species_scientific + confidence + photos[]. Only a
                // medium/high identification with a photo places a species (SP-2); "unknown" and low never do.
                string sci = d.Str("species_scientific", null);
                if (sci != null && d.Get("assignment") == null)
                {
                    string conf = d.Str("confidence", null);
                    List<object> photos = d.Arr("photos");
                    bool ok = sci != "unknown" && (conf == "medium" || conf == "high") && photos != null && photos.Count > 0;
                    row.Assignment = ok ? (conf == "high" ? "verified" : "spot") : "unknown";
                    row.Species = ok ? IdOf(sci) : null;
                    if (ok)
                    {
                        var first = photos[0] as Dictionary<string, object>;
                        row.SourceUrl = first != null ? first.Str("url", first.Str("source_url", null)) : photos[0] as string;
                        row.SourceDate = first != null ? first.Str("date", null) : null;
                    }
                }
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>Blender x,y of every world.json tree, in order (= IWorldData.Trees order), with the backdrop flag.</summary>
        public static List<Vector3> ReadWorldTrees(string path)
        {
            var root = ReadObject(path);
            var list = new List<Vector3>();
            if (root == null) return list;
            foreach (object o in root.Arr("trees") ?? new List<object>())
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                list.Add(new Vector3(d.Num("x"), d.Num("y"), d.Bool("backdrop") ? 1f : 0f));
            }
            return list;
        }

        /// <summary>Sets <see cref="StreetTreeRow.WorldIndex"/> of each row to the non-backdrop world tree within 0.5 m; returns the unmatched rows.</summary>
        public static List<StreetTreeRow> Match(List<StreetTreeRow> rows, List<Vector3> worldTrees)
        {
            var unmatched = new List<StreetTreeRow>();
            foreach (StreetTreeRow r in rows)
            {
                r.WorldIndex = -1;
                float best = MatchMetres * MatchMetres;
                for (int i = 0; i < worldTrees.Count; i++)
                {
                    Vector3 w = worldTrees[i];
                    if (w.z > 0.5f) continue;
                    float d = (w.x - r.X) * (w.x - r.X) + (w.y - r.Y) * (w.y - r.Y);
                    if (d <= best) { best = d; r.WorldIndex = i; }
                }
                if (r.WorldIndex < 0) unmatched.Add(r);
            }
            return unmatched;
        }

        /// <summary>Applies a later file's rows (by x,y within 0.5 m) whose assignment is not "unknown".</summary>
        public static int Overlay(List<StreetTreeRow> rows, List<StreetTreeRow> overlay)
        {
            int n = 0;
            if (overlay == null) return 0;
            foreach (StreetTreeRow o in overlay)
            {
                if (o.Assignment == "unknown" || string.IsNullOrEmpty(o.Species)) continue;
                foreach (StreetTreeRow r in rows)
                {
                    if ((r.X - o.X) * (r.X - o.X) + (r.Y - o.Y) * (r.Y - o.Y) > MatchMetres * MatchMetres) continue;
                    r.Assignment = o.Assignment; r.Species = o.Species; r.SourceUrl = o.SourceUrl; r.SourceDate = o.SourceDate;
                    n++;
                    break;
                }
            }
            return n;
        }

        /// <summary>Id rule of EDU-1 §4.2 applied to a scientific name.</summary>
        public static string IdOf(string scientific)
        {
            if (string.IsNullOrEmpty(scientific)) return null;
            string s = scientific.Trim().ToLowerInvariant().Replace("'", "").Replace("\"", "").Replace("‘", "").Replace("’", "");
            s = Regex.Replace(s, @"\s+spp?\.?$", "");
            s = Regex.Replace(s, @"\s+", "_");
            return s;
        }

        /// <summary>Linked ids that a medium/high link of street_fauna.json backs for this plant (EDU-1 §1, test 5).</summary>
        public static HashSet<string> AllowedLinks(string faunaPath, string plantId)
        {
            var allowed = new HashSet<string>(StringComparer.Ordinal);
            var root = ReadObject(faunaPath);
            if (root == null) return allowed;
            var banned = new HashSet<string>(StringComparer.Ordinal);
            foreach (string key in new[] { "unverified_links", "dropped_links" })
                foreach (object o in root.Arr(key) ?? new List<object>())
                {
                    var d = o as Dictionary<string, object>;
                    if (d != null && IdOf(d.Str("plant_scientific")) == plantId) banned.Add(IdOf(d.Str("animal_scientific")) ?? "");
                }
            foreach (object o in root.Arr("links") ?? new List<object>())
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                string conf = d.Str("confidence");
                if (conf != "medium" && conf != "high") continue;
                if (IdOf(d.Str("plant_scientific")) != plantId) continue;     // the plant must be exactly this entry
                string animal = IdOf(d.Str("animal_scientific"));
                if (animal != null && !banned.Contains(animal)) allowed.Add(animal);
            }
            return allowed;
        }

        /// <summary>Data-check problems of one species (EDU-1 tests 3 and 4); empty when it passes.</summary>
        public static List<string> Check(ParsedSpecies s, HashSet<string> allowSentences)
        {
            var problems = new List<string>();
            int words = Words(s.Status);
            if (!string.IsNullOrEmpty(s.Status) && s.StatusCards.Length == 0) problems.Add(s.Id + ": status has no card id");
            for (int i = 0; i < s.Sentences.Count; i++)
            {
                words += Words(s.Sentences[i]);
                if (s.SentenceCards[i].Length == 0) problems.Add(s.Id + ": sentence " + (i + 1) + " has no card id");
            }
            if (words > MaxWords) problems.Add(s.Id + ": " + words + " words (max " + MaxWords + ")");
            foreach (string text in new[] { s.NameHu, s.Status }.Concat(s.Sentences))
            {
                string bad = ForbiddenIn(text);
                if (bad != null && !allowSentences.Contains(text)) problems.Add(s.Id + ": forbidden word '" + bad + "' in \"" + text + "\"");
            }
            return problems;
        }

        /// <summary>The first forbidden word (whole word, any case) in the text, or null.</summary>
        public static string ForbiddenIn(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            foreach (Match m in Regex.Matches(text.ToLowerInvariant(), @"[\p{L}]+"))
                if (Array.IndexOf(ForbiddenWords, m.Value) >= 0) return m.Value;
            return null;
        }

        /// <summary>Sentences allowed to use a forbidden word (hover_text_allow.json: {"allow":[{"text":..,"card":..}]}); empty when missing.</summary>
        public static HashSet<string> ReadAllow(string path)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var root = ReadObject(path, false);
            if (root == null) return set;
            foreach (object o in root.Arr("allow") ?? new List<object>())
            {
                var d = o as Dictionary<string, object>;
                if (d != null && !string.IsNullOrEmpty(d.Str("card"))) set.Add(d.Str("text"));
            }
            return set;
        }

        private static int Words(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? 0 : s.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        // ------------------------------------------------------------------ import

        /// <summary>Runs the import. True when the catalogue was written (data-check problems are logged as warnings).</summary>
        public static bool Import()
        {
            ParsedText text = ReadText(HoverTextPath);
            List<StreetTreeRow> rows = ReadTrees(StreetTreesPath);
            if (text == null || rows == null)
            {
                HLLog.Warn("species importer: input missing; the previous catalogue (if any) stays");
                return false;
            }
            int overlaid = Overlay(rows, ReadTrees(TreePositionsPath, false));
            List<StreetTreeRow> unmatched = Match(rows, ReadWorldTrees(WorldJsonPath));
            foreach (StreetTreeRow r in unmatched)
                HLLog.Warn("species importer: street tree at x " + r.X.ToString("0.0") + ", y " + r.Y.ToString("0.0") + " (" + r.Address + ") matches no world.json tree within 0.5 m");

            HashSet<string> allow = ReadAllow(AllowPath);
            var ids = new HashSet<string>(text.Species.Select(s => s.Id), StringComparer.Ordinal);
            foreach (ParsedSpecies s in text.Species)
            {
                foreach (string p in Check(s, allow)) HLLog.Warn("species data check: " + p);
                HashSet<string> backed = AllowedLinks(FaunaPath, s.Id);
                s.Linked = s.Linked.Where(l => ids.Contains(l) && backed.Contains(l)).ToList();
            }

            WorldFolders(Dir + "/Entries");
            var cat = LoadOrCreate<SpeciesCatalogue>(Dir + "/SpeciesCatalogue.asset");
            cat.Species.Clear();
            foreach (ParsedSpecies s in text.Species)
            {
                var e = LoadOrCreate<SpeciesEntry>(Dir + "/Entries/" + s.Id + ".asset");
                e.Id = s.Id; e.Scientific = s.Scientific; e.Rank = s.Rank; e.Kind = s.Kind; e.NameHu = s.NameHu;
                e.StatusHu = s.Status ?? string.Empty;
                e.StatusCards = s.StatusCards;
                e.SentencesHu = s.Sentences.ToArray();
                e.SentenceCards = s.SentenceCards.Select(c => string.Join(",", c)).ToArray();
                e.Linked = s.Linked.ToArray();
                e.Image = LoadImage(s.Image);
                EditorUtility.SetDirty(e);
                cat.Species.Add(e);
            }
            cat.UnknownTitle = text.UnknownTitle;
            cat.UnknownSentences = text.UnknownSentences.ToArray();
            cat.UnknownSources = text.UnknownSources.ToArray();
            cat.StreetTrees = rows;
            cat.ImportNote = DateTime.UtcNow.ToString("yyyy-MM-dd") + ": " + text.Species.Count + " species, " + rows.Count + " street trees ("
                             + (rows.Count - unmatched.Count) + " matched, " + rows.Count(r => r.HasSpecies) + " with species, " + overlaid + " from tree_positions.json)";
            cat.Invalidate();
            EditorUtility.SetDirty(cat);

            bool tableOk = false;
            try { tableOk = WriteStringTable(text); }
            catch (Exception ex) { HLLog.Exception("species importer: writing the String Table failed; the game uses the catalogue copies", ex); }
            AssetDatabase.SaveAssets();
            HLLog.Info("species importer: " + cat.ImportNote + (tableOk ? "; String Table 'Species' (hu) written" : ""));
            return true;
        }

        private static Sprite LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string asset = path.StartsWith("Assets/", StringComparison.Ordinal) ? path : null;   // A5 art must be copied into Assets to be used
            return asset != null ? AssetDatabase.LoadAssetAtPath<Sprite>(asset) : null;
        }

        /// <summary>Creates/updates the localization settings, the hu locale and the "Species" String Table.</summary>
        public static bool WriteStringTable(ParsedText text)
        {
            WorldFolders(LocDir);
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(LocDir + "/LocalizationSettings.asset");
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, LocDir + "/LocalizationSettings.asset");
                }
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }
            var hu = new LocaleIdentifier("hu");
            Locale locale = LocalizationEditorSettings.GetLocale(hu);
            if (locale == null)
            {
                locale = Locale.CreateLocale(hu);
                AssetDatabase.CreateAsset(locale, LocDir + "/hu.asset");
                LocalizationEditorSettings.AddLocale(locale, false);
            }
            var selectors = settings.GetStartupLocaleSelectors();
            if (!selectors.Any(s => s is SpecificLocaleSelector sl && sl.LocaleId == hu))
                selectors.Insert(0, new SpecificLocaleSelector { LocaleId = hu });     // Hungarian-only play
            EditorUtility.SetDirty(settings);

            var collection = LocalizationEditorSettings.GetStringTableCollection(SpeciesText.Table)
                             ?? LocalizationEditorSettings.CreateStringTableCollection(SpeciesText.Table, LocDir);
            var table = collection.GetTable(hu) as StringTable ?? collection.AddNewTable(hu) as StringTable;
            if (table == null) return false;

            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ParsedSpecies s in text.Species)
            {
                keys[SpeciesEntry.NameKey(s.Id)] = s.NameHu;
                if (!string.IsNullOrEmpty(s.Status)) keys[SpeciesEntry.StatusKey(s.Id)] = s.Status;
                for (int i = 0; i < s.Sentences.Count; i++) keys[SpeciesEntry.SentenceKey(s.Id, i + 1)] = s.Sentences[i];
            }
            keys[SpeciesEntry.NameKey(SpeciesCard.UnknownId)] = text.UnknownTitle;
            for (int i = 0; i < text.UnknownSentences.Count; i++) keys[SpeciesEntry.SentenceKey(SpeciesCard.UnknownId, i + 1)] = text.UnknownSentences[i];

            foreach (var entry in collection.SharedData.Entries.ToList())
                if (!keys.ContainsKey(entry.Key)) collection.RemoveEntry(entry.Key);
            foreach (var kv in keys) table.AddEntry(kv.Key, kv.Value);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            EditorUtility.SetDirty(collection);

            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null && aa.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
            {
                aa.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;   // tables ship with the app
                EditorUtility.SetDirty(aa);
            }
            return true;
        }

        // ------------------------------------------------------------------ helpers

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void WorldFolders(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static Dictionary<string, object> ReadObject(string path, bool warnIfMissing = true)
        {
            try
            {
                if (!File.Exists(path))
                {
                    if (warnIfMissing) HLLog.Warn("species importer: " + path + " not found");
                    return null;
                }
                var root = MiniJson.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
                if (root == null) HLLog.Warn("species importer: " + path + " is not a JSON object");
                return root;
            }
            catch (Exception e)
            {
                HLLog.Warn("species importer: could not read " + path + ": " + e.Message);
                return null;
            }
        }

        private static string[] Strings(List<object> list)
        {
            if (list == null) return new string[0];
            var r = new List<string>();
            foreach (object o in list) if (o is string s && s.Length > 0) r.Add(s);
            return r.ToArray();
        }
    }
}
