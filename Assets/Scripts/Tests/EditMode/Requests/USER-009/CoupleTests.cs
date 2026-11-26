using System.Collections.Generic;
using System.Linq;
using HL.Contracts;
using HL.Core;
using HL.Game.Residents;
using HL.Tests.EditMode.Requests.User008;
using NUnit.Framework;

namespace HL.Tests.EditMode.Requests.User009
{
    /// <summary>
    /// USER-009 (owner play-test 2, 2026-11-26): "The two playable characters become a couple: one woman and one man."
    /// What it means for play (shared home, budget, who does what) follows Mechanics' GAME_SPINE (not written yet): these
    /// tests only fix what the owner said: two playable residents, one woman and one man (name and model), one family name,
    /// for every seed. Expected RED until Build changes the household roster.
    /// </summary>
    public sealed class CoupleTests
    {
        private static List<IResident> Household(int seed)
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = seed });
            return sim.Residents.Household.ToList();
        }

        [Test]
        public void TheHouseholdIsTwoPlayableResidents()
        {
            Assert.AreEqual(2, GameConstants.HouseholdCount);
            for (int seed = 1; seed <= 40; seed++) Assert.AreEqual(2, Household(seed).Count, "seed " + seed);
        }

        [Test]
        public void OneIsAWomanAndOneIsAMan_ByName_ForEverySeed()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var sexes = Household(seed).Select(r => NamesGenderTestKit.OfName(r.GivenName)).OrderBy(s => s).ToArray();
                Assert.AreEqual(new[] { Sex.Female, Sex.Male }, sexes, "seed " + seed + ": " + string.Join(" & ", Household(seed).Select(r => r.FullName).ToArray()));
            }
        }

        [Test]
        public void OneIsAWomanAndOneIsAMan_ByModel_ForEverySeed()
        {
            CharacterLibrary lib = NamesGenderTestKit.Library();
            for (int seed = 1; seed <= 40; seed++)
            {
                var sexes = Household(seed).Select(r => NamesGenderTestKit.ModelSex(lib, r)).OrderBy(s => s).ToArray();
                Assert.AreEqual(new[] { Sex.Female, Sex.Male }, sexes, "seed " + seed);
            }
        }

        [Test]
        public void TheCoupleSharesOneFamilyNameAndTwoDifferentGivenNames()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                List<IResident> h = Household(seed);
                string fam0 = h[0].FullName.Replace(h[0].GivenName, string.Empty).Trim(), fam1 = h[1].FullName.Replace(h[1].GivenName, string.Empty).Trim();
                Assert.AreEqual(fam0, fam1, "seed " + seed + ": a couple shares a family name");
                Assert.AreNotEqual(h[0].GivenName, h[1].GivenName, "seed " + seed);
            }
        }

        [Test]
        public void TheTwoPlayableModelsAreDifferent_SoThePlayerCanTellThemApart()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                List<IResident> h = Household(seed);
                Assert.AreNotEqual(h[0].Appearance, h[1].Appearance, "seed " + seed);
            }
        }

        [Test]
        public void NeighboursStillExistAndAreNotPlayable()
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = 3, NeighbourCount = GameConstants.NeighbourCount });
            Assert.AreEqual(2, sim.Residents.Household.Count);
            Assert.AreEqual(2 + GameConstants.NeighbourCount, sim.Residents.All.Count);
            Assert.AreEqual(2, sim.Residents.All.Count(r => r.IsHousehold));
        }
    }
}
