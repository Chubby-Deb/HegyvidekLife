using HL.Contracts;
using HL.Core;
using NUnit.Framework;

namespace HL.Tests.EditMode.Requests.User002
{
    /// <summary>
    /// USER-002 (owner play-test, 2026-11-26): "Starting money = 1% of the current value." The value before the request was
    /// 2,500,000 Ft (docs/GAME_SPEC.md budget line; GameConstants.StartMoney), so the new value is 25,000 Ft.
    /// NOTE for Build: ClockEconomyDecorTests still assert 2500000 in four places; they must move to GameConstants.StartMoney.
    /// </summary>
    public sealed class StartingMoneyTests
    {
        /// <summary>The start value before USER-002 (GAME_SPEC: "the household starts with 2,500,000 Ft").</summary>
        private const int PreviousStartMoney = 2500000;

        [Test]
        public void StartMoney_IsOnePercentOfThePreviousValue()
        {
            Assert.AreEqual(PreviousStartMoney / 100, GameConstants.StartMoney);
            Assert.AreEqual(25000, GameConstants.StartMoney);
        }

        [Test]
        public void NewGame_GivesTheHouseholdExactlyTheStartMoney()
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = 7 });
            Assert.AreEqual(GameConstants.StartMoney, sim.Economy.Money);
            Assert.AreEqual(25000, sim.Economy.Money);
        }

        [Test]
        public void NewPurseStartsWithTheStartMoney()
        {
            Assert.AreEqual(GameConstants.StartMoney, new Economy(new EventHub()).Money);
        }

        [Test]
        public void SecondNewGameResetsToTheStartMoneyNotTheOldBalance()
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = 7 });
            Assert.IsTrue(sim.Economy.TrySpend(1000, "test"));
            sim.NewGame(new NewGameConfig { Seed = 8 });
            Assert.AreEqual(25000, sim.Economy.Money);
        }

        [Test]
        public void StartMoneyStillBuysSomething_NotZeroAndNotNegative()
        {
            Assert.Greater(GameConstants.StartMoney, 0);
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = 7 });
            Assert.IsTrue(sim.Economy.CanAfford(1), "the household cannot afford anything at the start");
            Assert.IsFalse(sim.Economy.CanAfford(PreviousStartMoney), "the old budget must no longer be affordable");
        }
    }
}
