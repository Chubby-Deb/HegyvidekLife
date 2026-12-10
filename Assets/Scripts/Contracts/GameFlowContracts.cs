using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    // Save model, settings and game flow (spec 5.6, 5.7). Save DTOs are JsonUtility-friendly: [Serializable] classes or
    // structs with public fields, arrays instead of dictionaries. M9 writes them to
    // Application.persistentDataPath/saves/<slot>.json.

    /// <summary>Player settings (spec 5.6). Owned by M9's <see cref="ISettingsService"/>; edited by M8; saved in the save file and in PlayerPrefs.</summary>
    [Serializable]
    public sealed class GameSettings
    {
        /// <summary>Master volume 0…1 (M9 applies it to AudioListener.volume).</summary>
        public float MasterVolume = 0.8f;
        /// <summary>Household members act on their own when idle (M9 copies it to <see cref="ISimulation.HouseholdAutonomy"/>).</summary>
        public bool HouseholdAutonomy = true;
        /// <summary>Camera pan/orbit speed multiplier 0.5…2 (read by M5).</summary>
        public float CameraSpeed = 1f;
        /// <summary>Play speech blips during conversations (read by M4).</summary>
        public bool SpeechBlips = true;
        /// <summary>Show the help overlay when a game starts (M8 clears it after the first time).</summary>
        public bool ShowHelpOnStart = true;

        /// <summary>Returns a copy.</summary>
        public GameSettings Clone() { return (GameSettings)MemberwiseClone(); }
    }

    /// <summary>Clock part of a save.</summary>
    [Serializable]
    public struct ClockSave
    {
        /// <summary>Day number (1-based).</summary>
        public int Day;
        /// <summary>Minute of the day 0…1440.</summary>
        public float MinuteOfDay;
        /// <summary>Player speed (holds are not saved).</summary>
        public GameSpeed Speed;
    }

    /// <summary>One resident in a save. Written and read by M1.</summary>
    [Serializable]
    public sealed class ResidentSave
    {
        /// <summary>Resident id.</summary>
        public int Id;
        /// <summary>Given name.</summary>
        public string GivenName;
        /// <summary>Family name.</summary>
        public string FamilyName;
        /// <summary>Household member.</summary>
        public bool IsHousehold;
        /// <summary>Character model variant.</summary>
        public int Appearance;
        /// <summary>The three traits.</summary>
        public Trait[] Traits;
        /// <summary>Need values indexed by <see cref="NeedType"/> (length <see cref="GameConstants.NeedCount"/>).</summary>
        public float[] Needs;
        /// <summary>Active moodlets.</summary>
        public Moodlet[] Moodlets;
        /// <summary>False when the resident was never placed.</summary>
        public bool HasPosition;
        /// <summary>Feet position.</summary>
        public Vector3 Position;
        /// <summary>Heading in degrees.</summary>
        public float Yaw;
        /// <summary>Neighbour's own door point.</summary>
        public Vector3 HomePosition;
        /// <summary>Neighbour is inside their own building.</summary>
        public bool IsAway;
        /// <summary>Was asleep when saved (M1 lets autonomy send them back to bed).</summary>
        public bool IsAsleep;
        /// <summary>Labels of the queued actions, for information only: queues are not restored (residents re-plan after loading).</summary>
        public string[] QueueSummary;
    }

    /// <summary>One relationship in a save.</summary>
    [Serializable]
    public struct RelationshipSave
    {
        /// <summary>Lower resident id.</summary>
        public int A;
        /// <summary>Higher resident id.</summary>
        public int B;
        /// <summary>Value −100…100.</summary>
        public float Value;
    }

    /// <summary>Simulation part of a save. Produced by <see cref="ISimulation.Capture"/>, consumed by <see cref="ISimulation.Restore"/> (M1).</summary>
    [Serializable]
    public sealed class SimSave
    {
        /// <summary>Seed of the game.</summary>
        public int Seed;
        /// <summary>Clock.</summary>
        public ClockSave Clock;
        /// <summary>Household money in Ft.</summary>
        public int Money;
        /// <summary>Every resident.</summary>
        public ResidentSave[] Residents = new ResidentSave[0];
        /// <summary>Every non-zero relationship.</summary>
        public RelationshipSave[] Relationships = new RelationshipSave[0];
        /// <summary>Free-form JSON for anything else M1 needs to restore exactly (random state, timers). Opaque to other modules.</summary>
        public string Extra;
    }

    /// <summary>A whole save file (spec 5.7). Assembled and written by M9's SaveLoadService.</summary>
    [Serializable]
    public sealed class SaveGame
    {
        /// <summary>Format version (<see cref="GameConstants.SaveVersion"/>).</summary>
        public int Version = GameConstants.SaveVersion;
        /// <summary>Real time of saving, ISO 8601.</summary>
        public string SavedAt;
        /// <summary>Simulation state (M1).</summary>
        public SimSave Sim = new SimSave();
        /// <summary>Home layout (M7).</summary>
        public HomeLayoutSave Home = new HomeLayoutSave();
        /// <summary>Settings (M9).</summary>
        public GameSettings Settings = new GameSettings();
        /// <summary>Seen-species journal (EDU-1 §5). Missing in older saves: then empty.</summary>
        public SpeciesJournalSave Species = new SpeciesJournalSave();
        /// <summary>Street plots of EDU-3 (mowing, rainwater, boar). Missing in older saves: then the start state.</summary>
        public StreetStateSave Street = new StreetStateSave();
        /// <summary>EDU-2 situation neighbours, their memory and the journal notes. Missing in older saves: assigned afresh.</summary>
        public NeighbourStateSave Neighbours = new NeighbourStateSave();
    }

    /// <summary>
    /// Settings store. Implemented by M9 (HL.Game.Boot; registered in GameBootstrap.Awake). Read by M5, M4, M8; changed by
    /// M8's settings menu and by loading a save.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>The live settings (treat as read-only; change through <see cref="Apply"/>).</summary>
        GameSettings Current { get; }
        /// <summary>Copies the given settings in, applies volume and autonomy, stores them in PlayerPrefs and publishes <see cref="SettingsChanged"/>.</summary>
        void Apply(GameSettings settings);
    }

    /// <summary>
    /// Save files (spec 5.7). Implemented by M9. Called by M8 (pause menu), M9 (autosave every
    /// <see cref="GameConstants.AutosaveHours"/> game hours and on quit, quick save).
    /// </summary>
    public interface ISaveService
    {
        /// <summary>True when the slot has a readable save file.</summary>
        bool HasSave(string slot);
        /// <summary>
        /// Writes the running game: <see cref="ISimulation.Capture"/> + <see cref="IBuildService.CaptureLayout"/> +
        /// <see cref="ISettingsService.Current"/>. Publishes <see cref="GameSaved"/>. Returns false (and logs) on failure.
        /// </summary>
        bool Save(string slot);
        /// <summary>
        /// Reads the slot and replaces the running game: <see cref="ISimulation.Restore"/>, <see cref="IBuildService.RestoreLayout"/>,
        /// <see cref="ISettingsService.Apply"/>, then publishes <see cref="GameStarted"/> (IsNewGame = false). Returns false
        /// (and leaves the running game untouched) when the file is missing or unreadable.
        /// </summary>
        bool Load(string slot);
        /// <summary>Slots that have a save, newest first.</summary>
        void ListSlots(List<string> into);
    }

    /// <summary>
    /// Session flow (spec 5.7: Continue / New game on start). Implemented by M9 (HL.Game.Boot.GameFlow). Called by M8
    /// (start screen, pause menu) and by PlayMode tests.
    /// </summary>
    public interface IGameFlow
    {
        /// <summary>Start menu or playing.</summary>
        GamePhase Phase { get; }
        /// <summary>True when an autosave or manual save exists.</summary>
        bool CanContinue { get; }
        /// <summary>
        /// Starts a fresh game: <see cref="ISimulation.NewGame"/>, <see cref="IHomeService.FurnishStarter"/>, release the
        /// "start" hold, speed Normal, phase Playing, publish <see cref="GameStarted"/> (IsNewGame = true).
        /// </summary>
        void NewGame();
        /// <summary>Loads the newest save (falls back to <see cref="NewGame"/> when loading fails).</summary>
        void Continue();
        /// <summary>Autosaves and quits the application (stops play mode in the editor).</summary>
        void Quit();
    }
}
