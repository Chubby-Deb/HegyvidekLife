using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HL.Contracts;
using HL.Game.Neighbours;
using HL.Game.Street;
using HL.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// EDU-2 acceptance tests 9-12 in the real game: the household talks to the five situation neighbours through the normal
    /// action queue (Ask, Help, Invite are socials from the click menu); days pass by ticking the simulation clock.
    /// </summary>
    [TestFixture]
    [Category("Neighbours")]
    public sealed class NeighbourPlayTests
    {
        private const string ScreenDir = "docs/edu/visual/round-1";

        [TearDown] public void TearDown() { GameTestUtil.TearDown(); }

        private static IEnumerator Start()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            GameTestUtil.AdvanceClockTo(17f); // after work: most neighbours are home
            yield return GameTestUtil.Frames(5);
        }

        private static NeighbourService Service() { return (NeighbourService)GameTestUtil.Get<INeighbourService>(); }
        private static StreetService Street() { return (StreetService)GameTestUtil.Get<IStreetService>(); }
        private static IResident Household(int i) { return GameTestUtil.Get<IResidentRegistry>().Household[i]; }

        private static int Who(NeighbourService s, string situation)
        {
            foreach (NeighbourSave n in s.Model.Neighbours) if (n.Situation == situation) return n.ResidentId;
            Assert.Fail("no neighbour has " + situation);
            return 0;
        }

        /// <summary>The click-menu options an actor gets on a neighbour.</summary>
        private static List<MenuOption> Menu(int actor, int neighbour)
        {
            var into = new List<MenuOption>();
            GameTestUtil.Get<IInteractionMenu>().BuildOptions(new ContextMenuRequest { ActorId = actor, TargetKind = ClickTargetKind.Resident, TargetId = neighbour }, into);
            return into;
        }

        /// <summary>Runs the game until the neighbour is home (away residents get no social options).</summary>
        private static IEnumerator UntilHome(int neighbour)
        {
            IResident n = GameTestUtil.Get<IResidentRegistry>().Get(neighbour);
            Assert.IsNotNull(n);
            if (n.IsAway) yield return GameTestUtil.RunUntil(() => !n.IsAway, GameSpeed.Ultra, 120f);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            Assert.IsFalse(n.IsAway, "neighbour " + neighbour + " never came home");
        }

        /// <summary>
        /// Brings the actor next to the neighbour, enqueues the social and runs until it ends. A neighbour still walking home
        /// can be lost on the way ("stuck"); like a player clicking again, it retries up to three times.
        /// </summary>
        private static IEnumerator Talk(IResident actor, int neighbour, SocialKind social)
        {
            IResident n = GameTestUtil.Get<IResidentRegistry>().Get(neighbour);
            bool done = false;
            string why = null;
            for (int attempt = 0; attempt < 3 && !done; attempt++)
            {
                if (attempt > 0) yield return GameTestUtil.RunGameMinutes(10f, GameSpeed.Ultra, 30f);
                yield return UntilHome(neighbour);
                Vector3 p;
                if (GameTestUtil.TryNavPoint(n.Position + Vector3.right * 1.2f, 3f, out p)) GameTestUtil.Teleport(actor.Id, p);
                bool ended = false;
                System.Action<ActionEnded> onEnd = e =>
                {
                    if (e.ResidentId != actor.Id || e.Action == null || e.Action.Request.Kind != ActionKind.Social || e.Action.Request.Social != social) return;
                    ended = true; done = e.State == ActionState.Completed; why = e.State + " " + e.Action.FailReason;
                };
                Services.Events.Subscribe(onEnd);
                Assert.IsNotNull(actor.Enqueue(ActionRequest.Talk(neighbour, social)), "Enqueue refused " + social);
                yield return GameTestUtil.RunUntil(() => ended, GameSpeed.Ultra, 120f);
                Services.Events.Unsubscribe(onEnd);
                GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            }
            Assert.IsTrue(done, social + " with " + neighbour + " did not complete in 3 tries (" + (why ?? "no end") + ", away " + n.IsAway + ")");
        }

        /// <summary>Ticks the clock to 08:00 of a later day, hour by hour so hourly and daily events fire.</summary>
        private static IEnumerator ToDay(int day)
        {
            ISimulation sim = GameTestUtil.Get<ISimulation>();
            int guard = 0;
            while ((sim.Clock.Day < day || sim.Clock.HourOfDay < 8f) && guard++ < 24 * 12)
            {
                sim.Tick(60f);
                if (guard % 6 == 0) yield return null;
            }
            Assert.AreEqual(day, sim.Clock.Day);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator T09_AskAllFive_JournalShowsFiveNotesInTheirWords()
        {
            yield return Start();
            NeighbourService s = Service();
            Assert.AreEqual(5, s.Model.Neighbours.Count, "five situation neighbours");
            IResident he = Household(1); // O1 = A: he runs home, garden and neighbours
            foreach (NeighbourSave n in s.Model.Neighbours.ToList())
            {
                yield return UntilHome(n.ResidentId);
                Assert.IsTrue(Menu(he.Id, n.ResidentId).Any(o => o.Request.Social == SocialKind.AskSituation), "Ask offered for " + n.Situation);
                yield return Talk(he, n.ResidentId, SocialKind.AskSituation);
                Assert.IsFalse(Menu(he.Id, n.ResidentId).Any(o => o.Request.Social == SocialKind.AskSituation), "Ask again the same day for " + n.Situation);
            }
            Assert.AreEqual(5, s.Notes.Count, "five journal notes");
            foreach (NeighbourNoteSave note in s.Notes)
            {
                bool theirs = s.Model.Data.situations.Any(x => x.lines_hu.ask.Contains(note.Line));
                Assert.IsTrue(theirs, "note is not one of the neighbours' ask lines: " + note.Line);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator T10_HelpBoarGarden_ClearsFruitNextDoor_FewerBoarVisitsThere()
        {
            yield return Start();
            NeighbourService s = Service();
            StreetService street = Street();
            int boar = Who(s, "boar_garden");
            int plot; SmartObjectKind kind; string action;
            Assert.IsTrue(s.Model.HelpPlan(boar, street.Model, out plot, out kind, out action));
            Assert.IsTrue(street.Model.Plot(plot).Fruit, "fruit lies on the next plot before the help");
            float before = street.Model.BoarChance(plot);
            IResident he = Household(1);
            float rel = GameTestUtil.Get<ISimulation>().Relationships.Get(he.Id, boar);

            yield return Talk(he, boar, SocialKind.HelpNeighbour);
            yield return GameTestUtil.RunUntil(() => !street.Model.Plot(plot).Fruit, GameSpeed.Ultra, 150f);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            Assert.IsFalse(street.Model.Plot(plot).Fruit, "the helped action collected the fruit");
            Assert.Less(street.Model.BoarChance(plot), before, "boar chance falls on the helped plot");
            // +10 from the help (EditMode T3 checks the exact value); the talk itself adds the usual social gain on top
            Assert.GreaterOrEqual(GameTestUtil.Get<ISimulation>().Relationships.Get(he.Id, boar), rel + s.Model.Data.HelpRelationship);
            Assert.AreEqual(1, s.Model.Of(boar).HelpCount);
            // EDU-3 test 11 compares seeded boar nights with and without the help (StreetModelTests); here the inputs differ.
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator T11_EpisodeSwitch_GreetingRemembersHelp_InvitedPlotKeepsState()
        {
            yield return Start();
            NeighbourService s = Service();
            StreetService street = Street();
            ISimulation sim = GameTestUtil.Get<ISimulation>();
            IResident she = Household(0), he = Household(1);
            int boar = Who(s, "boar_garden"), yard = Who(s, "paved_yard");
            int yardPlot = StreetPlots.Load().PlotOfSituation("paved_yard");

            yield return Talk(he, boar, SocialKind.HelpNeighbour);
            int boarPlot; SmartObjectKind kind; string action;
            s.Model.HelpPlan(boar, street.Model, out boarPlot, out kind, out action);
            yield return GameTestUtil.RunUntil(() => s.Model.Of(boar).HelpCount > 0, GameSpeed.Ultra, 150f);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            Assert.AreEqual(1, s.Model.Of(boar).HelpCount, "help done");

            Assert.IsFalse(Menu(he.Id, yard).Any(o => o.Request.Social == SocialKind.InviteScheme), "O1 = A: he does not invite");
            sim.Relationships.Add(she.Id, yard, 100f);
            for (int tries = 0; tries < 6 && s.Model.Of(yard).SchemeEpisode < 0; tries++)
            {
                if (!Menu(she.Id, yard).Any(o => o.Request.Social == SocialKind.InviteScheme)) yield return ToDay(sim.Clock.Day + 1);
                yield return Talk(she, yard, SocialKind.InviteScheme);
            }
            Assert.GreaterOrEqual(s.Model.Of(yard).SchemeEpisode, 0, "invite accepted at full relationship");
            Assert.IsTrue(street.Model.Plot(yardPlot).HasBarrel, "the scheme puts a barrel on the yard");

            // listen from here: the couple may meet the neighbour on their own while the days pass, which uses up the
            // once-per-episode greeting before the test's own meeting
            string remember = s.Model.Data.Find("boar_garden").lines_hu.remember[0];
            string heard = null;
            System.Action<SpeechSpoken> onSpeech = e => { if (e.SpeakerId == boar && e.Line == remember) heard = e.Line; };
            Services.Events.Subscribe(onSpeech);
            int nextEpisodeDay = 2 + 3 * StreetModel.EpisodeOfDay(sim.Clock.Day);
            yield return ToDay(nextEpisodeDay);
            Assert.AreEqual(StreetModel.EpisodeOfDay(nextEpisodeDay), StreetModel.EpisodeOfDay(sim.Clock.Day));
            Assert.IsTrue(street.Model.Plot(yardPlot).HasBarrel, "the invited neighbour's plot keeps its barrel");
            if (heard == null) Services.Events.Publish(new ConversationStarted(0, he.Id, boar));
            yield return null;
            Services.Events.Unsubscribe(onSpeech);
            Assert.AreEqual(remember, heard, "greeting refers to the earlier help");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator T12_Screenshots_AskBubble_InviteMenu_Journal()
        {
            yield return Start();
            NeighbourService s = Service();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            string dir = Path.Combine(GameTestUtil.ProjectRoot, ScreenDir);
            Directory.CreateDirectory(dir);
            IResident she = Household(0), he = Household(1);
            int tidy = Who(s, "tidy_strip"), yard = Who(s, "paved_yard");

            // pause the moment the neighbour answers: at Ultra speed the bubble would expire before the shot
            System.Action<SpeechSpoken> pause = e => { if (e.SpeakerId == tidy && e.ConversationId == 0) GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused); };
            Services.Events.Subscribe(pause);
            yield return Talk(he, tidy, SocialKind.AskSituation);
            Services.Events.Unsubscribe(pause);
            IResident n = GameTestUtil.Get<IResidentRegistry>().Get(tidy);
            // the capture frames the pivot near its top edge: aim past the neighbour so head and bubble stay in the picture
            Vector3 ahead = Vector3.ProjectOnPlane(rig.Camera.transform.forward, Vector3.up).normalized;
            rig.FocusOn(n.Position + ahead * 5f, 10f, true);
            yield return GameTestUtil.Frames(10);
            Assert.IsTrue(Object.FindAnyObjectByType<HL.Game.Social.BubbleManager>().HasSpeech(tidy), "the neighbour's answer shows as a bubble");
            yield return ScreenshotUtil.Capture(rig.Camera, Path.Combine(dir, "edu2_ask_bubble.png"), true);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);

            yield return GameTestUtil.RunGameMinutes(GameConstants.SpeechMinutes + 2f, GameSpeed.Normal, 30f); // bubbles clear
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            IResident y = GameTestUtil.Get<IResidentRegistry>().Get(yard);
            rig.SetPose(y.Position, rig.Camera.transform.eulerAngles.y, 40f, 7f);
            yield return GameTestUtil.Frames(10);
            Assert.IsTrue(Menu(she.Id, yard).Any(o => o.Request.Social == SocialKind.InviteScheme), "Invite offered to the Green Office partner");
            Vector3 sp = rig.Camera.WorldToScreenPoint(y.Position + Vector3.up);
            UIRoot ui = Object.FindAnyObjectByType<UIRoot>();
            ui.ContextMenu.Show(new ContextMenuRequest { ActorId = she.Id, TargetKind = ClickTargetKind.Resident, TargetId = yard, WorldPoint = y.Position, ScreenPoint = sp });
            yield return GameTestUtil.Frames(10);
            yield return ScreenshotUtil.Capture(rig.Camera, Path.Combine(dir, "edu2_invite_menu.png"), true);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);
            ui.ContextMenu.Close(false);

            ui.ToggleJournal();
            yield return GameTestUtil.Frames(3);
            var texts = new List<string>();
            ui.Journal.CollectTexts(texts);
            Assert.IsTrue(texts.Any(t => t.Contains(s.Notes[0].Line)), "journal shows the neighbour's words");
            yield return ScreenshotUtil.Capture(rig.Camera, Path.Combine(dir, "edu2_journal.png"), true);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);
            ui.ToggleJournal();
        }
    }
}
