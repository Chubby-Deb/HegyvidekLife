using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HL.Contracts;
using HL.Game.Species;
using HL.Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// EDU-1 acceptance tests 7–11 (+ the journal-UI part of test 6) in the real game: the pointer is moved with the Input
    /// System onto a tree crown seen from above, so the card comes through the normal hover path (M5 raycast → species
    /// service → tooltip). Test 7 uses a fixture copy of the catalogue that sets one street tree to verified
    /// aesculus_hippocastanum; the real data assign no tree (EDU-1 §3.2).
    /// </summary>
    [TestFixture]
    [Category("Species")]
    public sealed class SpeciesHoverTests
    {
        private const string FixtureSpecies = "aesculus_hippocastanum";
        private const string ScreenDir = "docs/edu/visual/edu1";

        private Mouse addedMouse;
        private bool inputSettingsChanged;
        private InputSettings.BackgroundBehavior savedBackground;
        private InputSettings.EditorInputBehaviorInPlayMode savedEditorBehaviour;
        private SpeciesCatalogue fixture;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (addedMouse != null) { InputSystem.RemoveDevice(addedMouse); addedMouse = null; }
            if (inputSettingsChanged)
            {
                InputSystem.settings.backgroundBehavior = savedBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehaviour;
                inputSettingsChanged = false;
            }
            if (fixture != null) { Object.Destroy(fixture); fixture = null; }
            GameTestUtil.TearDown();
            yield return null;
        }

        // ------------------------------------------------------------------ tests

        [UnityTest, Timeout(300000)]
        public IEnumerator T07_VerifiedTree_ShowsSpeciesCardAndHidesWhenPointerLeaves()
        {
            yield return Start();
            SpeciesService svc = Service();
            int tree = UseFixture(svc);
            yield return PointAtTree(tree);
            string shown = Tooltip().ShownText;
            Assert.IsNotNull(svc.Hovered, "no species card under the pointer");
            Assert.AreEqual(FixtureSpecies, svc.Hovered.Id);
            Assert.IsNotNull(shown, "tooltip hidden");
            StringAssert.Contains(svc.Hovered.Name, shown);
            StringAssert.Contains("Aesculus hippocastanum", shown);
            StringAssert.Contains("Forrás:", shown);
            foreach (string s in svc.Hovered.Sentences) StringAssert.Contains(s, shown);

            yield return MovePointer(new Vector2(Screen.width * 0.5f, Screen.height - 4f));    // sky
            yield return null;   // the hover event comes in LateUpdate; the tooltip hides in the next Update
            Assert.IsNull(svc.Hovered, "card still hovered after the pointer left");
            Assert.IsNull(Tooltip().ShownText, "card still visible one frame after the pointer left");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T08_StreetTreeNearNo28_ShowsNotRecordedCard()
        {
            yield return Start();
            SpeciesService svc = Service();
            int tree = TreeNear(svc.Catalogue, "Böszörményi út 28");
            Assert.GreaterOrEqual(tree, 0, "no street tree near No. 28 in the catalogue");
            yield return PointAtTree(tree);
            Assert.IsNotNull(svc.Hovered, "no card over the street tree near No. 28");
            Assert.IsTrue(svc.Hovered.IsUnknown);
            string shown = Tooltip().ShownText;
            StringAssert.Contains("Utcai sorfa", shown);
            foreach (SpeciesEntry e in svc.Catalogue.Species) StringAssert.DoesNotContain(e.NameHu, shown.Split('\n')[0]);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T09_YardTree_ShowsNoSpeciesCard()
        {
            yield return Start();
            SpeciesService svc = Service();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            var street = new HashSet<int>(svc.Catalogue.StreetTrees.Select(r => r.WorldIndex));
            int yard = -1;
            for (int i = 0; i < world.Trees.Count && yard < 0; i++)
            {
                TreeInfo t = world.Trees[i];
                if (t.Backdrop || street.Contains(i) || t.CrownRadius < 1.5f) continue;
                bool alone = true;
                foreach (int s in street) if ((world.Trees[s].Position - t.Position).sqrMagnitude < 25f * 25f) { alone = false; break; }
                if (alone) yard = i;
            }
            Assert.GreaterOrEqual(yard, 0, "no yard tree found");
            yield return PointAtTree(yard);
            Assert.IsNull(svc.Hovered, "a yard tree got a species card");
            string shown = Tooltip().ShownText;
            if (shown != null) { StringAssert.DoesNotContain("Utcai sorfa", shown); StringAssert.DoesNotContain("Forrás:", shown); }
            Assert.IsNull(svc.CardForTree(yard));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T10_SaveQuitLoad_KeepsJournal()
        {
            yield return Start();
            SpeciesService svc = Service();
            svc.Restore(null);
            Assert.IsTrue(svc.AddToJournal("robinia_pseudoacacia", "Böszörményi út 28"));
            Assert.IsTrue(svc.AddToJournal("tilia_tomentosa", "Böszörményi út 16"));
            ISaveService saves = GameTestUtil.Get<ISaveService>();
            Assert.IsTrue(saves.Save("edu1test"), "save failed");
            svc.Restore(null);
            Assert.AreEqual(0, svc.Journal.Count);
            Assert.IsTrue(saves.Load("edu1test"), "load failed");
            yield return GameTestUtil.Frames(3);
            Assert.AreEqual(2, svc.Journal.Count, "journal entries lost over save/load");
            Assert.AreEqual("robinia_pseudoacacia", svc.Journal[0].Id);
            Assert.AreEqual("Böszörményi út 16", svc.Journal[1].FirstSeenAt);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T06b_JournalUi_HasNoCountAndNoTotal()
        {
            yield return Start();
            SpeciesService svc = Service();
            svc.Restore(null);
            svc.AddToJournal("robinia_pseudoacacia", "Böszörményi út 28");
            svc.AddToJournal("styphnolobium_japonicum", "Böszörményi út 30");
            UIRoot ui = Object.FindAnyObjectByType<UIRoot>();
            ui.ToggleJournal();
            yield return GameTestUtil.Frames(2);
            Assert.IsTrue(ui.Journal.IsOpen);
            var texts = new List<string>();
            ui.Journal.CollectTexts(texts);
            Assert.IsTrue(texts.Any(t => t.Contains(SpeciesJournalWindow.Title)), "journal title missing");
            var count = new Regex(@"\d+\s*/\s*\d+|\b\d+\s*(faj|db|darab)\b|\bösszesen\b|\btaláltál\b|\bpont\b|\bpontszám|\bjutalom", RegexOptions.IgnoreCase);
            // Hungarian legal citations ("269/2007. Korm. rendelet") are sourced hover text, not a count.
            var decree = new Regex(@"\b\d+/(19|20)\d{2}\.");
            foreach (string t in texts) Assert.IsFalse(count.IsMatch(decree.Replace(t, "")), "journal shows a count/total: \"" + t + "\"");
            ui.ToggleJournal();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator T11_Screenshots_CardAndJournal()
        {
            yield return Start();
            SpeciesService svc = Service();
            int tree = UseFixture(svc);
            yield return PointAtTree(tree);
            Assert.IsNotNull(Tooltip().ShownText, "no card to photograph");
            string dir = Path.Combine(GameTestUtil.ProjectRoot, ScreenDir);
            Directory.CreateDirectory(dir);
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            yield return CaptureWithCard(tree, Path.Combine(dir, "hover_01.png"));

            int unknown = TreeNear(svc.Catalogue, "Böszörményi út 28");
            yield return PointAtTree(unknown);
            yield return CaptureWithCard(unknown, Path.Combine(dir, "hover_02_not_recorded.png"));

            svc.Restore(null);
            svc.AddToJournal(FixtureSpecies, "Böszörményi út 28");
            svc.AddToJournal("robinia_pseudoacacia", "Böszörményi út 30");
            UIRoot ui = Object.FindAnyObjectByType<UIRoot>();
            ui.ToggleJournal();
            yield return GameTestUtil.Frames(3);
            yield return ScreenshotUtil.Capture(rig.Camera, Path.Combine(dir, "journal_01.png"), true);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);
            ui.ToggleJournal();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Screenshot with the hover card on it. The capture renders at its own resolution, so the pointer is
        /// re-queued over the crown in capture pixels; otherwise it misses the tree and the card hides.</summary>
        private IEnumerator CaptureWithCard(int index, string file)
        {
            TreeInfo t = GameTestUtil.Get<IWorldData>().Trees[index];
            Vector3 top = t.Position + Vector3.up * (t.Height - 0.3f);
            Camera cam = GameTestUtil.Get<ICameraRig>().Camera;
            string shownAtCapture = null;
            yield return ScreenshotUtil.Capture(cam, file, true,
                () =>
                {
                    Vector3 sp = cam.WorldToScreenPoint(top);
                    InputSystem.QueueStateEvent(PointerMouse(), new MouseState { position = new Vector2(sp.x, sp.y) });
                },
                () => shownAtCapture = Tooltip().ShownText);
            Assert.IsNotNull(ScreenshotUtil.LastPath, ScreenshotUtil.LastError);
            Assert.IsNotNull(shownAtCapture, "hover card not visible when the screenshot was taken");
        }

        private static IEnumerator Start()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            GameTestUtil.AdvanceClockTo(11f);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            yield return GameTestUtil.Frames(5);
        }

        private static SpeciesService Service()
        {
            var svc = (SpeciesService)GameTestUtil.Get<ISpeciesService>();
            Assert.IsNotNull(svc.Catalogue, "no generated species catalogue (run BuildAll / the species importer)");
            Assert.AreEqual(94, svc.Catalogue.StreetTrees.Count(r => r.WorldIndex >= 0), "catalogue street trees not matched to the world");
            return svc;
        }

        private static UiTooltip Tooltip()
        {
            var t = Object.FindAnyObjectByType<UiTooltip>();
            Assert.IsNotNull(t, "no tooltip");
            return t;
        }

        private int UseFixture(SpeciesService svc)
        {
            fixture = Object.Instantiate(svc.Catalogue);
            fixture.StreetTrees = svc.Catalogue.StreetTrees.Select(r => new StreetTreeRow
            {
                WorldIndex = r.WorldIndex, X = r.X, Y = r.Y, Address = r.Address, Assignment = r.Assignment, Species = r.Species
            }).ToList();
            StreetTreeRow row = fixture.StreetTrees.Where(r => r.WorldIndex >= 0).OrderBy(r => r.Address == "Böszörményi út 30" ? 0 : 1).First();
            row.Assignment = "verified";
            row.Species = FixtureSpecies;
            row.SourceUrl = "test fixture";
            svc.UseCatalogue(fixture);
            return row.WorldIndex;
        }

        private static int TreeNear(SpeciesCatalogue cat, string address)
        {
            StreetTreeRow row = cat.StreetTrees.FirstOrDefault(r => r.WorldIndex >= 0 && r.Address == address);
            return row != null ? row.WorldIndex : -1;
        }

        /// <summary>Looks steeply down on the tree and puts the pointer on its crown top.</summary>
        private IEnumerator PointAtTree(int index)
        {
            IWorldData world = GameTestUtil.Get<IWorldData>();
            TreeInfo t = world.Trees[index];
            Vector3 top = t.Position + Vector3.up * (t.Height - 0.3f);
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            rig.SetPose(t.Position, rig.Yaw, 80f, 30f);
            yield return GameTestUtil.Frames(40);
            Vector3 sp = rig.Camera.WorldToScreenPoint(top);
            Assert.Greater(sp.z, 0f, "tree behind the camera");
            yield return MovePointer(new Vector2(sp.x, sp.y));
            yield return GameTestUtil.Frames(3);
        }

        private Mouse PointerMouse()
        {
            if (!inputSettingsChanged)
            {
                savedBackground = InputSystem.settings.backgroundBehavior;
                savedEditorBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                inputSettingsChanged = true;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null) { mouse = InputSystem.AddDevice<Mouse>(); addedMouse = mouse; }
            if (!mouse.enabled) InputSystem.EnableDevice(mouse);
            mouse.MakeCurrent();
            return mouse;
        }

        private IEnumerator MovePointer(Vector2 screen)
        {
            Mouse mouse = PointerMouse();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen + new Vector2(1f, 0f) });
            yield return GameTestUtil.Frames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            yield return GameTestUtil.Frames(2);
        }
    }
}
