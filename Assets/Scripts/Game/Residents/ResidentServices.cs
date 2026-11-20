using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// The collaborators of the residents module, resolved once by <see cref="ResidentsRoot"/> (Start, and again when a game
    /// starts in case a module registered late) and shared by every resident view. Missing optional services are logged
    /// once and the residents degrade (for example: no heat service → residents count as shaded).
    /// </summary>
    public sealed class ResidentServices
    {
        /// <summary>Simulation root (seed).</summary>
        public ISimulation Simulation;
        /// <summary>All residents.</summary>
        public IResidentRegistry Residents;
        /// <summary>Usable objects.</summary>
        public ISmartObjectRegistry SmartObjects;
        /// <summary>Conversation engine.</summary>
        public IConversationService Conversations;
        /// <summary>Interaction definitions.</summary>
        public IInteractionLibrary Interactions;
        /// <summary>Game clock.</summary>
        public IClock Clock;
        /// <summary>Temperature and daylight.</summary>
        public IWeatherService Weather;
        /// <summary>Sun/shade queries (M2).</summary>
        public IHeatService Heat;
        /// <summary>The flat (M6).</summary>
        public IHomeService Home;
        /// <summary>World data (M2).</summary>
        public IWorldData World;
        /// <summary>Selection (M5).</summary>
        public ISelectionService Selection;
        /// <summary>Icons (M4).</summary>
        public IIconService Icons;
        /// <summary>God camera (M5).</summary>
        public ICameraRig CameraRig;

        private bool warnedHeat, warnedHome, warnedWorld, warnedIcons, warnedCamera, warnedSelection, warnedConversations;

        /// <summary>Resolves every service that is still missing; logs each missing one once.</summary>
        public void Resolve()
        {
            if (Simulation == null) Services.TryGet(out Simulation);
            if (Residents == null) Services.TryGet(out Residents);
            if (SmartObjects == null) Services.TryGet(out SmartObjects);
            if (Conversations == null) Services.TryGet(out Conversations);
            if (Interactions == null) Services.TryGet(out Interactions);
            if (Clock == null) Services.TryGet(out Clock);
            if (Weather == null) Services.TryGet(out Weather);
            if (Heat == null) Services.TryGet(out Heat);
            if (Home == null) Services.TryGet(out Home);
            if (World == null) Services.TryGet(out World);
            if (Selection == null) Services.TryGet(out Selection);
            if (Icons == null) Services.TryGet(out Icons);
            if (CameraRig == null) Services.TryGet(out CameraRig);

            if (Residents == null) HLLog.Error("Residents: IResidentRegistry is not registered; no resident can be shown");
            if (SmartObjects == null) HLLog.Error("Residents: ISmartObjectRegistry is not registered; objects cannot be used");
            if (Conversations == null && !warnedConversations) { warnedConversations = true; HLLog.Warn("Residents: IConversationService missing; social actions will fail"); }
            if (Heat == null && !warnedHeat) { warnedHeat = true; HLLog.Warn("Residents: IHeatService missing; residents outdoors count as shaded"); }
            if (Home == null && !warnedHome) { warnedHome = true; HLLog.Warn("Residents: IHomeService missing; household spawns on the street, go home/outside fail"); }
            if (World == null && !warnedWorld) { warnedWorld = true; HLLog.Warn("Residents: IWorldData missing; neighbours have no doors, stops or strolls"); }
            if (Icons == null && !warnedIcons) { warnedIcons = true; HLLog.Warn("Residents: IIconService missing; mood rings show no feeling icon"); }
            if (CameraRig == null && !warnedCamera) { warnedCamera = true; HLLog.Warn("Residents: ICameraRig missing; mood rings use Camera.main"); }
            if (Selection == null && !warnedSelection) { warnedSelection = true; HLLog.Warn("Residents: ISelectionService missing; no selection marker"); }
        }

        private Camera fallbackCamera;

        /// <summary>The camera mood rings face: the rig's camera, else Camera.main (cached), else null.</summary>
        public Camera Camera
        {
            get
            {
                if (CameraRig != null && CameraRig.Camera != null) return CameraRig.Camera;
                if (fallbackCamera == null) fallbackCamera = Camera.main;
                return fallbackCamera;
            }
        }

        /// <summary>Current hour of day (8 when the clock is missing).</summary>
        public float HourOfDay { get { return Clock != null ? Clock.HourOfDay : GameConstants.StartHour; } }

        /// <summary>Current air temperature (28 °C when the weather service is missing).</summary>
        public float TemperatureC { get { return Weather != null ? Weather.TemperatureC : 28f; } }
    }
}
