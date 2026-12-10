using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// Composition root of the game (ARCHITECTURE section 5). Runs first (ExecutionOrder.Bootstrap): clears the service
    /// registry, creates <c>HL.Core.Simulation</c> on the shared event hub, registers it with all its sub-services, creates
    /// and registers <see cref="ISettingsService"/>, <see cref="ISaveService"/> and <see cref="IGameFlow"/>, wires the
    /// simulation runner and holds the clock until the player starts or continues a game. Module roots register their own
    /// services in their Awake (ExecutionOrder.ModuleRoot) right after this.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.Bootstrap)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap active;

        private ISimulation simulation;
        private SettingsService settings;
        private SaveLoadService saves;
        private GameFlow flow;
        private SimulationRunner runner;

        /// <summary>The bootstrap of the loaded game scene, or null.</summary>
        public static GameBootstrap Active { get { return active; } }

        /// <summary>The simulation created in Awake (null if creating it failed).</summary>
        public ISimulation Simulation { get { return simulation; } }

        /// <summary>True when Awake completed and every boot service is registered.</summary>
        public bool IsReady { get; private set; }

        /// <summary>Settings service on this object.</summary>
        public SettingsService Settings { get { return settings; } }

        /// <summary>Save service on this object.</summary>
        public SaveLoadService Saves { get { return saves; } }

        /// <summary>Game flow on this object.</summary>
        public GameFlow Flow { get { return flow; } }

        /// <summary>Simulation runner on this object.</summary>
        public SimulationRunner Runner { get { return runner; } }

        private void Awake()
        {
            if (active != null && active != this)
            {
                HLLog.Error("a second GameBootstrap was found on '" + name + "'; it is disabled (only Main.unity's Boot object may have one)");
                enabled = false;
                return;
            }
            active = this;
            QualityPicker.Apply();   // WIN-1: school-PC preset on integrated GPUs, before any renderer starts

            // A fresh registry and hub for this scene: nothing from an earlier scene may receive our events.
            Services.Clear();
            IEventHub hub = Services.Events;

            try
            {
                simulation = new HL.Core.Simulation(hub);
            }
            catch (Exception e)
            {
                HLLog.Exception("creating the simulation failed; the game cannot run", e);
                return;
            }
            Services.RegisterSimulation(simulation);

            settings = GetOrAdd<SettingsService>();
            saves = GetOrAdd<SaveLoadService>();
            flow = GetOrAdd<GameFlow>();
            runner = GetOrAdd<SimulationRunner>();
            GetOrAdd<HotkeyRouter>();
            Services.Register<ISpeciesService>(GetOrAdd<HL.Game.Species.SpeciesService>());   // EDU-1 species hover + journal
            Services.Register<IStreetService>(GetOrAdd<HL.Game.Street.StreetService>());     // EDU-3 street interactions
            Services.Register<INeighbourService>(GetOrAdd<HL.Game.Neighbours.NeighbourService>()); // EDU-2 neighbours

            settings.Initialize(simulation, hub);
            Services.Register<ISettingsService>(settings);
            saves.Initialize(simulation, hub, settings, flow);
            Services.Register<ISaveService>(saves);
            flow.Initialize(simulation, hub, settings, saves);
            Services.Register<IGameFlow>(flow);
            runner.Initialize(simulation);

            // Time stands still until New game / Continue (GameFlow releases the hold).
            simulation.Clock.SetHold(HoldReasons.Start, true);
            Time.timeScale = simulation.Clock.TimeScale;

            IsReady = true;
            HLLog.Info("bootstrap ready (simulation, settings, saves, flow registered)");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active = null;
        }

        private T GetOrAdd<T>() where T : Component
        {
            T component = GetComponent<T>();
            if (component == null) component = gameObject.AddComponent<T>();
            return component;
        }

        private void OnDestroy()
        {
            if (active != this) return;
            active = null;
            if (simulation != null) Services.Unregister<ISimulation>(simulation);
            Time.timeScale = 1f;
        }
    }
}
