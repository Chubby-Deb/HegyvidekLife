using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Eco1
{
    /// <summary>
    /// ECO-1 (REFINEMENT_LOOP Build item 2, ecology layer v1): the DATA the layer shows, team/reality/ecology_pack_v1.json.
    /// Rules from docs/edu/MECHANICS.md NS-1..NS-3, EV-1..EV-3: only the *_value fields may become numbers on screen (HEAT-006 shade,
    /// HEAT-007 felt heat); everything else is a coarse state (none/few/some/many); null means "not recorded: show nothing".
    /// These tests run on the pack file itself, so they hold whatever Build's layer looks like, and they fail if a later pack edit
    /// invents a value. The layer's own tests need Build's API (see team/test-design/ECO-1.md).
    /// </summary>
    [Category("Eco1")]
    public sealed class EcologyPackTests
    {
        [Serializable] private sealed class Flowering { public int[] months; public string text; public string note; public string[] cards; public int level; }
        [Serializable] private sealed class Pollinators { public string visitors_when_flowering; public string basis; public string note; public string[] groups; public string[] cards; public int level; }
        [Serializable] private sealed class FeltHeat { public float pet_reduction_value = float.NaN; public string[] cards; public int level; }
        [Serializable] private sealed class Shade { public float transmissivity_value = float.NaN; public string unit; public string[] cards; public int level; public FeltHeat felt_heat; }
        [Serializable] private sealed class Birds { public string state; public string note; }
        [Serializable] private sealed class Species
        {
            public string id, name_hu, scientific;
            public Flowering flowering; public Pollinators pollinators; public Shade shade; public Birds birds;
        }
        [Serializable] private sealed class Boar { public string state_default; public string basis; public string[] cards; public string[] raises_visits; public string[] raises_cards; public string rule; }
        [Serializable] private sealed class Links { public Boar boar; }
        [Serializable] private sealed class Pack { public string version; public Species[] species; public Links street_links; }

        private static readonly string[] States = { "none", "few", "some", "many" };

        private static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }
        private static string PackPath { get { return Path.Combine(Root, "team/reality/ecology_pack_v1.json"); } }
        private static string PackText() { return File.ReadAllText(PackPath); }

        private static Pack Load()
        {
            Assert.IsTrue(File.Exists(PackPath), "team/reality/ecology_pack_v1.json is missing");
            Pack p = JsonUtility.FromJson<Pack>(PackText());
            Assert.IsNotNull(p);
            Assert.IsNotNull(p.species);
            return p;
        }

        private static HashSet<string> KnownCardIds()
        {
            var ids = new HashSet<string>();
            var rx = new Regex("\"id\"\\s*:\\s*\"([A-Z0-9]+-\\d+)\"");
            foreach (string f in Directory.GetFiles(Path.Combine(Root, "research/cards"), "*.json"))
                foreach (Match m in rx.Matches(File.ReadAllText(f))) ids.Add(m.Groups[1].Value);
            foreach (Match m in rx.Matches(File.ReadAllText(Path.Combine(Root, "team/reality/species/street_species_cards.json")))) ids.Add(m.Groups[1].Value);
            return ids;
        }

        private static bool NotRecorded(string note) { return !string.IsNullOrEmpty(note) && note.StartsWith("not recorded"); }

        // ------------------------------------------------------------------ loads, ids, cards

        [Test]
        public void Pack_LoadsWithTheKnownVersionAndTenUniqueSpecies()
        {
            Pack p = Load();
            Assert.AreEqual("ecology_pack_v1", p.version);
            Assert.AreEqual(10, p.species.Length, "the pack holds the 10 street species of v1");
            Assert.AreEqual(p.species.Length, p.species.Select(s => s.id).Distinct().Count(), "species ids are unique");
            foreach (Species s in p.species) Assert.IsFalse(string.IsNullOrEmpty(s.name_hu), s.id + ": name_hu");
        }

        [Test]
        public void EverySpeciesId_HasAHoverCardInBothLanguages()
        {
            Pack p = Load();
            string hu = File.ReadAllText(Path.Combine(Root, "team/reality/species/hover_text_hu.json"));
            string en = File.ReadAllText(Path.Combine(Root, "team/reality/species/hover_text_en.json"));
            foreach (Species s in p.species)
            {
                string key = "\"" + s.id + "\"";
                Assert.IsTrue(hu.Contains(key), s.id + " has no entry in hover_text_hu.json (ids must match the hover ids)");
                Assert.IsTrue(en.Contains(key), s.id + " has no entry in hover_text_en.json");
            }
        }

        [Test]
        public void EveryCardIdInThePack_ExistsInTheCardFiles()
        {
            HashSet<string> known = KnownCardIds();
            Assert.Greater(known.Count, 100, "set-up: card ids not read");
            var missing = new SortedSet<string>();
            foreach (Match m in Regex.Matches(PackText(), "\"((?:SPC|HEAT|FAUNA|INSECT|MIN|GOV|HOME|WATER|AGM5|CLIM|SSP)-\\d+)\""))
                if (!known.Contains(m.Groups[1].Value)) missing.Add(m.Groups[1].Value);
            Assert.IsEmpty(missing, "cards cited in the pack that exist in no card file: " + string.Join(", ", missing.ToArray()));
        }

        // ------------------------------------------------------------------ NS-3: numbers only from HEAT-006/007

        [Test]
        public void OnlyTwoFieldsAreNumbers_ShadeFromHeat006_AndFeltHeatFromHeat007()
        {
            var keys = new SortedSet<string>(Regex.Matches(PackText(), "\"([a-z_]+_value)\"").Cast<Match>().Select(m => m.Groups[1].Value));
            CollectionAssert.AreEquivalent(new[] { "transmissivity_value", "pet_reduction_value" }, keys,
                "a new *_value field is a new number on screen: it needs a card and a test (NS-1/NS-3)");
            foreach (Species s in Load().species)
            {
                if (s.shade == null || float.IsNaN(s.shade.transmissivity_value)) continue;
                CollectionAssert.AreEqual(new[] { "HEAT-006" }, s.shade.cards, s.id + ": shade value must cite exactly HEAT-006");
                Assert.AreEqual(4, s.shade.level, s.id + ": HEAT-006 is evidence level 4 (Szeged)");
                Assert.GreaterOrEqual(s.shade.transmissivity_value, 0.04f, s.id + ": outside the HEAT-006 range 0.04-0.21 (NS-1)");
                Assert.LessOrEqual(s.shade.transmissivity_value, 0.21f, s.id + ": outside the HEAT-006 range 0.04-0.21 (NS-1)");
                if (s.shade.felt_heat != null && !float.IsNaN(s.shade.felt_heat.pet_reduction_value))
                {
                    CollectionAssert.AreEqual(new[] { "HEAT-007" }, s.shade.felt_heat.cards, s.id + ": felt heat must cite exactly HEAT-007");
                    Assert.AreEqual(-9.3f, s.shade.felt_heat.pet_reduction_value, 0.001f, s.id + ": HEAT-007 median PET is -9.3");
                }
            }
        }

        [Test]
        public void ShadeValues_AreExactlyTheRecordedOnes()
        {
            // the four values the pack records on 2026-11-26 (HEAT-006 medians); a change must be a conscious edit of this test
            var expected = new Dictionary<string, float>
            {
                { "tilia", 0.08f }, { "styphnolobium_japonicum", 0.13f }, { "aesculus_hippocastanum", 0.21f }, { "celtis", 0.04f }
            };
            Pack p = Load();
            foreach (Species s in p.species)
            {
                bool has = s.shade != null && !float.IsNaN(s.shade.transmissivity_value);
                if (expected.ContainsKey(s.id)) { Assert.IsTrue(has, s.id + " lost its shade value"); Assert.AreEqual(expected[s.id], s.shade.transmissivity_value, 0.0001f, s.id); }
                else Assert.IsFalse(has, s.id + ": a shade number appeared that this test does not know; check HEAT-006 first");
            }
        }

        // ------------------------------------------------------------------ NS-2 states, null stays hidden

        [Test]
        public void Pollinator_IsAStateWordNeverANumber_AndAlwaysHasItsBasis()
        {
            Assert.IsFalse(Regex.IsMatch(PackText(), "\"visitors_when_flowering\"\\s*:\\s*-?\\d"), "visitors must be a state word, not a number (NS-2)");
            foreach (Species s in Load().species)
            {
                Pollinators pl = s.pollinators;
                Assert.IsNotNull(pl, s.id + ": pollinators block");
                if (string.IsNullOrEmpty(pl.visitors_when_flowering))
                {
                    Assert.IsTrue(NotRecorded(pl.note), s.id + ": no pollinator state, so the note must say 'not recorded'");
                    continue;
                }
                CollectionAssert.Contains(States, pl.visitors_when_flowering, s.id + ": state must be none/few/some/many");
                Assert.IsNotEmpty(pl.cards, s.id + ": a state needs cards");
                Assert.IsNotEmpty(pl.groups, s.id + ": a state names the visitor groups");
                Assert.IsTrue(pl.basis.Contains("game convention") || pl.basis.Contains("SPC-"), s.id + ": basis must say it is a convention or cite a card");
            }
        }

        [Test]
        public void MissingFloweringMonths_AreMarkedNotRecorded_AndPresentOnesAreValid()
        {
            foreach (Species s in Load().species)
            {
                Flowering f = s.flowering;
                Assert.IsNotNull(f, s.id + ": flowering block");
                if (f.months == null || f.months.Length == 0)
                {
                    Assert.IsTrue(NotRecorded(f.note), s.id + ": no months, so the note must say 'not recorded' (never invent a season)");
                    continue;
                }
                Assert.IsTrue(f.months.All(m => m >= 1 && m <= 12), s.id + ": months are 1-12");
                CollectionAssert.AreEqual(f.months.OrderBy(m => m).ToArray(), f.months, s.id + ": months ascending");
                Assert.IsNotEmpty(f.cards, s.id + ": months need a card");
                Assert.IsTrue(f.level >= 1 && f.level <= 5, s.id + ": evidence level 1-5");
            }
        }

        [Test]
        public void FloweringMonths_AreExactlyTheRecordedOnes()
        {
            var expected = new Dictionary<string, int[]>
            {
                { "robinia_pseudoacacia", new[] { 5, 6 } },
                { "tilia", new[] { 6, 7 } },                       // SPC-016 (Reality 68f7d6a)
                { "styphnolobium_japonicum", new[] { 7, 8 } },     // SPC-016 over SPC-010 per EV-1
                { "fraxinus", new[] { 4 } },                       // SPC-016, SPC-017
                { "aesculus_hippocastanum", new[] { 4, 5 } },
                { "acer", new[] { 4, 5 } },
                { "tilia_tomentosa", new[] { 6, 7 } },             // SPC-018 (Reality 35ab153)
                { "celtis", new[] { 4, 5 } }                       // SPC-019
            };
            foreach (Species s in Load().species)
            {
                if (expected.ContainsKey(s.id)) CollectionAssert.AreEqual(expected[s.id], s.flowering.months, s.id);
                else Assert.IsTrue(s.flowering.months == null || s.flowering.months.Length == 0, s.id + ": months appeared that this test does not know; check the card (SPC-008/010/016/017/018/019)");
            }
        }

        [Test]
        public void Birds_AreNotRecordedAnywhere_SoNothingShows()
        {
            foreach (Species s in Load().species)
            {
                Assert.IsTrue(s.birds == null || string.IsNullOrEmpty(s.birds.state), s.id + ": a bird state appeared; add its card and a layer test first");
                Assert.IsTrue(s.birds != null && NotRecorded(s.birds.note), s.id + ": birds note must say 'not recorded'");
            }
        }

        [Test]
        public void Boar_HasADefaultState_ItsCards_AndTheOneStepRule()
        {
            Boar b = Load().street_links.boar;
            Assert.IsNotNull(b);
            CollectionAssert.Contains(States, b.state_default);
            CollectionAssert.IsSubsetOf(new[] { "FAUNA-014", "FAUNA-001" }, b.cards);
            Assert.IsNotEmpty(b.raises_visits, "the attractants the layer can react to");
            Assert.IsNotEmpty(b.raises_cards);
            StringAssert.Contains("one step", b.rule, "NS-2: one action moves a state at most one step");
            Assert.IsTrue(b.basis.Contains("game convention"), "the default state is a convention, not evidence");
        }
    }
}
