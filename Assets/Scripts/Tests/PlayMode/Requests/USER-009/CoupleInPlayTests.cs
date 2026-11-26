using System.Collections;
using System.Linq;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.User009
{
    /// <summary>
    /// USER-009 in the running game, from docs/edu/GAME_SPINE.md §1 (DRAFT v1; the role split [O1] is an owner choice and is not tested):
    /// the player plays a couple of two residents, switches between them, they share one budget, and each has their own needs.
    /// </summary>
    [TestFixture]
    [Category("User009")]
    public sealed class CoupleInPlayTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ThePlayerCanSwitchBetweenTheTwoPartners_AndControlsBoth()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            ISelectionService selection = GameTestUtil.Get<ISelectionService>();
            Assert.AreEqual(2, registry.Household.Count);

            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 4; i++)
            {
                if (selection.SelectedId != 0) { seen.Add(selection.SelectedId); Assert.IsTrue(selection.CanControlSelected, "selected resident " + selection.SelectedId + " is not controllable"); }
                selection.CycleHousehold();
                yield return null;
            }
            CollectionAssert.AreEquivalent(registry.Household.Select(r => r.Id).ToArray(), seen.ToArray(), "cycling must reach both partners and no one else");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheCoupleSharesOnePurse_ButHasSeparateNeeds()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            IEconomy economy = GameTestUtil.Get<IEconomy>();
            IResident a = registry.Household[0], b = registry.Household[1];

            int before = economy.Money;
            Assert.IsTrue(economy.TrySpend(500, "test"));
            Assert.AreEqual(before - 500, economy.Money, "one shared budget");

            a.SetNeed(NeedType.Fun, 20f);
            b.SetNeed(NeedType.Fun, 80f);
            Assert.AreEqual(20f, a.GetNeed(NeedType.Fun), 0.01f);
            Assert.AreEqual(80f, b.GetNeed(NeedType.Fun), 0.01f, "each partner has their own needs");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BothPartnersAppearInTheStreetAsDifferentModels()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            IResidentViews views = GameTestUtil.Get<IResidentViews>();
            foreach (IResident r in registry.Household) Assert.IsNotNull(views.Get(r.Id), r.FullName + " has no body in the scene");
            Assert.AreNotEqual(registry.Household[0].Appearance, registry.Household[1].Appearance);
        }
    }
}
