using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HL.EditorTools.Species;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Edu2
{
    /// <summary>
    /// EDU-2 (USER-003, docs/edu/requests/EDU-2-npc-interactions.md §7 tests 4 (accept-chance part), 7, 8 and the data side of 1, 2, 3, 6):
    /// team/mechanics-npc/neighbour_situations.json. Relationship deltas, moodlet sizes and accept chances are game balance: these tests
    /// check SIGNS and BOUNDS, never a particular value. The tests that need Build's code (assignment, Ask once a day, Help, invite,
    /// remember, journal) are in team/test-design/EDU-2.md Part B.
    /// </summary>
    [Category("Edu2")]
    public sealed class NeighbourSituationsDataTests
    {
        [Serializable] private sealed class Lines { public string[] ask, help_done, invite_yes, invite_no, remember, wish_met, wish_broken; }
        [Serializable] private sealed class Wish { public string interactionId, targetPlot, condition; }
        [Serializable] private sealed class Readout { public string quantity, rule, cardId; }
        [Serializable] private sealed class Situation
        {
            public string id, requiresTrait, scheme; public Wish wish; public string[] conflictsWith, cards; public Readout hoverReadout; public Lines lines_hu;
        }
        [Serializable] private sealed class Balance { public string source; public float askRelationship, helpRelationship, wishMetRelationship; }
        [Serializable] private sealed class Switches { public string O1, O3; }
        [Serializable] private sealed class Data { public Switches switches; public Balance balance; public Situation[] situations; }

        private const string Path = "team/mechanics-npc/neighbour_situations.json";
        private static string Text() { return EduDataKit.Read(Path); }
        private static Data Load()
        {
            Data d = JsonUtility.FromJson<Data>(Text());
            Assert.IsNotNull(d); Assert.IsNotEmpty(d.situations, "no situations in " + Path);
            return d;
        }

        private static IEnumerable<string> AllLines(Lines l)
        {
            return new[] { l.ask, l.help_done, l.invite_yes, l.invite_no, l.remember, l.wish_met, l.wish_broken }
                .Where(a => a != null).SelectMany(a => a);
        }

        // ------------------------------------------------------------------ shape

        [Test]
        public void FiveSituations_WithUniqueIds_TheSeedOfTheSpec()
        {
            Data d = Load();
            CollectionAssert.AreEquivalent(new[] { "heat_night", "boar_garden", "fruit_tree", "tidy_strip", "paved_yard" }, d.situations.Select(s => s.id).ToArray());
        }

        [Test]
        public void TraitRequirements_AreTheSpecsOnes()
        {
            Data d = Load();
            Assert.AreEqual("HeatSensitive", d.situations.First(s => s.id == "heat_night").requiresTrait);
            Assert.AreEqual("Neat", d.situations.First(s => s.id == "tidy_strip").requiresTrait);
            foreach (Situation s in d.situations.Where(s => s.id != "heat_night" && s.id != "tidy_strip"))
                Assert.IsTrue(string.IsNullOrEmpty(s.requiresTrait), s.id + " needs no trait");
        }

        [Test]
        public void EverySituation_CanBeAskedAndRemembered()
        {
            foreach (Situation s in Load().situations)
            {
                Assert.IsNotEmpty(s.lines_hu.ask, s.id + ": Ask needs a line (§2)");
                Assert.IsNotEmpty(s.lines_hu.remember, s.id + ": the next episode's greeting needs a remember line (§2, test 6)");
                Assert.IsNotEmpty(s.lines_hu.help_done, s.id + ": Help needs an answer line");
            }
        }

        [Test]
        public void InviteLines_ExistExactlyWhereASchemeIsLinked()
        {
            foreach (Situation s in Load().situations)
            {
                bool linked = !string.IsNullOrEmpty(s.scheme);
                if (linked) CollectionAssert.Contains(new[] { "fence_grant", "kertemben" }, s.scheme, s.id);
                Assert.AreEqual(linked, s.lines_hu.invite_yes != null && s.lines_hu.invite_yes.Length > 0, s.id + ": invite_yes");
                Assert.AreEqual(linked, s.lines_hu.invite_no != null && s.lines_hu.invite_no.Length > 0, s.id + ": invite_no");
            }
        }

        [Test]
        public void EveryWish_PointsToAnExistingEdu3ActionOrTheExistingSocial_AndHasItsReactionLine()
        {
            string street = EduDataKit.Read("team/mechanics-street/street_interactions.json");
            var ids = new HashSet<string>(Regex.Matches(street, "\"id\"\\s*:\\s*\"([a-z_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
            ids.Add("invite_in"); // the existing social, not an EDU-3 action
            foreach (Situation s in Load().situations)
            {
                if (string.IsNullOrEmpty(s.wish.interactionId)) continue; // fruit_tree: indifferent
                foreach (string part in s.wish.interactionId.Split('|'))
                    Assert.IsTrue(ids.Contains(part) || ids.Any(i => i.StartsWith(part)), s.id + ": wish action '" + part + "' is not in street_interactions.json");
                CollectionAssert.Contains(new[] { "self", "next", "street" }, s.wish.targetPlot, s.id);
                Assert.IsNotEmpty(s.lines_hu.wish_met, s.id + ": a wish that can be met needs a 'Végre!' line (§4)");
            }
            Assert.IsNotEmpty(Load().situations.First(s => s.id == "tidy_strip").lines_hu.wish_broken, "tidy_strip is the 'Bosszant' case (§4)");
        }

        [Test]
        public void Conflicts_ArePairedBothWays_WhereBothSidesAreSituations()
        {
            Data d = Load();
            var ids = new HashSet<string>(d.situations.Select(s => s.id));
            foreach (Situation s in d.situations)
                foreach (string c in s.conflictsWith ?? new string[0])
                    if (ids.Contains(c))
                        CollectionAssert.Contains(d.situations.First(x => x.id == c).conflictsWith, s.id, s.id + " conflicts with " + c + " but not the other way round");
            CollectionAssert.Contains(d.situations.First(s => s.id == "boar_garden").conflictsWith, "fruit_tree", "the spec's own example pair");
        }

        // ------------------------------------------------------------------ test 7 and 8: words, numbers, traceability

        [Test]
        public void Lines_ContainNoInstructionOrJudgementWord_AndNoNumber()
        {
            var bad = new List<string>();
            foreach (Situation s in Load().situations)
                foreach (string line in AllLines(s.lines_hu))
                {
                    string w = SpeciesImporter.ForbiddenIn(line);
                    if (w != null) bad.Add(s.id + ": '" + w + "' in \"" + line + "\"");
                    if (Regex.IsMatch(line, "\\d")) bad.Add(s.id + ": a number in \"" + line + "\" (NS-3: a number needs its card on the hover, not in a neighbour's mouth)");
                }
            Assert.IsEmpty(bad, string.Join("\n", bad.ToArray()));
        }

        [Test]
        public void Traceability_EveryCardAndHoverReadoutNamesAnExistingCard()
        {
            HashSet<string> known = EduDataKit.CardIds();
            foreach (Situation s in Load().situations)
            {
                Assert.IsNotEmpty(s.cards, s.id + ": cards");
                foreach (string c in s.cards) Assert.IsTrue(known.Contains(c), s.id + ": card " + c + " does not exist");
                if (s.hoverReadout != null && !string.IsNullOrEmpty(s.hoverReadout.quantity))
                {
                    Assert.IsTrue(known.Contains(s.hoverReadout.cardId), s.id + ": hoverReadout card " + s.hoverReadout.cardId + " does not exist");
                    CollectionAssert.Contains(s.cards, s.hoverReadout.cardId, s.id + ": the readout's card is also listed on the situation");
                }
            }
        }

        // ------------------------------------------------------------------ balance: signs and bounds only

        [Test]
        public void Balance_IsLabelledGameBalance_WithTheRightSigns()
        {
            string t = Text();
            Balance b = Load().balance;
            Assert.AreEqual("game balance", b.source);
            Assert.Greater(b.askRelationship, 0f, "Ask raises the relationship");
            Assert.Greater(b.helpRelationship, b.askRelationship, "Help is worth more than Ask (§2: +10 vs +3)");
            Assert.Greater(b.wishMetRelationship, 0f);
            Assert.Greater(EduDataKit.NumberAfter(t, "\"Segítettünk egymásnak\"", "value"), 0f, "helping is a good moodlet");
            Assert.Greater(EduDataKit.NumberAfter(t, "\"Végre!\"", "value"), 0f, "a met wish is a good moodlet");
            Assert.Less(EduDataKit.NumberAfter(t, "\"Bosszant\"", "value"), 0f, "a broken wish is a bad moodlet");
        }

        [Test]
        public void AcceptChance_StaysBetweenTheClampsForEveryRelationship_AndEveryTrait()
        {
            string t = Text();
            float bas = EduDataKit.NumberAfter(t, "\"accept\"", "base"), rel = EduDataKit.NumberAfter(t, "\"accept\"", "relWeight");
            float min = EduDataKit.NumberAfter(t, "\"accept\"", "min"), max = EduDataKit.NumberAfter(t, "\"accept\"", "max");
            Assert.AreEqual(0.05f, min, 0.0001f, "§4: clamped 0.05-0.95");
            Assert.AreEqual(0.95f, max, 0.0001f);
            Assert.Greater(rel, 0f, "a better relationship makes acceptance more likely");
            float green = EduDataKit.NumberAfter(t, "\"traitBonus\"", "GreenThumb"), neat = EduDataKit.NumberAfter(t, "\"traitBonus\"", "Neat:kertemben");
            Assert.Greater(green, 0f, "§4: Green-thumb raises the chance");
            Assert.Less(neat, 0f, "§4: Neat lowers the chance for 'Kertemben a természet'");
            foreach (float bonus in new[] { 0f, green, neat, green + neat })
                for (int r = 0; r <= 100; r += 5)
                {
                    float chance = Mathf.Clamp(bas + rel * r / 100f + bonus, min, max); // the §4 formula
                    Assert.That(chance, Is.InRange(0.05f, 0.95f));
                }
        }

        [Test]
        public void OwnerSwitches_O1AndO3_ArePresentAndAB()
        {
            Switches s = Load().switches;
            CollectionAssert.Contains(new[] { "A", "B" }, s.O1);
            CollectionAssert.Contains(new[] { "A", "B" }, s.O3);
        }

        [Test]
        public void TheTwoDataFiles_AgreeOnTheSwitches()
        {
            Assert.AreEqual(Regex.Match(EduDataKit.Read("team/mechanics-street/street_interactions.json"), "\"O1\"\\s*:\\s*\"(.)\"").Groups[1].Value, Load().switches.O1, "O1 differs between EDU-2 and EDU-3 data");
            Assert.AreEqual(Regex.Match(EduDataKit.Read("team/mechanics-street/street_interactions.json"), "\"O3\"\\s*:\\s*\"(.)\"").Groups[1].Value, Load().switches.O3, "O3 differs between EDU-2 and EDU-3 data");
        }
    }
}
