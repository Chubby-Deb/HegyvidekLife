using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Episodes
{
    /// <summary>
    /// Data rules for team/mechanics-episodes/episodes.json (Mechanics, GAME_SPINE 2, CLIM-1..5, BUD-1).
    /// Read-only; runs without Build's reader. Design: team/test-design/EPISODES.md. Category Episodes.
    /// </summary>
    [TestFixture, Category("Episodes")]
    public class EpisodesDataTests
    {
        private const string Path = "team/mechanics-episodes/episodes.json";
        private const string Mechanics = "docs/edu/MECHANICS.md";

        [Serializable] private class Day { public string season; public int month; public int day; public int startHour; public bool heatwaveCurve; public string[] events; }
        [Serializable] private class Variants { public Day[] A; public Day[] B; }
        [Serializable] private class Episode { public string id; public int year; public string label_hu; public Day[] days; public Variants variants; }
        [Serializable] private class Switches { public string O2; public string Q8; }
        [Serializable] private class Line { public string name; public long ft; public string cardId; public int level; }
        [Serializable] private class Budget { public long yearlyFt; public string label_hu; public string rule; public Line[] lines; public bool sameEveryEpisode; }
        [Serializable] private class Root { public int version; public Switches switches; public Episode[] episodes; public int gapYearsBetweenEpisodes; public Budget greenOfficeBudget; }

        private static readonly string[] KnownEvents = { "council_session", "boar_night_after", "storm_17h", "voucher_letter", "delivery_check" };
        private static readonly string[] Paths = { "SSP1-2.6", "SSP2-4.5", "SSP5-8.5" };

        private string raw;
        private Root root;

        [SetUp]
        public void Load()
        {
            raw = EduDataKit.Read(Path);
            root = JsonUtility.FromJson<Root>(raw);
            Assert.NotNull(root, "episodes.json parses");
        }

        private Episode Ep(string id) { return root.episodes.First(e => e.id == id); }

        /// <summary>Every day entry of an episode, both variants where present, with a label for messages.</summary>
        private IEnumerable<KeyValuePair<string, Day>> AllDays()
        {
            foreach (Episode e in root.episodes)
            {
                if (e.days != null) foreach (Day d in e.days) yield return new KeyValuePair<string, Day>(e.id, d);
                if (e.variants != null)
                {
                    if (e.variants.A != null) foreach (Day d in e.variants.A) yield return new KeyValuePair<string, Day>(e.id + "/A", d);
                    if (e.variants.B != null) foreach (Day d in e.variants.B) yield return new KeyValuePair<string, Day>(e.id + "/B", d);
                }
            }
        }

        private static string Season(int month) { return month >= 3 && month <= 5 ? "spring" : month >= 6 && month <= 8 ? "summer" : month >= 9 && month <= 11 ? "autumn" : "winter"; }

        [Test]
        public void Episodes_ArePresentThenTheThreeFutureYears()
        {
            Assert.AreEqual(1, root.version);
            CollectionAssert.AreEqual(new[] { "present", "e2040", "e2060", "e2080" }, root.episodes.Select(e => e.id).ToArray());
            CollectionAssert.AreEqual(new[] { 2026, 2040, 2060, 2080 }, root.episodes.Select(e => e.year).ToArray());
        }

        [Test]
        public void Prologue_OneSummerDayInVariantA_ThreeSeasonDaysInVariantB()
        {
            Episode p = Ep("present");
            Assert.AreEqual(1, p.variants.A.Length, "O2 = A: one-day prologue");
            Assert.AreEqual("summer", p.variants.A[0].season);
            Assert.IsTrue(p.variants.A[0].heatwaveCurve, "the July heatwave day");
            Assert.IsEmpty(p.variants.A[0].events ?? new string[0], "no storm or other event in the prologue");
            CollectionAssert.AreEqual(new[] { "spring", "summer", "autumn" }, p.variants.B.Select(d => d.season).ToArray(), "O2 = B: four equal 3-day episodes");
        }

        [Test]
        public void FutureEpisodes_HaveThreeDays_SpringSummerAutumn_InOrder()
        {
            foreach (string id in new[] { "e2040", "e2060", "e2080" })
            {
                Day[] d = Ep(id).days;
                Assert.AreEqual(3, d.Length, id);
                CollectionAssert.AreEqual(new[] { "spring", "summer", "autumn" }, d.Select(x => x.season).ToArray(), id);
            }
        }

        [Test]
        public void EveryDay_IsARealDate_InItsSeason_WithAValidStartHour()
        {
            foreach (var kv in AllDays())
            {
                Day d = kv.Value;
                Assert.DoesNotThrow(() => new DateTime(2026, d.month, d.day), kv.Key + ": month/day is a real date");
                Assert.AreEqual(Season(d.month), d.season, kv.Key + ": month matches the season");
                Assert.That(d.startHour, Is.InRange(0, 23), kv.Key + ": start hour");
            }
        }

        [Test]
        public void EveryEvent_IsKnown_AndOnlyOnItsSeason()
        {
            foreach (var kv in AllDays())
            {
                foreach (string ev in kv.Value.events ?? new string[0])
                {
                    CollectionAssert.Contains(KnownEvents, ev, kv.Key + ": unknown event");
                    if (ev == "storm_17h") Assert.AreEqual("summer", kv.Value.season, kv.Key + ": the 17:00 storm is a summer event (EDU-3 2.2)");
                    if (ev == "voucher_letter" || ev == "delivery_check") Assert.AreEqual("autumn", kv.Value.season, kv.Key + ": results on the autumn day (EDU-3 3)");
                    if (ev == "council_session") Assert.AreEqual("spring", kv.Value.season, kv.Key);
                }
            }
        }

        [Test]
        public void EachFutureEpisode_HasOneStormOneVoucherOneDelivery()
        {
            foreach (string id in new[] { "e2040", "e2060", "e2080" })
            {
                var all = Ep(id).days.SelectMany(d => d.events ?? new string[0]).ToList();
                Assert.AreEqual(1, all.Count(x => x == "storm_17h"), id);
                Assert.AreEqual(1, all.Count(x => x == "voucher_letter"), id + ": voucher once per episode");
                Assert.AreEqual(1, all.Count(x => x == "delivery_check"), id);
            }
        }

        [Test]
        public void HeatwaveCurve_IsOnEverySummerDay_AndOnlyThere()
        {
            foreach (var kv in AllDays())
                Assert.AreEqual(kv.Value.season == "summer", kv.Value.heatwaveCurve, kv.Key + ": Q8 = A, every summer day uses the 21-35 C curve");
            Assert.AreEqual(21f, EduDataKit.NumberAfter(raw, "\"heatwaveCurve\": {", "minC"));
            Assert.AreEqual(35f, EduDataKit.NumberAfter(raw, "\"heatwaveCurve\": {", "maxC"));
            Assert.AreEqual(5f, EduDataKit.NumberAfter(raw, "\"heatwaveCurve\": {", "minHour"));
            Assert.AreEqual(15f, EduDataKit.NumberAfter(raw, "\"heatwaveCurve\": {", "maxHour"));
        }

        [Test]
        public void Switches_O2AndQ8_ArePresentWithOnlyAorB()
        {
            Assert.That(root.switches.O2, Is.EqualTo("A").Or.EqualTo("B"));
            Assert.That(root.switches.Q8, Is.EqualTo("A").Or.EqualTo("B"));
            Assert.That(raw, Does.Contain("\"switchHelp\""), "each switch is explained");
            Assert.That(Regex.IsMatch(raw, "\"O2\"\\s*:\\s*\\{\\s*\"A\"") && Regex.IsMatch(raw, "\"Q8\"\\s*:\\s*\\{\\s*\"A\""), "help text for both values of both switches");
            Assert.That(raw, Does.Contain("\"B\""));
        }

        [Test]
        public void Q8B_ShiftsExist_ForEveryPathAndFutureYear_AndRiseWithYearAndPath()
        {
            float prevPath = -1;
            foreach (string p in Paths)
            {
                float prevYear = -1;
                foreach (string y in new[] { "2040", "2060", "2080" })
                {
                    float v = ShiftOf(p, y);
                    Assert.IsFalse(float.IsNaN(v), p + " " + y);
                    Assert.GreaterOrEqual(v, prevYear, p + ": the shift does not fall with the year");
                    prevYear = v;
                }
                float last = ShiftOf(p, "2080");
                Assert.GreaterOrEqual(last, prevPath, "stronger path, not smaller shift");
                prevPath = last;
            }
        }

        private float ShiftOf(string path, string year)
        {
            int a = raw.IndexOf("\"q8B_shiftC\"", StringComparison.Ordinal);
            Assert.GreaterOrEqual(a, 0, "q8B_shiftC present");
            return EduDataKit.NumberAfter(raw.Substring(a), "\"" + path + "\"", year);
        }

        [Test]
        public void ClimateCardIds_Exist()
        {
            var known = EduDataKit.CardIds();
            var ids = Regex.Matches(raw, "\"(SSP-\\d+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            Assert.IsNotEmpty(ids);
            foreach (string id in ids) Assert.IsTrue(known.Contains(id), "SSP card " + id + " exists");
            foreach (Line l in root.greenOfficeBudget.lines) Assert.IsTrue(known.Contains(l.cardId), "budget card " + l.cardId + " exists");
        }

        [Test]
        public void ClimateByPath_HasAllThreePathsAndSixIndicators_InEveryFutureEpisode_AndRisesWithPath()
        {
            string[] keys = { "annualMeanC", "summerMeanC", "hotDays", "tropicalNights", "heatwaveDays", "frostDays" };
            foreach (string y in new[] { "e2040", "e2060", "e2080" })
            {
                string anchor = "\"id\": \"" + y + "\"";
                foreach (string k in keys)
                {
                    float s1 = Indicator(anchor, Paths[0], k), s2 = Indicator(anchor, Paths[1], k), s5 = Indicator(anchor, Paths[2], k);
                    Assert.IsFalse(float.IsNaN(s1) || float.IsNaN(s2) || float.IsNaN(s5), y + " " + k);
                    if (k == "frostDays") { Assert.GreaterOrEqual(s1, s2, y + " frost falls"); Assert.GreaterOrEqual(s2, s5, y + " frost falls"); }
                    else { Assert.LessOrEqual(s1, s2, y + " " + k); Assert.LessOrEqual(s2, s5, y + " " + k); }
                }
            }
        }

        private float Indicator(string episodeAnchor, string path, string key)
        {
            int a = raw.IndexOf(episodeAnchor, StringComparison.Ordinal);
            int b = raw.IndexOf("\"byPath\"", a, StringComparison.Ordinal);
            return EduDataKit.NumberAfter(raw.Substring(b), "\"" + path + "\"", key);
        }

        [Test]
        public void GapBetweenEpisodes_Is20Years_AndMatchesTheYears()
        {
            Assert.AreEqual(20, root.gapYearsBetweenEpisodes);
            Assert.AreEqual(20, Ep("e2060").year - Ep("e2040").year);
            Assert.AreEqual(20, Ep("e2080").year - Ep("e2060").year);
        }

        // ---- BUD-1 ----

        [Test]
        public void Budget_LabelIsExactlyThePartialPublicSourcesText()
        {
            Assert.AreEqual("részleges, nyilvános forrásokból", root.greenOfficeBudget.label_hu);
            Assert.AreEqual("BUD-1", root.greenOfficeBudget.rule);
        }

        [Test]
        public void Budget_TotalIsTheSumOfTheLines_AndTheSameEveryEpisode()
        {
            Budget b = root.greenOfficeBudget;
            Assert.AreEqual(b.yearlyFt, b.lines.Sum(l => l.ft), "no unlabelled remainder");
            Assert.IsTrue(b.sameEveryEpisode, "no inflation or growth in the futures (EV-2)");
        }

        [Test]
        public void Budget_LinesAreExactlyTheBud1Lines_WithCardsAndLevels()
        {
            string bud = BudSection();
            Budget b = root.greenOfficeBudget;
            Assert.AreEqual(2, b.lines.Length, "only the two card-backed lines");
            Line wild = b.lines.First(l => l.cardId == "FAUNA-004");
            Line adapt = b.lines.First(l => l.cardId == "GOV-004");
            Assert.AreEqual(45000000L, wild.ft); Assert.AreEqual(1, wild.level);
            Assert.AreEqual(31000000L, adapt.ft); Assert.AreEqual(1, adapt.level);
            Assert.AreEqual(76000000L, b.yearlyFt);
            // the same figures and cards are in MECHANICS BUD-1
            Assert.That(bud, Does.Contain("45 M Ft")); Assert.That(bud, Does.Contain("FAUNA-004"));
            Assert.That(bud, Does.Contain("31 M HUF")); Assert.That(bud, Does.Contain("GOV-004"));
            Assert.That(bud, Does.Contain("76 M Ft"));
            Assert.That(bud, Does.Contain("részleges, nyilvános forrásokból"));
        }

        [Test]
        public void Budget_WildlifeSubLinesInTheDocSumToTheLine()
        {
            // BUD-1: fence grant 23 + wildlife count 4 + deterrent devices 4 + camera traps 9 + other equipment and vehicles 5 = 45
            Match m = Regex.Match(BudSection(), "fence grant (\\d+) \\+ wildlife count (\\d+) \\+ deterrent devices (\\d+) \\+ camera traps (\\d+) \\+ other equipment and\\s+vehicles (\\d+)");
            Assert.IsTrue(m.Success, "sub-line sentence found");
            int sum = 0; for (int i = 1; i <= 5; i++) sum += int.Parse(m.Groups[i].Value);
            Assert.AreEqual(root.greenOfficeBudget.lines.First(l => l.cardId == "FAUNA-004").ft / 1000000, sum);
        }

        [Test]
        public void Budget_DoesNotContainTheRejectedIdeas()
        {
            // BUD-1: the 300 M Ft front gardens and 100 M Ft Janos-hegyi ut lines were ideas / voted down, not in the envelope.
            foreach (Line l in root.greenOfficeBudget.lines)
            {
                Assert.AreNotEqual(300000000L, l.ft, l.name);
                Assert.AreNotEqual(100000000L, l.ft, l.name);
            }
            Assert.AreNotEqual(300000000L, root.greenOfficeBudget.yearlyFt);
        }

        private static string BudSection()
        {
            string t = EduDataKit.Read(Mechanics);
            int a = t.IndexOf("**BUD-1", StringComparison.Ordinal);
            Assert.GreaterOrEqual(a, 0, "BUD-1 in MECHANICS.md");
            int b = t.IndexOf("**Status", a, StringComparison.Ordinal);
            return t.Substring(a, (b < 0 ? t.Length : b) - a);
        }
    }
}
