using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    // Contracts of the simulation (spec 5.1–5.4). Everything in this file is implemented by M1 in HL.Core as plain C#
    // (no MonoBehaviour, no scene access) unless a member says otherwise. Time unit: game minutes (= scaled seconds).

    // ------------------------------------------------------------------ data

    /// <summary>One need change of an interaction. Created by M1 (interaction library); read by M1 (autonomy, gains) and M8 (tooltips).</summary>
    [Serializable]
    public struct NeedDelta
    {
        /// <summary>Which need changes.</summary>
        public NeedType Need;
        /// <summary>Total change over the whole interaction (positive restores).</summary>
        public float Amount;

        /// <summary>Creates a need change.</summary>
        public NeedDelta(NeedType need, float amount) { Need = need; Amount = amount; }
    }

    /// <summary>
    /// A timed or conditional mood modifier (spec 5.2). Created and aged by M1; listed by M8 (name, value, timer); saved in
    /// <see cref="ResidentSave.Moodlets"/>.
    /// </summary>
    [Serializable]
    public sealed class Moodlet
    {
        /// <summary>Kind of moodlet; a resident holds at most one of each kind.</summary>
        public MoodletId Id;
        /// <summary>English display name, e.g. "Nice chat".</summary>
        public string Name;
        /// <summary>Mood contribution, positive or negative.</summary>
        public int Value;
        /// <summary>Game minutes left; ignored when <see cref="TotalMinutes"/> is 0.</summary>
        public float RemainingMinutes;
        /// <summary>Original length in game minutes; 0 = conditional (lasts while its condition holds, no timer shown).</summary>
        public float TotalMinutes;
        /// <summary>Feeling this moodlet makes dominant when it is the strongest.</summary>
        public Feeling Feeling;
        /// <summary>Icon key (<see cref="IconKeys.Moodlet"/>).</summary>
        public string IconKey;

        /// <summary>True when the moodlet runs on a timer (M8 shows the remaining time).</summary>
        public bool IsTimed { get { return TotalMinutes > 0f; } }
    }

    /// <summary>
    /// A request to do something. Built by M1 (context-menu options, autonomy), M3 (routines) and M8 (HUD buttons);
    /// turned into an <see cref="ActionItem"/> by <see cref="IResident.Enqueue"/>.
    /// </summary>
    [Serializable]
    public struct ActionRequest
    {
        /// <summary>What to do.</summary>
        public ActionKind Kind;
        /// <summary>Destination for <see cref="ActionKind.GoTo"/> (Unity world metres).</summary>
        public Vector3 Position;
        /// <summary>Smart object for <see cref="ActionKind.UseObject"/>.</summary>
        public int SmartObjectId;
        /// <summary>Interaction id for <see cref="ActionKind.UseObject"/> (see <see cref="InteractionIds"/>).</summary>
        public string InteractionId;
        /// <summary>Other resident for <see cref="ActionKind.Social"/>.</summary>
        public int TargetResidentId;
        /// <summary>Opening move for <see cref="ActionKind.Social"/>.</summary>
        public SocialKind Social;
        /// <summary>Who asked.</summary>
        public ActionSource Source;

        /// <summary>Walk to a point.</summary>
        public static ActionRequest GoTo(Vector3 position, ActionSource source = ActionSource.Player)
        {
            return new ActionRequest { Kind = ActionKind.GoTo, Position = position, Source = source };
        }

        /// <summary>Use an interaction of a smart object.</summary>
        public static ActionRequest Use(int smartObjectId, string interactionId, ActionSource source = ActionSource.Player)
        {
            return new ActionRequest { Kind = ActionKind.UseObject, SmartObjectId = smartObjectId, InteractionId = interactionId, Source = source };
        }

        /// <summary>Walk to another resident and talk.</summary>
        public static ActionRequest Talk(int targetResidentId, SocialKind kind, ActionSource source = ActionSource.Player)
        {
            return new ActionRequest { Kind = ActionKind.Social, TargetResidentId = targetResidentId, Social = kind, Source = source };
        }

        /// <summary>Go home (household: into the flat; neighbour: to their own door, then away).</summary>
        public static ActionRequest GoHome(ActionSource source = ActionSource.Player)
        {
            return new ActionRequest { Kind = ActionKind.GoHome, Source = source };
        }

        /// <summary>Leave the flat.</summary>
        public static ActionRequest GoOutside(ActionSource source = ActionSource.Player)
        {
            return new ActionRequest { Kind = ActionKind.GoOutside, Source = source };
        }

        /// <summary>Neighbour visits the household's flat.</summary>
        public static ActionRequest VisitHome()
        {
            return new ActionRequest { Kind = ActionKind.VisitHome, Source = ActionSource.System };
        }
    }

    /// <summary>
    /// An entry of a resident's action queue. Created and mutated only by M1; M3 reads it to execute; M8 lists it and
    /// cancels through <see cref="IResident.CancelAction"/>.
    /// </summary>
    public sealed class ActionItem
    {
        /// <summary>Unique id within the session.</summary>
        public int Id;
        /// <summary>What was asked.</summary>
        public ActionRequest Request;
        /// <summary>Life-cycle state.</summary>
        public ActionState State;
        /// <summary>Short English label for the queue, e.g. "Sleep", "Chat with Anna".</summary>
        public string Label;
        /// <summary>Icon key for the queue.</summary>
        public string IconKey;
        /// <summary>Length of the Performing phase in game minutes (0 = instant).</summary>
        public float DurationMinutes;
        /// <summary>Game minutes spent in the Performing phase.</summary>
        public float ElapsedMinutes;
        /// <summary>Animation M3 plays while Performing.</summary>
        public ResidentAnim Anim;
        /// <summary>One of <see cref="FailReasons"/> when State is Failed, else null.</summary>
        public string FailReason;

        /// <summary>Progress of the Performing phase 0…1 (0 while not performing or when the length is open).</summary>
        public float Progress01
        {
            get { return DurationMinutes > 0f ? Mathf.Clamp01(ElapsedMinutes / DurationMinutes) : 0f; }
        }
    }

    /// <summary>
    /// Definition of an advertised interaction (spec 5.4). Created by M1's interaction library (data-driven, one place for
    /// balancing); read by M1 (autonomy, gains), M3 (animation) and M8 (labels).
    /// </summary>
    public sealed class InteractionDef
    {
        /// <summary>Id, one of <see cref="InteractionIds"/> or a custom one.</summary>
        public string Id;
        /// <summary>English menu label, e.g. "Sleep".</summary>
        public string Label;
        /// <summary>Icon key (<see cref="IconKeys.Interaction"/>).</summary>
        public string IconKey;
        /// <summary>Length in game minutes (the maximum when <see cref="EndWhenRestored"/> is set).</summary>
        public float DurationMinutes;
        /// <summary>Need changes spread evenly over the duration.</summary>
        public NeedDelta[] Gains;
        /// <summary>Animation while performing.</summary>
        public ResidentAnim Anim;
        /// <summary>Price in Ft charged to the household when a household resident starts it (0 = free; neighbours never pay).</summary>
        public int Cost;
        /// <summary>Money in Ft the household earns when a household resident completes it.</summary>
        public int Pay;
        /// <summary>Moodlet given on completion (<see cref="MoodletId.None"/> = none).</summary>
        public MoodletId FinishMoodlet;
        /// <summary>The resident is asleep while performing (energy +12/h, hunger decay ×0.5).</summary>
        public bool IsSleep;
        /// <summary>Ends early once every need it restores is full.</summary>
        public bool EndWhenRestored;
        /// <summary>Autonomy may pick it (false for "work from home" and similar player-only choices).</summary>
        public bool AllowAutonomy;
    }

    /// <summary>
    /// A place of a smart object a resident occupies. Created by the object's owner (M2 street, M6 furniture); read by M3.
    /// </summary>
    public sealed class SmartSlot
    {
        /// <summary>Point on the NavMesh the resident walks to first (world).</summary>
        public Vector3 ApproachPosition;
        /// <summary>Where the feet are while using the slot (world); M3 blends from the approach point.</summary>
        public Vector3 UsePosition;
        /// <summary>Heading in degrees around +Y while using the slot.</summary>
        public float UseYaw;
        /// <summary>Posture while using the slot.</summary>
        public Posture Posture;
        /// <summary>Resident id holding the slot, 0 = free. Managed by <see cref="SmartObject.ReserveSlot"/>.</summary>
        public int OccupantId;
    }

    /// <summary>
    /// A usable object: a street bench, a tram shelter, a café table or a piece of furniture. Plain data, no scene reference.
    /// Created and registered by its owner (M2 for the street, M6 for placed home objects) with
    /// <see cref="ISmartObjectRegistry.Register"/>; advertised by M1; used by M3; clicked through <see cref="IClickTarget"/>.
    /// </summary>
    public sealed class SmartObject
    {
        /// <summary>Registry id (assigned by <see cref="ISmartObjectRegistry.Register"/>; not stable across sessions).</summary>
        public int Id;
        /// <summary>What it is; decides the default interactions.</summary>
        public SmartObjectKind Kind;
        /// <summary>English name for menus, e.g. "Bench", "Double bed".</summary>
        public string DisplayName;
        /// <summary>World position (used for distance costs).</summary>
        public Vector3 Position;
        /// <summary>Sun state of the place: Indoors for furniture; the owner (M2) keeps Sun/Shade current for street objects.</summary>
        public SunExposure Exposure;
        /// <summary>Room id inside the flat, −1 outdoors.</summary>
        public int RoomId = -1;
        /// <summary>Owner's own id: placed-object instance id (M6) or POI id (M2).</summary>
        public int OwnerRef;
        /// <summary>Places residents can occupy; never null (may be empty for objects that are not used in place).</summary>
        public SmartSlot[] Slots = new SmartSlot[0];
        /// <summary>Interaction ids offered. Leave null to get M1's defaults for <see cref="Kind"/> (filled in by Register).</summary>
        public string[] Interactions;

        private List<string> unavailable;

        /// <summary>False when the owner switched the interaction off (for example "watch TV" without a TV). Called by M1 and M3.</summary>
        public bool IsAvailable(string interactionId)
        {
            return unavailable == null || !unavailable.Contains(interactionId);
        }

        /// <summary>Switches an interaction on or off. Called by the owner (M6 for <see cref="InteractionIds.WatchTv"/>).</summary>
        public void SetAvailable(string interactionId, bool available)
        {
            if (available) { if (unavailable != null) unavailable.Remove(interactionId); }
            else
            {
                if (unavailable == null) unavailable = new List<string>();
                if (!unavailable.Contains(interactionId)) unavailable.Add(interactionId);
            }
        }

        /// <summary>True when the object offers the interaction id at all.</summary>
        public bool Offers(string interactionId)
        {
            if (Interactions == null) return false;
            for (int i = 0; i < Interactions.Length; i++) if (Interactions[i] == interactionId) return true;
            return false;
        }

        /// <summary>Number of free slots. Called by M1 (autonomy, menu).</summary>
        public int FreeSlotCount
        {
            get
            {
                int free = 0;
                for (int i = 0; i < Slots.Length; i++) if (Slots[i].OccupantId == 0) free++;
                return free;
            }
        }

        /// <summary>Slot index held by the resident, −1 if none.</summary>
        public int SlotOf(int residentId)
        {
            for (int i = 0; i < Slots.Length; i++) if (Slots[i].OccupantId == residentId) return i;
            return -1;
        }

        /// <summary>
        /// Reserves the free slot nearest to <paramref name="from"/> for the resident and returns its index; returns the slot
        /// already held if there is one; −1 when all are taken. Called by M3 when a UseObject action starts moving.
        /// </summary>
        public int ReserveSlot(int residentId, Vector3 from)
        {
            int held = SlotOf(residentId);
            if (held >= 0) return held;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i].OccupantId != 0) continue;
                float d = (Slots[i].ApproachPosition - from).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            if (best >= 0) Slots[best].OccupantId = residentId;
            return best;
        }

        /// <summary>Frees the slot held by the resident, if any. Called by M3 when the action ends in any way.</summary>
        public void ReleaseSlot(int residentId)
        {
            for (int i = 0; i < Slots.Length; i++) if (Slots[i].OccupantId == residentId) Slots[i].OccupantId = 0;
        }
    }

    /// <summary>What was clicked, by whom. Built by M5; published in <see cref="ContextMenuRequested"/>; answered by M1's <see cref="IInteractionMenu"/>; shown by M8.</summary>
    public struct ContextMenuRequest
    {
        /// <summary>Selected household resident who will act.</summary>
        public int ActorId;
        /// <summary>Kind of thing clicked.</summary>
        public ClickTargetKind TargetKind;
        /// <summary>Resident id or smart-object id, 0 for ground and home shell.</summary>
        public int TargetId;
        /// <summary>Clicked point in the world.</summary>
        public Vector3 WorldPoint;
        /// <summary>Clicked point on screen in pixels (origin bottom-left), where M8 opens the menu.</summary>
        public Vector2 ScreenPoint;
    }

    /// <summary>One entry of the context menu. Created by M1 (<see cref="IInteractionMenu.BuildOptions"/>); shown by M8, which enqueues <see cref="Request"/> when chosen.</summary>
    public sealed class MenuOption
    {
        /// <summary>English label.</summary>
        public string Label;
        /// <summary>Icon key.</summary>
        public string IconKey;
        /// <summary>False = shown greyed out with <see cref="DisabledReason"/>.</summary>
        public bool Enabled = true;
        /// <summary>Why it is disabled, e.g. "Occupied", "Not enough money".</summary>
        public string DisabledReason;
        /// <summary>What to enqueue on the actor when chosen.</summary>
        public ActionRequest Request;
    }

    /// <summary>Snapshot of a running conversation. Owned by M1; read by M4 (choreography) and M8.</summary>
    public sealed class ConversationInfo
    {
        /// <summary>Conversation id (unique within the session, never 0).</summary>
        public int Id;
        /// <summary>Resident ids taking part (2…4).</summary>
        public readonly List<int> ParticipantIds = new List<int>(GameConstants.ConversationMaxParticipants);
        /// <summary>Resident id of the current or last speaker.</summary>
        public int SpeakerId;
        /// <summary>World point the group stands around (midpoint of the first two at the start).</summary>
        public Vector3 Centre;
        /// <summary>Turns completed so far.</summary>
        public int TurnsDone;
    }

    /// <summary>One relationship of a resident, for lists. Filled by M1; shown by M8.</summary>
    public struct RelationshipEntry
    {
        /// <summary>The other resident.</summary>
        public int OtherId;
        /// <summary>Value −100…100.</summary>
        public float Value;
        /// <summary>Band of the value.</summary>
        public RelationshipLevel Level;
    }

    /// <summary>What a room contains, for the décor score. Built by M6 after every layout change; consumed by M1's <see cref="IDecorService"/>.</summary>
    public sealed class RoomDecorInput
    {
        /// <summary>Floor area in m².</summary>
        public float AreaM2;
        /// <summary>Décor value of every item in the room.</summary>
        public readonly List<int> ItemDecor = new List<int>();
        /// <summary>Number of light sources in the room.</summary>
        public int LightCount;
        /// <summary>Sum of the décor values of the room's wall and floor finishes.</summary>
        public int FinishDecor;
        /// <summary>Number of clutter objects (0 unless a module adds clutter).</summary>
        public int ClutterCount;
    }

    /// <summary>Parameters of a new game. Built by M9; consumed by <see cref="ISimulation.NewGame"/>.</summary>
    [Serializable]
    public sealed class NewGameConfig
    {
        /// <summary>Random seed; the same seed gives the same residents and the same simulation.</summary>
        public int Seed = 12345;
        /// <summary>Directable residents living in the flat.</summary>
        public int HouseholdCount = GameConstants.HouseholdCount;
        /// <summary>Autonomous neighbours.</summary>
        public int NeighbourCount = GameConstants.NeighbourCount;
        /// <summary>Household money at the start, in Ft (GameFlow fills it from Resources/HL/balance.json).</summary>
        public int StartMoney = GameConstants.StartMoney;
    }

    // ------------------------------------------------------------------ services

    /// <summary>
    /// Root of the simulation. Implemented by M1 as <c>HL.Core.Simulation</c> with the public constructor
    /// <c>Simulation(IEventHub hub)</c>. Created by M9's GameBootstrap, registered with
    /// <see cref="Services.RegisterSimulation"/>, ticked by M9's SimulationRunner, saved/loaded by M9's SaveLoadService.
    /// </summary>
    public interface ISimulation
    {
        /// <summary>Game clock.</summary>
        IClock Clock { get; }
        /// <summary>Temperature and daylight.</summary>
        IWeatherService Weather { get; }
        /// <summary>Household money.</summary>
        IEconomy Economy { get; }
        /// <summary>All residents.</summary>
        IResidentRegistry Residents { get; }
        /// <summary>All usable objects.</summary>
        ISmartObjectRegistry SmartObjects { get; }
        /// <summary>Relationship values.</summary>
        IRelationshipService Relationships { get; }
        /// <summary>Conversation engine.</summary>
        IConversationService Conversations { get; }
        /// <summary>Interaction definitions.</summary>
        IInteractionLibrary Interactions { get; }
        /// <summary>Context-menu option builder.</summary>
        IInteractionMenu Menu { get; }
        /// <summary>Room décor scores.</summary>
        IDecorService Decor { get; }

        /// <summary>Whether household members act on their own when idle. Set by M9 from <see cref="GameSettings.HouseholdAutonomy"/>.</summary>
        bool HouseholdAutonomy { get; set; }

        /// <summary>Seed of the running game.</summary>
        int Seed { get; }

        /// <summary>
        /// Starts a fresh game: clock at day 1 08:00, money <see cref="GameConstants.StartMoney"/>, a new roster (ids from 1,
        /// household first, without positions), no relationships. Cancels all actions and conversations, publishes
        /// <see cref="ResidentsReset"/>. Does NOT clear the smart-object registry. Called by M9's GameFlow.
        /// </summary>
        void NewGame(NewGameConfig config);

        /// <summary>
        /// Advances the whole simulation by <paramref name="gameMinutes"/> (already scaled by game speed; 0 while paused).
        /// Called once per frame by M9's SimulationRunner and directly by tests. Must not allocate per call.
        /// </summary>
        void Tick(float gameMinutes);

        /// <summary>Returns a save snapshot of clock, money, residents and relationships. Called by M9's SaveLoadService.</summary>
        SimSave Capture();

        /// <summary>Replaces the simulation state with a snapshot (same side effects as NewGame, then the saved state). Called by M9's SaveLoadService.</summary>
        void Restore(SimSave save);
    }

    /// <summary>
    /// Game clock (spec 5.1): 1 game minute = 1 real second at speed 1. Implemented by M1. Read by everyone; speed set by M8
    /// (buttons) and M9 (hotkeys); holds set by M7 (build mode), M8 (menus) and M9 (start menu).
    /// </summary>
    public interface IClock
    {
        /// <summary>Day number, starting at 1.</summary>
        int Day { get; }
        /// <summary>Minute of the current day, 0 ≤ value &lt; 1440.</summary>
        float MinuteOfDay { get; }
        /// <summary>Hour of the current day as a fraction, 0 ≤ value &lt; 24.</summary>
        float HourOfDay { get; }
        /// <summary>Game minutes since day 1 00:00.</summary>
        double TotalMinutes { get; }
        /// <summary>Speed chosen by the player (ignores holds).</summary>
        GameSpeed Speed { get; }
        /// <summary>True when the speed is Paused or any hold is active.</summary>
        bool IsPaused { get; }
        /// <summary>Effective multiplier: 0 when paused or held, else 1, 2 or 4. M9 copies it into Time.timeScale.</summary>
        float TimeScale { get; }
        /// <summary>Sets the player's speed; publishes <see cref="SpeedChanged"/>.</summary>
        void SetSpeed(GameSpeed speed);
        /// <summary>Paused ↔ the last non-paused speed; publishes <see cref="SpeedChanged"/>.</summary>
        void TogglePause();
        /// <summary>Adds or removes a named hold that stops time without changing <see cref="Speed"/> (reasons: "build", "menu", "start"); publishes <see cref="SpeedChanged"/>.</summary>
        void SetHold(string reason, bool on);
    }

    /// <summary>Air temperature and daylight (spec 5.1). Implemented by M1. Read by M2 (lighting, heat), M8 (HUD), M1 (heat maths).</summary>
    public interface IWeatherService
    {
        /// <summary>Current air temperature in °C (21 at 05:00, 35 at 15:00, smooth).</summary>
        float TemperatureC { get; }
        /// <summary>Hour of sunrise (about 5.0).</summary>
        float SunriseHour { get; }
        /// <summary>Hour of sunset (about 20.5).</summary>
        float SunsetHour { get; }
        /// <summary>True between sunrise and sunset.</summary>
        bool IsSunUp { get; }
        /// <summary>0 at night … 1 in full daylight, with smooth dawn and dusk; drives light intensity in M2.</summary>
        float Daylight01 { get; }
        /// <summary>Temperature at any hour of the day (for tests and tooltips).</summary>
        float TemperatureAt(float hourOfDay);
    }

    /// <summary>Household money in Ft (spec 5.5). Implemented by M1. Called by M7 (buy, sell, finishes), M1 (interaction costs, income) and M8 (display).</summary>
    public interface IEconomy
    {
        /// <summary>Current money.</summary>
        int Money { get; }
        /// <summary>True when at least <paramref name="amount"/> is available.</summary>
        bool CanAfford(int amount);
        /// <summary>Deducts the amount if affordable and publishes <see cref="MoneyChanged"/>; returns false and changes nothing otherwise.</summary>
        bool TrySpend(int amount, string reason);
        /// <summary>Adds the amount and publishes <see cref="MoneyChanged"/>.</summary>
        void Earn(int amount, string reason);
    }

    /// <summary>
    /// A resident: identity, needs, mood, situation and action queue (spec 5.2). Implemented by M1 (<c>HL.Core.Resident</c>).
    /// Read by M3, M4, M5, M8; orders enqueued by M8 (menu, HUD), M1 (autonomy) and M3 (routines); the "executor" members
    /// are called only by M3's agent of this resident.
    /// </summary>
    public interface IResident
    {
        // identity
        /// <summary>Stable id, 1-based; saved.</summary>
        int Id { get; }
        /// <summary>Hungarian given name, e.g. "Anna".</summary>
        string GivenName { get; }
        /// <summary>Full name in Hungarian order, e.g. "Kovács Anna".</summary>
        string FullName { get; }
        /// <summary>True for the directable household members.</summary>
        bool IsHousehold { get; }
        /// <summary>Character model variant (any non-negative number; M3 takes it modulo its prefab count).</summary>
        int Appearance { get; }
        /// <summary>The three traits.</summary>
        IReadOnlyList<Trait> Traits { get; }
        /// <summary>True when the resident has the trait.</summary>
        bool HasTrait(Trait trait);

        // state
        /// <summary>Need value 0…100.</summary>
        float GetNeed(NeedType need);
        /// <summary>Sets a need (clamped). For tests, cheats and the playtest; not used by gameplay modules.</summary>
        void SetNeed(NeedType need, float value);
        /// <summary>Mood −100…100 (weighted needs plus moodlets).</summary>
        float Mood { get; }
        /// <summary>Band of the mood.</summary>
        MoodState MoodState { get; }
        /// <summary>Dominant feeling.</summary>
        Feeling Feeling { get; }
        /// <summary>Active moodlets, strongest first.</summary>
        IReadOnlyList<Moodlet> Moodlets { get; }
        /// <summary>True while performing a sleep interaction.</summary>
        bool IsAsleep { get; }
        /// <summary>True while a neighbour is inside their own building (no view in the scene, not clickable).</summary>
        bool IsAway { get; }
        /// <summary>Id of the conversation the resident is in, 0 = none.</summary>
        int ConversationId { get; }

        // situation (written by M3)
        /// <summary>False until M3 has placed the resident for the first time.</summary>
        bool HasPosition { get; }
        /// <summary>Feet position in the world.</summary>
        Vector3 Position { get; }
        /// <summary>Heading in degrees around +Y.</summary>
        float Yaw { get; }
        /// <summary>Indoors, shade or sun.</summary>
        SunExposure Exposure { get; }
        /// <summary>Room of the flat the resident is in, −1 when not in the flat.</summary>
        int RoomId { get; }
        /// <summary>Standing, sitting or lying.</summary>
        Posture Posture { get; }
        /// <summary>Neighbour: pavement point in front of their own door. Household: unused.</summary>
        Vector3 HomePosition { get; }

        // queue
        /// <summary>The queue, current action first (at most <see cref="GameConstants.QueueMax"/>).</summary>
        IReadOnlyList<ActionItem> Queue { get; }
        /// <summary>The action in state Moving or Performing, or null.</summary>
        ActionItem CurrentAction { get; }
        /// <summary>
        /// Appends an action; returns it, or null when the queue is full or the request is invalid. A Player request cancels a
        /// current action whose source is not Player. Publishes <see cref="QueueChanged"/>.
        /// </summary>
        ActionItem Enqueue(ActionRequest request);
        /// <summary>Cancels a queued or current action; publishes <see cref="ActionEnded"/> (Cancelled) and <see cref="QueueChanged"/>. Returns false for an unknown id.</summary>
        bool CancelAction(int actionId);
        /// <summary>Cancels everything in the queue.</summary>
        void ClearQueue();

        // executor API: only M3's agent for this resident calls these
        /// <summary>
        /// When there is no current action: makes the next queued item current (state Moving), publishes
        /// <see cref="ActionStarted"/> and returns it; returns null when the queue is empty. M3 calls it every frame while idle.
        /// </summary>
        ActionItem BeginNextAction();
        /// <summary>
        /// The resident has arrived and is in place: state becomes Performing and M1 starts the timer, charges the cost and
        /// applies gains. M1 ends the action itself (Completed) and publishes <see cref="ActionEnded"/>. For UseObject and Social.
        /// </summary>
        void BeginPerforming();
        /// <summary>Ends the current action as Completed right now (GoTo, GoHome, GoOutside, VisitHome on arrival); publishes <see cref="ActionEnded"/>.</summary>
        void CompleteCurrentAction();
        /// <summary>Ends the current action as Failed with one of <see cref="FailReasons"/>; publishes <see cref="ActionEnded"/> and, for household members, a notification.</summary>
        void FailCurrentAction(string reason);
        /// <summary>Reports the feet position and heading. M3 calls it every frame for visible residents.</summary>
        void SetPosition(Vector3 position, float yaw);
        /// <summary>Reports sun exposure and room. M3 calls it every <see cref="GameConstants.ExposureSampleSeconds"/>.</summary>
        void SetEnvironment(SunExposure exposure, int roomId);
        /// <summary>Reports the posture whenever it changes.</summary>
        void SetPosture(Posture posture);
        /// <summary>Marks a neighbour as away (after GoHome) or back (morning routine).</summary>
        void SetAway(bool away);
        /// <summary>Stores the neighbour's own door point (chosen by M3 at first spawn; saved).</summary>
        void SetHomePosition(Vector3 position);
    }

    /// <summary>All residents of the running game. Implemented by M1. Read by M3 (views), M5 (selection), M8 (panels), M9 (telemetry).</summary>
    public interface IResidentRegistry
    {
        /// <summary>Everyone, household first, ordered by id.</summary>
        IReadOnlyList<IResident> All { get; }
        /// <summary>The directable household members.</summary>
        IReadOnlyList<IResident> Household { get; }
        /// <summary>The resident with that id, or null.</summary>
        IResident Get(int residentId);
    }

    /// <summary>Usable objects of street and flat. Implemented by M1. M2 and M6 register/unregister; M1, M3, M5 and M8 look up.</summary>
    public interface ISmartObjectRegistry
    {
        /// <summary>
        /// Adds the object, assigns <see cref="SmartObject.Id"/> (never 0), fills <see cref="SmartObject.Interactions"/> with
        /// the defaults of its kind when null, publishes <see cref="SmartObjectRegistered"/> and returns the id.
        /// </summary>
        int Register(SmartObject smartObject);
        /// <summary>Removes the object, fails every action that targets it and publishes <see cref="SmartObjectUnregistered"/>.</summary>
        void Unregister(int smartObjectId);
        /// <summary>The object with that id, or null.</summary>
        SmartObject Get(int smartObjectId);
        /// <summary>Every registered object.</summary>
        IReadOnlyList<SmartObject> All { get; }
    }

    /// <summary>Relationship values per pair (spec 5.3). Implemented by M1. Read by M8; changed by M1's conversation engine.</summary>
    public interface IRelationshipService
    {
        /// <summary>Value −100…100 between two residents (symmetric; 0 for strangers).</summary>
        float Get(int residentA, int residentB);
        /// <summary>Band of the value between two residents.</summary>
        RelationshipLevel LevelOf(int residentA, int residentB);
        /// <summary>Changes the value (clamped), publishes <see cref="RelationshipChanged"/> and returns the new value.</summary>
        float Add(int residentA, int residentB, float delta);
        /// <summary>Adds every non-zero relationship of the resident to <paramref name="into"/>, highest first.</summary>
        void GetAll(int residentId, List<RelationshipEntry> into);
    }

    /// <summary>
    /// Conversation engine (spec 5.3). Implemented by M1; it runs the turns in <see cref="ISimulation.Tick"/> and publishes
    /// <see cref="ConversationStarted"/>, <see cref="ConversationJoined"/>, <see cref="SpeechSpoken"/>,
    /// <see cref="ReactionShown"/>, <see cref="ConversationLeft"/> and <see cref="ConversationEnded"/>.
    /// Called by M3 (start on arrival); events consumed by M4 (bubbles, choreography) and M9 (telemetry).
    /// </summary>
    public interface IConversationService
    {
        /// <summary>Running conversations.</summary>
        IReadOnlyList<ConversationInfo> Active { get; }
        /// <summary>The conversation with that id, or null.</summary>
        ConversationInfo Get(int conversationId);
        /// <summary>
        /// Asks the target to stand still for the approaching initiator: cancels the target's current action if it is
        /// autonomous and still Moving, and keeps autonomy from choosing a new one for a few game minutes. Returns false
        /// when the target will not wait (player order, asleep, away). M3 calls it when a Social action starts moving.
        /// </summary>
        bool RequestWait(int initiatorId, int targetId);
        /// <summary>
        /// Starts a conversation or joins the target's. Requires both within <see cref="GameConstants.ConversationRange"/>.
        /// On success M1 cancels the target's interruptible action, gives the target a System Social action in state
        /// Performing, sets <see cref="IResident.ConversationId"/> on both and publishes the events. M3 calls it on arrival and
        /// then calls <see cref="IResident.BeginPerforming"/> on the initiator; M1 completes the Social actions when the
        /// conversation ends or the resident leaves.
        /// </summary>
        SocialStartResult TryStart(int initiatorId, int targetId, SocialKind kind, out int conversationId);
        /// <summary>Takes the resident out of their conversation (it ends when fewer than two remain).</summary>
        void Leave(int residentId);
    }

    /// <summary>Interaction definitions and display text (data-driven). Implemented by M1. Read by M1, M3, M6, M7, M8.</summary>
    public interface IInteractionLibrary
    {
        /// <summary>Definition of an interaction id, or null when unknown.</summary>
        InteractionDef Get(string interactionId);
        /// <summary>Default interaction ids of a kind of object (empty for kinds without interactions).</summary>
        IReadOnlyList<string> DefaultsFor(SmartObjectKind kind);
    }

    /// <summary>Builds the context-menu options for a click (spec 5.6). Implemented by M1. Called by M8 when it receives <see cref="ContextMenuRequested"/>.</summary>
    public interface IInteractionMenu
    {
        /// <summary>
        /// Clears <paramref name="into"/> and fills it: Ground → "Go here"; SmartObject → its interactions (disabled with a
        /// reason when occupied, unavailable or unaffordable); Resident → the directed socials of spec 5.3 that apply;
        /// HomeShell → "Go home". Never returns entries for a non-household actor.
        /// </summary>
        void BuildOptions(ContextMenuRequest request, List<MenuOption> into);
    }

    /// <summary>Room décor scores (spec 5.5). Implemented by M1. Fed by M6 after every layout change; read by M1 (moodlets) and M8 (build panel).</summary>
    public interface IDecorService
    {
        /// <summary>Stores the contents of a room, recomputes its score and publishes <see cref="RoomDecorChanged"/>.</summary>
        void SetRoom(int roomId, RoomDecorInput input);
        /// <summary>Score −10…+10 of a room (0 for unknown rooms). +2 and above gives "Lovely room" with that value.</summary>
        float GetScore(int roomId);
        /// <summary>Forgets all rooms (before a layout is rebuilt).</summary>
        void Clear();
    }
}
