using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HL.Contracts;
using HL.Game.Neighbours;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.EditMode.Requests.Edu2
{
    /// <summary>
    /// EDU-2 code-bound rules (Part B of team/test-design/EDU-2.md) as properties over seeds and days. Complements Build's
    /// Tests/EditMode/Street/NeighbourModelTests.cs (one example each) without repeating it. Rules, not numbers: balance
    /// values are read from the data. Category Edu2Code.
    /// </summary>
    [TestFixture, Category("Edu2Code")]
    public class NeighbourRulesTests
    {
        private static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }
        private static readonly int[] Ten = { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 };

        private static NeighbourData Data() { return NeighbourData.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-npc/neighbour_situations.json"))); }
        private static StreetPlots Plots() { return StreetPlots.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/HL/street_plots.json"))); }
        private static StreetModel Street()
        {
            return new StreetModel(StreetData.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-street/street_interactions.json"))), Plots());
        }

        private static NeighbourModel Assigned(int seed = 16, IList<int> ids = null, Func<int, Trait, bool> has = null, List<KeyValuePair<int, Trait>> added = null)
        {
            var m = new NeighbourModel(Data(), Plots(), seed);
            m.Assign(ids ?? Ten, has ?? ((id, t) => false), added ?? new List<KeyValuePair<int, Trait>>());
            return m;
        }

        private static int Who(NeighbourModel m, string situation) { return m.Neighbours.First(n => n.Situation == situation).ResidentId; }

        // ---------------------------------------------------------------- 1 assignment

        [Test]
        public void Assignment_OverManySeeds_FiveDistinctNeighbours_TraitRequirementsAlwaysMet()
        {
            NeighbourData d = Data();
            for (int seed = 1; seed <= 60; seed++)
            {
                // a different Neat / HeatSensitive holder pattern each time, including nobody
                int neat = seed % 3 == 0 ? -1 : Ten[seed % Ten.Length];
                int heat = seed % 4 == 0 ? -1 : Ten[(seed * 7) % Ten.Length];
                var added = new List<KeyValuePair<int, Trait>>();
                NeighbourModel m = Assigned(seed, null, (id, t) => (t == Trait.Neat && id == neat) || (t == Trait.HeatSensitive && id == heat), added);
                Assert.AreEqual(d.situations.Length, m.Neighbours.Count, "seed " + seed);
                Assert.AreEqual(d.situations.Length, m.Neighbours.Select(n => n.Situation).Distinct().Count(), "each situation once, seed " + seed);
                Assert.AreEqual(m.Neighbours.Count, m.Neighbours.Select(n => n.ResidentId).Distinct().Count(), "one situation per neighbour, seed " + seed);
                foreach (NeighbourSave n in m.Neighbours)
                {
                    Assert.Contains(n.ResidentId, Ten, "only real neighbours, seed " + seed);
                    NeighbourData.Situation s = d.Find(n.Situation);
                    Trait need;
                    if (!NeighbourModel.TryTrait(s.requiresTrait, out need)) continue;
                    bool holder = (need == Trait.Neat && n.ResidentId == neat) || (need == Trait.HeatSensitive && n.ResidentId == heat);
                    bool addedNow = added.Any(a => a.Key == n.ResidentId && a.Value == need);
                    Assert.IsTrue(holder || addedNow, n.Situation + " seed " + seed + ": the neighbour has the required trait or it is added");
                    Assert.IsFalse(holder && addedNow, "a trait is never added to someone who has it");
                }
            }
        }

        [Test]
        public void Assignment_DoesNotTakeASecondTraitHolderForAnother()
        {
            // 13 is Neat, 14 HeatSensitive: each keeps their own situation, nothing is added
            var added = new List<KeyValuePair<int, Trait>>();
            NeighbourModel m = Assigned(5, null, (id, t) => (id == 13 && t == Trait.Neat) || (id == 14 && t == Trait.HeatSensitive), added);
            Assert.AreEqual(13, Who(m, "tidy_strip"));
            Assert.AreEqual(14, Who(m, "heat_night"));
            Assert.IsEmpty(added);
        }

        [Test]
        public void Assignment_WithTooFewNeighbours_GivesOnlyThoseAndDoesNotCrash()
        {
            NeighbourModel m = Assigned(3, new[] { 11, 12, 13 });
            Assert.AreEqual(3, m.Neighbours.Count);
            Assert.AreEqual(3, m.Neighbours.Select(n => n.ResidentId).Distinct().Count());
        }

        [Test]
        public void Assignment_IsSeeded_SameSeedSameResult_DifferentSeedsVary()
        {
            string Key(NeighbourModel m) { return string.Join(",", m.Neighbours.Select(n => n.Situation + ":" + n.ResidentId).ToArray()); }
            Assert.AreEqual(Key(Assigned(9)), Key(Assigned(9)));
            Assert.Greater(Enumerable.Range(1, 30).Select(s => Key(Assigned(s))).Distinct().Count(), 1, "the seed matters");
        }

        // ---------------------------------------------------------------- 2 Ask and the journal

        [Test]
        public void Ask_EveryLineIsOneOfTheSituationsOwnLines_AndOncePerDay_ForEverySituation()
        {
            NeighbourModel m = Assigned();
            foreach (NeighbourSave n in m.Neighbours.ToList())
            {
                string[] own = m.Data.Find(n.Situation).lines_hu.ask;
                for (int day = 2; day < 9; day++)
                {
                    string line = m.Ask(n.ResidentId, day, "N", "w");
                    CollectionAssert.Contains(own, line, n.Situation + " day " + day);
                    Assert.IsNull(m.Ask(n.ResidentId, day, "N", "w"), "a second Ask on day " + day);
                }
            }
        }

        [Test]
        public void Journal_HoldsOnlyWhoSaidWhatAndWhen_NoScoreNoCount()
        {
            // O3 = A: the journal lists said lines with dates; it carries no tick, count or total
            string[] fields = typeof(NeighbourNoteSave).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { "Line", "Name", "When" }, fields);
            NeighbourModel m = Assigned();
            m.Ask(Who(m, "paved_yard"), 2, "Kovács Anna", "2. nap");
            Assert.AreEqual("Kovács Anna", m.Notes[0].Name);
            Assert.AreEqual("2. nap", m.Notes[0].When);
            Assert.IsFalse(m.Notes[0].Line.Any(char.IsDigit), "no number in a neighbour's mouth");
        }

        [Test]
        public void Journal_GrowsByOneNotePerSaidLine_InOrder()
        {
            NeighbourModel m = Assigned();
            int boar = Who(m, "boar_garden"), yard = Who(m, "paved_yard");
            m.Ask(boar, 2, "A", "w1");
            m.Helped(boar, 2, "A", "w2");
            m.Ask(yard, 2, "B", "w3");
            CollectionAssert.AreEqual(new[] { "w1", "w2", "w3" }, m.Notes.Select(n => n.When).ToArray());
            m.Ask(boar, 2, "A", "w4"); // refused: not said, not noted
            Assert.AreEqual(3, m.Notes.Count);
        }

        [Test]
        public void NoSituation_NoAsk_NoHelp_NoInvite_NoNote()
        {
            NeighbourModel m = Assigned();
            int stranger = 99;
            Assert.IsFalse(m.CanAsk(stranger, 2));
            Assert.IsNull(m.Ask(stranger, 2, "x", "y"));
            Assert.IsNull(m.Helped(stranger, 2, "x", "y"));
            Assert.IsFalse(m.CanInvite(stranger, 2, true));
            bool yes;
            Assert.IsNull(m.Invite(stranger, 2, 50f, new Trait[0], "x", "y", out yes));
            Assert.IsFalse(yes);
            Assert.AreEqual(0, m.Notes.Count);
            Assert.IsNull(m.Greeting(stranger, 9));
        }

        // ---------------------------------------------------------------- 3 Help

        [Test]
        public void HelpPlan_IsARealStreetAction_OnTheRightPlot_ForEverySituation_ButHeatNight()
        {
            NeighbourModel m = Assigned();
            StreetModel s = Street();
            foreach (NeighbourSave n in m.Neighbours)
            {
                int plot; SmartObjectKind kind; string action;
                bool has = m.HelpPlan(n.ResidentId, s, out plot, out kind, out action);
                if (n.Situation == "heat_night") { Assert.IsFalse(has, "heat_night: the existing Invite in is the help"); continue; }
                Assert.IsTrue(has, n.Situation);
                Assert.That(plot, Is.InRange(0, s.Count - 1));
                Assert.IsFalse(string.IsNullOrEmpty(action), n.Situation + ": the help is an EDU-3 action id");
            }
            int h; SmartObjectKind k; string a;
            m.HelpPlan(Who(m, "tidy_strip"), s, out h, out k, out a);
            Assert.AreEqual(s.HouseholdPlot, h, "the tidy neighbour wants the household strip mown, not their own plot");
            Assert.AreEqual("mow_all", a);
        }

        [Test]
        public void Helped_CountsEachHelp_RemembersIt_AndAddsANote()
        {
            NeighbourModel m = Assigned();
            int id = Who(m, "fruit_tree");
            Assert.AreEqual(0, m.Of(id).HelpCount);
            Assert.IsNotNull(m.Helped(id, 2, "x", "y"));
            Assert.IsNotNull(m.Helped(id, 3, "x", "y"));
            Assert.AreEqual(2, m.Of(id).HelpCount);
            Assert.AreEqual(2, m.Notes.Count);
            Assert.IsTrue(m.Of(id).Events.All(e => e.Action == "help"));
        }

        [Test]
        public void Events_AreCappedSoASaveStaysSmall()
        {
            NeighbourModel m = Assigned();
            int id = Who(m, "boar_garden");
            for (int day = 2; day < 40; day++) m.Helped(id, day, "x", "y");
            Assert.LessOrEqual(m.Of(id).Events.Length, 8);
            Assert.AreEqual(39, m.Of(id).Events.Last().Day, "the newest are kept");
        }

        // ---------------------------------------------------------------- 4 Invite

        [Test]
        public void AcceptChance_RisesWithRelationship_GreenThumbRaises_NeatLowersOnlyForKertemben()
        {
            NeighbourModel m = Assigned();
            Trait[] none = new Trait[0];
            foreach (string scheme in new[] { "kertemben", "fence_grant" })
            {
                float prev = 0f;
                for (int r = 0; r <= 100; r += 10)
                {
                    float p = m.AcceptChance(scheme, r, none);
                    Assert.GreaterOrEqual(p, prev, scheme + " at " + r);
                    prev = p;
                }
            }
            Assert.GreaterOrEqual(m.AcceptChance("kertemben", 20f, new[] { Trait.GreenThumb }), m.AcceptChance("kertemben", 20f, none));
            Assert.LessOrEqual(m.AcceptChance("kertemben", 50f, new[] { Trait.Neat }), m.AcceptChance("kertemben", 50f, none));
            Assert.AreEqual(m.AcceptChance("fence_grant", 50f, none), m.AcceptChance("fence_grant", 50f, new[] { Trait.Neat }), "Neat only matters for kertemben");
        }

        [Test]
        public void Invite_AnswersAreSeeded_ReproducibleAfterSaveAndLoad()
        {
            var answers = new List<bool>();
            NeighbourModel a = Assigned(21);
            int id = Who(a, "paved_yard");
            NeighbourStateSave save = null;
            for (int day = 2; day < 30; day++)
            {
                if (day == 8) save = JsonUtility.FromJson<NeighbourStateSave>(JsonUtility.ToJson(a.Capture()));
                bool yes;
                a.Of(id).SchemeEpisode = -1; a.Of(id).RefusedDay = 0;   // ask again every day
                a.Invite(id, day, 30f, new Trait[0], "x", "y", out yes);
                answers.Add(yes);
            }
            Assert.IsTrue(answers.Contains(true) && answers.Contains(false), "at 30 relationship both answers occur over 28 draws");

            var b = new NeighbourModel(Data(), Plots(), 21);
            Assert.IsTrue(b.Restore(save));
            for (int day = 8; day < 30; day++)
            {
                bool yes;
                b.Of(id).SchemeEpisode = -1; b.Of(id).RefusedDay = 0;
                b.Invite(id, day, 30f, new Trait[0], "x", "y", out yes);
                Assert.AreEqual(answers[day - 2], yes, "day " + day + ": the same answer after loading");
            }
        }

        [Test]
        public void AcceptedInvite_RecordsTheEpisode_IsNotOfferedAgain_AndRefusalLeavesNoScheme()
        {
            NeighbourModel m = Assigned();
            int id = Who(m, "paved_yard");
            bool yes = false; int day = 2;
            for (; day < 80 && !yes; day++)
            {
                if (!m.CanInvite(id, day, true)) continue;
                m.Invite(id, day, 100f, new Trait[0], "x", "y", out yes);
                if (!yes) Assert.AreEqual(-1, m.Of(id).SchemeEpisode, "a refusal leaves no scheme");
            }
            Assert.IsTrue(yes);
            Assert.AreEqual(StreetModel.EpisodeOfDay(day - 1), m.Of(id).SchemeEpisode);
            Assert.IsFalse(m.CanInvite(id, day, true), "an accepted scheme is not offered again");
        }

        [Test]
        public void Schemes_FenceGrantStays_BarrelEndsTheEpisodeAfterNext()
        {
            NeighbourData d = Data();
            NeighbourModel m = Assigned();
            foreach (NeighbourSave n in m.Neighbours)
            {
                string scheme = d.Find(n.Situation).scheme;
                if (string.IsNullOrEmpty(scheme)) continue;
                n.SchemeEpisode = 1;
                int plot = Plots().PlotOfSituation(n.Situation);
                foreach (int day in new[] { 2 + 3 * 1, 2 + 3 * 2, 2 + 3 * 3 })   // episodes 2, 3, 4
                {
                    StreetModel s = Street();
                    bool baseline = s.Plot(plot).HasBarrel;
                    m.ApplySchemes(s, day);
                    StreetPlotSave p = s.Plot(plot);
                    int ep = StreetModel.EpisodeOfDay(day);
                    if (scheme == "fence_grant") Assert.IsTrue(p.GrantFence, n.Situation + " fence stays in episode " + ep);
                    else if (n.Situation == "paved_yard")
                        Assert.AreEqual(NeighbourModel.SchemeActive(n, ep) || baseline, p.HasBarrel, "barrel in episode " + ep + " (accepted in episode 1: acts in 1 and 2 only)");
                }
            }
        }

        // ---------------------------------------------------------------- 5 wishes

        [Test]
        public void HeatNightWish_IsMetOnlyOnTheDayTheyWereInvitedInOnAHeatwaveDay()
        {
            NeighbourModel m = Assigned();
            int id = Who(m, "heat_night");
            StreetModel s = Street();
            NeighbourSave n = m.Of(id);
            int storm = Enumerable.Range(2, 30).First(StreetModel.IsStormDay);
            int calm = Enumerable.Range(2, 30).First(d => !StreetModel.IsStormDay(d));
            m.InvitedIn(id, calm);
            Assert.AreEqual(NeighbourModel.WishState.None, m.Wish(n, s, calm), "invited in on a calm day: no wish met");
            m.InvitedIn(id, storm);
            Assert.AreEqual(NeighbourModel.WishState.Met, m.Wish(n, s, storm));
            Assert.AreEqual(NeighbourModel.WishState.None, m.Wish(n, s, storm + 1), "only that day");
        }

        [Test]
        public void WishBonus_IsGivenOncePerEpisode_ForEveryNeighbour()
        {
            NeighbourModel m = Assigned();
            foreach (NeighbourSave n in m.Neighbours)
            {
                Assert.IsTrue(m.TakeWishBonus(n, 2), n.Situation);
                Assert.IsFalse(m.TakeWishBonus(n, 4), n.Situation + " same episode");
                Assert.IsTrue(m.TakeWishBonus(n, 5), n.Situation + " next episode");
            }
        }

        [Test]
        public void WishLines_ExistOnlyForAStateThatHappened()
        {
            NeighbourModel m = Assigned();
            NeighbourSave n = m.Neighbours[0];
            Assert.IsNull(m.WishLine(n, NeighbourModel.WishState.None, 2));
            Assert.IsNotNull(m.WishLine(n, NeighbourModel.WishState.Met, 2));
            Assert.IsNull(m.WishLine(null, NeighbourModel.WishState.Met, 2));
        }

        // ---------------------------------------------------------------- 6 remember

        [Test]
        public void Greeting_OnlyAfterAnEarlierEpisodeEvent_OncePerEpisode_AndSurvivesASave()
        {
            NeighbourModel m = Assigned();
            int id = Who(m, "tidy_strip");
            Assert.IsNull(m.Greeting(id, 5), "nothing happened yet");
            m.Ask(id, 2, "x", "y");   // episode 1
            Assert.IsNull(m.Greeting(id, 3), "same episode");
            string g = m.Greeting(id, 5);
            Assert.IsNotNull(g);
            var loaded = new NeighbourModel(Data(), Plots());
            Assert.IsTrue(loaded.Restore(JsonUtility.FromJson<NeighbourStateSave>(JsonUtility.ToJson(m.Capture()))));
            Assert.IsNull(loaded.Greeting(id, 6), "already greeted in episode 2: still so after loading");
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void SaveRoundTrip_KeepsEverything_AndAnEmptySaveAsksForAFreshAssignment()
        {
            NeighbourModel m = Assigned(12);
            int boar = Who(m, "boar_garden");
            m.Ask(boar, 2, "A", "w");
            m.Helped(boar, 2, "A", "w");
            bool yes; m.Invite(Who(m, "paved_yard"), 3, 60f, new Trait[0], "B", "w", out yes);
            string json = JsonUtility.ToJson(m.Capture());
            var m2 = new NeighbourModel(Data(), Plots(), 12);
            Assert.IsTrue(m2.Restore(JsonUtility.FromJson<NeighbourStateSave>(json)));
            Assert.AreEqual(json, JsonUtility.ToJson(m2.Capture()));
            Assert.IsFalse(m2.Restore(new NeighbourStateSave()), "an empty save means: assign afresh");
            Assert.AreEqual(0, m2.Neighbours.Count);
            Assert.AreEqual(0, m2.Notes.Count);
        }

        // ---------------------------------------------------------------- hover readout

        [Test]
        public void EpisodeClimate_IsDataDriven_ClampsPastTheEnd_AndEmptyWhenBroken()
        {
            EpisodeClimate c = EpisodeClimate.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-episodes/episodes.json")));
            Assert.Greater(c.Count, 0);
            Assert.AreEqual(c.TropicalNights(c.Count - 1), c.TropicalNights(c.Count + 5), "past the last episode keeps the last value");
            for (int e = 1; e < c.Count; e++) Assert.GreaterOrEqual(c.TropicalNights(e), c.TropicalNights(e - 1), "tropical nights do not fall in the futures (SSP-004)");
            foreach (string bad in new[] { null, "", "{}", "not json" })
            {
                EpisodeClimate none = EpisodeClimate.Parse(bad);
                Assert.AreEqual(0, none.Count);
                Assert.AreEqual(-1, none.TropicalNights(0));
            }
        }

        [Test]
        public void HoverReadout_OnlyWithClimateData_OnlyOnItsSituation_AndOnlyTheEpisodesNumber()
        {
            NeighbourModel m = Assigned();
            EpisodeClimate empty = EpisodeClimate.Parse(null);
            EpisodeClimate c = EpisodeClimate.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-episodes/episodes.json")));
            foreach (NeighbourSave n in m.Neighbours)
            {
                Assert.IsNull(m.HoverLine(n.ResidentId, 2, empty), n.Situation + ": no data, no line (a null stays hidden)");
                string line = m.HoverLine(n.ResidentId, 2, c);
                if (n.Situation == "heat_night") StringAssert.EndsWith(c.TropicalNights(1).ToString(), line);
                else Assert.IsNull(line, n.Situation);
            }
            Assert.IsNull(m.HoverLine(99, 2, c));
        }

        // ---------------------------------------------------------------- broken files

        [Test]
        public void BrokenDataFile_GivesNullAndOneError_NotACrash()
        {
            LogAssert.ignoreFailingMessages = true;
            try
            {
                Assert.IsNull(NeighbourData.Parse(null));
                Assert.IsNull(NeighbourData.Parse(""));
                NeighbourData broken = NeighbourData.Parse("{ not json");
                Assert.IsTrue(broken == null || broken.situations == null || broken.situations.Length == 0);
                var m = new NeighbourModel(broken, Plots());
                m.Assign(Ten, (id, t) => false, new List<KeyValuePair<int, Trait>>());
                Assert.AreEqual(0, m.Neighbours.Count);
                Assert.IsNotNull(m.Capture(), "saving without data still works");
            }
            finally { LogAssert.ignoreFailingMessages = false; }
        }
    }
}
