using System.Collections.Generic;
using System.Linq;
using HL.Contracts;
using HL.Core;
using HL.Game.Residents;
using NUnit.Framework;

namespace HL.Tests.EditMode.Requests.User008
{
    /// <summary>
    /// USER-008 (owner play-test 2, 2026-11-26): "a resident with a female (Hungarian) name appears as a female character, a
    /// male name as male." For every named resident of every new game (many seeds, full neighbour roster) the gender of the
    /// model (character library look) equals the gender of the given name. Expected RED until Build maps names to models.
    /// </summary>
    public sealed class GenderFollowsNameTests
    {
        private static IEnumerable<IResident> Roster(int seed)
        {
            var sim = new Simulation(new EventHub());
            sim.NewGame(new NewGameConfig { Seed = seed, NeighbourCount = GameConstants.NeighbourCount });
            return sim.Residents.All.ToList();
        }

        [Test]
        public void EveryGivenNameHasAKnownGender()
        {
            var unknown = new HashSet<string>();
            for (int seed = 1; seed <= 60; seed++)
                foreach (IResident r in Roster(seed))
                    if (NamesGenderTestKit.OfName(r.GivenName) == Sex.Unknown) unknown.Add(r.GivenName);
            Assert.IsEmpty(unknown, "names with no known gender (add to NamesGenderTestKit if they are real Hungarian names): " + string.Join(", ", unknown.ToArray()));
        }

        [Test]
        public void EveryModelHasAGender()
        {
            CharacterLibrary lib = NamesGenderTestKit.Library();
            var unknown = new List<string>();
            for (int i = 0; i < lib.Count; i++)
                if (NamesGenderTestKit.OfLook(lib.LookOf(i)) == Sex.Unknown) unknown.Add(i + ":" + lib.LookOf(i));
            Assert.IsEmpty(unknown, "looks whose gender cannot be read from the name: " + string.Join(", ", unknown.ToArray()));
        }

        [Test]
        public void EveryNamedResidentsModelMatchesTheNamesGender_Across60Games()
        {
            CharacterLibrary lib = NamesGenderTestKit.Library();
            var mismatches = new List<string>();
            int checkedResidents = 0;
            for (int seed = 1; seed <= 60; seed++)
                foreach (IResident r in Roster(seed))
                {
                    checkedResidents++;
                    Sex name = NamesGenderTestKit.OfName(r.GivenName), model = NamesGenderTestKit.ModelSex(lib, r);
                    if (name != model) mismatches.Add("seed " + seed + ": " + r.FullName + " (name " + name + ") shows as " + lib.LookOf(r.Appearance) + " (" + model + ")");
                }
            Assert.Greater(checkedResidents, 200, "too few residents were checked");
            Assert.IsEmpty(mismatches, mismatches.Count + " of " + checkedResidents + " residents have a model of the other gender (first 10):\n" + string.Join("\n", mismatches.Take(10).ToArray()));
        }

        [Test]
        public void TheLibraryOffersBothGenders_SoTheMappingIsPossible()
        {
            CharacterLibrary lib = NamesGenderTestKit.Library();
            var set = Enumerable.Range(0, lib.Count).Select(i => NamesGenderTestKit.OfLook(lib.LookOf(i))).ToList();
            Assert.IsTrue(set.Contains(Sex.Female), "no female model");
            Assert.IsTrue(set.Contains(Sex.Male), "no male model");
        }

        [Test]
        public void SameSeedGivesTheSameModelsAgain_TheMappingIsDeterministic()
        {
            var a = Roster(77).Select(r => r.FullName + ":" + r.Appearance).ToList();
            var b = Roster(77).Select(r => r.FullName + ":" + r.Appearance).ToList();
            CollectionAssert.AreEqual(a, b);
        }
    }
}
