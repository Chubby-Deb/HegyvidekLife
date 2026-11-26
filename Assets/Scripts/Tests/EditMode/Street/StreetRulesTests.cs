using System.IO;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode
{
    /// <summary>EDU-3 §7 acceptance tests 2-5 and 7 on the rules engine, with the real data file.</summary>
    public sealed class StreetRulesTests
    {
        private static StreetData Data()
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "team/mechanics-street/street_interactions.json");
            StreetData d = StreetData.Parse(File.ReadAllText(path));
            Assert.IsNotNull(d, "street_interactions.json cannot be parsed");
            return d;
        }

        [Test]
        public void Mowing_LeavingTheStripReachesManyInTwoDays_MowAllDropsAtOnce_MosaicConverges()
        {
            StreetData.Interaction m = Data().Find("mowing");
            StreetLevel s = StreetLevel.Keves;
            s = StreetRules.NextDay(s, m, MowRegime.None); Assert.AreEqual(StreetLevel.Nehany, s);
            s = StreetRules.NextDay(s, m, MowRegime.None); Assert.AreEqual(StreetLevel.Sok, s);
            Assert.AreEqual(StreetLevel.Keves, StreetRules.AfterMowing(StreetLevel.Sok, m, MowRegime.MowAll));
            Assert.AreEqual(StreetLevel.Nehany, StreetRules.NextDay(StreetLevel.Sok, m, MowRegime.Mosaic));
            Assert.AreEqual(StreetLevel.Nehany, StreetRules.NextDay(StreetLevel.Keves, m, MowRegime.Mosaic));
            Assert.AreEqual(StreetLevel.Nehany, StreetRules.NextDay(StreetLevel.Nehany, m, MowRegime.Mosaic));
            Assert.IsFalse(StreetRules.VisitorsShown(m, StreetSeason.Autumn), "autumn shows no visitors");
            Assert.IsTrue(StreetRules.VisitorsShown(m, StreetSeason.Spring));
        }

        [Test]
        public void Runoff_AndBarrel_MatchTheRequestNumbers()
        {
            StreetData d = Data();
            float asphalt = d.FindNumber("runoff_asphalt").value, grid = d.FindNumber("runoff_grassgrid").value, cap = d.FindNumber("barrel_volume").value;
            float mm = d.Find("rainwater").balance.stormMm;
            Assert.AreEqual(425f, StreetRules.RunoffLitres(mm, 50f, asphalt), 0.01f);
            Assert.AreEqual(50f, StreetRules.RunoffLitres(mm, 50f, grid), 0.01f);
            StreetRules.Barrel(mm, 20f, cap, 0f, out float b, out float drain);
            Assert.AreEqual(200f, b, 0.01f); Assert.AreEqual(0f, drain, 0.01f);
            StreetRules.Barrel(mm, 40f, cap, 0f, out b, out drain);
            Assert.AreEqual(300f, b, 0.01f); Assert.AreEqual(100f, drain, 0.01f);
        }

        [Test]
        public void BoarChance_BasePerAttractantAndFence()
        {
            StreetData.Balance bal = Data().Find("boar_attractants").balance;
            Assert.AreEqual(bal.visitChanceBase, StreetRules.BoarChance(bal, 0, false), 1e-5f);
            Assert.AreEqual(bal.visitChanceBase + 2 * bal.visitChancePerAttractant, StreetRules.BoarChance(bal, 2, false), 1e-5f);
            Assert.AreEqual((bal.visitChanceBase + bal.visitChancePerAttractant) * bal.fenceFactor, StreetRules.BoarChance(bal, 1, true), 1e-5f);
        }

        [Test]
        public void Voucher_TwoCriteria25k_Three50k_Never100k_SmallPlotNothing()
        {
            StreetData.Kertemben k = Data().rewards.kertemben;
            Assert.AreEqual(0, StreetRules.Voucher(k, 80f, StreetLevel.Nehany, StreetLevel.Keves, false));
            Assert.AreEqual(25000, StreetRules.Voucher(k, 80f, StreetLevel.Nehany, StreetLevel.Nehany, false));
            Assert.AreEqual(50000, StreetRules.Voucher(k, 80f, StreetLevel.Sok, StreetLevel.Sok, true));
            Assert.AreEqual(0, StreetRules.Voucher(k, 49f, StreetLevel.Sok, StreetLevel.Sok, true));
            Assert.IsTrue(StreetRules.RainKept(false, 0.3f));
            Assert.IsFalse(StreetRules.RainKept(false, 0.85f));
        }
    }
}
