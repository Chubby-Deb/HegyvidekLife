using System.IO;
using HL.Contracts;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode
{
    /// <summary>EDU-3 §7 tests 2-5 through the game state (<see cref="StreetModel"/>), with the real data and plot files.</summary>
    public sealed class StreetModelTests
    {
        private static StreetModel Model(int seed = 16)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            StreetData d = StreetData.Parse(File.ReadAllText(Path.Combine(root, "team/mechanics-street/street_interactions.json")));
            StreetPlots p = StreetPlots.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/HL/street_plots.json")));
            Assert.IsNotNull(d); Assert.IsNotNull(p);
            Assert.GreaterOrEqual(p.HouseholdIndex, 0, "street_plots.json has no household plot");
            return new StreetModel(d, p, seed);
        }

        [Test]
        public void Mowing_InPlay_LeaveTwoDaysReachesMany_MowAllSameDay_RegimeCarries()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            m.Apply(h, "mow_all");
            Assert.AreEqual(StreetLevel.Keves, m.Flowering(h));
            m.Apply(h, "mow_none");
            m.NewDay(2); Assert.AreEqual(StreetLevel.Nehany, m.Flowering(h));
            m.NewDay(3); Assert.AreEqual(StreetLevel.Sok, m.Flowering(h));
            m.Apply(h, "mow_all"); Assert.AreEqual(StreetLevel.Keves, m.Flowering(h), "mow all drops at once");
            m.Apply(h, "mow_mosaic");
            for (int d = 4; d < 8; d++) m.NewDay(d);
            Assert.AreEqual(StreetLevel.Nehany, m.Flowering(h), "mosaic converges to néhány");
            Assert.AreEqual((int)MowRegime.Mosaic, m.Plot(h).Regime, "regime carries over");
        }

        [Test]
        public void Visitors_NotShownOnAutumnDays()
        {
            StreetModel m = Model();
            for (int day = 2; day < 11; day++)
                Assert.AreEqual(StreetRules.SeasonOfDay(day) != StreetSeason.Autumn, m.VisitorsShown(day), "day " + day);
        }

        [Test]
        public void Storm_InPlay_LitresMatchTheExamples()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            Assert.AreEqual("asphalt", m.Plot(h).Surface);
            Assert.AreEqual(50f, m.Area(h).yardM2);
            m.Storm(1);
            Assert.AreEqual(425f, m.Plot(h).LastYardDrainL, 0.01f, "50 m² asphalt");
            Assert.AreEqual(400f, m.Plot(h).LastRoofDrainL, 0.01f, "no barrel: all roof water to the drain");
            m.Apply(h, "rain_barrel");
            m.Apply(h, "unseal_grassgrid");
            m.Storm(4);
            Assert.AreEqual(50f, m.Plot(h).LastYardDrainL, 0.01f, "grass-grid");
            Assert.AreEqual(300f, m.Plot(h).BarrelLitres, 0.01f, "40 m² roof caps at 300 L");
            Assert.AreEqual(100f, m.Plot(h).LastRoofDrainL, 0.01f, "the rest to the drain");
            StringAssert.Contains("Hordóban: 300 liter", m.Hover(h, SmartObjectKind.Gutter, 4));
            Assert.IsFalse(m.Available(h, "rain_barrel"), "one barrel");
            m.Apply(h, "water_from_barrel");
            Assert.AreEqual(0f, m.Plot(h).BarrelLitres);
        }

        [Test]
        public void Boar_ChanceFollowsAttractantsAndFence_ComparedWithData()
        {
            StreetModel m = Model();
            StreetData.Balance b = m.Data.Find("boar_attractants").balance;
            int h = m.HouseholdPlot;
            for (int i = 0; i < m.Count; i++) { m.Apply(i, "collect_fruit"); m.Apply(i, "remove_green_waste"); m.Apply(i, "take_bowl_in"); }
            Assert.AreEqual(b.visitChanceBase, m.BoarChance(h), 1e-5f);
            m.Plot(h + 1).Fruit = true;
            Assert.AreEqual(b.visitChanceBase + b.visitChancePerAttractant, m.BoarChance(h), 1e-5f, "neighbour's fruit counts");
            int fenced = System.Array.FindIndex(m.Layout.plots, p => p.fenced);
            Assert.GreaterOrEqual(fenced, 0);
            Assert.AreEqual(StreetRules.BoarChance(b, m.AttractantsAround(fenced), true), m.BoarChance(fenced), 1e-5f);
            Assert.AreEqual(StreetRules.BoarChance(b, m.AttractantsAround(fenced), false) * b.fenceFactor, m.BoarChance(fenced), 1e-5f);
        }

        [Test]
        public void Boar_FruitLeftGivesMoreRootingThanCollected_Seeded()
        {
            int left = Nights(true), collected = Nights(false);
            Assert.Greater(left, collected, "rooting with fruit left " + left + " vs collected " + collected);
        }

        private static int Nights(bool leaveFruit)
        {
            int total = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                StreetModel m = Model(seed);
                int h = m.HouseholdPlot;
                for (int day = 2; day < 30; day++)
                {
                    if (!leaveFruit) for (int i = 0; i < m.Count; i++) { m.Apply(i, "collect_fruit"); m.Apply(i, "remove_green_waste"); m.Apply(i, "take_bowl_in"); }
                    m.NewDay(day + 1);
                    if (m.Plot(h).RootedToday) total++;
                }
            }
            return total;
        }

        [Test]
        public void Voucher_OncePerEpisodeOnAutumn_AmountsFromCriteria()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            int criteria;
            Assert.AreEqual(0, m.DecideVoucher(2, out criteria), "spring day: none");
            m.Apply(h, "mow_none");
            m.NewDay(2); m.NewDay(3);
            m.Apply(h, "rain_barrel"); m.Storm(3); m.Apply(h, "water_from_barrel");
            m.NewDay(4);
            Assert.AreEqual(50000, m.DecideVoucher(4, out criteria));
            Assert.AreEqual(3, criteria);
            Assert.AreEqual(0, m.DecideVoucher(4, out criteria), "once per episode");
            m.Apply(h, "mow_all");
            m.NewDay(5); m.NewDay(6); m.NewDay(7);
            Assert.AreEqual(0, m.DecideVoucher(7, out criteria), "flowering kevés, barrel not used this episode");
        }

        [Test]
        public void MoneyAndFeeding_PricesFromData_NoFeedAction()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            StreetData.Action gravel = m.ActionOf("street.unseal_gravel");
            Assert.AreEqual(Mathf.RoundToInt(gravel.priceFtPer10m2 * Mathf.Ceil(m.Area(h).yardM2 / 10f)), m.Price(h, gravel));
            Assert.AreEqual(15000, m.Price(h, m.ActionOf("street.rain_barrel")));
            foreach (StreetData.Interaction i in m.Data.interactions)
                foreach (StreetData.Action a in i.actions)
                    StringAssert.DoesNotContain("etet", a.label_hu.ToLowerInvariant(), a.id);
        }

        [Test]
        public void Save_CaptureRestoreRoundTrips()
        {
            StreetModel m = Model();
            int h = m.HouseholdPlot;
            m.Apply(h, "rain_barrel"); m.Apply(h, "unseal_gravel"); m.Apply(h, "mow_none"); m.NewDay(2); m.Storm(3);
            StreetStateSave s = JsonUtility.FromJson<StreetStateSave>(JsonUtility.ToJson(m.Capture()));
            StreetModel n = Model();
            n.Restore(s);
            Assert.AreEqual(JsonUtility.ToJson(m.Capture()), JsonUtility.ToJson(n.Capture()));
            n.Restore(null);
            Assert.IsFalse(n.Plot(h).HasBarrel, "null restores the start state");
        }
    }
}
