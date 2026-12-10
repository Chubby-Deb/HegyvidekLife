using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// JSON save files (spec 5.7, ARCHITECTURE section 9) implementing <see cref="ISaveService"/>. Files live in
    /// <c>Application.persistentDataPath/saves/&lt;slot&gt;.json</c> and are written through a <c>.tmp</c> file, so a crash
    /// never leaves half a save. Autosaves every <see cref="GameConstants.AutosaveHours"/> game hours (on
    /// <see cref="HourChanged"/>) and when the application quits.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveLoadService : MonoBehaviour, ISaveService
    {
        /// <summary>When set, saves go to this folder instead of persistentDataPath/saves (PlayMode tests).</summary>
        public static string DirectoryOverride;

        [Tooltip("Write the autosave slot every AutosaveHours game hours and on quit.")]
        [SerializeField] private bool autosaveEnabled = true;

        private ISimulation simulation;
        private IEventHub hub;
        private ISettingsService settings;
        private GameFlow flow;
        private int hoursSinceAutosave;
        private bool savedOnQuit;
        private bool subscribed;
        private readonly List<string> slotScratch = new List<string>(8);

        /// <summary>Autosave on/off (tests switch it off so they never overwrite the player's autosave).</summary>
        public bool AutosaveEnabled { get { return autosaveEnabled; } set { autosaveEnabled = value; } }

        /// <summary>Folder that holds the save files.</summary>
        public static string SaveDirectory
        {
            get
            {
                return string.IsNullOrEmpty(DirectoryOverride)
                    ? Path.Combine(Application.persistentDataPath, "saves")
                    : DirectoryOverride;
            }
        }

        /// <summary>Full path of a slot's file.</summary>
        public static string PathFor(string slot) { return Path.Combine(SaveDirectory, slot + ".json"); }

        /// <summary>Connects the service. Called by GameBootstrap in Awake.</summary>
        public void Initialize(ISimulation sim, IEventHub eventHub, ISettingsService settingsService, GameFlow gameFlow)
        {
            simulation = sim;
            hub = eventHub;
            settings = settingsService;
            flow = gameFlow;
        }

        private void Start()
        {
            if (hub == null) hub = Services.Events;
            if (simulation == null) Services.TryGet(out simulation);
            if (settings == null) Services.TryGet(out settings);
            if (flow == null) flow = GetComponent<GameFlow>();
            if (simulation == null) HLLog.Error("SaveLoadService: no ISimulation registered; saving and loading are unavailable");
            hub.Subscribe<HourChanged>(OnHourChanged);
            hub.Subscribe<GameStarted>(OnGameStarted);
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (subscribed && hub != null)
            {
                hub.Unsubscribe<HourChanged>(OnHourChanged);
                hub.Unsubscribe<GameStarted>(OnGameStarted);
            }
            Services.Unregister<ISaveService>(this);
        }

        private bool IsPlaying { get { return flow != null && flow.Phase == GamePhase.Playing; } }

        private bool autosavePending;

        private void OnGameStarted(GameStarted e)
        {
            hoursSinceAutosave = 0;
            autosavePending = false;
            savedOnQuit = false;
        }

        private void OnHourChanged(HourChanged e)
        {
            if (!autosaveEnabled || !IsPlaying) return;
            hoursSinceAutosave++;
            if (hoursSinceAutosave < GameConstants.AutosaveHours) return;
            hoursSinceAutosave = 0;
            // review round 1 (CROSS #6): HourChanged fires inside Simulation.Step before HourBegan pays the daily income;
            // saving here would store 18:00 without the income (lost on load). Save after the tick, in LateUpdate.
            autosavePending = true;
        }

        private void LateUpdate()
        {
            if (!autosavePending) return;
            autosavePending = false;
            if (autosaveEnabled && IsPlaying) Save(GameConstants.AutoSaveSlot);
        }

        private void OnApplicationQuit()
        {
            SaveOnQuit();
        }

        /// <summary>Writes the autosave once per session when a game is running. Called on quit by GameFlow.Quit and OnApplicationQuit.</summary>
        public void SaveOnQuit()
        {
            if (savedOnQuit || !autosaveEnabled || !IsPlaying) return;
            savedOnQuit = true;
            Save(GameConstants.AutoSaveSlot);
        }

        /// <inheritdoc/>
        public bool HasSave(string slot)
        {
            if (!IsValidSlot(slot)) return false;
            SaveGame game;
            string reason;
            return TryRead(slot, out game, out reason);
        }

        /// <summary>The slot with the newest readable save, or null.</summary>
        public string NewestSlot()
        {
            slotScratch.Clear();
            ListSlots(slotScratch);
            for (int i = 0; i < slotScratch.Count; i++) if (HasSave(slotScratch[i])) return slotScratch[i];
            return null;
        }

        /// <inheritdoc/>
        public void ListSlots(List<string> into)
        {
            if (into == null) return;
            string dir = SaveDirectory;
            if (!Directory.Exists(dir)) return;
            string[] files;
            try { files = Directory.GetFiles(dir, "*.json"); }
            catch (Exception e) { HLLog.Exception("listing saves in " + dir + " failed", e); return; }
            var found = new List<KeyValuePair<DateTime, string>>(files.Length);
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i];
                if (!f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                string slot = Path.GetFileNameWithoutExtension(f);
                if (!IsValidSlot(slot)) continue;
                DateTime time;
                try { time = File.GetLastWriteTimeUtc(f); } catch (Exception) { time = DateTime.MinValue; }
                found.Add(new KeyValuePair<DateTime, string>(time, slot));
            }
            found.Sort((a, b) => b.Key.CompareTo(a.Key));
            for (int i = 0; i < found.Count; i++) into.Add(found[i].Value);
        }

        /// <inheritdoc/>
        public bool Save(string slot)
        {
            if (hub == null) hub = Services.Events;
            if (!IsValidSlot(slot))
            {
                HLLog.Error("cannot save: invalid slot name '" + slot + "' (letters, digits, '_' and '-' only)");
                hub.Publish(new GameSaved(slot, false));
                return false;
            }
            if (simulation == null || !IsPlaying)
            {
                HLLog.Warn("cannot save slot '" + slot + "': no game is running");
                hub.Publish(new GameSaved(slot, false));
                return false;
            }

            bool ok = false;
            string path = PathFor(slot);
            try
            {
                var game = new SaveGame
                {
                    SavedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    Sim = simulation.Capture(),
                    Home = CaptureHome(),
                    Settings = settings != null ? settings.Current.Clone() : new GameSettings(),
                    Species = CaptureSpecies(),
                    Street = CaptureStreet(),
                    Neighbours = CaptureNeighbours()
                };
                string json = JsonUtility.ToJson(game, true);
                Directory.CreateDirectory(SaveDirectory);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                ReplaceFile(tmp, path);
                ok = true;
                HLLog.Info("saved slot '" + slot + "' to " + path);
            }
            catch (Exception e)
            {
                HLLog.Exception("saving slot '" + slot + "' to " + path + " failed", e);
            }
            hub.Publish(new GameSaved(slot, ok));
            return ok;
        }

        private static SpeciesJournalSave CaptureSpecies()
        {
            ISpeciesService species;
            if (!Services.TryGet(out species)) return new SpeciesJournalSave();
            try { return species.Capture() ?? new SpeciesJournalSave(); }
            catch (Exception e)
            {
                HLLog.Exception("capturing the seen-species journal failed; saving it empty", e);
                return new SpeciesJournalSave();
            }
        }

        private static StreetStateSave CaptureStreet()
        {
            IStreetService street;
            if (!Services.TryGet(out street)) return new StreetStateSave();
            try { return street.Capture() ?? new StreetStateSave(); }
            catch (Exception e)
            {
                HLLog.Exception("capturing the street plots failed; saving the start state", e);
                return new StreetStateSave();
            }
        }

        private static NeighbourStateSave CaptureNeighbours()
        {
            INeighbourService neighbours;
            if (!Services.TryGet(out neighbours)) return new NeighbourStateSave();
            try { return neighbours.Capture() ?? new NeighbourStateSave(); }
            catch (Exception e)
            {
                HLLog.Exception("capturing the neighbours failed; saving them empty", e);
                return new NeighbourStateSave();
            }
        }

        /// <inheritdoc/>
        public bool Load(string slot)
        {
            if (!IsValidSlot(slot))
            {
                HLLog.Error("cannot load: invalid slot name '" + slot + "'");
                return false;
            }
            if (simulation == null)
            {
                HLLog.Error("cannot load slot '" + slot + "': no simulation");
                return false;
            }
            SaveGame game;
            string reason;
            if (!TryRead(slot, out game, out reason))
            {
                HLLog.Warn("cannot load slot '" + slot + "': " + reason);
                return false;
            }

            try
            {
                LeaveBuildMode();
                simulation.Restore(game.Sim);
            }
            catch (Exception e)
            {
                HLLog.Exception("restoring the simulation from slot '" + slot + "' failed", e);
                return false;
            }

            IBuildService build;
            if (Services.TryGet(out build))
            {
                try { build.RestoreLayout(game.Home ?? new HomeLayoutSave()); }
                catch (Exception e) { HLLog.Exception("restoring the home layout from slot '" + slot + "' failed; the flat may be incomplete", e); }
            }
            else HLLog.Warn("no IBuildService registered: the home layout of slot '" + slot + "' was not restored");

            if (settings != null && game.Settings != null) settings.Apply(game.Settings);

            ISpeciesService species;
            if (Services.TryGet(out species))
            {
                try { species.Restore(game.Species); }
                catch (Exception e) { HLLog.Exception("restoring the seen-species journal from slot '" + slot + "' failed", e); }
            }

            IStreetService street;
            if (Services.TryGet(out street))
            {
                try { street.Restore(game.Street); }
                catch (Exception e) { HLLog.Exception("restoring the street plots from slot '" + slot + "' failed", e); }
            }

            INeighbourService neighbourService;
            if (Services.TryGet(out neighbourService))
            {
                try { neighbourService.Restore(game.Neighbours); }
                catch (Exception e) { HLLog.Exception("restoring the neighbours from slot '" + slot + "' failed", e); }
            }

            HLLog.Info("loaded slot '" + slot + "' (day " + game.Sim.Clock.Day + ", " + GameConstants.FormatClock(game.Sim.Clock.MinuteOfDay) + ")");
            if (flow != null) flow.EnterPlaying(false);
            else
            {
                HLLog.Error("SaveLoadService has no GameFlow; publishing GameStarted directly");
                simulation.Clock.SetHold(HoldReasons.Start, false);
                hub.Publish(new GameStarted(false));
            }
            return true;
        }

        /// <summary>Reads and validates a slot without touching the running game.</summary>
        public static bool TryRead(string slot, out SaveGame game, out string reason)
        {
            game = null;
            string path = PathFor(slot);
            if (!File.Exists(path)) { reason = "no file " + path; return false; }
            string json;
            try { json = File.ReadAllText(path, Encoding.UTF8); }
            catch (Exception e) { reason = "unreadable file (" + e.Message + ")"; return false; }
            if (string.IsNullOrWhiteSpace(json)) { reason = "empty file"; return false; }
            try { game = JsonUtility.FromJson<SaveGame>(json); }
            catch (Exception e) { reason = "invalid JSON (" + e.Message + ")"; game = null; return false; }
            if (game == null) { reason = "invalid JSON"; return false; }
            if (game.Version != GameConstants.SaveVersion)
            {
                reason = "save version " + game.Version + " is not supported (expected " + GameConstants.SaveVersion + ")";
                game = null;
                return false;
            }
            if (game.Sim == null || game.Sim.Residents == null) { reason = "the save has no simulation data"; game = null; return false; }
            reason = null;
            return true;
        }

        /// <summary>Deletes a slot's file (tests and a future delete button). Returns true when a file was removed.</summary>
        public static bool Delete(string slot)
        {
            if (!IsValidSlot(slot)) return false;
            string path = PathFor(slot);
            try
            {
                if (!File.Exists(path)) return false;
                File.Delete(path);
                return true;
            }
            catch (Exception e)
            {
                HLLog.Exception("deleting " + path + " failed", e);
                return false;
            }
        }

        /// <summary>Slot names are file names: letters, digits, '_' and '-', at most 64 characters.</summary>
        public static bool IsValidSlot(string slot)
        {
            if (string.IsNullOrEmpty(slot) || slot.Length > 64) return false;
            for (int i = 0; i < slot.Length; i++)
            {
                char c = slot[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) return false;
            }
            return true;
        }

        private static HomeLayoutSave CaptureHome()
        {
            IBuildService build;
            if (!Services.TryGet(out build))
            {
                HLLog.Warn("no IBuildService registered: saving without a home layout");
                return new HomeLayoutSave();
            }
            return build.CaptureLayout() ?? new HomeLayoutSave();
        }

        private static void LeaveBuildMode()
        {
            IBuildService build;
            if (Services.TryGet(out build) && build.IsActive) build.SetActive(false);
        }

        private static void ReplaceFile(string tmp, string path)
        {
            if (!File.Exists(path))
            {
                File.Move(tmp, path);
                return;
            }
            try
            {
                File.Replace(tmp, path, null);
            }
            catch (Exception)
            {
                // File.Replace is not available on every file system; fall back to copy + delete.
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
        }
    }
}
