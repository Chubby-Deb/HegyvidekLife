using System;
using System.Linq;
using HL.EditorTools.Species;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.User005
{
    /// <summary>
    /// EDU-5 (trams) data rules for team/mechanics-trams/trams.json, checked against world.json, couple.json and the cards.
    /// Design: team/test-design/USER-005.md. Category User005. Values the data labels "game convention" (5 min wait, 2 min per
    /// pair, 3 h trip) are asserted only where docs/edu/requests/EDU-5-trams.md states them outright.
    /// </summary>
    [TestFixture, Category("User005")]
    public class TramsDataTests
    {
        [Serializable] private class Sw { public string T1, T2; }
        [Serializable] private class Ride { public float waitMin, minPerPairPassed, fareFt; public string provenance; }
        [Serializable] private class Pair { public string id; public float[] s; public string label_hu; }
        [Serializable] private class Labels { public string lineName, stopLabel_hu, provenance; public Pair[] stopPairs; }
        [Serializable] private class Commute { public string role, stopPair, leaveAt, offMapFrom, returnAt, provenance; }
        [Serializable] private class Trip { public string id, label_hu; public string[] cards; public float offMapHours; public int[] showAsRange; }
        [Serializable] private class Hover { public string[] stopCards; }
        [Serializable] private class Tr { public int version; public Sw switches; public Ride ride; public Labels labels; public Commute commute; public Trip[] trips; public Hover hover; public string tripProvenance; }
        [Serializable] private class Stop { public float s; public string side; }
        [Serializable] private class Street { public Stop[] tramStops; }
        [Serializable] private class World { public Street street; }
        [Serializable] private class Off { public string role; public int from, to; }
        [Serializable] private class Cp { public Off officeBlock; }

        private Tr t;

        [SetUp] public void Load() { t = JsonUtility.FromJson<Tr>(EduDataKit.Read("team/mechanics-trams/trams.json")); Assert.NotNull(t); Assert.NotNull(t.trips); }

        [Test]
        public void Switches_T1AndT2_AreAorB_AndT1AMeansNoNamesAndNoLine()
        {
            Assert.That(t.switches.T1, Is.EqualTo("A").Or.EqualTo("B"));
            Assert.That(t.switches.T2, Is.EqualTo("A").Or.EqualTo("B"));
            if (t.switches.T1 == "A")
            {
                Assert.IsTrue(string.IsNullOrEmpty(t.labels.lineName), "TRAM-1: no line number until a card exists");
                foreach (Pair p in t.labels.stopPairs) Assert.IsTrue(string.IsNullOrEmpty(p.label_hu), "no stop name for pair " + p.id);
            }
            else RealNames_AreTheCardedOnes();
        }

        /// <summary>
        /// T1 = B (Reality carded the line and stops: research/cards/local_trams.json). BKK-001: the pairs from south to north are
        /// Kiss János altábornagy utca, Királyhágó tér, Kék Golyó utca. BKK-002: lines 59, 59A, 59B. The data cites both card ids.
        /// </summary>
        private void RealNames_AreTheCardedOnes()
        {
            string[] names = { "Kiss János altábornagy utca", "Királyhágó tér", "Kék Golyó utca" };
            for (int i = 0; i < 3; i++) StringAssert.Contains(names[i], t.labels.stopPairs[i].label_hu, "pair " + t.labels.stopPairs[i].id + " is named as BKK-001 says");
            Assert.IsFalse(string.IsNullOrEmpty(t.labels.lineName), "the line is named once BKK-002 exists");
            StringAssert.Contains("59", t.labels.lineName);
            string raw = EduDataKit.Read("team/mechanics-trams/trams.json");
            StringAssert.Contains("BKK-001", raw, "stop names cite their card");
            StringAssert.Contains("BKK-002", raw, "line names cite their card");
            Assert.IsTrue(EduDataKit.CardIds().Contains("BKK-001") && EduDataKit.CardIds().Contains("BKK-002"));
        }

        [Test]
        public void StopPairs_CoverExactlyTheSixStopsOfWorldJson_AsThreeOrderedPairs()
        {
            World w = JsonUtility.FromJson<World>(EduDataKit.Read("Assets/World/world.json"));
            float[] world = w.street.tramStops.Select(x => x.s).OrderBy(x => x).ToArray();
            float[] listed = t.labels.stopPairs.SelectMany(p => p.s).OrderBy(x => x).ToArray();
            Assert.AreEqual(world.Length, listed.Length);
            for (int i = 0; i < world.Length; i++) Assert.AreEqual(world[i], listed[i], 0.001f, "stop " + i);
            CollectionAssert.AreEqual(new[] { "south", "middle", "north" }, t.labels.stopPairs.Select(p => p.id).ToArray());
            foreach (Pair p in t.labels.stopPairs)
            {
                Assert.AreEqual(2, p.s.Length, p.id);
                Stop a = w.street.tramStops.First(x => Mathf.Abs(x.s - p.s[0]) < 0.01f), b = w.street.tramStops.First(x => Mathf.Abs(x.s - p.s[1]) < 0.01f);
                Assert.AreNotEqual(a.side, b.side, p.id + ": a pair is one stop on each side of the street");
            }
            for (int i = 1; i < t.labels.stopPairs.Length; i++)
                Assert.Greater(t.labels.stopPairs[i].s.Min(), t.labels.stopPairs[i - 1].s.Max(), "pairs are in order along the street");
        }

        [Test]
        public void Ride_FareIsZero_WaitAndPerPairArePositive_WithAProvenanceNote()
        {
            Assert.AreEqual(0f, t.ride.fareFt, "TRAM-2: a ride costs time, not money");
            Assert.AreEqual(5f, t.ride.waitMin, "EDU-5 2: wait 5 game minutes");
            Assert.AreEqual(2f, t.ride.minPerPairPassed, "EDU-5 2: 2 game minutes per stop pair passed");
            Assert.IsNotEmpty(t.ride.provenance, "PROV-1: an invented value carries its note");
        }

        [Test]
        public void Commute_IsTheGreenOfficePartners_ThroughTheMiddlePair_AndMatchesTheOfficeBlock()
        {
            Cp couple = JsonUtility.FromJson<Cp>(EduDataKit.Read("team/mechanics-couple/couple.json"));
            Assert.AreEqual(couple.officeBlock.role, t.commute.role);
            Assert.AreEqual("middle", t.commute.stopPair);
            Assert.IsTrue(t.labels.stopPairs.Any(p => p.id == t.commute.stopPair));
            Assert.AreEqual(TimeSpan.FromHours(couple.officeBlock.from), TimeSpan.Parse(t.commute.offMapFrom), "off the map when the office block starts");
            Assert.AreEqual(TimeSpan.FromHours(couple.officeBlock.to), TimeSpan.Parse(t.commute.returnAt), "back when the office block ends");
            TimeSpan leave = TimeSpan.Parse(t.commute.leaveAt), off = TimeSpan.Parse(t.commute.offMapFrom);
            Assert.Less(leave, off, "she walks to the stop before the block starts");
            Assert.IsNotEmpty(t.commute.provenance);
        }

        [Test]
        public void Trips_AreTheFourPlaces_EachWithItsOwnCards_ThreeHoursOffMap()
        {
            CollectionAssert.AreEquivalent(new[] { "pagony_raingarden", "diana_cistern", "istenhegyi_meadow", "janoshegy" }, t.trips.Select(x => x.id).ToArray());
            CollectionAssert.AreEquivalent(new[] { "WATER-001" }, t.trips.Single(x => x.id == "pagony_raingarden").cards);
            CollectionAssert.AreEquivalent(new[] { "WATER-003" }, t.trips.Single(x => x.id == "diana_cistern").cards);
            CollectionAssert.AreEquivalent(new[] { "FLORA-018", "INSECT-001" }, t.trips.Single(x => x.id == "istenhegyi_meadow").cards);
            CollectionAssert.AreEquivalent(new[] { "AGM6-001" }, t.trips.Single(x => x.id == "janoshegy").cards);
            foreach (Trip x in t.trips) Assert.AreEqual(3f, x.offMapHours, x.id + ": 3 game hours (EDU-5 3.2)");
            Assert.IsNotEmpty(t.tripProvenance);
        }

        [Test]
        public void JanosHegy_IsShownAsTheRangeThreeToFive_NeverASingleNumber()
        {
            Trip j = t.trips.Single(x => x.id == "janoshegy");
            CollectionAssert.AreEqual(new[] { 3, 5 }, j.showAsRange);
            foreach (Trip x in t.trips.Where(x => x.id != "janoshegy")) Assert.IsTrue(x.showAsRange == null || x.showAsRange.Length == 0, x.id);
        }

        [Test]
        public void EveryCardInTheTramData_Exists()
        {
            var known = EduDataKit.CardIds();
            foreach (string id in t.trips.SelectMany(x => x.cards).Concat(t.hover.stopCards).Concat(new[] { "WATER-007" }))
                Assert.IsTrue(known.Contains(id), id + " exists in research/cards");
            CollectionAssert.AreEquivalent(new[] { "HOME-016", "HOME-005" }, t.hover.stopCards);
        }

        [Test]
        public void TripPairs_ShowTheInfiltrationBanBesideTheRainGarden_WithNoComment()
        {
            string raw = EduDataKit.Read("team/mechanics-trams/trams.json");
            StringAssert.Contains("\"alsoShowCard\": \"WATER-007\"", raw);
            StringAssert.Contains("\"if\": [\"pagony_raingarden\"]", raw);
        }

        [Test]
        public void TramText_HasNoRouteClaimNoLineNumberNoDigitsInLabels_AndNoInstruction()
        {
            string[] texts = new[] { t.labels.stopLabel_hu }.Concat(t.trips.Select(x => x.label_hu)).ToArray();
            foreach (string s in texts)
            {
                Assert.IsNotEmpty(s);
                Assert.IsNull(SpeciesImporter.ForbiddenIn(s), "'" + s + "' has a forbidden word");
                StringAssert.DoesNotContain("járat", s.ToLowerInvariant());
                StringAssert.DoesNotContain("vonal", s.ToLowerInvariant(), "no line or route claim (TRAM-1)");
            }
            Assert.AreEqual("Villamosmegálló", t.labels.stopLabel_hu);
            if (t.switches.T1 == "A") Assert.IsFalse(t.labels.stopLabel_hu.Any(char.IsDigit), "no line number in the stop label");
        }
    }
}
