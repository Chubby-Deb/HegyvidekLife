using System.Collections;
using System.Collections.Generic;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// End-to-end smoke tests of the assembled game (M9): each test loads Main.unity, starts a seeded new game and checks
    /// one promise of the spec through the public contracts only. Unexpected error logs fail a test (Unity Test Framework).
    /// </summary>
    [TestFixture]
    [Category("Smoke")]
    public sealed class SmokeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator MainSceneLoadsWithEveryServiceAndNoErrors()
        {
            yield return GameTestUtil.LoadMainScene();

            Scene scene = SceneManager.GetActiveScene();
            GameObject[] roots = scene.GetRootGameObjects();
            var names = new List<string>();
            for (int i = 0; i < roots.Length; i++) names.Add(roots[i].name);
            int last = -1;
            for (int i = 0; i < SceneNames.All.Length; i++)
            {
                int index = names.IndexOf(SceneNames.All[i]);
                Assert.GreaterOrEqual(index, 0, "root '" + SceneNames.All[i] + "' is missing from Main.unity");
                Assert.Greater(index, last, "root '" + SceneNames.All[i] + "' is out of order");
                last = index;
            }

            Assert.AreEqual(GamePhase.StartMenu, GameTestUtil.Get<IGameFlow>().Phase, "the game must wait on the start menu");
            Assert.IsTrue(GameTestUtil.Get<IClock>().IsPaused, "the clock must be held until a game starts");

            RequireServices();

            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude).Length, "exactly one AudioListener");
            Assert.IsNotNull(GameTestUtil.Get<ICameraRig>().Camera, "the camera rig has no camera");
            int eventSystems = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Exclude).Length;
            Assert.AreEqual(1, eventSystems, "exactly one EventSystem");

            GameTestUtil.DisableFirstRunHelp();
            GameBootstrap.Active.Flow.NewGame(GameTestUtil.DefaultSeed);
            yield return GameTestUtil.WaitForHouseholdViews(20f);
            yield return GameTestUtil.RunGameMinutes(10f, GameSpeed.Ultra, 20f);
            Assert.IsTrue(GameTestUtil.WaitResult, "the clock did not advance after NewGame");
            Assert.AreEqual(0, GameBootstrap.Active.Runner.FailedTicks, "simulation ticks threw exceptions");
        }

        private static void RequireServices()
        {
            GameTestUtil.Get<ISimulation>();
            GameTestUtil.Get<IClock>();
            GameTestUtil.Get<IWeatherService>();
            GameTestUtil.Get<IEconomy>();
            GameTestUtil.Get<IResidentRegistry>();
            GameTestUtil.Get<ISmartObjectRegistry>();
            GameTestUtil.Get<IRelationshipService>();
            GameTestUtil.Get<IConversationService>();
            GameTestUtil.Get<IInteractionLibrary>();
            GameTestUtil.Get<IInteractionMenu>();
            GameTestUtil.Get<IDecorService>();
            GameTestUtil.Get<ISettingsService>();
            GameTestUtil.Get<ISaveService>();
            GameTestUtil.Get<IGameFlow>();
            GameTestUtil.Get<IWorldData>();
            GameTestUtil.Get<IWorldView>();
            GameTestUtil.Get<IHeatService>();
            GameTestUtil.Get<IHomeService>();
            GameTestUtil.Get<ICatalogue>();
            GameTestUtil.Get<IBuildService>();
            GameTestUtil.Get<IResidentViews>();
            GameTestUtil.Get<IIconService>();
            GameTestUtil.Get<ICameraRig>();
            GameTestUtil.Get<IInputService>();
            GameTestUtil.Get<ISelectionService>();
            GameTestUtil.Get<IAudioService>();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator NavMeshExistsOnStreetAndInTheFlat()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            Assert.Greater(tri.indices.Length / 3, 100, "the NavMesh is missing or tiny");

            IHomeService home = GameTestUtil.Get<IHomeService>();
            Vector3 p;
            Assert.IsTrue(GameTestUtil.TryNavPoint(home.EntryInside, 1f, out p), "no NavMesh at the flat's entrance (inside)");
            Assert.IsTrue(GameTestUtil.TryNavPoint(home.EntryOutside, 1f, out p), "no NavMesh at the flat's entrance (outside)");

            var path = new NavMeshPath();
            Vector3 inside, outside;
            GameTestUtil.TryNavPoint(home.GetSpawnPoint(0), 1f, out inside);
            IWorldData world = GameTestUtil.Get<IWorldData>();
            GameTestUtil.TryNavPoint(world.PointOnStreet(world.StreetLength * 0.5f), 12f, out outside);
            Assert.IsTrue(NavMesh.CalculatePath(inside, outside, NavMesh.AllAreas, path), "no path from the flat to the street");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, "the path from the flat to the street is incomplete");
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator HouseholdResidentsExistAndReachAClickedPoint()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            Assert.AreEqual(GameConstants.HouseholdCount, registry.Household.Count, "household size");
            Assert.GreaterOrEqual(registry.All.Count - registry.Household.Count, 10, "spec: 10–14 neighbours");

            // Same path as a click on the ground: the context menu for a Ground target offers "Go here".
            IResident actor = registry.Household[0];
            actor.ClearQueue();
            ApplyAutonomy(false);
            Vector3 target;
            Assert.IsTrue(GameTestUtil.TryNavPoint(GameTestUtil.Get<IHomeService>().EntryOutside, 2f, out target), "no NavMesh outside the door");
            var options = new List<MenuOption>();
            var request = new ContextMenuRequest
            {
                ActorId = actor.Id,
                TargetKind = ClickTargetKind.Ground,
                TargetId = 0,
                WorldPoint = target,
                ScreenPoint = new Vector2(720f, 450f)
            };
            GameTestUtil.Get<IInteractionMenu>().BuildOptions(request, options);
            MenuOption goHere = options.Find(o => o.Enabled && o.Request.Kind == ActionKind.GoTo);
            Assert.IsNotNull(goHere, "the ground context menu offers no enabled 'Go here'");

            ActionItem item = actor.Enqueue(goHere.Request);
            Assert.IsNotNull(item, "Enqueue refused the Go here request");
            ActionState final = ActionState.Queued;
            System.Action<ActionEnded> onEnded = e => { if (e.Action == item) final = e.State; };
            Services.Events.Subscribe(onEnded);
            yield return GameTestUtil.RunUntil(() => final != ActionState.Queued, GameSpeed.Ultra, 90f);
            Services.Events.Unsubscribe(onEnded);

            Assert.AreEqual(ActionState.Completed, final, "the Go here action did not complete (fail reason: " + item.FailReason + ")");
            float distance = Vector3.Distance(Flat(actor.Position), Flat(target));
            Assert.Less(distance, 1.0f, "the resident stopped " + distance.ToString("0.00") + " m from the clicked point");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator NeedsChangeOverTime()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResident r = GameTestUtil.Get<IResidentRegistry>().Household[0];
            var before = new float[GameConstants.NeedCount];
            for (int n = 0; n < before.Length; n++) before[n] = r.GetNeed((NeedType)n);
            yield return GameTestUtil.RunGameMinutes(60f, GameSpeed.Ultra, 40f);
            Assert.IsTrue(GameTestUtil.WaitResult, "one game hour did not pass at speed 4 within 40 s");
            float change = 0f;
            for (int n = 0; n < before.Length; n++) change += Mathf.Abs(r.GetNeed((NeedType)n) - before[n]);
            Assert.Greater(change, 2f, "needs did not change during one game hour");
            Assert.AreNotEqual(before[(int)NeedType.Hunger], r.GetNeed(NeedType.Hunger), "hunger did not change");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ConversationHappensAndBubblesAppear()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            IResident a = registry.Household[0];
            IResident b = registry.Household[1];
            int conversations = 0, lines = 0, maxBubbles = 0;
            System.Action<ConversationStarted> onStart = e => conversations++;
            System.Action<SpeechSpoken> onSpeech = e => lines++;
            Services.Events.Subscribe(onStart);
            Services.Events.Subscribe(onSpeech);
            Assert.IsNotNull(a.Enqueue(ActionRequest.Talk(b.Id, SocialKind.Chat)), "Enqueue refused the Chat request");

            yield return GameTestUtil.RunUntil(() =>
            {
                int bubbles = GameTestUtil.CountVisibleBubbles();
                if (bubbles > maxBubbles) maxBubbles = bubbles;
                return lines > 0 && maxBubbles > 0;
            }, GameSpeed.Ultra, 150f); // 150 s at speed 4 = 10 game hours at most

            Services.Events.Unsubscribe(onStart);
            Services.Events.Unsubscribe(onSpeech);
            Assert.Greater(conversations, 0, "no conversation started");
            Assert.Greater(lines, 0, "no line was spoken");
            Assert.Greater(maxBubbles, 0, "no speech/reaction bubble became visible");
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator HeatDropsInTheSunAndRecoversInTheShade()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.AdvanceClockTo(14f);
            yield return GameTestUtil.Frames(3);
            Assert.Greater(GameTestUtil.Get<IWeatherService>().TemperatureC, 30f, "14:00 should be hotter than 30 °C");

            Vector3 sun, shade;
            Assert.IsTrue(FindExposure(SunExposure.Sun, out sun), "no sunny sidewalk point at 14:00");
            Assert.IsTrue(FindExposure(SunExposure.Shade, out shade), "no shaded sidewalk point at 14:00");

            ApplyAutonomy(false);
            IResident r = GameTestUtil.Get<IResidentRegistry>().Household[0];
            r.ClearQueue();
            yield return null;

            Assert.IsTrue(GameTestUtil.Teleport(r.Id, sun), "could not move the resident into the sun");
            r.SetNeed(NeedType.Heat, 70f);
            yield return GameTestUtil.RunGameMinutes(30f, GameSpeed.Ultra, 30f);
            Assert.AreEqual(SunExposure.Sun, r.Exposure, "the resident should sample Sun at the sunny point");
            float afterSun = r.GetNeed(NeedType.Heat);
            Assert.Less(afterSun, 65f, "heat comfort did not drop in the sun (70 → " + afterSun + ")");

            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            r.ClearQueue();
            Assert.IsTrue(GameTestUtil.Teleport(r.Id, shade), "could not move the resident into the shade");
            yield return GameTestUtil.Frames(3);
            r.SetNeed(NeedType.Heat, 50f);
            yield return GameTestUtil.RunGameMinutes(30f, GameSpeed.Ultra, 30f);
            Assert.AreEqual(SunExposure.Shade, r.Exposure, "the resident should sample Shade at the shaded point");
            float afterShade = r.GetNeed(NeedType.Heat);
            Assert.Greater(afterShade, 51.5f, "heat comfort did not recover in the shade (50 → " + afterShade + ")");
        }

        private static bool FindExposure(SunExposure wanted, out Vector3 point)
        {
            IWorldData world = GameTestUtil.Get<IWorldData>();
            IHeatService heat = GameTestUtil.Get<IHeatService>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            IReadOnlyList<SidewalkPoint> points = world.SidewalkPoints;
            Vector3 houseDoor = home.EntryOutside;
            float best = float.MaxValue;
            point = Vector3.zero;
            bool found = false;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 p;
                if (!GameTestUtil.TryNavPoint(points[i].Position, 0.75f, out p)) continue;
                if (heat.SampleOutdoor(p + Vector3.up * GameConstants.ChestHeight) != wanted) continue;
                // Stable choice: the same exposure 3 m around, so a small agent offset does not flip it.
                if (heat.SampleOutdoor(p + new Vector3(0.6f, GameConstants.ChestHeight, 0f)) != wanted) continue;
                if (heat.SampleOutdoor(p + new Vector3(-0.6f, GameConstants.ChestHeight, 0f)) != wanted) continue;
                float d = (p - houseDoor).sqrMagnitude;
                if (d < best) { best = d; point = p; found = true; }
            }
            return found;
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator HomeViewTogglesTheShell()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            IWorldView world = GameTestUtil.Get<IWorldView>();
            Assert.IsTrue(world.HomeShellVisible, "the shell should be visible in street view");
            Assert.Greater(home.Rooms.Count, 3, "the flat needs hall, living, kitchen, bedroom, bathroom");
            Assert.GreaterOrEqual(home.PlacedObjects.Count, CatalogIds.Required.Length / 2, "the starter furnishing is missing");

            home.SetHomeView(true);
            yield return null;
            Assert.IsTrue(home.IsHomeView);
            Assert.IsFalse(world.HomeShellVisible, "home view must hide the shell");
            home.SetWallMode(WallViewMode.CutAway);
            yield return null;
            Assert.AreEqual(WallViewMode.CutAway, home.WallMode);

            home.SetHomeView(false);
            yield return null;
            Assert.IsFalse(home.IsHomeView);
            Assert.IsTrue(world.HomeShellVisible, "leaving home view must show the shell again");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator BuildModePlacesMovesAndSellsAnItem()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IBuildService build = GameTestUtil.Get<IBuildService>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            IEconomy economy = GameTestUtil.Get<IEconomy>();
            CatalogItem item = GameTestUtil.Get<ICatalogue>().Find(CatalogIds.PlantFloor);
            Assert.IsNotNull(item, "catalogue item " + CatalogIds.PlantFloor + " is missing");

            build.SetActive(true);
            yield return null;
            Assert.IsTrue(build.IsActive, "build mode did not open");
            Assert.IsTrue(GameTestUtil.Get<IClock>().IsPaused, "build mode must pause the clock");

            PlacementQuery first;
            Assert.IsTrue(FindValidPlacement(build, home, item.Id, 0, null, out first), "no valid spot for a floor plant in the flat");
            int money0 = economy.Money;
            PlacementIssue issue;
            int id = build.TryPlace(first, false, out issue);
            Assert.Greater(id, 0, "TryPlace failed: " + issue);
            Assert.AreEqual(PlacementIssue.None, issue);
            Assert.AreEqual(money0 - item.Price, economy.Money, "buying must cost the item's price");
            PlacedObjectInfo placed = home.GetPlaced(id);
            Assert.IsNotNull(placed, "the placed item is not in the home");
            if (item.Kind != SmartObjectKind.None)
                Assert.IsNotNull(GameTestUtil.Get<ISmartObjectRegistry>().Get(placed.SmartObjectId), "the new item is not a usable smart object");
            Assert.IsTrue(build.CanUndo, "placing must be undoable");

            PlacementQuery second;
            Assert.IsTrue(FindValidPlacement(build, home, item.Id, id, first, out second), "no second valid spot to move the plant to");
            PlacementResult moveTo = build.Validate(second);
            PlacedItemSave target = moveTo.Snapped;
            target.InstanceId = id;
            Assert.IsTrue(home.MoveObject(id, target), "MoveObject failed");
            yield return null;
            PlacedObjectInfo moved = home.GetPlaced(id);
            Assert.IsNotNull(moved);
            Assert.AreEqual(target.X, moved.Data.X, 0.01f, "the item did not move (x)");
            Assert.AreEqual(target.Z, moved.Data.Z, 0.01f, "the item did not move (z)");
            Assert.AreEqual(money0 - item.Price, economy.Money, "moving must be free");

            Assert.IsTrue(build.Sell(id), "Sell failed");
            yield return null;
            Assert.IsNull(home.GetPlaced(id), "the sold item is still in the home");
            int refund = Mathf.RoundToInt(item.Price * GameConstants.SellRefund);
            Assert.AreEqual(money0 - item.Price + refund, economy.Money, "selling must refund 80 %");

            build.SetActive(false);
            yield return null;
            Assert.IsFalse(build.IsActive);
            Assert.IsFalse(GameTestUtil.Get<IClock>().IsPaused, "leaving build mode must release the clock");
        }

        private static bool FindValidPlacement(IBuildService build, IHomeService home, string itemId, int ignoreId,
            PlacementQuery? avoid, out PlacementQuery found)
        {
            IReadOnlyList<RoomInfo> rooms = home.Rooms;
            for (int r = 0; r < rooms.Count; r++)
            {
                Rect rect = rooms[r].LocalRect;
                for (float x = rect.xMin + 0.5f; x < rect.xMax - 0.4f; x += 0.5f)
                {
                    for (float z = rect.yMin + 0.5f; z < rect.yMax - 0.4f; z += 0.5f)
                    {
                        if (avoid.HasValue && Mathf.Abs(avoid.Value.X - x) < 1.5f && Mathf.Abs(avoid.Value.Z - z) < 1.5f) continue;
                        var q = new PlacementQuery { ItemId = itemId, X = x, Z = z, Rot = 0, IgnoreInstanceId = ignoreId };
                        if (build.Validate(q).IsValid) { found = q; return true; }
                    }
                }
            }
            found = default(PlacementQuery);
            return false;
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator SaveThenLoadRestoresTheGame()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            yield return GameTestUtil.RunGameMinutes(45f, GameSpeed.Ultra, 30f);
            GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
            yield return null;

            ISaveService saves = GameTestUtil.Get<ISaveService>();
            IEconomy economy = GameTestUtil.Get<IEconomy>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            Assert.IsTrue(economy.TrySpend(12345, "test"), "could not spend money");
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            registry.Household[0].SetNeed(NeedType.Fun, 33f);

            Snapshot saved = Snapshot.Take();
            const string slot = "hl_test_roundtrip";
            Assert.IsTrue(saves.Save(slot), "Save failed");
            Assert.IsTrue(saves.HasSave(slot), "HasSave is false right after saving");

            // Change everything the save covers.
            Assert.IsTrue(economy.TrySpend(5000, "test"), "could not spend after saving");   // USER-002: 25,000 Ft start
            GameTestUtil.Get<ISimulation>().Tick(120f);
            registry.Household[0].SetNeed(NeedType.Fun, 90f);
            if (home.PlacedObjects.Count > 0) home.RemoveObject(home.PlacedObjects[0].Data.InstanceId);
            yield return null;
            Assert.AreNotEqual(saved.Money, economy.Money);

            Assert.IsTrue(saves.Load(slot), "Load failed");
            Snapshot loaded = Snapshot.Take();
            saved.AssertEqual(loaded);
            Assert.AreEqual(GamePhase.Playing, GameTestUtil.Get<IGameFlow>().Phase);
            yield return GameTestUtil.WaitForHouseholdViews(20f);
        }

        private static void ApplyAutonomy(bool on)
        {
            ISettingsService settings = GameTestUtil.Get<ISettingsService>();
            GameSettings s = settings.Current.Clone();
            s.HouseholdAutonomy = on;
            settings.Apply(s);
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        /// <summary>Everything a save must restore exactly (spec AC11).</summary>
        private sealed class Snapshot
        {
            public int Day;
            public float Minute;
            public int Money;
            public readonly List<string> Residents = new List<string>();
            public readonly List<float[]> Needs = new List<float[]>();
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<float> Relationships = new List<float>();
            public readonly List<string> Layout = new List<string>();
            public readonly List<string> Finishes = new List<string>();

            public static Snapshot Take()
            {
                var s = new Snapshot();
                IClock clock = GameTestUtil.Get<IClock>();
                s.Day = clock.Day;
                s.Minute = clock.MinuteOfDay;
                s.Money = GameTestUtil.Get<IEconomy>().Money;
                IReadOnlyList<IResident> all = GameTestUtil.Get<IResidentRegistry>().All;
                IRelationshipService rel = GameTestUtil.Get<IRelationshipService>();
                for (int i = 0; i < all.Count; i++)
                {
                    IResident r = all[i];
                    s.Residents.Add(r.Id + ":" + r.FullName + ":" + r.IsHousehold + ":" + r.Moodlets.Count);
                    var needs = new float[GameConstants.NeedCount];
                    for (int n = 0; n < needs.Length; n++) needs[n] = r.GetNeed((NeedType)n);
                    s.Needs.Add(needs);
                    s.Positions.Add(r.HasPosition ? r.Position : Vector3.zero);
                    for (int j = i + 1; j < all.Count; j++) s.Relationships.Add(rel.Get(r.Id, all[j].Id));
                }
                IHomeService home = GameTestUtil.Get<IHomeService>();
                IReadOnlyList<PlacedObjectInfo> placed = home.PlacedObjects;
                for (int i = 0; i < placed.Count; i++)
                {
                    PlacedItemSave d = placed[i].Data;
                    s.Layout.Add(d.ItemId + "@" + d.X.ToString("0.00") + "," + d.Y.ToString("0.00") + "," + d.Z.ToString("0.00") + "r" + d.Rot);
                }
                s.Layout.Sort(System.StringComparer.Ordinal);
                IReadOnlyList<RoomInfo> rooms = home.Rooms;
                for (int i = 0; i < rooms.Count; i++)
                    s.Finishes.Add(rooms[i].Id + ":" + home.GetWallFinish(rooms[i].Id) + "/" + home.GetFloorFinish(rooms[i].Id));
                return s;
            }

            public void AssertEqual(Snapshot other)
            {
                Assert.AreEqual(Day, other.Day, "day");
                Assert.AreEqual(Minute, other.Minute, 0.01f, "minute of day");
                Assert.AreEqual(Money, other.Money, "money");
                CollectionAssert.AreEqual(Residents, other.Residents, "residents (id, name, household, moodlet count)");
                for (int i = 0; i < Needs.Count; i++)
                {
                    for (int n = 0; n < Needs[i].Length; n++)
                        Assert.AreEqual(Needs[i][n], other.Needs[i][n], 0.01f, "need " + (NeedType)n + " of " + Residents[i]);
                    Assert.Less(Vector3.Distance(Positions[i], other.Positions[i]), 0.05f, "position of " + Residents[i]);
                }
                Assert.AreEqual(Relationships.Count, other.Relationships.Count, "relationship count");
                for (int i = 0; i < Relationships.Count; i++) Assert.AreEqual(Relationships[i], other.Relationships[i], 0.01f, "relationship " + i);
                CollectionAssert.AreEqual(Layout, other.Layout, "home layout");
                CollectionAssert.AreEqual(Finishes, other.Finishes, "wall and floor finishes");
            }
        }
    }
}
