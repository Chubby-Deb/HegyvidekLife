using System;
using System.Linq;
using System.Text.RegularExpressions;
using HL.EditorTools.Species;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Edu4
{
    /// <summary>
    /// EDU-4 (playable couple) data rules for team/mechanics-couple/couple.json, checked against the other data files.
    /// Runs without Build's code. Balance numbers (source "game balance") are checked for shape, not value, except the ones the
    /// request or GAME_SPEC state outright. Design: team/test-design/EDU-4.md. Category Edu4.
    /// </summary>
    [TestFixture, Category("Edu4")]
    public class CoupleDataTests
    {
        [Serializable] private class Partner { public string role, gender, givenNamePool; public string[] traitsFixed; public int ageStart; }
        [Serializable] private class Block { public string role, label_hu, source; public string[] days; public int from, to; }
        [Serializable] private class Lists { public string[] green_office, home, both; }
        [Serializable] private class Work { public string role, label_hu, source; public int payFt; public float hours; }
        [Serializable] private class Talk { public string label_hu, moodlet, source; public int fromHour, value, durationH; public float hours; }
        [Serializable] private class Switches { public string O1, O2, O3, C1; }
        [Serializable]
        private class Couple
        {
            public int version; public Switches switches; public Partner[] partners; public bool familyNameShared;
            public Block officeBlock; public Lists roleActions; public Work workFromHome; public int startRelationship; public Talk eveningTalk;
            public string greenOfficeBudgetRule;
        }
        [Serializable] private class Sw2 { public string O1, O2, O3; }
        [Serializable] private class SwHolder { public Sw2 switches; }

        private const string File = "team/mechanics-couple/couple.json";
        private Couple c;
        private string raw;

        [SetUp] public void Load() { raw = EduDataKit.Read(File); c = JsonUtility.FromJson<Couple>(raw); Assert.NotNull(c); Assert.NotNull(c.partners); }

        [Test]
        public void ExactlyTwoPartners_OneWomanHeadsTheGreenOffice_OneManRunsTheHome()
        {
            Assert.AreEqual(2, c.partners.Length);
            Partner she = c.partners.Single(p => p.role == "green_office"), he = c.partners.Single(p => p.role == "home");
            Assert.AreEqual("female", she.gender);
            Assert.AreEqual("male", he.gender);
            Assert.IsTrue(c.familyNameShared, "one shared family name (USER-009)");
        }

        [Test]
        public void Partners_AreAdults_AndPartnersOfAboutTheSameAge()
        {
            foreach (Partner p in c.partners) Assert.GreaterOrEqual(p.ageStart, 18, p.role);
            Assert.LessOrEqual(Math.Abs(c.partners[0].ageStart - c.partners[1].ageStart), 10, "a couple (tolerance, not a game fact)");
        }

        [Test]
        public void Switches_O1AndO3_AgreeWithTheOtherDataFiles_O2WithEpisodes_C1IsAorB()
        {
            Assert.AreEqual("A", c.switches.O1, "O1 decided by the owner 2026-12-08");
            Sw2 npc = JsonUtility.FromJson<SwHolder>(EduDataKit.Read("team/mechanics-npc/neighbour_situations.json")).switches;
            Sw2 street = JsonUtility.FromJson<SwHolder>(EduDataKit.Read("team/mechanics-street/street_interactions.json")).switches;
            Assert.AreEqual(c.switches.O1, npc.O1); Assert.AreEqual(c.switches.O1, street.O1);
            Assert.AreEqual(c.switches.O3, npc.O3); Assert.AreEqual(c.switches.O3, street.O3);
            Assert.AreEqual(c.switches.O2, Regex.Match(EduDataKit.Read("team/mechanics-episodes/episodes.json"), "\"O2\"\\s*:\\s*\"([AB])\"").Groups[1].Value, "O2 is one switch in two files");
            Assert.That(c.switches.C1, Is.EqualTo("A").Or.EqualTo("B"));
            Assert.That(c.switches.O2, Is.EqualTo("A").Or.EqualTo("B"));
            Assert.That(c.switches.O3, Is.EqualTo("A").Or.EqualTo("B"));
        }

        [Test]
        public void RoleActions_AreThreeDisjointLists_GreenOfficeOnesAreHers_HomeOnesAreHis()
        {
            var all = c.roleActions.green_office.Concat(c.roleActions.home).Concat(c.roleActions.both).ToList();
            Assert.AreEqual(all.Count, all.Distinct().Count(), "an action is in one list only");
            CollectionAssert.AreEquivalent(new[] { "open_fence_call", "invite_scheme", "council_session" }, c.roleActions.green_office, "only she opens the fence call, invites to a scheme, attends the council (EDU-4 2)");
            CollectionAssert.AreEquivalent(new[] { "work_from_home" }, c.roleActions.home);
            Assert.IsFalse(c.roleActions.both.Any(a => a == "open_fence_call" || a == "invite_scheme"), "he cannot do the Green Office actions (EDU-4 3)");
        }

        [Test]
        public void EveryStreetAction_IsInTheCoupleLists_AndTheListedOnesExist()
        {
            string street = EduDataKit.Read("team/mechanics-street/street_interactions.json");
            var streetIds = Regex.Matches(street, "\"id\"\\s*:\\s*\"([a-z_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            var coupleIds = c.roleActions.green_office.Concat(c.roleActions.both).ToList();
            foreach (string a in c.roleActions.both.Where(x => x != "ask" && x != "help"))
                CollectionAssert.Contains(streetIds, a, a + " is an EDU-3 action");
            CollectionAssert.Contains(streetIds, "open_fence_call");
            foreach (string id in new[] { "mow_all", "mow_mosaic", "mow_none", "rain_barrel", "unseal_gravel", "unseal_grassgrid", "water_from_barrel", "collect_fruit", "remove_green_waste", "take_bowl_in" })
                CollectionAssert.Contains(coupleIds, id, "EDU-3 household action " + id + " is available to a partner");
            CollectionAssert.Contains(c.roleActions.both, "ask"); CollectionAssert.Contains(c.roleActions.both, "help");
        }

        [Test]
        public void InviteAndCouncil_PointAtRealThings()
        {
            Assert.IsTrue(Regex.IsMatch(EduDataKit.Read("team/mechanics-npc/neighbour_situations.json"), "\"scheme\"\\s*:\\s*\"(fence_grant|kertemben)\""), "invite_scheme needs schemes in the neighbour data");
            Assert.IsTrue(EduDataKit.Read("team/mechanics-episodes/episodes.json").Contains("\"council_session\""), "council_session is an event in episodes.json");
        }

        [Test]
        public void OfficeBlock_IsHers_OnSpringAndAutumnDays_InsideOneDay_WithItsLabel()
        {
            Assert.AreEqual("green_office", c.officeBlock.role);
            CollectionAssert.AreEquivalent(new[] { "spring", "autumn" }, c.officeBlock.days, "spring and autumn days only (summer is the storm day)");
            Assert.That(c.officeBlock.from, Is.InRange(0, 23));
            Assert.That(c.officeBlock.to, Is.InRange(1, 24));
            Assert.Less(c.officeBlock.from, c.officeBlock.to);
            Assert.AreEqual("A Zöld Irodában", c.officeBlock.label_hu);
            Assert.IsNotEmpty(c.officeBlock.source, "an invented value carries its source note (PROV-1)");
            Assert.Less(c.officeBlock.to, c.eveningTalk.fromHour, "she is back before the evening talk");
        }

        [Test]
        public void WorkFromHome_IsHis_AndPaysWhatGameSpecSays()
        {
            Assert.AreEqual("home", c.workFromHome.role);
            Assert.AreEqual("Otthonról dolgozom", c.workFromHome.label_hu);
            Assert.AreEqual(6000, c.workFromHome.payFt, "GAME_SPEC 5.5: 6,000 Ft per session");
            Assert.AreEqual(2f, c.workFromHome.hours, 1e-3f, "per 2-hour session (GAME_SPINE 7a)");
            StringAssert.Contains("GAME_SPEC", c.workFromHome.source);
        }

        [Test]
        public void EveningTalk_IsAfterWork_PositiveMoodlet_WithLabelAndSource()
        {
            Assert.AreEqual("Megbeszéljük a napot", c.eveningTalk.label_hu);
            Assert.AreEqual("Megbeszéltük", c.eveningTalk.moodlet);
            Assert.Greater(c.eveningTalk.value, 0, "a positive moodlet");
            Assert.Greater(c.eveningTalk.durationH, 0);
            Assert.That(c.eveningTalk.fromHour, Is.InRange(17, 23));
            Assert.Greater(c.eveningTalk.hours, 0f);
            Assert.IsNotEmpty(c.eveningTalk.source);
        }

        [Test]
        public void StartRelationship_IsPartners_AndTheBudgetRuleIsBud1()
        {
            Assert.That(c.startRelationship, Is.InRange(60, 100), "partners start as close friends or better");
            StringAssert.Contains("BUD-1", c.greenOfficeBudgetRule);
            StringAssert.Contains("never the household purse", c.greenOfficeBudgetRule);
            Assert.IsTrue(EduDataKit.Read("team/mechanics-episodes/episodes.json").Contains("\"greenOfficeBudget\""), "the envelope BUD-1 points to exists");
        }

        [Test]
        public void EveryLabelPlayersSee_HasNoInstructionWord()
        {
            foreach (string l in new[] { c.officeBlock.label_hu, c.workFromHome.label_hu, c.eveningTalk.label_hu, c.eveningTalk.moodlet })
            {
                string w = SpeciesImporter.ForbiddenIn(l);
                Assert.IsNull(w, "'" + l + "' contains forbidden word " + w);
            }
        }
    }
}
