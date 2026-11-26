using System;
using System.Collections.Generic;
using System.Linq;
using HL.EditorTools.Species;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Edu3
{
    /// <summary>
    /// EDU-3 (USER-004, docs/edu/requests/EDU-3-street-interactions.md §7 tests 1, 2 (data part), 3, 4 (data part), 5, 6, 7, 8): the data
    /// file team/mechanics-street/street_interactions.json and the rules it must obey. Prices, storm size and boar chances are game
    /// balance: these tests check their RELATIONS (positive, between 0 and 1, fence lowers) and never a particular value. The evidence
    /// numbers (runoff shares, barrel volume) ARE checked, against their cards' ranges. The simulation tests (§7 2, 4, 9-11) need
    /// Build's code and are listed in team/test-design/EDU-3.md Part B.
    /// </summary>
    [Category("Edu3")]
    public sealed class StreetInteractionsDataTests
    {
        [Serializable] private sealed class Action { public string id, label_hu, requiresRole; public float hours = float.NaN, priceFt = float.NaN, priceFtPer10m2 = float.NaN; }
        [Serializable] private sealed class Number { public string name, unit, cardId; public float value = float.NaN; public float[] range; public int level; }
        [Serializable] private sealed class State { public string[] names, values, visitorsSeasons; public int stepPerDay; }
        [Serializable] private sealed class Balance
        {
            public string source;
            public float visitChanceBase = float.NaN, visitChancePerAttractant = float.NaN, fenceFactor = float.NaN, stormMm = float.NaN;
        }
        [Serializable] private sealed class Interaction { public string id, targetKind; public Action[] actions; public State state; public Number[] numbers; public Balance balance; public string[] cards, attractants; }
        [Serializable] private sealed class Switches { public string O1, O3; }
        [Serializable] private sealed class Kertemben { public string cardId; public float minPlotM2; public string[] criteria; }
        [Serializable] private sealed class Rewards { public Kertemben kertemben; }
        [Serializable] private sealed class Data { public int version; public Switches switches; public Interaction[] interactions; public Rewards rewards; }

        private const string Path = "team/mechanics-street/street_interactions.json";
        private static string Text() { return EduDataKit.Read(Path); }
        private static Data Load()
        {
            Data d = JsonUtility.FromJson<Data>(Text());
            Assert.IsNotNull(d); Assert.IsNotEmpty(d.interactions, "no interactions in " + Path);
            return d;
        }
        private static Interaction Find(Data d, string id) { return d.interactions.First(i => i.id == id); }

        // ------------------------------------------------------------------ test 1: numbers carry a real card, level and a card range

        [Test]
        public void Numbers_EachHasAnExistingCardALevelAndItsValueInsideItsRange()
        {
            HashSet<string> known = EduDataKit.CardIds();
            int count = 0;
            foreach (Interaction i in Load().interactions)
                foreach (Number n in i.numbers ?? new Number[0])
                {
                    count++;
                    Assert.IsTrue(known.Contains(n.cardId), i.id + "/" + n.name + ": card " + n.cardId + " does not exist (NS-3)");
                    Assert.IsTrue(n.level >= 1 && n.level <= 5, i.id + "/" + n.name + ": evidence level 1-5 (EV-1)");
                    Assert.AreEqual(2, n.range.Length, n.name + ": range is [low, high]");
                    Assert.GreaterOrEqual(n.value, n.range[0], n.name + " below its card range");
                    Assert.LessOrEqual(n.value, n.range[1], n.name + " above its card range");
                    Assert.IsFalse(string.IsNullOrEmpty(n.unit), n.name + ": unit");
                }
            Assert.Greater(count, 5, "set-up: numbers not read");
        }

        [Test]
        public void RunoffShares_AreInsideTheirCardRanges()
        {
            // EDU-3 §7 test 1: 0.80-0.90 asphalt (HOME-017), 0.7 paving on sand, 0.3 gravel, 0.1 grass-grid (WATER-014), 0.10-0.15 unpaved (HOME-017)
            Number[] n = Find(Load(), "rainwater").numbers;
            Func<string, float> v = name => n.First(x => x.name == name).value;
            Assert.That(v("runoff_asphalt"), Is.InRange(0.80f, 0.90f));
            Assert.AreEqual(0.7f, v("runoff_paving_on_sand"), 0.0001f);
            Assert.AreEqual(0.3f, v("runoff_gravel"), 0.0001f);
            Assert.AreEqual(0.1f, v("runoff_grassgrid"), 0.0001f);
            Assert.That(v("runoff_unpaved"), Is.InRange(0.10f, 0.15f));
            Assert.AreEqual(300f, v("barrel_volume"), 0.0001f, "HOME-021: the barrel holds 300 L");
            Assert.AreEqual("HOME-021", n.First(x => x.name == "barrel_volume").cardId);
        }

        [Test]
        public void EveryCardListedOnAnInteraction_Exists()
        {
            HashSet<string> known = EduDataKit.CardIds();
            foreach (Interaction i in Load().interactions)
                foreach (string c in i.cards ?? new string[0]) Assert.IsTrue(known.Contains(c), i.id + ": card " + c + " does not exist");
        }

        // ------------------------------------------------------------------ test 3: runoff arithmetic (spec's rule, applied to the data's numbers)

        /// <summary>The §2.2 rule as the spec states it: litres = mm x m2 x share. A reference for the spec's own examples; Build's function is tested against the same examples in Part B.</summary>
        private static float RunoffLitres(float mm, float areaM2, float share) { return mm * areaM2 * share; }

        [Test]
        public void RunoffExamples_OfTheSpec_FollowFromTheDataNumbers()
        {
            Data d = Load();
            float mm = d.interactions.First(i => i.id == "rainwater").balance.stormMm;
            Number[] n = Find(d, "rainwater").numbers;
            float asphalt = n.First(x => x.name == "runoff_asphalt").value, grid = n.First(x => x.name == "runoff_grassgrid").value;
            float barrel = n.First(x => x.name == "barrel_volume").value;
            Assert.AreEqual(425f, RunoffLitres(mm, 50f, asphalt), 0.01f, "50 m2 asphalt yard (spec §7 test 3)");
            Assert.AreEqual(50f, RunoffLitres(mm, 50f, grid), 0.01f, "the same yard after grass-grid unsealing");
            Assert.AreEqual(200f, Mathf.Min(barrel, mm * 20f), 0.01f, "a 20 m2 roof fills the barrel to 200 L");
            Assert.AreEqual(300f, Mathf.Min(barrel, mm * 40f), 0.01f, "a 40 m2 roof caps at 300 L");
            Assert.AreEqual(100f, mm * 40f - Mathf.Min(barrel, mm * 40f), 0.01f, "and 100 L go to the drain");
        }

        // ------------------------------------------------------------------ mowing state (data part of test 2)

        [Test]
        public void Mowing_HasThreeOrderedStates_TargetsByRegime_OneStepPerDay_NoAutumnVisitors()
        {
            Interaction m = Find(Load(), "mowing");
            CollectionAssert.AreEqual(new[] { "kevés", "néhány", "sok" }, m.state.values, "NS-2 words, ordered few < some < many");
            CollectionAssert.AreEquivalent(new[] { "flowering", "visitors" }, m.state.names);
            Assert.AreEqual(1, m.state.stepPerDay, "NS-2: a state moves at most one step per day");
            CollectionAssert.DoesNotContain(m.state.visitorsSeasons, "autumn", "autumn days show no visitors (EDU-3 §2.1)");
            string t = Text();
            Assert.That(t, Does.Match("\"mow_all\"\\s*:\\s*\"kevés\""));
            Assert.That(t, Does.Match("\"mow_mosaic\"\\s*:\\s*\"néhány\""));
            Assert.That(t, Does.Match("\"mow_none\"\\s*:\\s*\"sok\""));
            Assert.AreEqual(0f, m.actions.First(a => a.id == "mow_none").hours, "leaving it takes no time");
            Assert.Greater(m.actions.First(a => a.id == "mow_all").hours, 0f);
        }

        // ------------------------------------------------------------------ test 4 (data part): boar chances are well-formed, not specific numbers

        [Test]
        public void BoarBalance_IsLabelledGameBalance_AndTheRelationsHold()
        {
            Balance b = Find(Load(), "boar_attractants").balance;
            Assert.AreEqual("game balance", b.source, "not an evidence value");
            Assert.That(b.visitChanceBase, Is.GreaterThan(0f).And.LessThan(1f), "base chance is a probability");
            Assert.Greater(b.visitChancePerAttractant, 0f, "each attractant raises the chance (FAUNA-006)");
            Assert.That(b.fenceFactor, Is.GreaterThan(0f).And.LessThan(1f), "a fence lowers the chance (FAUNA-006)");
            Interaction i = Find(Load(), "boar_attractants");
            Assert.AreEqual(3, i.attractants.Length, "fallen fruit, green waste, pet food");
        }

        [Test]
        public void BoarPopulation_NeverAppearsAsANumber_ExceptTheRemovalTotalOnTheTrapSign()
        {
            // NS-2: no population number. The one allowed figure is FAUNA-010's removal total, present episode only.
            Number[] n = Find(Load(), "boar_attractants").numbers;
            Assert.AreEqual(1, n.Length);
            Assert.AreEqual("FAUNA-010", n[0].cardId);
            Assert.That(Text(), Does.Match("\"episode\"\\s*:\\s*\"present only\""));
            StringAssert.DoesNotContain("population", Text().ToLowerInvariant(), "no population field in the data (NS-2)");
        }

        // ------------------------------------------------------------------ test 5: recognition rewards

        [Test]
        public void Recognition_PaysOnlyTwoAndThreeCriteria_NeverTheHundredThousandTier_AndNeedsFiftySquareMetres()
        {
            string t = Text();
            Assert.AreEqual(25000f, EduDataKit.NumberAfter(t, "\"vouchersFt\"", "2"), "FLORA-021 amount for 2 criteria");
            Assert.AreEqual(50000f, EduDataKit.NumberAfter(t, "\"vouchersFt\"", "3"), "FLORA-021 amount for 3 criteria");
            Assert.IsTrue(float.IsNaN(EduDataKit.NumberAfter(t, "\"vouchersFt\"", "1")), "1 criterion pays nothing");
            Assert.IsTrue(float.IsNaN(EduDataKit.NumberAfter(t, "\"vouchersFt\"", "4")), "no 4-criteria tier");
            Assert.That(t, Does.Not.Match("\"vouchersFt\"[^}]*100000"), "the 100,000 Ft tier is not given");
            Rewards r = Load().rewards;
            Assert.AreEqual(50f, r.kertemben.minPlotM2, "FLORA-021: at least 50 m2 of natural soil");
            Assert.AreEqual(3, r.kertemben.criteria.Length, "the three criteria the game models");
            Assert.IsTrue(EduDataKit.CardIds().Contains(r.kertemben.cardId));
        }

        // ------------------------------------------------------------------ tests 6-8: words, money, no feeding

        private static IEnumerable<string> AllLabels(Data d) { return d.interactions.SelectMany(i => i.actions).Select(a => a.label_hu); }

        [Test]
        public void Labels_ContainNoInstructionOrJudgementWord()
        {
            var bad = new List<string>();
            foreach (string l in AllLabels(Load()))
            {
                string w = SpeciesImporter.ForbiddenIn(l);
                if (w != null) bad.Add("'" + w + "' in \"" + l + "\"");
            }
            Assert.IsEmpty(bad, "EDU-1 test 4 rule (no instruction, no judgement; CHARTER 1.3): " + string.Join("; ", bad.ToArray()));
        }

        [Test]
        public void PricesAndHours_AreNeverNegative_AndAllOtherActionsAreFree()
        {
            foreach (Interaction i in Load().interactions)
                foreach (Action a in i.actions)
                {
                    Assert.GreaterOrEqual(a.hours, 0f, a.id + ": hours");
                    float price = !float.IsNaN(a.priceFt) ? a.priceFt : a.priceFtPer10m2;
                    Assert.IsFalse(float.IsNaN(price), a.id + ": needs a price (0 if free)");
                    Assert.GreaterOrEqual(price, 0f, a.id + ": a negative price would pay the player (money never below 0 only if prices are not negative)");
                }
            Interaction rain = Find(Load(), "rainwater");
            Assert.Greater(rain.actions.First(a => a.id == "rain_barrel").priceFt, 0f, "the barrel costs money (§4)");
            Assert.AreEqual(0f, rain.actions.First(a => a.id == "water_from_barrel").priceFt, "watering from the barrel is free");
            Assert.Greater(rain.actions.First(a => a.id == "unseal_grassgrid").priceFtPer10m2, rain.actions.First(a => a.id == "unseal_gravel").priceFtPer10m2, "§4: grass-grid is dearer than gravel");
        }

        [Test]
        public void NoActionOffersToFeedAnAnimal()
        {
            // HOME-002: feeding wild animals is banned in District XII. Hungarian etet/eteted/etetem, English feed.
            foreach (Interaction i in Load().interactions)
                foreach (Action a in i.actions)
                {
                    string s = (a.id + " " + a.label_hu).ToLowerInvariant();
                    Assert.IsFalse(s.Contains("feed") || s.Contains("etet") || s.Contains("eleség"), a.id + ": feeding action");
                }
        }

        // ------------------------------------------------------------------ switches (owner choices are data, not code)

        [Test]
        public void OwnerSwitches_O1AndO3_ArePresentAndAB()
        {
            Switches s = Load().switches;
            CollectionAssert.Contains(new[] { "A", "B" }, s.O1);
            CollectionAssert.Contains(new[] { "A", "B" }, s.O3);
        }

        [Test]
        public void FenceCall_IsRoleRestrictedOnlyThroughTheSwitch()
        {
            Action a = Find(Load(), "boar_attractants").actions.First(x => x.id == "open_fence_call");
            StringAssert.Contains("O1", a.requiresRole, "the role limit must be tied to switch O1 (A = Green Office partner only)");
        }
    }
}
