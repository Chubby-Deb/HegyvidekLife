using System.Collections;
using System.Linq;
using HL.Contracts;
using HL.Game.Neighbours;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.Edu2
{
    /// <summary>
    /// EDU-2 in the running game, beyond Build's T09-T12: the neighbours' state goes through the real service's Capture/Restore
    /// (the path SaveGame.Neighbours uses), and a neighbour is never directable (the only social options are the EDU-2 ones).
    /// Category Edu2Live.
    /// </summary>
    [TestFixture, Category("Edu2Live")]
    public sealed class NeighbourLiveStateTests
    {
        [TearDown] public void TearDown() { GameTestUtil.TearDown(); }

        [UnityTest, Timeout(600000)]
        public IEnumerator ServiceState_SurvivesCaptureAndRestore_AskStaysUsedUp()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            var s = (NeighbourService)GameTestUtil.Get<INeighbourService>();
            int day = GameTestUtil.Get<ISimulation>().Clock.Day;
            NeighbourSave first = s.Model.Neighbours[0];
            Assert.IsNotNull(s.Model.Ask(first.ResidentId, day, "Teszt", "most"));
            s.Model.Helped(first.ResidentId, day, "Teszt", "most");

            string json = JsonUtility.ToJson(s.Capture());
            s.Restore(new NeighbourStateSave());                // a different state in between
            s.Restore(JsonUtility.FromJson<NeighbourStateSave>(json));

            Assert.AreEqual(json, JsonUtility.ToJson(s.Capture()), "the neighbours' state is restored exactly");
            Assert.AreEqual(2, s.Notes.Count, "the journal comes back with the state");
            Assert.IsFalse(s.Model.CanAsk(first.ResidentId, day), "Ask stays used up for the day after loading");
            Assert.AreEqual(1, s.Model.Of(first.ResidentId).HelpCount);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NeighbourMenus_TalkToThatNeighbour_NeverOrderThemToUseAnObject()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            GameTestUtil.AdvanceClockTo(17f);
            yield return GameTestUtil.Frames(5);
            var s = (NeighbourService)GameTestUtil.Get<INeighbourService>();
            var he = GameTestUtil.Get<IResidentRegistry>().Household[1];
            foreach (NeighbourSave n in s.Model.Neighbours)
            {
                var opts = new System.Collections.Generic.List<MenuOption>();
                GameTestUtil.Get<IInteractionMenu>().BuildOptions(new ContextMenuRequest { ActorId = he.Id, TargetKind = ClickTargetKind.Resident, TargetId = n.ResidentId }, opts);
                foreach (MenuOption o in opts.Where(x => x.Request.Kind == ActionKind.Social && (x.Request.Social == SocialKind.AskSituation || x.Request.Social == SocialKind.HelpNeighbour || x.Request.Social == SocialKind.InviteScheme)))
                    Assert.AreEqual(n.ResidentId, o.Request.TargetResidentId, "an EDU-2 option talks to this neighbour");
                Assert.IsFalse(opts.Any(o => o.Request.Kind == ActionKind.UseObject), n.Situation + ": a neighbour cannot be ordered to use an object (autonomous residents)");
            }
        }
    }
}
