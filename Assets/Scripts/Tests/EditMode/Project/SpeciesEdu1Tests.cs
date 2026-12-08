using System.Collections.Generic;
using System.IO;
using System.Linq;
using HL.Contracts;
using HL.EditorTools.Species;
using HL.Game.Species;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Project
{
    /// <summary>
    /// EDU-1 acceptance tests 1–6 (docs/edu/requests/EDU-1-species-hover.md §7), EditMode part. They read the real team
    /// JSON (team/reality/species, team/mechanics-hover) and Assets/World/world.json through the importer's functions.
    /// </summary>
    public sealed class SpeciesEdu1Tests
    {
        private static SpeciesImporter.ParsedText Text()
        {
            var t = SpeciesImporter.ReadText(SpeciesImporter.HoverTextPath);
            Assert.IsNotNull(t, "hover_text_hu.json missing or broken");
            return t;
        }

        [Test]
        public void T01_DataLoad_AllStreetTreesMatchWorldTrees()
        {
            List<StreetTreeRow> rows = SpeciesImporter.ReadTrees(SpeciesImporter.StreetTreesPath);
            Assert.IsNotNull(rows, "street_trees.json missing");
            Assert.AreEqual(94, rows.Count, "EDU-1 §2 lists 94 street trees");
            List<Vector3> world = SpeciesImporter.ReadWorldTrees(SpeciesImporter.WorldJsonPath);
            Assert.Greater(world.Count, 0, "world.json has no trees");
            List<StreetTreeRow> unmatched = null;
            Assert.DoesNotThrow(() => unmatched = SpeciesImporter.Match(rows, world));
            Assert.IsEmpty(unmatched, "unmatched street trees: " + string.Join("; ", unmatched.Select(r => r.X.ToString("0.0") + "," + r.Y.ToString("0.0"))));
            Assert.AreEqual(94, rows.Select(r => r.WorldIndex).Distinct().Count(), "two street trees matched the same world tree");
        }

        [Test]
        public void T02_NoInvention_UnknownRowsNeverCarryASpecies()
        {
            List<StreetTreeRow> rows = SpeciesImporter.ReadTrees(SpeciesImporter.StreetTreesPath);
            SpeciesImporter.Overlay(rows, SpeciesImporter.ReadTrees(SpeciesImporter.TreePositionsPath, false));
            foreach (StreetTreeRow r in rows)
            {
                if (r.Assignment == "unknown") Assert.IsFalse(r.HasSpecies, r.Address + ": an unknown row must resolve to the not-recorded card");
                if (string.IsNullOrEmpty(r.Species)) Assert.IsFalse(r.HasSpecies, r.Address + ": no species id may be set when the JSON species is null");
            }
            // the generated catalogue (if BuildAll ran) holds the same rule
            var cat = Resources.Load<SpeciesCatalogue>(SpeciesCatalogue.ResourcePath);
            if (cat != null)
                foreach (StreetTreeRow r in cat.StreetTrees)
                    if (string.IsNullOrEmpty(r.Species)) Assert.IsFalse(r.HasSpecies);
        }

        [Test]
        public void T03_Traceability_EverySentenceHasACardAndCardsAreShort()
        {
            var allow = SpeciesImporter.ReadAllow(SpeciesImporter.AllowPath);
            var problems = new List<string>();
            var sourced = SourcedWithoutCards();
            foreach (var s in Text().Species)
                problems.AddRange(SpeciesImporter.Check(s, allow).Where(p => !p.Contains("forbidden word") && !sourced.Contains(p)));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [System.Serializable] private sealed class RawRef { public string[] cards, sources; }
        [System.Serializable] private sealed class RawSentence { public string[] cards, sources; }
        [System.Serializable] private sealed class RawSpecies { public string id; public RawRef status; public RawSentence[] sentences; }
        [System.Serializable] private sealed class RawText { public RawSpecies[] species; }

        /// <summary>
        /// The importer's "has no card id" messages that do not count: a status or sentence with empty 'cards' and a non-empty
        /// 'sources' (Reality's rosa pattern, fa62ceb: a photo or inventory row is its source, not a card).
        /// </summary>
        private static HashSet<string> SourcedWithoutCards()
        {
            var ok = new HashSet<string>();
            RawText raw = JsonUtility.FromJson<RawText>(File.ReadAllText(SpeciesImporter.HoverTextPath));
            foreach (RawSpecies s in raw != null && raw.species != null ? raw.species : new RawSpecies[0])
            {
                if (s.status != null && (s.status.cards == null || s.status.cards.Length == 0) && s.status.sources != null && s.status.sources.Length > 0)
                    ok.Add(s.id + ": status has no card id");
                for (int i = 0; s.sentences != null && i < s.sentences.Length; i++)
                    if ((s.sentences[i].cards == null || s.sentences[i].cards.Length == 0) && s.sentences[i].sources != null && s.sentences[i].sources.Length > 0)
                        ok.Add(s.id + ": sentence " + (i + 1) + " has no card id");
            }
            return ok;
        }

        [Test]
        public void T04_ForbiddenWords_NoInstructionOrJudgement()
        {
            var allow = SpeciesImporter.ReadAllow(SpeciesImporter.AllowPath);
            var text = Text();
            var problems = new List<string>();
            foreach (var s in text.Species) problems.AddRange(SpeciesImporter.Check(s, allow).Where(p => p.Contains("forbidden word")));
            foreach (string u in text.UnknownSentences.Concat(new[] { text.UnknownTitle }))
            {
                string bad = SpeciesImporter.ForbiddenIn(u);
                if (bad != null && !allow.Contains(u)) problems.Add("unknown_street_tree: '" + bad + "' in \"" + u + "\"");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            // the checker itself: whole words, any case
            Assert.AreEqual("kell", SpeciesImporter.ForbiddenIn("Ezt KELL tudni."));
            Assert.IsNull(SpeciesImporter.ForbiddenIn("A kellemes árnyék."));
        }

        [Test]
        public void T05_LinkedSpecies_OnlyMediumHighLinksWithAnEntry()
        {
            var text = Text();
            var ids = new HashSet<string>(text.Species.Select(s => s.Id));
            var problems = new List<string>();
            foreach (var s in text.Species)
            {
                HashSet<string> backed = SpeciesImporter.AllowedLinks(SpeciesImporter.FaunaPath, s.Id);
                foreach (string l in s.Linked)
                    if (ids.Contains(l) && !backed.Contains(l)) problems.Add(s.Id + " → " + l + " is not a medium/high link of street_fauna.json");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));

            // a linked id without an entry is not shown on the card
            var cat = ScriptableObject.CreateInstance<SpeciesCatalogue>();
            var e = ScriptableObject.CreateInstance<SpeciesEntry>();
            e.Id = "test_tree"; e.NameHu = "próbafa"; e.Linked = new[] { "no_such_species" };
            cat.Species.Add(e);
            var go = new GameObject("species");
            try
            {
                var svc = go.AddComponent<SpeciesService>();
                svc.UseCatalogue(cat);
                SpeciesCard card = svc.CardForSpecies("test_tree");
                Assert.IsNotNull(card);
                Assert.IsEmpty(card.Linked);
                Assert.IsFalse(SpeciesService.Format(card).Contains("Ezen a fán élhet"));
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(e); Object.DestroyImmediate(cat); }
        }

        [Test]
        public void T06_Journal_OncePerSpeciesAndOnlyAfterOneSecond()
        {
            var cat = ScriptableObject.CreateInstance<SpeciesCatalogue>();
            var e = ScriptableObject.CreateInstance<SpeciesEntry>();
            e.Id = "robinia_pseudoacacia"; e.NameHu = "fehér akác";
            cat.Species.Add(e);
            cat.UnknownSentences = new[] { "Ennek a fának a faja nincs feljegyezve." };
            var go = new GameObject("species");
            try
            {
                var svc = go.AddComponent<SpeciesService>();
                svc.UseCatalogue(cat);
                float now = 100f;
                svc.Clock = () => now;
                SpeciesCard card = svc.CardForSpecies(e.Id);

                svc.SetHoveredCard(card, 1);
                now += 0.6f; svc.Tick();
                svc.SetHoveredCard(null, -1);
                Assert.AreEqual(0, svc.Journal.Count, "hovering < 1 s adds nothing");

                svc.SetHoveredCard(card, 1);
                now += 1.1f; svc.Tick();
                svc.SetHoveredCard(null, -1);
                svc.SetHoveredCard(card, 2);
                now += 2f; svc.Tick();
                Assert.AreEqual(1, svc.Journal.Count, "hovering the same species twice gives one entry");

                svc.SetHoveredCard(svc.CardForSpecies(SpeciesCard.UnknownId), 3);
                now += 2f; svc.Tick();
                Assert.AreEqual(1, svc.Journal.Count, "the not-recorded card never enters the journal");

                var save = svc.Capture();
                svc.Restore(null);
                Assert.AreEqual(0, svc.Journal.Count);
                svc.Restore(save);
                Assert.AreEqual(1, svc.Journal.Count);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(e); Object.DestroyImmediate(cat); }
        }
    }
}
