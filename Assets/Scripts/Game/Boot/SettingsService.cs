using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// Player settings (spec 5.6) implementing <see cref="ISettingsService"/>. Loads PlayerPrefs key <see cref="PrefsKey"/>
    /// when the bootstrap initialises it, applies the master volume to <c>AudioListener.volume</c> and household autonomy
    /// to <see cref="ISimulation.HouseholdAutonomy"/>, persists every change and publishes <see cref="SettingsChanged"/>.
    /// <see cref="Current"/> is one live instance for the whole session (SettingsChanged carries it).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsService : MonoBehaviour, ISettingsService
    {
        /// <summary>PlayerPrefs key holding the settings as JSON.</summary>
        public const string PrefsKey = "HL.Settings";

        /// <summary>When false, settings are applied but not written to PlayerPrefs (PlayMode tests keep the player's prefs intact).</summary>
        public static bool PersistToPlayerPrefs = true;

        /// <summary>Owner rule 2026-11-26: automated runs are silent. True mutes all audio (tests set it); a -batchmode run is always muted.</summary>
        public static bool MuteAll;

        /// <summary>True when the game must make no sound (<see cref="MuteAll"/> or a -batchmode run).</summary>
        public static bool Silent { get { return MuteAll || Application.isBatchMode; } }

        private readonly GameSettings current = new GameSettings();
        private ISimulation simulation;
        private IEventHub hub;
        private bool initialized;

        /// <inheritdoc/>
        public GameSettings Current { get { return current; } }

        /// <summary>Loads the stored settings and applies them. Called by GameBootstrap in Awake, before any module starts.</summary>
        public void Initialize(ISimulation sim, IEventHub eventHub)
        {
            simulation = sim;
            hub = eventHub;
            LoadFromPlayerPrefs();
            Sanitize(current);
            ApplyToRuntime();
            initialized = true;
        }

        private void Start()
        {
            if (initialized) return;
            // Defensive: the component was added without a bootstrap (should not happen in Main.unity).
            HLLog.Warn("SettingsService started without GameBootstrap; initialising from registered services");
            ISimulation sim;
            Services.TryGet(out sim);
            Initialize(sim, Services.Events);
        }

        /// <inheritdoc/>
        public void Apply(GameSettings settings)
        {
            if (settings == null)
            {
                HLLog.Warn("SettingsService.Apply called with null; keeping the current settings");
                return;
            }
            if (!ReferenceEquals(settings, current))
            {
                try { JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(settings), current); }
                catch (Exception e) { HLLog.Exception("copying settings failed", e); return; }
            }
            Sanitize(current);
            ApplyToRuntime();
            Persist();
            if (hub == null) hub = Services.Events;
            hub.Publish(new SettingsChanged(current));
        }

        /// <summary>Clamps out-of-range values (hand-edited prefs, old saves).</summary>
        public static void Sanitize(GameSettings s)
        {
            if (s == null) return;
            if (float.IsNaN(s.MasterVolume) || float.IsInfinity(s.MasterVolume)) s.MasterVolume = 0.8f;
            s.MasterVolume = Mathf.Clamp01(s.MasterVolume);
            if (float.IsNaN(s.CameraSpeed) || float.IsInfinity(s.CameraSpeed)) s.CameraSpeed = 1f;
            s.CameraSpeed = Mathf.Clamp(s.CameraSpeed, 0.5f, 2f);
        }

        private void ApplyToRuntime()
        {
            AudioListener.volume = Silent ? 0f : current.MasterVolume;
            if (simulation == null) Services.TryGet(out simulation);
            if (simulation != null) simulation.HouseholdAutonomy = current.HouseholdAutonomy;
        }

        private void LoadFromPlayerPrefs()
        {
            string json = null;
            try { json = PlayerPrefs.GetString(PrefsKey, null); }
            catch (Exception e) { HLLog.Exception("reading PlayerPrefs " + PrefsKey + " failed", e); }
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                JsonUtility.FromJsonOverwrite(json, current);
            }
            catch (Exception e)
            {
                HLLog.Warn("stored settings are unreadable, using defaults (" + e.Message + ")");
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new GameSettings()), current);
            }
        }

        private void Persist()
        {
            if (!PersistToPlayerPrefs) return;
            try
            {
                PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(current));
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                HLLog.Exception("writing settings to PlayerPrefs failed", e);
            }
        }

        private void OnDestroy()
        {
            Services.Unregister<ISettingsService>(this);
        }
    }
}
