using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.1 clock and 5.5 economy and décor score.</summary>
    public class ClockEconomyDecorTests
    {
        // ------------------------------------------------------------------ clock

        [Test]
        public void NewGameStartsDayOneAt0800WithStartMoney()
        {
            Simulation sim = CoreTestKit.NewSim();
            Assert.AreEqual(1, sim.Clock.Day);
            Assert.AreEqual(8f, sim.Clock.HourOfDay, 1e-4f);
            Assert.AreEqual(GameConstants.StartMoney, sim.Economy.Money);
            Assert.AreEqual(2, sim.Residents.Household.Count);
        }

        [Test]
        public void SpeedsGiveTimeScales()
        {
            Simulation sim = CoreTestKit.NewSim();
            sim.Clock.SetSpeed(GameSpeed.Normal);
            Assert.AreEqual(1f, sim.Clock.TimeScale);
            sim.Clock.SetSpeed(GameSpeed.Fast);
            Assert.AreEqual(2f, sim.Clock.TimeScale);
            sim.Clock.SetSpeed(GameSpeed.Ultra);
            Assert.AreEqual(4f, sim.Clock.TimeScale);
            sim.Clock.TogglePause();
            Assert.IsTrue(sim.Clock.IsPaused);
            Assert.AreEqual(0f, sim.Clock.TimeScale);
            sim.Clock.TogglePause();
            Assert.AreEqual(GameSpeed.Ultra, sim.Clock.Speed, "unpause returns to the last running speed");
        }

        [Test]
        public void HoldsPauseUntilAllReleased()
        {
            Simulation sim = CoreTestKit.NewSim();
            sim.Clock.SetSpeed(GameSpeed.Normal);
            sim.Clock.SetHold(HoldReasons.Build, true);
            sim.Clock.SetHold(HoldReasons.Menu, true);
            Assert.IsTrue(sim.Clock.IsPaused);
            Assert.IsTrue(sim.ClockImpl.HasHold(HoldReasons.Build));
            sim.Clock.SetHold(HoldReasons.Build, false);
            Assert.IsTrue(sim.Clock.IsPaused);
            sim.Clock.SetHold(HoldReasons.Menu, false);
            Assert.IsFalse(sim.Clock.IsPaused);
            Assert.AreEqual(1f, sim.Clock.TimeScale);
        }

        [Test]
        public void TickAdvancesClockAndPublishesHoursAndDays()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub);
            var hours = new List<int>();
            int days = 0;
            hub.Subscribe<HourChanged>(e => hours.Add(e.Hour));
            hub.Subscribe<DayChanged>(e => days++);
            CoreTestKit.Run(sim, 17f * 60f); // 08:00 → 01:00 next day
            Assert.AreEqual(2, sim.Clock.Day);
            Assert.AreEqual(1f, sim.Clock.HourOfDay, 1e-3f);
            Assert.AreEqual(17, hours.Count);
            Assert.AreEqual(9, hours[0]);
            Assert.AreEqual(1, days);
        }

        [Test]
        public void InvalidTicksAreIgnoredAndHugeTicksClamped()
        {
            Simulation sim = CoreTestKit.NewSim();
            double before = sim.ClockImpl.TotalMinutes;
            sim.Tick(0f);
            sim.Tick(-5f);
            sim.Tick(float.NaN);
            Assert.AreEqual(before, sim.ClockImpl.TotalMinutes, 1e-6);
            sim.Tick(5000f);
            Assert.AreEqual(before + Simulation.MaxTickMinutes, sim.ClockImpl.TotalMinutes, 0.01);
        }

        [Test]
        public void WeatherFollowsTheClock()
        {
            Simulation sim = CoreTestKit.NewSim();
            CoreTestKit.RunUntilHour(sim, 15f);
            Assert.AreEqual(35f, sim.Weather.TemperatureC, 0.01f);
            Assert.IsTrue(sim.Weather.IsSunUp);
            CoreTestKit.RunUntilHour(sim, 5f);
            Assert.AreEqual(21f, sim.Weather.TemperatureC, 0.01f);
            Assert.AreEqual(21f, sim.Weather.TemperatureAt(5f), 0.01f);
        }

        // ------------------------------------------------------------------ economy

        [Test]
        public void SpendEarnAndRefuseOverspending()
        {
            var hub = new EventHub();
            var eco = new Economy(hub);
            eco.ResetTo(10000);
            var changes = new List<MoneyChanged>();
            hub.Subscribe<MoneyChanged>(e => changes.Add(e));
            Assert.IsTrue(eco.TrySpend(2500, "Lamp"));
            Assert.AreEqual(7500, eco.Money);
            Assert.IsFalse(eco.TrySpend(8000, "Sofa"));
            Assert.AreEqual(7500, eco.Money);
            Assert.IsFalse(eco.CanAfford(7501));
            Assert.IsTrue(eco.CanAfford(7500));
            eco.Earn(500, "Gift");
            Assert.AreEqual(8000, eco.Money);
            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual(-2500, changes[0].Delta);
            Assert.AreEqual(500, changes[1].Delta);
            Assert.AreEqual(8000, changes[1].Money);
        }

        [Test]
        public void NegativeAmountsAreRejected()
        {
            var eco = new Economy(new EventHub());
            eco.ResetTo(1000);
            Assert.IsFalse(eco.TrySpend(-50, "bad"));
            eco.Earn(-50, "bad");
            Assert.AreEqual(1000, eco.Money);
        }

        [Test]
        public void PurchaseAndEightyPercentRefund()
        {
            var eco = new Economy(new EventHub());
            eco.ResetTo(100000);
            Assert.IsTrue(eco.TryPurchase(45000, "Sofa"));
            Assert.AreEqual(55000, eco.Money);
            Assert.AreEqual(36000, eco.Refund(45000, "Sofa"));
            Assert.AreEqual(91000, eco.Money);
            Assert.AreEqual(1000, Economy.RefundFor(1250));
            Assert.AreEqual(2, Economy.RefundFor(3));
            Assert.AreEqual(0, Economy.RefundFor(0));
            Assert.IsFalse(eco.TryPurchase(1000000, "Piano"));
        }

        [Test]
        public void DailyIncomeArrivesAt1800OncePerDay()
        {
            Simulation sim = CoreTestKit.NewSim();
            CoreTestKit.RunUntilHour(sim, 17.9f);
            Assert.AreEqual(GameConstants.StartMoney, sim.Economy.Money);
            CoreTestKit.Run(sim, 10f);
            Assert.AreEqual(GameConstants.StartMoney + 18000, sim.Economy.Money);
            CoreTestKit.Run(sim, 23f * 60f);
            Assert.AreEqual(GameConstants.StartMoney + 18000, sim.Economy.Money);
            CoreTestKit.Run(sim, 60f);
            Assert.AreEqual(GameConstants.StartMoney + 36000, sim.Economy.Money);
        }

        [Test]
        public void WorkFromHomePaysSixThousandOnCompletion()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetAllNeeds(r, 90f);
            SmartObject desk = CoreTestKit.AddObject(sim, SmartObjectKind.Desk, Vector3.zero);
            ActionItem item = CoreTestKit.StartUsing(sim, r, desk, InteractionIds.WorkFromHome);
            CoreTestKit.Run(sim, 60f);
            Assert.AreEqual(GameConstants.StartMoney, sim.Economy.Money, "paid on completion");
            CoreTestKit.Run(sim, 61f);
            Assert.AreEqual(ActionState.Completed, item.State);
            Assert.AreEqual(GameConstants.StartMoney + 6000, sim.Economy.Money);
        }

        [Test]
        public void CafeCostsIsChargedAndFailsWithoutMoney()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            Resident r = CoreTestKit.R(sim, 1);
            SmartObject cafe = CoreTestKit.AddObject(sim, SmartObjectKind.CafeTable, Vector3.zero, SunExposure.Shade, 2);
            CoreTestKit.StartUsing(sim, r, cafe, InteractionIds.CoffeePastry);
            Assert.AreEqual(GameConstants.StartMoney - 1200, sim.Economy.Money);
            r.ClearQueue();
            cafe.ReleaseSlot(r.Id);

            sim.EconomyImpl.ResetTo(100);
            ActionItem broke = CoreTestKit.StartUsing(sim, r, cafe, InteractionIds.CoffeePastry);
            Assert.AreEqual(ActionState.Failed, broke.State);
            Assert.AreEqual(FailReasons.NoMoney, broke.FailReason);
            Assert.AreEqual(100, sim.Economy.Money);
        }

        // ------------------------------------------------------------------ décor

        private static RoomDecorInput Room(float area, int lights, int finish, int clutter, params int[] items)
        {
            var input = new RoomDecorInput { AreaM2 = area, LightCount = lights, FinishDecor = finish, ClutterCount = clutter };
            for (int i = 0; i < items.Length; i++) input.ItemDecor.Add(items[i]);
            return input;
        }

        [Test]
        public void DecorScoreFromItemsLightAndClutter()
        {
            Assert.AreEqual(3.5f, DecorService.Compute(Room(20f, 1, 0, 0, 4, 4, 2)), 1e-3f);
            Assert.AreEqual(1.5f, DecorService.Compute(Room(20f, 0, 0, 0, 4, 4, 2)), 1e-3f, "no light −1");
            Assert.AreEqual(4.0f, DecorService.Compute(Room(20f, 3, 0, 0, 4, 4, 2)), 1e-3f, "two or more lights +1.5");
            Assert.AreEqual(0.5f, DecorService.Compute(Room(20f, 1, 0, 2, 4, 4, 2)), 1e-3f, "clutter −1.5 each");
            Assert.AreEqual(4.5f, DecorService.Compute(Room(20f, 1, 4, 0, 4, 4, 2)), 1e-3f, "finishes count");
            Assert.AreEqual(10f, DecorService.Compute(Room(10f, 2, 0, 0, 50, 50)), 1e-3f, "clamped at 10");
            Assert.AreEqual(-10f, DecorService.Compute(Room(10f, 0, 0, 10)), 1e-3f, "clamped at −10");
            Assert.AreEqual(DecorService.Compute(Room(6f, 1, 0, 0, 3)), DecorService.Compute(Room(1f, 1, 0, 0, 3)), 1e-3f, "area at least 6 m²");
        }

        [Test]
        public void LovelyAndFilthyMoodletValues()
        {
            Assert.AreEqual(0, DecorService.LovelyValue(1.9f));
            Assert.AreEqual(2, DecorService.LovelyValue(2f));
            Assert.AreEqual(6, DecorService.LovelyValue(6.5f));
            Assert.AreEqual(10, DecorService.LovelyValue(10f));
            Assert.AreEqual(0, DecorService.FilthyValue(-2.9f));
            Assert.AreEqual(-3, DecorService.FilthyValue(-3f));
            Assert.AreEqual(-10, DecorService.FilthyValue(-10f));
        }

        [Test]
        public void DecorServiceStoresScoresAndPublishes()
        {
            var hub = new EventHub();
            var decor = new DecorService(hub);
            float published = float.NaN;
            hub.Subscribe<RoomDecorChanged>(e => published = e.Score);
            Assert.IsFalse(decor.HasRoom(2));
            decor.SetRoom(2, Room(20f, 1, 0, 0, 4, 4, 2));
            Assert.IsTrue(decor.HasRoom(2));
            Assert.AreEqual(3.5f, decor.GetScore(2), 1e-3f);
            Assert.AreEqual(3.5f, published, 1e-3f);
            decor.Clear();
            Assert.AreEqual(0f, decor.GetScore(2));
        }
    }
}
