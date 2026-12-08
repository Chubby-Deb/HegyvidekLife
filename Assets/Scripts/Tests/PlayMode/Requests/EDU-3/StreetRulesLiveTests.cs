using System.Collections;
using System.Collections.Generic;
using HL.Contracts;
using HL.Game.Street;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.Edu3
{
    /// <summary>
    /// EDU-3 Part B in the running game (team/test-design/EDU-3.md), not duplicating Build's StreetPlayTests (9, 10, 12): the money floor
    /// through the real action queue (test 7), the voucher letter through the real economy and event (test 5, O3 = A), and the live
    /// menus offering no feeding and no household fence call (test 8, O1 = A).
    /// </summary>
    [TestFixture]
    [Category("Edu3Live")]
    public sealed class StreetRulesLiveTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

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

        [UnityTest, Timeout(300000)]
        public IEnumerator MoneyFloor_AnActionTheHouseholdCannotPayForIsRefused_NothingChanges_MoneyStaysAboveZero()
        {
            yield return Start();
            StreetService s = Service();
            int h = s.Model.HouseholdPlot;
            IEconomy economy = GameTestUtil.Get<IEconomy>();
            StreetTarget yard = Target(s, SmartObjectKind.YardSurface);
            int price = s.Model.Price(h, s.Model.ActionOf("street.unseal_grassgrid"));
            Assert.Greater(price, economy.Money, "set-up: the start money cannot pay for the grass-grid unsealing");
            string surface = s.Model.Plot(h).Surface;
            int before = economy.Money;

            IResident r = GameTestUtil.Get<IResidentRegistry>().Household[0];
            ActionState end = ActionState.Queued;
            bool ended = false;
            System.Action<ActionEnded> onEnd = e =>
            {
                if (e.ResidentId != r.Id || e.Action == null || e.Action.Request.InteractionId != "street.unseal_grassgrid") return;
                ended = true; end = e.State;
            };
            Services.Events.Subscribe(onEnd);
            ActionItem item = r.Enqueue(ActionRequest.Use(yard.SmartObjectId, "street.unseal_grassgrid"));
            if (item != null) yield return GameTestUtil.RunUntil(() => ended, GameSpeed.Ultra, 60f);
            Services.Events.Unsubscribe(onEnd);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);

            if (item != null) Assert.AreNotEqual(ActionState.Completed, end, "the action must not complete without the money (EDU-3 §4: money never below 0)");
            Assert.AreEqual(surface, s.Model.Plot(h).Surface, "the yard must not change");
            Assert.AreEqual(before, economy.Money, "nothing was charged");
            Assert.GreaterOrEqual(economy.Money, 0);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Voucher_ArrivesAsAMoneyLetterOnceOnTheAutumnEvening_WithTheEvent_AndNothingOnOtherDays()
        {
            yield return Start();
            StreetService s = Service();
            int h = s.Model.HouseholdPlot;
            IEconomy economy = GameTestUtil.Get<IEconomy>();
            var granted = new List<StreetVoucherGranted>();
            System.Action<StreetVoucherGranted> on = e => granted.Add(e);
            Services.Events.Subscribe(on);

            // meet all three modelled criteria: strip left (néhány/sok), barrel used
            s.Model.Apply(h, "mow_none");
            s.Model.Apply(h, "rain_barrel");
            s.Model.NewDay(2); s.Model.NewDay(3);
            s.Model.Storm(3);
            s.Model.Apply(h, "water_from_barrel");
            int before = economy.Money;

            Assert.AreEqual(0, s.GrantVoucher(2), "a spring day: no letter");
            Assert.AreEqual(0, s.GrantVoucher(3), "a summer day: no letter");
            Assert.AreEqual(before, economy.Money);
            int amount = s.GrantVoucher(4);
            Assert.Greater(amount, 0, "an autumn evening with 3 criteria brings a voucher");
            Assert.AreEqual(before + amount, economy.Money, "the letter adds the money");
            Assert.AreEqual(1, granted.Count, "one event");
            Assert.AreEqual(amount, granted[0].Amount);
            Assert.Less(amount, 100000, "the 100,000 Ft tier is never given");
            Assert.AreEqual(0, s.GrantVoucher(4), "once per episode");
            Assert.AreEqual(1, granted.Count);
            Services.Events.Unsubscribe(on);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator LiveMenus_OfferNoFeedingAction_AndNoFenceCallToTheHousehold()
        {
            yield return Start();
            StreetService s = Service();
            ISmartObjectRegistry registry = GameTestUtil.Get<ISmartObjectRegistry>();
            int seen = 0;
            foreach (StreetTarget t in s.Targets)
            {
                if (t.SmartObjectId == 0) continue;
                SmartObject so = registry.Get(t.SmartObjectId);
                Assert.IsNotNull(so);
                foreach (string id in so.Interactions)
                {
                    seen++;
                    string lower = id.ToLowerInvariant();
                    Assert.IsFalse(lower.Contains("feed") || lower.Contains("etet"), id + ": feeding wild animals is banned in District XII (HOME-002)");
                    if (id == "street.open_fence_call")
                        Assert.IsFalse(so.IsAvailable(id), "O1 = A: the fence call is not a household action");
                }
            }
            Assert.Greater(seen, 5, "set-up: the street targets advertise their actions");
        }
    }
}
