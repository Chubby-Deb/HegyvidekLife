using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// Session flow (spec 5.7) implementing <see cref="IGameFlow"/>: start menu → new game or continue → playing.
    /// Its Start runs after every other Start (ExecutionOrder.GameFlow), so all subscriptions exist when it publishes
    /// <see cref="GamePhaseChanged"/> and, with <c>-autostart</c>/<c>-continue</c>, starts the game itself.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.GameFlow)]
    [DisallowMultipleComponent]
    public sealed class GameFlow : MonoBehaviour, IGameFlow
    {
        private ISimulation simulation;
        private IEventHub hub;
        private ISettingsService settings;
        private SaveLoadService saves;
        private GamePhase phase = GamePhase.StartMenu;
        private bool started;

        /// <inheritdoc/>
        public GamePhase Phase { get { return phase; } }

        /// <inheritdoc/>
        public bool CanContinue { get { return saves != null && saves.NewestSlot() != null; } }

        /// <summary>True once Start ran (every module has started and the start phase was published).</summary>
        public bool IsStarted { get { return started; } }

        /// <summary>Seed of the last new game (0 before the first one).</summary>
        public int LastSeed { get; private set; }

        /// <summary>Number of games started (new or loaded) in this scene; tests wait for it to change.</summary>
        public int GamesStarted { get; private set; }

        /// <summary>Connects the flow. Called by GameBootstrap in Awake.</summary>
        public void Initialize(ISimulation sim, IEventHub eventHub, ISettingsService settingsService, SaveLoadService saveService)
        {
            simulation = sim;
            hub = eventHub;
            settings = settingsService;
            saves = saveService;
        }

        private void Start()
        {
            if (hub == null) hub = Services.Events;
            if (simulation == null) Services.TryGet(out simulation);
            if (settings == null) Services.TryGet(out settings);
            if (saves == null) saves = GetComponent<SaveLoadService>();
            if (simulation == null) HLLog.Error("GameFlow: no ISimulation registered; the game cannot start");

            started = true;
            SetPhase(GamePhase.StartMenu, true);

            switch (BootArgs.Mode)
            {
                case AutoStartMode.NewGame:
                    HLLog.Info("auto start: new game");
                    NewGame();
                    break;
                case AutoStartMode.Continue:
                    HLLog.Info("auto start: continue");
                    Continue();
                    break;
            }
        }

        /// <inheritdoc/>
        public void NewGame()
        {
            NewGame(BootArgs.HasSeed ? BootArgs.Seed : RandomSeed());
        }

        /// <summary>Starts a new game with a fixed seed (tests, <c>-seed</c>). Same steps as <see cref="NewGame()"/>.</summary>
        public void NewGame(int seed)
        {
            if (simulation == null)
            {
                HLLog.Error("NewGame: no simulation");
                return;
            }
            if (seed <= 0) seed = RandomSeed();
            LeaveBuildMode();
            try
            {
                simulation.NewGame(new NewGameConfig { Seed = seed, StartMoney = GameBalance.Current.startMoney });
            }
            catch (Exception e)
            {
                HLLog.Exception("starting a new game failed", e);
                return;
            }
            LastSeed = seed;

            IHomeService home;
            if (Services.TryGet(out home))
            {
                try { home.FurnishStarter(); }
                catch (Exception e) { HLLog.Exception("starter furnishing failed; the flat may be empty", e); }
            }
            else HLLog.Warn("no IHomeService registered: the flat is not furnished");

            simulation.HouseholdAutonomy = settings != null ? settings.Current.HouseholdAutonomy : true;
            simulation.Clock.SetSpeed(GameSpeed.Normal);
            HLLog.Info("new game started (seed " + seed + ")");
            EnterPlaying(true);
        }

        /// <inheritdoc/>
        public void Continue()
        {
            string slot = saves != null ? saves.NewestSlot() : null;
            if (slot != null && saves.Load(slot)) return;
            HLLog.Warn(slot == null ? "Continue: there is no save; starting a new game" : "Continue: loading '" + slot + "' failed; starting a new game");
            NewGame();
        }

        /// <inheritdoc/>
        public void Quit()
        {
            if (saves != null) saves.SaveOnQuit();
            HLLog.Info("quitting");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Common tail of new game and load (ARCHITECTURE section 5): release the start hold, phase Playing, publish
        /// <see cref="GameStarted"/>. Called by <see cref="NewGame(int)"/> and by SaveLoadService.Load.
        /// </summary>
        public void EnterPlaying(bool isNewGame)
        {
            if (simulation != null) simulation.Clock.SetHold(HoldReasons.Start, false);
            SetPhase(GamePhase.Playing, false);
            GamesStarted++;
            if (hub == null) hub = Services.Events;
            hub.Publish(new GameStarted(isNewGame));
        }

        private void SetPhase(GamePhase next, bool force)
        {
            if (!force && phase == next) return;
            phase = next;
            if (!started) return; // GameFlow.Start publishes the first phase once everyone listens
            if (hub == null) hub = Services.Events;
            hub.Publish(new GamePhaseChanged(phase));
        }

        private static void LeaveBuildMode()
        {
            IBuildService build;
            if (Services.TryGet(out build) && build.IsActive) build.SetActive(false);
        }

        private static int RandomSeed()
        {
            int s = unchecked((int)(DateTime.UtcNow.Ticks & 0x7fffffff));
            return s <= 0 ? 1 : s;
        }

        private void OnDestroy()
        {
            Services.Unregister<IGameFlow>(this);
        }
    }
}
