using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// The only driver of HL.Core (ARCHITECTURE section 6). Every frame it advances the simulation by the real frame time
    /// (clamped against hitches) times the clock's effective time scale, so the clock, the weather and every resident's
    /// needs, moodlets, actions, conversations and autonomy move in game minutes; then it copies the scale into
    /// <c>Time.timeScale</c> so NavMesh agents, animators and bubbles follow the game speed. Allocation-free per frame.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.SimulationRunner)]
    [DisallowMultipleComponent]
    public sealed class SimulationRunner : MonoBehaviour
    {
        /// <summary>Largest real frame time fed into one tick, in seconds (a hitch never jumps the game forward).</summary>
        public const float MaxRealDeltaSeconds = 0.1f;

        private const float ErrorLogIntervalSeconds = 5f;

        private ISimulation simulation;
        private IClock clock;
        private int failedTicks;
        private float nextErrorLogTime;

        /// <summary>Game minutes advanced in the last frame (0 while paused or held).</summary>
        public float LastTickMinutes { get; private set; }

        /// <summary>Number of ticks that threw since the scene started (each one is logged, rate-limited).</summary>
        public int FailedTicks { get { return failedTicks; } }

        /// <summary>Connects the runner to the simulation. Called by GameBootstrap in Awake.</summary>
        public void Initialize(ISimulation sim)
        {
            simulation = sim;
            clock = sim != null ? sim.Clock : null;
        }

        private void Start()
        {
            if (simulation == null)
            {
                ISimulation found;
                if (Services.TryGet(out found)) Initialize(found);
            }
            if (simulation == null || clock == null)
            {
                HLLog.Error("SimulationRunner: no ISimulation registered; the game cannot advance (is GameBootstrap on the Boot object?)");
                enabled = false;
            }
        }

        private void Update()
        {
            float real = Time.unscaledDeltaTime;
            if (real > MaxRealDeltaSeconds) real = MaxRealDeltaSeconds;
            float minutes = real * clock.TimeScale;
            LastTickMinutes = minutes;
            if (minutes > 0f)
            {
                try
                {
                    simulation.Tick(minutes);
                }
                catch (Exception e)
                {
                    failedTicks++;
                    if (Time.unscaledTime >= nextErrorLogTime)
                    {
                        nextErrorLogTime = Time.unscaledTime + ErrorLogIntervalSeconds;
                        HLLog.Exception("simulation tick failed (" + failedTicks + " failed ticks so far)", e);
                    }
                }
            }
            float scale = clock.TimeScale;
            if (Time.timeScale != scale) Time.timeScale = scale;
        }

        private void OnDisable()
        {
            // Leave the engine running at normal speed when the game is torn down (tests, scene change, quit).
            Time.timeScale = 1f;
        }
    }
}
