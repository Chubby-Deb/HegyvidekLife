using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// Shared PlayMode helpers (M9): load Main.unity, start a deterministic new game, run game time at a given speed with a
    /// real-time timeout, jump the clock, find NavMesh points and count visible bubbles. Tests never write the player's
    /// saves or PlayerPrefs: saves go to a temporary folder, settings are not persisted, autosave is off.
    /// </summary>
    public static class GameTestUtil
    {
        /// <summary>Seed every test game uses unless a test picks another one.</summary>
        public const int DefaultSeed = 4242;

        /// <summary>Folder for test saves (deleted by <see cref="TearDown"/>).</summary>
        public static string TestSaveDirectory
        {
            get { return Path.Combine(Application.temporaryCachePath, "hl_test_saves"); }
        }

        /// <summary>Project folder (parent of Assets).</summary>
        public static string ProjectRoot
        {
            get { return Directory.GetParent(Application.dataPath).FullName; }
        }

        /// <summary>Project Logs folder (screenshots and playtest report go there).</summary>
        public static string LogsDirectory
        {
            get { return Path.Combine(ProjectRoot, "Logs"); }
        }

        /// <summary>Loads Main.unity in single mode and waits until GameFlow.Start ran (start menu shown).</summary>
        public static IEnumerator LoadMainScene()
        {
            SaveLoadService.DirectoryOverride = TestSaveDirectory;
            SettingsService.PersistToPlayerPrefs = false;
            BootArgs.Override(AutoStartMode.None, 0);
            Time.timeScale = 1f;

            AsyncOperation op;
#if UNITY_EDITOR
            op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                GeneratedPaths.MainScene, new LoadSceneParameters(LoadSceneMode.Single));
#else
            op = SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(GeneratedPaths.MainScene), LoadSceneMode.Single);
#endif
            Assert.IsNotNull(op, GeneratedPaths.MainScene + " could not be loaded; run HL.EditorTools.ProjectBuilder.BuildAll first");
            while (!op.isDone) yield return null;

            float waited = 0f;
            while (waited < 30f && !FlowStarted())
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(GameBootstrap.Active, "Main.unity has no active GameBootstrap");
            Assert.IsTrue(GameBootstrap.Active.IsReady, "GameBootstrap did not finish its Awake");
            Assert.IsTrue(FlowStarted(), "GameFlow.Start did not run within 30 s");
            GameBootstrap.Active.Saves.AutosaveEnabled = false;
        }

        private static bool FlowStarted()
        {
            return GameBootstrap.Active != null && GameBootstrap.Active.Flow != null && GameBootstrap.Active.Flow.IsStarted;
        }

        /// <summary>Loads Main.unity and starts a new game with a fixed seed; waits until the household's views exist.</summary>
        public static IEnumerator LoadAndStartNewGame(int seed = DefaultSeed)
        {
            yield return LoadMainScene();
            DisableFirstRunHelp();
            GameBootstrap.Active.Flow.NewGame(seed);
            Assert.AreEqual(GamePhase.Playing, GameBootstrap.Active.Flow.Phase, "NewGame did not reach the Playing phase");
            yield return WaitForHouseholdViews(20f);
            Assert.IsFalse(Get<IClock>().IsPaused, "the clock is paused or held right after NewGame");
        }

        /// <summary>Waits until every household member has a scene view (M3 spawns them on GameStarted).</summary>
        /// <summary>
        /// The first-run "How to play" window is modal and holds the clock (HoldReasons.Menu) until closed; tests that
        /// start a game call this before NewGame so time runs.
        /// </summary>
        public static void DisableFirstRunHelp()
        {
            ISettingsService settings;
            if (!Services.TryGet(out settings) || settings.Current == null || !settings.Current.ShowHelpOnStart) return;
            GameSettings s = settings.Current.Clone();
            s.ShowHelpOnStart = false;
            settings.Apply(s);
        }

        public static IEnumerator WaitForHouseholdViews(float timeoutSeconds)
        {
            float waited = 0f;
            while (waited < timeoutSeconds && !HouseholdViewsReady())
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(HouseholdViewsReady(), "household resident views were not spawned within " + timeoutSeconds + " s");
            // Two more frames: every view has reported its position to the simulation.
            yield return null;
            yield return null;
        }

        private static bool HouseholdViewsReady()
        {
            IResidentRegistry registry;
            IResidentViews views;
            if (!Services.TryGet(out registry) || !Services.TryGet(out views)) return false;
            IReadOnlyList<IResident> household = registry.Household;
            if (household.Count == 0) return false;
            for (int i = 0; i < household.Count; i++) if (views.Get(household[i].Id) == null) return false;
            return true;
        }

        /// <summary>Restores every static the tests changed and deletes the test saves.</summary>
        public static void TearDown()
        {
            Time.timeScale = 1f;
            SaveLoadService.DirectoryOverride = null;
            SettingsService.PersistToPlayerPrefs = true;
            BootArgs.Reset();
            try
            {
                if (Directory.Exists(TestSaveDirectory)) Directory.Delete(TestSaveDirectory, true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HL] could not delete the test save folder: " + e.Message);
            }
        }

        /// <summary>Shortcut for a registered service; fails the test when it is missing.</summary>
        public static T Get<T>() where T : class
        {
            T service;
            Assert.IsTrue(Services.TryGet(out service), typeof(T).Name + " is not registered");
            return service;
        }

        /// <summary>Runs the game at <paramref name="speed"/> until <paramref name="gameMinutes"/> passed or the real timeout hit. Returns via <see cref="WaitResult"/>.</summary>
        public static IEnumerator RunGameMinutes(float gameMinutes, GameSpeed speed, float realTimeoutSeconds)
        {
            IClock clock = Get<IClock>();
            clock.SetSpeed(speed);
            double start = clock.TotalMinutes;
            float waited = 0f;
            while (clock.TotalMinutes - start < gameMinutes && waited < realTimeoutSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            WaitResult = clock.TotalMinutes - start >= gameMinutes;
        }

        /// <summary>Runs the game at <paramref name="speed"/> until <paramref name="condition"/> holds or the real timeout hit; result in <see cref="WaitResult"/>.</summary>
        public static IEnumerator RunUntil(Func<bool> condition, GameSpeed speed, float realTimeoutSeconds)
        {
            Get<IClock>().SetSpeed(speed);
            float waited = 0f;
            WaitResult = condition();
            while (!WaitResult && waited < realTimeoutSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
                WaitResult = condition();
            }
        }

        /// <summary>Result of the last <see cref="RunGameMinutes"/> / <see cref="RunUntil"/>.</summary>
        public static bool WaitResult { get; private set; }

        /// <summary>Waits a number of rendered frames.</summary>
        public static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>Jumps the simulation clock forward to the given hour of day by ticking the simulation directly.</summary>
        public static void AdvanceClockTo(float hourOfDay)
        {
            ISimulation sim = Get<ISimulation>();
            float target = hourOfDay * 60f;
            float now = sim.Clock.MinuteOfDay;
            float minutes = Mathf.Repeat(target - now, 1440f);
            if (minutes > 0.01f) sim.Tick(minutes);
        }

        /// <summary>Nearest NavMesh point within <paramref name="radius"/>, or false.</summary>
        public static bool TryNavPoint(Vector3 near, float radius, out Vector3 point)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(near, out hit, radius, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
            point = near;
            return false;
        }

        /// <summary>Number of active world-space speech/reaction/thought bubble canvases (M4, sorting order CanvasOrders.Bubbles).</summary>
        public static int CountVisibleBubbles()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            int count = 0;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (!c.enabled || c.renderMode != RenderMode.WorldSpace) continue;
                if (c.sortingOrder != CanvasOrders.Bubbles) continue;
                CanvasGroup group = c.GetComponent<CanvasGroup>();
                if (group != null && group.alpha <= 0.01f) continue;
                count++;
            }
            return count;
        }

        /// <summary>The NavMeshAgent that moves a resident's view (M3), or null.</summary>
        public static NavMeshAgent AgentOf(int residentId)
        {
            IResidentView view = Get<IResidentViews>().Get(residentId);
            if (view == null || view.Root == null) return null;
            NavMeshAgent agent = view.Root.GetComponent<NavMeshAgent>();
            return agent != null ? agent : view.Root.GetComponentInChildren<NavMeshAgent>(true);
        }

        /// <summary>Moves a resident's view instantly to a NavMesh point (tests only).</summary>
        public static bool Teleport(int residentId, Vector3 point)
        {
            NavMeshAgent agent = AgentOf(residentId);
            if (agent == null || !agent.isActiveAndEnabled) return false;
            return agent.Warp(point);
        }
    }
}
