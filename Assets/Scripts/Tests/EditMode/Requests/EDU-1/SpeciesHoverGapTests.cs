using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HL.Contracts;
using HL.EditorTools.Species;
using HL.Game.Species;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Edu1
{
    /// <summary>
    /// EDU-1 (species hover): tests for rules of docs/edu/requests/EDU-1-species-hover.md that its 6 EditMode acceptance tests
    /// (SpeciesEdu1Tests T01–T06) do not check: the SP-2 evidence rules on the data (§3.2), the "no colour that means good or
    /// bad" rule of the card (§1), rank honesty (§4.2), the not-recorded card (§3.3), missing-file fallback (§6) and journal
    /// persistence details (§5). Reads the real team JSON; never writes it.
    /// </summary>
    public sealed class SpeciesHoverGapTests
    {
        // ------------------------------------------------------------------ raw street_trees.json (fields the importer drops)

        [Serializable] private sealed class RawTree
        {
            public int index;
            public string species;
            public string assignment;
            public string confidence;
            public string source_url;
            public string source_date;
        }

        [Serializable] private sealed class RawTrees { public RawTree[] trees; }

        private static RawTree[] RawStreetTrees()
        {
            string text = File.ReadAllText(SpeciesImporter.StreetTreesPath);
            // JsonUtility reads "species": null as an empty string, which is what we want for "no species".
            RawTrees raw = JsonUtility.FromJson<RawTrees>(text);
            Assert.IsNotNull(raw);
            Assert.IsNotNull(raw.trees);
            return raw.trees;
        }

        private static IEnumerable<RawTree> Assigned()
        {
            return RawStreetTrees().Where(t => !string.IsNullOrEmpty(t.assignment) && t.assignment != "unknown");
        }

        // ------------------------------------------------------------------ SP-2: what may place a species on a tree

        [Test]
        public void SP2_EveryAssignedTreeNamesItsSource()
        {
            foreach (RawTree t in Assigned())
            {
                string who = "tree " + t.index;
                Assert.IsFalse(string.IsNullOrEmpty(t.species), who + ": assigned but no species id");
                Assert.IsFalse(string.IsNullOrEmpty(t.source_url), who + ": assigned without source_url (§3.2 stores source_url)");
                Assert.IsFalse(string.IsNullOrEmpty(t.source_date), who + ": assigned without source_date (§3.2 stores the date of the source)");
                Assert.That(new[] { "spot", "verified" }, Contains.Item(t.assignment), who + ": assignment must be spot or verified");
            }
        }

        [Test]
        public void SP2_NoLowConfidenceRowPlacesASpecies()
        {
            foreach (RawTree t in Assigned())
                Assert.AreNotEqual("low", t.confidence, "tree " + t.index + ": a 'low' identification never places a species (§3.2, input rule)");
        }

        [Test]
        public void SP2_NoSourceOlderThanMay2022PlacesASpecies()
        {
            // §3.2: about 30 trees were felled and replaced in spring 2022, so photos before May 2022 never place a species.
            foreach (RawTree t in Assigned())
            {
                DateTime d;
                Assert.IsTrue(DateTime.TryParse(t.source_date, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out d), "tree " + t.index + ": source_date '" + t.source_date + "' is not a date");
                Assert.GreaterOrEqual(d, new DateTime(2022, 5, 1), "tree " + t.index + ": source from " + t.source_date + " predates the 2022 replanting");
            }
        }

        [Test]
        public void SP2_EverySpeciesIdOfTheTreesIsTheScientificNameInTheHouseFormat()
        {
            foreach (RawTree t in Assigned())
                StringAssert.IsMatch("^[a-z]+(_[a-z]+)*$", t.species, "tree " + t.index + ": id must be lower-case scientific name with underscores (§4.2)");
        }

        [Test]
        public void SP2_TheModelTreesAreMarkedAsStandInsInTheData()
        {
            // §3.2: an assignment means "the real tree seen at this spot is X", the model tree is a stand-in. The data file must say so.
            string text = File.ReadAllText(SpeciesImporter.StreetTreesPath);
            StringAssert.Contains("stand-in", text, "street_trees.json lost its stand-in caveat");
        }

        // ------------------------------------------------------------------ §4.2 rank honesty and id format

        [Test]
        public void Rank_GenusEntriesNameOnlyAGenusAndSpeciesEntriesNameASpecies()
        {
            var problems = new List<string>();
            foreach (var s in SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath).Species)
            {
                int words = (s.Scientific ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                if (s.Rank == "genus" && words != 1) problems.Add(s.Id + ": genus card names '" + s.Scientific + "' (finer than its rank)");
                if (s.Rank == "species" && words != 2) problems.Add(s.Id + ": species card names '" + s.Scientific + "'");
                if (s.Rank == "cultivar" && words < 3) problems.Add(s.Id + ": cultivar card names '" + s.Scientific + "'");
                if (s.Rank != "genus" && s.Rank != "species" && s.Rank != "cultivar") problems.Add(s.Id + ": unknown rank '" + s.Rank + "'");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Id_EveryEntryIdIsTheScientificNameInTheHouseFormat()
        {
            var problems = new List<string>();
            foreach (var s in SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath).Species)
                if (SpeciesImporter.IdOf(s.Scientific) != s.Id) problems.Add(s.Id + " != IdOf('" + s.Scientific + "') = " + SpeciesImporter.IdOf(s.Scientific));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Id_NoTwoEntriesShareAnId_AndEveryEntryHasAHungarianName()
        {
            var text = SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath);
            Assert.AreEqual(text.Species.Count, text.Species.Select(s => s.Id).Distinct().Count(), "duplicate species ids");
            foreach (var s in text.Species)
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.NameHu), s.Id + ": no Hungarian name (Hungarian-only play)");
        }

        [Test]
        public void Id_EveryAssignedTreeSpeciesEitherHasAnEntryOrIsReportedAsMissing()
        {
            // §6: an id without an entry falls back to the not-recorded card and is logged. This test only documents which ones do,
            // so a change in the data shows up here: ids not in hover_text_hu.json today must be exactly the genus-level ones awaiting text.
            var ids = new HashSet<string>(SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath).Species.Select(s => s.Id));
            string[] missing = Assigned().Select(t => t.species).Where(id => !ids.Contains(id)).Distinct().ToArray();
            foreach (string id in missing)
                Assert.IsFalse(id.Contains("_"), id + " is missing from hover_text_hu.json and is not a genus-level id");
        }

        // ------------------------------------------------------------------ §3.3 the not-recorded card

        [Test]
        public void NotRecorded_EverySentenceHasASourceAndNoTreeCountsAreGiven()
        {
            var text = SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath);
            Assert.AreEqual("Utcai sorfa", text.UnknownTitle);
            Assert.IsNotEmpty(text.UnknownSentences, "the not-recorded card has no sentences");
            Assert.IsNotEmpty(text.UnknownSources, "the not-recorded card has no source line");
            foreach (string s in text.UnknownSentences)
                Assert.IsFalse(Regex.IsMatch(s, @"(?<!\d)\d{1,3}(?!\d)"), "§3.3: no counts on this card (a year is allowed): \"" + s + "\"");
        }

        [Test]
        public void NotRecorded_PlantingsAreWordedAsPlannedOrAnnouncedNeverAsDone()
        {
            var text = SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath);
            string joined = string.Join(" ", text.UnknownSentences.ToArray());
            if (joined.Contains("ültetés")) // any mention of planting must carry the tense of a plan
                Assert.IsTrue(joined.Contains("terveztek") || joined.Contains("jelentették be"),
                    "§3.3: planting is only 'tervezték' (planned) or 'jelentették be' (announced); no source records it as done");
        }

        // ------------------------------------------------------------------ §1 the card never judges

        private static SpeciesCard CardOf(string id, string status, string[] sentences, string[] cards, string[] linkedNames = null)
        {
            var e = ScriptableObject.CreateInstance<SpeciesEntry>();
            e.Id = id; e.NameHu = "próbafa"; e.Scientific = "Probus arbor"; e.StatusHu = status;
            e.SentencesHu = sentences; e.SentenceCards = cards; e.StatusCards = new string[0];
            var cat = ScriptableObject.CreateInstance<SpeciesCatalogue>();
            cat.Species.Add(e);
            var go = new GameObject("species");
            try
            {
                var svc = go.AddComponent<SpeciesService>();
                svc.UseCatalogue(cat);
                return svc.CardForSpecies(id);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(e); UnityEngine.Object.DestroyImmediate(cat); }
        }

        [Test]
        public void Card_UsesOnlyAGreyForTheSourceLine_NoGoodOrBadColours()
        {
            SpeciesCard card = CardOf("probus_arbor", "Nem őshonos.", new[] { "Egy mondat." }, new[] { "HEAT-006" });
            string text = SpeciesService.Format(card);
            MatchCollection colours = Regex.Matches(text, @"<color=#([0-9A-Fa-f]{6})>");
            foreach (Match m in colours)
            {
                int r = Convert.ToInt32(m.Groups[1].Value.Substring(0, 2), 16), g = Convert.ToInt32(m.Groups[1].Value.Substring(2, 2), 16),
                    b = Convert.ToInt32(m.Groups[1].Value.Substring(4, 2), 16);
                float max = Mathf.Max(r, Mathf.Max(g, b)), min = Mathf.Min(r, Mathf.Min(g, b));
                Assert.Less((max - min) / max, 0.25f, "#" + m.Groups[1].Value + " is a saturated colour: it could read as good/bad (§1)");
            }
            foreach (string mark in new[] { "✓", "✔", "✗", "✘", "⚠", "★", "☆", "!" })
                Assert.IsFalse(text.Contains(mark), "card contains the judging mark " + mark);
        }

        [Test]
        public void Card_SourceLineListsTheCardIds_AndIsAbsentWithoutAnyCard()
        {
            SpeciesCard with = CardOf("probus_arbor", "Nem őshonos.", new[] { "Egy mondat." }, new[] { "HEAT-006", "FLORA-025" });
            StringAssert.StartsWith("Forrás: ", with.SourceLine);
            StringAssert.Contains("HEAT-006", with.SourceLine);
            StringAssert.Contains("FLORA-025", with.SourceLine);

            SpeciesCard without = CardOf("probus_arbor", string.Empty, new string[0], new string[0]);
            Assert.IsTrue(string.IsNullOrEmpty(without.SourceLine), "no card ids: no empty 'Forrás:' line");
            Assert.IsFalse(SpeciesService.Format(without).Contains("Forrás"));
        }

        [Test]
        public void Card_WithoutAnImageHasNoPictureAndNoEmptyFrame()
        {
            SpeciesCard card = CardOf("probus_arbor", "Nem őshonos.", new[] { "Egy mondat." }, new[] { "HEAT-006" });
            Assert.IsNull(card.Image);
            StringAssert.DoesNotContain("<sprite", SpeciesService.Format(card));
        }

        [Test]
        public void Card_UnknownIdsGiveNoCard_NotAnExceptionAndNotAGuess()
        {
            var cat = ScriptableObject.CreateInstance<SpeciesCatalogue>();
            var go = new GameObject("species");
            try
            {
                var svc = go.AddComponent<SpeciesService>();
                svc.UseCatalogue(cat);
                Assert.IsNull(svc.CardForSpecies("no_such_species"));
                Assert.IsNull(svc.CardForSpecies(null));
                Assert.IsNull(svc.CardForSpecies(string.Empty));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(cat); }
        }

        // ------------------------------------------------------------------ §6 missing or broken data must not crash

        [Test]
        public void MissingDataFiles_ReturnNullInsteadOfThrowing()
        {
            string nowhere = Path.Combine(Application.temporaryCachePath, "hl_no_such_species_file.json");
            Assert.DoesNotThrow(() => Assert.IsNull(SpeciesImporter.ReadText(nowhere)));
            Assert.DoesNotThrow(() => Assert.IsNull(SpeciesImporter.ReadTrees(nowhere, false)));
        }

        [Test]
        public void ServiceWithoutACatalogueGivesNoCardAndKeepsTheHoverOff()
        {
            var go = new GameObject("species");
            try
            {
                var svc = go.AddComponent<SpeciesService>();
                svc.UseCatalogue(null);
                Assert.IsNull(svc.CardForSpecies("robinia_pseudoacacia"));
                Assert.IsNull(svc.Hovered);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ §5 journal details

        private static SpeciesService NewService(out GameObject go, params string[] ids)
        {
            var cat = ScriptableObject.CreateInstance<SpeciesCatalogue>();
            foreach (string id in ids)
            {
                var e = ScriptableObject.CreateInstance<SpeciesEntry>();
                e.Id = id; e.NameHu = id;
                cat.Species.Add(e);
            }
            go = new GameObject("species");
            var svc = go.AddComponent<SpeciesService>();
            svc.UseCatalogue(cat);
            return svc;
        }

        [Test]
        public void Journal_KeepsTheOrderFound_AndTheFirstSeenAddress()
        {
            GameObject go;
            SpeciesService svc = NewService(out go, "a_a", "b_b", "c_c");
            try
            {
                svc.AddToJournal("b_b", "Böszörményi út 40");
                svc.AddToJournal("a_a", "Böszörményi út 44-46");
                svc.AddToJournal("b_b", "Böszörményi út 99"); // a repeat changes nothing
                Assert.AreEqual(new[] { "b_b", "a_a" }, svc.Journal.Select(j => j.Id).ToArray());
                Assert.AreEqual("Böszörményi út 40", svc.Journal[0].FirstSeenAt);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void Journal_SaveAndRestoreRoundTripKeepsOrderAndAddress_AndDropsDuplicatesAndBlanks()
        {
            GameObject go1, go2;
            SpeciesService a = NewService(out go1, "a_a", "b_b");
            SpeciesService b = NewService(out go2, "a_a", "b_b");
            try
            {
                a.AddToJournal("b_b", "No. 40");
                a.AddToJournal("a_a", "No. 44-46");
                SpeciesJournalSave save = a.Capture();
                b.Restore(save);
                Assert.AreEqual(new[] { "b_b", "a_a" }, b.Journal.Select(j => j.Id).ToArray());
                Assert.AreEqual("No. 40", b.Journal[0].FirstSeenAt);

                // a damaged save never produces a duplicate, a null row or an entry for the not-recorded card
                b.Restore(new SpeciesJournalSave
                {
                    Entries = new[]
                    {
                        new SpeciesJournalEntry { Id = "a_a", FirstSeenAt = "x" }, null,
                        new SpeciesJournalEntry { Id = "a_a", FirstSeenAt = "y" }, new SpeciesJournalEntry { Id = string.Empty },
                        new SpeciesJournalEntry { Id = SpeciesCard.UnknownId }
                    }
                });
                Assert.AreEqual(new[] { "a_a" }, b.Journal.Select(j => j.Id).ToArray());
                Assert.AreEqual("x", b.Journal[0].FirstSeenAt);
                Assert.DoesNotThrow(() => b.Restore(null));
                Assert.AreEqual(0, b.Journal.Count);
            }
            finally { UnityEngine.Object.DestroyImmediate(go1); UnityEngine.Object.DestroyImmediate(go2); }
        }

        [Test]
        public void Journal_NotRecordedCardNeverEntersTheJournal()
        {
            GameObject go;
            SpeciesService svc = NewService(out go, "a_a");
            try
            {
                Assert.IsFalse(svc.AddToJournal(SpeciesCard.UnknownId, "No. 28"));
                Assert.AreEqual(0, svc.Journal.Count);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void Journal_ContractsCarryNoCountTotalOrScore()
        {
            // §5: no score, no percentage, no "x of y found". The saved shape and the change event may not even have a field for it.
            string[] banned = { "count", "total", "score", "percent", "progress", "points", "badge", "reward" };
            foreach (Type t in new[] { typeof(SpeciesJournalSave), typeof(SpeciesJournalEntry), typeof(SpeciesJournalChanged), typeof(SpeciesCard) })
                foreach (var f in t.GetFields())
                    foreach (string word in banned)
                        Assert.IsFalse(f.Name.ToLowerInvariant().Contains(word), t.Name + "." + f.Name + " looks like a score field (§5)");
        }
    }
}
