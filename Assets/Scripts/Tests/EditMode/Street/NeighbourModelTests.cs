using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.Game.Neighbours;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode
{
    /// <summary>EDU-2 §7 tests 1-6 on the neighbour state (<see cref="NeighbourModel"/>) with the real data and plot files.</summary>
    public sealed class NeighbourModelTests
    {
        private static readonly int[] Ids = { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 };

        private static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }

        private static NeighbourData Data(string o1 = null)
        {
            string json = File.ReadAllText(Path.Combine(Root, "team/mechanics-npc/neighbour_situations.json"));
            if (o1 != null) json = json.Replace("\"O1\": \"A\"", "\"O1\": \"" + o1 + "\"");
            NeighbourData d = NeighbourData.Parse(json);
            Assert.IsNotNull(d);
            return d;
        }

        private static StreetPlots Plots() { return StreetPlots.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/HL/street_plots.json"))); }

        private static StreetModel Street()
        {
            StreetData d = StreetData.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-street/street_interactions.json")));
            return new StreetModel(d, Plots());
        }

        private static NeighbourModel Assigned(out List<KeyValuePair<int, Trait>> added, string o1 = null)
        {
            var m = new NeighbourModel(Data(o1), Plots(), 16);
            added = new List<KeyValuePair<int, Trait>>();
            m.Assign(Ids, (id, t) => id == 13 && t == Trait.Neat, added);
            return m;
        }

        private static int Who(NeighbourModel m, string situation)
        {
            foreach (NeighbourSave n in m.Neighbours) if (n.Situation == situation) return n.ResidentId;
            Assert.Fail("no neighbour has " + situation);
            return 0;
        }

        [Test]
        public void T1_Assignment_FiveSituationsOnceEach_TraitsMetOrAdded()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            Assert.AreEqual(5, m.Neighbours.Count);
            var seen = new HashSet<string>(); var people = new HashSet<int>();
            foreach (NeighbourSave n in m.Neighbours) { Assert.IsTrue(seen.Add(n.Situation)); Assert.IsTrue(people.Add(n.ResidentId)); }
            Assert.AreEqual(13, Who(m, "tidy_strip"), "the Neat neighbour gets tidy_strip");
            Assert.AreEqual(1, added.Count, "nobody is HeatSensitive: the trait is added once");
            Assert.AreEqual(Trait.HeatSensitive, added[0].Value);
            Assert.AreEqual(Who(m, "heat_night"), added[0].Key);
            List<KeyValuePair<int, Trait>> again;
            NeighbourModel m2 = Assigned(out again);
            for (int i = 0; i < 5; i++) Assert.AreEqual(m.Neighbours[i].ResidentId, m2.Neighbours[i].ResidentId, "seeded");
        }

        [Test]
        public void T2_Ask_LineAndNote_OncePerDay()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            int id = Who(m, "boar_garden");
            Assert.IsTrue(m.CanAsk(id, 2));
            string line = m.Ask(id, 2, "Teszt Elek", "2. nap");
            Assert.AreEqual(m.Data.Find("boar_garden").lines_hu.ask[0], line);
            Assert.AreEqual(1, m.Notes.Count);
            Assert.AreEqual(line, m.Notes[0].Line);
            Assert.IsFalse(m.CanAsk(id, 2), "second Ask the same day is not offered");
            Assert.IsNull(m.Ask(id, 2, "Teszt Elek", "2. nap"));
            Assert.IsTrue(m.CanAsk(id, 3));
            Assert.IsFalse(m.CanAsk(99, 2), "no situation: no Ask");
        }

        [Test]
        public void T3_Help_BoarGarden_CollectsFruitOnTheNextPlot()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            StreetModel s = Street();
            int id = Who(m, "boar_garden");
            int plot; SmartObjectKind kind; string action;
            Assert.IsTrue(m.HelpPlan(id, s, out plot, out kind, out action));
            Assert.AreEqual("collect_fruit", action);
            Assert.AreEqual(SmartObjectKind.Attractant, kind);
            int own = Plots().PlotOfSituation("boar_garden");
            Assert.AreEqual(1, Mathf.Abs(plot - own), "the next plot");
            Assert.IsTrue(s.Plot(plot).Fruit, "fruit lies there before");
            Assert.AreEqual(NeighbourModel.WishState.None, m.Wish(m.Neighbours[IndexOf(m, id)], s, 2));
            s.Apply(plot, action);
            Assert.AreEqual(0, s.Plot(plot).Fruit ? 1 : 0);
            Assert.AreEqual(NeighbourModel.WishState.Met, m.Wish(m.Neighbours[IndexOf(m, id)], s, 2));
            Assert.IsNotNull(m.Helped(id, 2, "x", "y"));
            Assert.Greater(m.Data.HelpRelationship, m.Data.AskRelationship);
        }

        private static int IndexOf(NeighbourModel m, int id)
        {
            for (int i = 0; i < m.Neighbours.Count; i++) if (m.Neighbours[i].ResidentId == id) return i;
            return -1;
        }

        [Test]
        public void T4_Invite_ChanceClamped_GreenOfficeSwitch_SchemeCarriesOneEpisode()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            int yard = Who(m, "paved_yard");
            for (int r = 0; r <= 100; r += 10)
            {
                float p = m.AcceptChance("kertemben", r, new[] { Trait.GreenThumb, Trait.Neat });
                Assert.That(p, Is.InRange(m.Data.AcceptMin, m.Data.AcceptMax));
            }
            Assert.IsFalse(m.CanInvite(yard, 2, false), "O1 = A: only the Green Office partner");
            Assert.IsTrue(m.CanInvite(yard, 2, true));
            Assert.IsFalse(m.CanInvite(Who(m, "tidy_strip"), 2, true), "no scheme, no invite");
            Assert.IsFalse(m.CanInvite(Who(m, "fruit_tree"), 2, true), "fruit_tree has no scheme since the review (EDU-2 §9)");
            NeighbourModel b = Assigned(out added, "B");
            Assert.IsTrue(b.CanInvite(Who(b, "paved_yard"), 2, false), "O1 = B: either partner");

            bool accepted = false;
            for (int day = 2; day < 40 && !accepted; day++)
                if (m.CanInvite(yard, day, true)) m.Invite(yard, day, 100f, new Trait[0], "x", "y", out accepted);
            Assert.IsTrue(accepted, "a full relationship is accepted within some days");
            NeighbourSave n = m.Of(yard);
            int ep = n.SchemeEpisode;
            Assert.IsTrue(NeighbourModel.SchemeActive(n, ep));
            Assert.IsTrue(NeighbourModel.SchemeActive(n, ep + 1));
            Assert.IsFalse(NeighbourModel.SchemeActive(n, ep + 2));

            StreetModel s = Street();
            int plot = Plots().PlotOfSituation("paved_yard");
            Assert.IsFalse(s.Plot(plot).HasBarrel);
            NeighbourStateSave save = JsonUtility.FromJson<NeighbourStateSave>(JsonUtility.ToJson(m.Capture()));
            var loaded = new NeighbourModel(Data(), Plots(), 16);
            Assert.IsTrue(loaded.Restore(save));
            int nextEpisodeDay = 2 + 3 * ep; // first day of the next episode
            CollectionAssert.Contains(loaded.ApplySchemes(s, nextEpisodeDay), plot);
            Assert.IsTrue(s.Plot(plot).HasBarrel, "the invited neighbour has a barrel in the next episode");
        }

        [Test]
        public void T4c_FruitTree_KeepsCollecting_AfterOneHelp_AtFriend()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            StreetModel s = Street();
            int id = Who(m, "fruit_tree");
            int plot = Plots().PlotOfSituation("fruit_tree");
            int min = m.Data.Find("fruit_tree").keepsCollecting.relationshipMin;
            Assert.AreEqual(40, min);
            Assert.IsTrue(s.Plot(plot).Fruit);
            CollectionAssert.IsEmpty(m.ApplySchemes(s, 2, r => 100f), "no Help yet");
            m.Helped(id, 2, "x", "y");
            CollectionAssert.IsEmpty(m.ApplySchemes(s, 2, r => min - 1f), "below Friend");
            CollectionAssert.Contains(m.ApplySchemes(s, 2, r => min), plot);
            Assert.IsFalse(s.Plot(plot).Fruit);
            Assert.IsTrue(Plots().plots[plot].petBowl, "fruit_tree owns the pet bowl");
            NeighbourStateSave save = JsonUtility.FromJson<NeighbourStateSave>(JsonUtility.ToJson(m.Capture()));
            Assert.AreEqual(1, System.Array.Find(save.Neighbours, x => x.ResidentId == id).HelpCount, "help count is saved");
        }

        [Test]
        public void T7_HeatNight_Hover_ShowsEpisodeTropicalNights_FixedPerEpisode()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            EpisodeClimate c = EpisodeClimate.Parse(File.ReadAllText(Path.Combine(Root, "team/mechanics-episodes/episodes.json")));
            Assert.AreEqual(4, c.Count, "present + 2040/2060/2080");
            Assert.AreEqual("SSP2-4.5", c.Path);
            int id = Who(m, "heat_night");
            Assert.AreEqual("Évente várható trópusi éjszakák: 3", m.HoverLine(id, 1, c), "present: 1991-2020 baseline");
            Assert.AreEqual("Évente várható trópusi éjszakák: 10", m.HoverLine(id, 2, c), "2040, SSP2-4.5");
            Assert.AreEqual(m.HoverLine(id, 2, c), m.HoverLine(id, 4, c), "fixed within the episode");
            Assert.AreEqual("Évente várható trópusi éjszakák: 15", m.HoverLine(id, 5, c), "2060, SSP2-4.5");
            Assert.IsNull(m.HoverLine(Who(m, "tidy_strip"), 2, c), "no readout on other situations");
        }

        [Test]
        public void T4b_Refusal_AllowsAskingAgainNextDay()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            int id = Who(m, "paved_yard");
            for (int day = 2; day < 60; day++)
            {
                if (!m.CanInvite(id, day, true)) continue;
                bool yes;
                m.Invite(id, day, 0f, new[] { Trait.Neat }, "x", "y", out yes);
                if (yes) continue;
                Assert.IsFalse(m.CanInvite(id, day, true), "not again the same day");
                Assert.IsTrue(m.CanInvite(id, day + 1, true), "again next day");
                return;
            }
            Assert.Fail("never refused at the lowest chance");
        }

        [Test]
        public void T5_Conflict_TidyStrip_MowAllMeets_UnmownBothers_FlowersFollowEdu3()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            StreetModel s = Street();
            NeighbourSave tidy = m.Neighbours[IndexOf(m, Who(m, "tidy_strip"))];
            int h = s.HouseholdPlot;
            s.Apply(h, "mow_all");
            Assert.AreEqual(NeighbourModel.WishState.Met, m.Wish(tidy, s, 2));
            s.Apply(h, "mow_none");
            s.NewDay(2);
            Assert.AreEqual(StreetLevel.Nehany, s.Flowering(h), "the strip follows EDU-3");
            Assert.AreEqual(NeighbourModel.WishState.Broken, m.Wish(tidy, s, 2));
            Assert.IsNotNull(m.WishLine(tidy, NeighbourModel.WishState.Broken, 2));
            Assert.IsTrue(m.TakeWishBonus(tidy, 2));
            Assert.IsFalse(m.TakeWishBonus(tidy, 3), "once per episode");
        }

        [Test]
        public void T6_Remember_HelpInOneEpisode_GreetingInTheNext()
        {
            List<KeyValuePair<int, Trait>> added;
            NeighbourModel m = Assigned(out added);
            int id = Who(m, "boar_garden");
            m.Helped(id, 2, "x", "y");
            Assert.IsNull(m.Greeting(id, 3), "same episode: no greeting");
            string g = m.Greeting(id, 5);
            Assert.AreEqual(m.Data.Find("boar_garden").lines_hu.remember[0], g);
            Assert.IsNull(m.Greeting(id, 6), "once per episode");
        }

        [Test]
        public void MissingData_NoSituations_NoCrash()
        {
            var m = new NeighbourModel(null, Plots());
            m.Assign(Ids, (id, t) => false, new List<KeyValuePair<int, Trait>>());
            Assert.AreEqual(0, m.Neighbours.Count);
            Assert.IsFalse(m.CanAsk(11, 2));
            Assert.IsFalse(m.Restore(null));
        }
    }
}
