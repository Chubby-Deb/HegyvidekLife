using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;

namespace HL.Tests.EditMode
{
    /// <summary>USER-002: a new game starts with 1 % of the former 2,500,000 Ft, taken from the balance data.</summary>
    public sealed class StartMoneyTests
    {
        [Test]
        public void BalanceData_StartMoneyIsOnePercentOfTheFormerValue()
        {
            Assert.AreEqual(25000, GameBalance.Load().startMoney);
            Assert.AreEqual(25000, GameConstants.StartMoney, "the fallback must match the data");
        }

        [Test]
        public void NewGame_UsesTheStartMoneyOfTheConfig()
        {
            var sim = new HL.Core.Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { HouseholdCount = 0, NeighbourCount = 0, StartMoney = GameBalance.Load().startMoney });
            Assert.AreEqual(25000, sim.Economy.Money);
            sim.NewGame(new NewGameConfig { HouseholdCount = 0, NeighbourCount = 0, StartMoney = 777 });
            Assert.AreEqual(777, sim.Economy.Money, "the start money comes from the config, not a constant");
        }
    }
}
