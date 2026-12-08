using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HL.Contracts;
using HL.Core;
using HL.EditorTools.Species;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Edu3
{
    /// <summary>
    /// EDU-3 Part B (team/test-design/EDU-3.md), the code-bound rules, through StreetModel / StreetRules with the real data and plot
    /// files. Complements Build's StreetModelTests (mowing 2-day path, storm examples on the household plot, boar chance, seeded
    /// rooting, one voucher path, price, save round trip) with the properties those do not cover: every start state and regime, every
    /// plot, edge cases, hover text, reproducibility, missing data. Balance values are read from the data, never written as literals.
    /// </summary>
    [Category("Edu3")]
    public sealed class StreetRulesInPlayTests
    {
        private static StreetModel Model(int seed = 16)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            StreetData d = StreetData.Parse(File.ReadAllText(Path.Combine(root, "team/mechanics-street/street_interactions.json")));
            StreetPlots p = StreetPlots.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/HL/street_plots.json")));
            Assert.IsNotNull(d); Assert.IsNotNull(p);
            return new StreetModel(d, p, seed);
        }

        private static readonly MowRegime[] Regimes = { MowRegime.MowAll, MowRegime.Mosaic, MowRegime.None };
        private static readonly StreetLevel[] Levels = { StreetLevel.Keves, StreetLevel.Nehany, StreetLevel.Sok };

        // ------------------------------------------------------------------ 2 mowing: every start state, every regime

        [Test]
        public void Mowing_FromAnyState_MovesAtMostOneStepPerDay_AndReachesTheRegimeTarget()
        {
            StreetData.Interaction mowing = Model().Data.Find("mowing");
            foreach (MowRegime r in Regimes)
                foreach (StreetLevel start in Levels)
                {
                    StreetLevel target = StreetRules.MowTarget(mowing, r), cur = start;
                    for (int day = 0; day < 4; day++)
                    {
                        StreetLevel next = StreetRules.NextDay(cur, mowing, r);
                        Assert.LessOrEqual(Mathf.Abs((int)next - (int)cur), mowing.state.stepPerDay, r + " from " + start + ": more than one step in a day (NS-2)");
                        Assert.LessOrEqual(Mathf.Abs((int)next - (int)target), Mathf.Abs((int)cur - (int)target), r + ": moved away from its target");
                        cur = next;
                    }
                    Assert.AreEqual(target, cur, r + " from " + start + " must have reached its target within 3 days");
                }
        }

        [Test]
        public void MowAll_DropsToFewAtOnce_FromEveryState_AndLeavingOrMosaicNeverRaisesOrLowersAtOnce()
        {
            StreetData.Interaction mowing = Model().Data.Find("mowing");
            foreach (StreetLevel s in Levels)
            {
                Assert.AreEqual(StreetLevel.Keves, StreetRules.AfterMowing(s, mowing, MowRegime.MowAll), "mow all from " + s);
                Assert.AreEqual(s, StreetRules.AfterMowing(s, mowing, MowRegime.Mosaic), "mosaic changes the regime, not today's state");
                Assert.AreEqual(s, StreetRules.AfterMowing(s, mowing, MowRegime.None), "leaving it changes the regime, not today's state");
            }
        }

        [Test]
        public void TheRegime_CarriesIntoTheNextEpisode_OnEveryPlot()
        {
            StreetModel m = Model();
            for (int i = 0; i < m.Count; i++) m.Apply(i, "mow_none");
            for (int day = 2; day < 2 + 6; day++) m.NewDay(day); // two episodes of three days
            for (int i = 0; i < m.Count; i++)
            {
                Assert.AreEqual((int)MowRegime.None, m.Plot(i).Regime, "plot " + i);
                Assert.AreEqual(StreetLevel.Sok, m.Flowering(i), "plot " + i + " keeps flowering at its target");
            }
        }

        [Test]
        public void Visitors_FollowTheStripInSpringAndSummer_AndAreKevesAndAnnouncedAbsentInAutumn()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            m.Apply(h, "mow_none"); m.NewDay(2); m.NewDay(3);
            Assert.AreEqual(StreetLevel.Sok, m.Flowering(h));
            Assert.AreEqual(StreetLevel.Sok, m.Visitors(h, 3), "summer day: visitors follow the strip");
            int autumn = Enumerable.Range(2, 6).First(d => StreetRules.SeasonOfDay(d) == StreetSeason.Autumn);
            Assert.AreEqual(StreetLevel.Keves, m.Visitors(h, autumn), "autumn: no visitors");
            string hover = m.Hover(h, SmartObjectKind.GrassStrip, autumn);
            StringAssert.DoesNotContain("Viráglátogatók: sok", hover);
            StringAssert.Contains("nincsenek", hover, "autumn hover says so instead of showing a state");
        }

        // ------------------------------------------------------------------ 3 runoff / barrel on every plot and edge case

        [Test]
        public void Storm_OnEveryPlot_ConservesWater_AndNeverOverfillsTheBarrel()
        {
            StreetModel m = Model();
            for (int i = 0; i < m.Count; i++) m.Apply(i, "rain_barrel");
            for (int storm = 0; storm < 3; storm++)
            {
                m.Storm(1 + storm * 3);
                for (int i = 0; i < m.Count; i++)
                {
                    StreetPlotSave p = m.Plot(i);
                    float roof = m.StormMm * m.Area(i).roofM2;
                    Assert.LessOrEqual(p.BarrelLitres, m.BarrelCapacity + 1e-3f, "plot " + i + ": barrel above its capacity");
                    Assert.AreEqual(roof, p.LastBarrelInL + p.LastRoofDrainL, 0.01f, "plot " + i + ": roof water must go into the barrel or to the drain, none lost");
                    Assert.GreaterOrEqual(p.LastRoofDrainL, 0f);
                    Assert.AreEqual(StreetRules.RunoffLitres(m.StormMm, m.Area(i).yardM2, m.RunoffShare(p.Surface)), p.LastYardDrainL, 0.01f, "plot " + i + ": yard runoff");
                }
            }
        }

        [Test]
        public void Storm_WithAFullBarrel_SendsAllRoofWaterToTheDrain()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            m.Apply(h, "rain_barrel");
            m.Storm(1); m.Storm(4); // the first storm fills it (the household roof gives more than the barrel holds)
            StreetPlotSave p = m.Plot(h);
            Assert.AreEqual(m.BarrelCapacity, p.BarrelLitres, 0.01f);
            Assert.AreEqual(0f, p.LastBarrelInL, 0.01f, "a full barrel takes nothing");
            Assert.AreEqual(m.StormMm * m.Area(h).roofM2, p.LastRoofDrainL, 0.01f, "all roof water to the drain");
            m.Apply(h, "water_from_barrel");
            Assert.AreEqual(0f, p.BarrelLitres, "watering empties it and so frees room for the next storm (§2.2)");
            Assert.IsTrue(m.Plot(h).BarrelUsedThisEpisode);
        }

        [Test]
        public void RunoffOrdering_FollowsTheSurfaces_AsphaltMostGrassGridLeast()
        {
            StreetModel m = Model();
            float a = m.RunoffShare("asphalt"), p = m.RunoffShare("paving_on_sand"), g = m.RunoffShare("gravel"), gg = m.RunoffShare("grassgrid"), u = m.RunoffShare("unpaved");
            Assert.Greater(a, p); Assert.Greater(p, g); Assert.Greater(g, gg); Assert.Greater(g, u, "gravel runs off more than unpaved soil");
            Assert.AreEqual("HOME-017", m.RunoffCard("asphalt")); Assert.AreEqual("WATER-014", m.RunoffCard("gravel"));
        }

        [Test]
        public void Unsealing_OffersOnlyGravelAndGrassGrid_AndOnlyWhereItLowersRunoff()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            Assert.IsNotNull(m.ActionOf("street.unseal_gravel")); Assert.IsNotNull(m.ActionOf("street.unseal_grassgrid"));
            Assert.IsNull(m.ActionOf("street.unseal_asphalt"), "the unsealing action offers gravel and grass-grid only");
            m.Apply(h, "unseal_grassgrid");
            Assert.IsFalse(m.Available(h, "unseal_grassgrid"), "already grass-grid");
            Assert.IsFalse(m.Available(h, "unseal_gravel"), "gravel would raise the runoff of a grass-grid yard");
        }

        [Test]
        public void Storm_OnAPlotWithoutAYardOrRoofArea_GivesZeroLitres_NotAnError()
        {
            var plots = new StreetPlots { plots = new[] { new StreetPlots.Plot { id = "x", household = true, surface = "asphalt" } } };
            StreetData d = Model().Data;
            var m = new StreetModel(d, plots);
            Assert.DoesNotThrow(() => m.Storm(1));
            Assert.AreEqual(0f, m.Plot(0).LastYardDrainL);
            Assert.AreEqual(0f, m.Plot(0).LastRoofDrainL);
        }

        [Test]
        public void StormDays_AreExactlyTheSummerDays()
        {
            for (int day = 1; day < 40; day++) Assert.AreEqual(StreetRules.SeasonOfDay(day) == StreetSeason.Summer, StreetModel.IsStormDay(day), "day " + day);
            Assert.AreEqual(17, StreetModel.StormHour, "EDU-3 §2.2: the storm falls at 17:00");
        }

        // ------------------------------------------------------------------ 4 boar

        [Test]
        public void BoarChance_RisesWithEveryAttractant_StaysAProbability_AndAFenceLowersIt()
        {
            StreetData.Balance b = Model().Data.Find("boar_attractants").balance;
            float last = -1f;
            for (int n = 0; n <= 12; n++)
            {
                float c = StreetRules.BoarChance(b, n, false);
                Assert.That(c, Is.InRange(0f, 1f), n + " attractants");
                Assert.GreaterOrEqual(c, last, "more attractants never lower the chance (FAUNA-006)");
                if (n > 0 && last < 1f) Assert.Greater(c, last - 1e-6f);
                Assert.LessOrEqual(StreetRules.BoarChance(b, n, true), c + 1e-6f, "a fence never raises it");
                last = c;
            }
            Assert.AreEqual(1f, StreetRules.BoarChance(b, 1000, false), "clamped to 1");
            Assert.AreEqual(0f, StreetRules.BoarChance(null, 3, false), "no data: no visits");
        }

        [Test]
        public void RemovingAllAttractants_MeansEveryPlotsChanceEqualsTheBaseChance()
        {
            StreetModel m = Model();
            StreetData.Balance b = m.Data.Find("boar_attractants").balance;
            for (int i = 0; i < m.Count; i++) { m.Apply(i, "collect_fruit"); m.Apply(i, "remove_green_waste"); m.Apply(i, "take_bowl_in"); }
            for (int i = 0; i < m.Count; i++)
                Assert.AreEqual(m.Area(i).fenced ? b.visitChanceBase * b.fenceFactor : b.visitChanceBase, m.BoarChance(i), 1e-5f, "plot " + i);
        }

        [Test]
        public void BoarNights_AreReproducibleFromTheSeed_AndAfterSaveAndLoad()
        {
            string Run(StreetModel m, int from, int to) { var sb = new System.Text.StringBuilder(); for (int d = from; d < to; d++) { m.NewDay(d); for (int i = 0; i < m.Count; i++) sb.Append(m.Plot(i).RootedToday ? '1' : '0'); } return sb.ToString(); }
            Assert.AreEqual(Run(Model(5), 2, 30), Run(Model(5), 2, 30), "same seed, same nights");
            StreetModel a = Model(5), b = Model(5);
            Run(a, 2, 12);
            string tailA = Run(a, 12, 30);
            Run(b, 2, 12);
            StreetModel c = Model(99);
            c.Restore(JsonUtility.FromJson<StreetStateSave>(JsonUtility.ToJson(b.Capture())));
            Assert.AreEqual(tailA, Run(c, 12, 30), "a loaded game continues with the same nights");
        }

        [Test]
        public void BoarLevel_IsAStateOfTheLastNights_Keves0_Nehany1_Sok2OrMore()
        {
            StreetModel m = Model();
            for (int i = 0; i < m.Count; i++) { m.Apply(i, "collect_fruit"); m.Apply(i, "remove_green_waste"); m.Apply(i, "take_bowl_in"); }
            // after enough quiet days the level is the lowest on a plot that had no attractants around it
            for (int d = 2; d < 8; d++) m.NewDay(d);
            for (int i = 0; i < m.Count; i++)
            {
                int visits = m.Plot(i).RecentVisits.Sum();
                Assert.LessOrEqual(m.Plot(i).RecentVisits.Length, StreetModel.BoarWindowNights, "the window is the last nights only");
                Assert.AreEqual(visits <= 0 ? StreetLevel.Keves : visits == 1 ? StreetLevel.Nehany : StreetLevel.Sok, m.BoarLevel(i), "plot " + i);
            }
        }

        [Test]
        public void NoPopulationNumberAnywhere_AllHoverTextsShowOnlyCardIdsAsNumbers()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            for (int d = 2; d < 8; d++) m.NewDay(d);
            m.Storm(3);
            foreach (SmartObjectKind k in new[] { SmartObjectKind.Attractant, SmartObjectKind.GrassStrip })
                foreach (int day in new[] { 2, 3, 4 })
                {
                    string text = m.Hover(h, k, day);
                    string noIds = Regex.Replace(text, "[A-Z0-9]+-\\d+", "");
                    Assert.IsFalse(Regex.IsMatch(noIds, "\\d"), k + " hover shows a number (NS-2/NS-3: states only, boar never counted): " + text);
                }
        }

        // ------------------------------------------------------------------ 5 recognition

        [Test]
        public void Voucher_ByCriteria_NeverTheTopTier_AndNeverOnAPlotUnderTheMinimum()
        {
            StreetData.Kertemben rule = Model().Data.rewards.kertemben;
            var amounts = new HashSet<int>();
            foreach (StreetLevel f in Levels) foreach (StreetLevel v in Levels) foreach (bool rain in new[] { false, true })
            {
                int met = (f >= StreetLevel.Nehany ? 1 : 0) + (v >= StreetLevel.Nehany ? 1 : 0) + (rain ? 1 : 0);
                int got = StreetRules.Voucher(rule, rule.minPlotM2, f, v, rain);
                amounts.Add(got);
                Assert.AreEqual(met >= 3 ? 50000 : met == 2 ? 25000 : 0, got, "criteria " + met);
                Assert.AreEqual(0, StreetRules.Voucher(rule, rule.minPlotM2 - 0.1f, f, v, rain), "a plot just under the minimum area gets nothing");
            }
            CollectionAssert.AreEquivalent(new[] { 0, 25000, 50000 }, amounts, "only these three amounts exist; 100,000 Ft is never given");
        }

        [Test]
        public void RainKept_IsTheBarrelUsedOrARunoffShareOfAtMostPointThree()
        {
            StreetModel m = Model();
            Assert.IsTrue(StreetRules.RainKept(true, m.RunoffShare("asphalt")), "barrel used");
            Assert.IsFalse(StreetRules.RainKept(false, m.RunoffShare("asphalt")));
            Assert.IsFalse(StreetRules.RainKept(false, m.RunoffShare("paving_on_sand")));
            Assert.IsTrue(StreetRules.RainKept(false, m.RunoffShare("gravel")), "0.3 counts (FLORA-021 game mapping)");
            Assert.IsTrue(StreetRules.RainKept(false, m.RunoffShare("grassgrid")));
        }

        [Test]
        public void DecideVoucher_OnlyOnAnAutumnDay_AndOncePerEpisode_AndAgainInTheNextEpisode()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot, criteria;
            m.Apply(h, "mow_none"); m.Apply(h, "rain_barrel");
            m.NewDay(2); m.NewDay(3);
            m.Storm(3); m.Apply(h, "water_from_barrel");
            int day = 4;
            Assert.AreEqual(StreetSeason.Autumn, StreetRules.SeasonOfDay(day));
            Assert.AreEqual(0, m.DecideVoucher(2, out criteria), "spring");
            Assert.AreEqual(0, m.DecideVoucher(3, out criteria), "summer");
            Assert.AreEqual(50000, m.DecideVoucher(day, out criteria));
            Assert.AreEqual(3, criteria);
            Assert.AreEqual(0, m.DecideVoucher(day, out criteria), "once per episode");
            for (int d = 5; d <= 7; d++) m.NewDay(d);
            m.Storm(6); m.Apply(h, "water_from_barrel");
            Assert.AreEqual(50000, m.DecideVoucher(7, out criteria), "the next episode can pay again");
        }

        [Test]
        public void NoHouseholdPlot_NoVoucher_AndNoCrash()
        {
            var m = new StreetModel(Model().Data, new StreetPlots { plots = new[] { new StreetPlots.Plot { id = "n", household = false, naturalSoilM2 = 80 } } });
            int c;
            Assert.AreEqual(-1, m.HouseholdPlot);
            Assert.AreEqual(0, m.DecideVoucher(4, out c));
        }

        // ------------------------------------------------------------------ 6, 7, 8 words, money, feeding on the real strings

        [Test]
        public void EveryHoverText_ContainsNoInstructionOrJudgementWord()
        {
            StreetModel m = Model();
            for (int d = 2; d < 8; d++) m.NewDay(d);
            m.Apply(m.HouseholdPlot, "rain_barrel"); m.Storm(3);
            var bad = new List<string>();
            foreach (int plot in Enumerable.Range(0, m.Count))
                foreach (SmartObjectKind k in new[] { SmartObjectKind.GrassStrip, SmartObjectKind.YardSurface, SmartObjectKind.Gutter, SmartObjectKind.Attractant })
                    foreach (int day in new[] { 2, 3, 4 })
                        foreach (string line in m.Hover(plot, k, day).Split('\n'))
                        {
                            string w = SpeciesImporter.ForbiddenIn(line);
                            if (w != null) bad.Add("'" + w + "' in \"" + line + "\"");
                        }
            Assert.IsEmpty(bad.Distinct().ToArray(), "CHARTER 1.3: no instruction, no judgement");
            foreach (StreetData.Interaction i in m.Data.interactions)
                foreach (StreetData.Action a in i.actions) Assert.IsNull(SpeciesImporter.ForbiddenIn(a.label_hu), a.id);
        }

        [Test]
        public void EveryStatedHoverNumber_ComesWithItsCardId()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            m.Apply(h, "rain_barrel"); m.Storm(3);
            StringAssert.Contains("HOME-017", m.Hover(h, SmartObjectKind.YardSurface, 3), "runoff share names its card");
            StringAssert.Contains("HOME-021", m.Hover(h, SmartObjectKind.Gutter, 3), "barrel volume names its card");
            StringAssert.Contains("SSP-011", m.Hover(h, SmartObjectKind.Gutter, 3), "the storm readout names its cards");
            StringAssert.Contains("INSECT-002", m.Hover(h, SmartObjectKind.GrassStrip, 3));
            StringAssert.Contains("FAUNA-006", m.Hover(h, SmartObjectKind.Attractant, 3));
        }

        [Test]
        public void Prices_AreChargedFromTheData_AndMoneyNeverGoesBelowZero()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            foreach (StreetData.Interaction i in m.Data.interactions)
                foreach (StreetData.Action a in i.actions) Assert.GreaterOrEqual(m.Price(h, a), 0, a.id);
            var economy = new Economy(new EventHub());
            int price = m.Price(h, m.ActionOf("street.unseal_grassgrid"));
            Assert.Greater(price, GameConstants.StartMoney, "set-up: the dearest action costs more than the start money, so the floor matters");
            Assert.IsFalse(economy.CanAfford(price));
            int before = economy.Money;
            Assert.IsFalse(economy.TrySpend(price, "unsealing"), "a purchase with too little money is refused");
            Assert.AreEqual(before, economy.Money, "and takes nothing");
            Assert.GreaterOrEqual(economy.Money, 0);
        }

        [Test]
        public void FenceCall_IsNeverOfferedToTheHouseholdWhileOnlyTheGreenOfficePartnerMay()
        {
            StreetModel m = Model();
            Assert.IsFalse(m.Available(m.HouseholdPlot, "open_fence_call"), "O1 = A: the call belongs to the Green Office partner; not a household action");
            StringAssert.Contains("O1", m.ActionOf("street.open_fence_call").requiresRole);
        }

        // ------------------------------------------------------------------ missing data (§6)

        [Test]
        public void MissingOrBrokenFiles_GiveNullOrAnEmptyModel_NeverACrash()
        {
            Assert.IsNull(StreetData.Parse(null)); Assert.IsNull(StreetData.Parse(""));
            Assert.IsNull(StreetPlots.Parse(null)); Assert.IsNull(StreetPlots.Parse(""));
            var m = new StreetModel(null, null);
            Assert.AreEqual(0, m.Count);
            Assert.AreEqual(-1, m.HouseholdPlot);
            int c;
            Assert.DoesNotThrow(() => { m.NewDay(2); m.Storm(3); m.DecideVoucher(4, out c); m.Capture(); m.Restore(null); });
            Assert.IsNull(m.ActionOf("street.mow_all"));
        }

        [Test]
        public void UnknownActionIds_AreRefused()
        {
            StreetModel m = Model();
            Assert.IsFalse(m.Apply(0, "feed_boar"));
            Assert.IsFalse(m.Available(0, "feed_boar"));
            Assert.IsNull(m.ActionOf("mow_all"), "ids carry the 'street.' prefix");
            Assert.IsNull(m.ActionOf("street.feed_boar"));
        }
    }
}
