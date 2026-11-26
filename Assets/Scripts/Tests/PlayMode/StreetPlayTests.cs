using System.Collections;
using System.IO;
using HL.Contracts;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// EDU-3 acceptance tests 9, 10 and 12 in the real game: a household member mows the strip and buys the barrel through
    /// the normal action queue; days and the 17:00 storm come as the clock's own events. Test 11 (seeded boar nights) runs in
    /// EditMode (StreetModelTests) because many nights at play speed take too long.
    /// </summary>
    [TestFixture]
    [Category("Street")]
    public sealed class StreetPlayTests
    {
        private const string ScreenDir = "docs/edu/visual/round-1";

        [TearDown] public void TearDown() { GameTestUtil.TearDown(); }

        private static IEnumerator Start()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            GameTestUtil.AdvanceClockTo(10f);
            yield return GameTestUtil.Frames(5);
        }

        private static StreetService Service() { return (StreetService)GameTestUtil.Get<IStreetService>(); }

        private static StreetTarget Target(StreetService s, SmartObjectKind kind)
        {
            int h = s.Model.HouseholdPlot;
            foreach (StreetTarget t in s.Targets) if (t.Plot == h && t.Kind == kind) return t;
            Assert.Fail("no " + kind + " target on the household plot");
            return null;
        }

        private static IEnumerator Do(StreetTarget t, string action)
        {
            IResident r = GameTestUtil.Get<IResidentRegistry>().Household[0];
            bool done = false, failed = false;
            System.Action<ActionEnded> onEnd = e =>
            {
                if (e.ResidentId != r.Id || e.Action == null || e.Action.Request.InteractionId != StreetModel.Prefix + action) return;
                if (e.State == ActionState.Completed) done = true; else failed = true;
            };
            Services.Events.Subscribe(onEnd);
            Assert.IsNotNull(r.Enqueue(ActionRequest.Use(t.SmartObjectId, StreetModel.Prefix + action)), "Enqueue refused " + action);
            yield return GameTestUtil.RunUntil(() => done || failed, GameSpeed.Ultra, 150f);
            Services.Events.Unsubscribe(onEnd);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            Assert.IsTrue(done, action + " did not complete (failed: " + failed + ")");
        }

        private static IEnumerator Shot(StreetService s, string file)
        {
            StreetPlotView v = s.Views[s.Model.HouseholdPlot];
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            rig.SetPose(v.transform.position + v.transform.forward * 2f, v.transform.eulerAngles.y + 180f, 50f, 13f);
            yield return GameTestUtil.Frames(30);
            string dir = Path.Combine(GameTestUtil.ProjectRoot, ScreenDir);
            Directory.CreateDirectory(dir);
            yield return ScreenshotUtil.Capture(rig.Camera, Path.Combine(dir, file), false);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator T09_MowAllThenLeaveTwoDays_GrassAndFlowersChangeByStep_HoverShowsStateAndCards()
        {
            yield return Start();
            StreetService s = Service();
            Assert.AreEqual(s.Model.Count, s.Views.Count, "every plot is placed");
            int h = s.Model.HouseholdPlot;
            StreetTarget grass = Target(s, SmartObjectKind.GrassStrip);
            Assert.AreNotEqual(0, grass.SmartObjectId);
            yield return Shot(s, "edu3_grass_before.png");

            yield return Do(grass, "mow_all");
            StreetPlotView v = s.Views[h];
            Assert.AreEqual(StreetLevel.Keves, s.Model.Flowering(h));
            float h0 = v.GrassHeight;
            int f0 = v.VisibleFlowers;
            yield return Do(grass, "mow_none");

            int day = GameTestUtil.Get<IClock>().Day;
            Services.Events.Publish(new DayChanged(day + 1));
            yield return null;
            Assert.AreEqual(StreetLevel.Nehany, s.Model.Flowering(h));
            Assert.Greater(v.GrassHeight, h0); Assert.Greater(v.VisibleFlowers, f0);
            float h1 = v.GrassHeight;
            Services.Events.Publish(new DayChanged(day + 2));
            yield return null;
            Assert.AreEqual(StreetLevel.Sok, s.Model.Flowering(h));
            Assert.Greater(v.GrassHeight, h1);

            string hover = grass.DisplayName;
            StringAssert.Contains("Virágzó növények: sok", hover);
            StringAssert.Contains("INSECT-002", hover);
            yield return Shot(s, "edu3_grass_after.png");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator T10_StormAt17OnSummerDay_WaterShows_BarrelFills_HoverLitresMatch()
        {
            yield return Start();
            StreetService s = Service();
            int h = s.Model.HouseholdPlot;
            StreetTarget gutter = Target(s, SmartObjectKind.Gutter);
            StreetTarget yard = Target(s, SmartObjectKind.YardSurface);
            yield return Shot(s, "edu3_yard_before.png");

            int money = GameTestUtil.Get<IEconomy>().Money;
            yield return Do(gutter, "rain_barrel");
            Assert.AreEqual(money - 15000, GameTestUtil.Get<IEconomy>().Money, "barrel price charged");
            Assert.IsTrue(s.Model.Plot(h).HasBarrel);

            int summer = 3;
            Assert.IsTrue(StreetModel.IsStormDay(summer));
            Services.Events.Publish(new HourChanged(summer, StreetModel.StormHour));
            yield return null;
            Assert.IsTrue(s.Storming);
            Assert.IsTrue(s.Views[h].WaterShowing, "water sheet on the paving");
            Assert.AreEqual(1f, s.Views[h].BarrelFill, 1e-3f, "40 m² roof fills the barrel");
            StringAssert.Contains("udvar 425", yard.DisplayName);
            StringAssert.Contains("Hordóban: 300 liter", gutter.DisplayName);
            StringAssert.Contains("tető 100", gutter.DisplayName);
            yield return Shot(s, "edu3_yard_storm.png");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator T12_Attractants_CollectFruitOnNeighbour_AndScreens()
        {
            yield return Start();
            StreetService s = Service();
            int h = s.Model.HouseholdPlot;
            StreetTarget fruit = null;
            foreach (StreetTarget t in s.Targets) if (t.Kind == SmartObjectKind.Attractant && t.Plot != h && s.Model.Plot(t.Plot).Fruit) fruit = t;
            Assert.IsNotNull(fruit, "a neighbour plot with fallen fruit");
            yield return Shot(s, "edu3_attractants_before.png");
            yield return Do(fruit, "collect_fruit");
            Assert.IsFalse(s.Model.Plot(fruit.Plot).Fruit);
            StringAssert.Contains("Vaddisznó-látogatás:", fruit.DisplayName);
            yield return Shot(s, "edu3_attractants_after.png");
        }
    }
}
