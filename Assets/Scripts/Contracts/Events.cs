using UnityEngine;

namespace HL.Contracts
{
    // Every event that crosses a module border. All are structs published synchronously on Services.Events
    // (M1 publishes on the IEventHub it was constructed with, which is the same instance).
    // Subscribe: Services.Events.Subscribe<HourChanged>(OnHour);  Publish: Services.Events.Publish(new HourChanged(day, hour));

    // ------------------------------------------------------------------ clock, money

    /// <summary>Player speed or a hold changed. Published by M1 (IClock). Consumed by M8 (speed buttons), M9 (Time.timeScale), M4.</summary>
    public struct SpeedChanged
    {
        /// <summary>Speed chosen by the player.</summary>
        public readonly GameSpeed Speed;
        /// <summary>True when time stands still (Paused or held).</summary>
        public readonly bool IsPaused;
        /// <summary>Creates the event.</summary>
        public SpeedChanged(GameSpeed speed, bool isPaused) { Speed = speed; IsPaused = isPaused; }
    }

    /// <summary>A full game hour began. Published by M1. Consumed by M3 (routines), M9 (autosave), M2 (street lamps).</summary>
    public struct HourChanged
    {
        /// <summary>Day number.</summary>
        public readonly int Day;
        /// <summary>Hour 0…23 that just began.</summary>
        public readonly int Hour;
        /// <summary>Creates the event.</summary>
        public HourChanged(int day, int hour) { Day = day; Hour = hour; }
    }

    /// <summary>A new day began at 00:00. Published by M1 (after HourChanged for hour 0). Consumed by M8.</summary>
    public struct DayChanged
    {
        /// <summary>The new day number.</summary>
        public readonly int Day;
        /// <summary>Creates the event.</summary>
        public DayChanged(int day) { Day = day; }
    }

    /// <summary>Household money changed. Published by M1 (IEconomy). Consumed by M8 (top bar, coin sound) and M7.</summary>
    public struct MoneyChanged
    {
        /// <summary>Money after the change.</summary>
        public readonly int Money;
        /// <summary>Signed change in Ft.</summary>
        public readonly int Delta;
        /// <summary>Short English reason, e.g. "Daily income", "Sofa".</summary>
        public readonly string Reason;
        /// <summary>Creates the event.</summary>
        public MoneyChanged(int money, int delta, string reason) { Money = money; Delta = delta; Reason = reason; }
    }

    // ------------------------------------------------------------------ residents

    /// <summary>The roster was replaced (new game or load); every earlier IResident reference is dead. Published by M1. M3 destroys its views; M5 clears the selection; M8 clears panels.</summary>
    public struct ResidentsReset { }

    /// <summary>A resident's mood band changed. Published by M1. Consumed by M3 (ring colour) and M8.</summary>
    public struct MoodChanged
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>Band before.</summary>
        public readonly MoodState OldState;
        /// <summary>Band now.</summary>
        public readonly MoodState NewState;
        /// <summary>Creates the event.</summary>
        public MoodChanged(int residentId, MoodState oldState, MoodState newState) { ResidentId = residentId; OldState = oldState; NewState = newState; }
    }

    /// <summary>A moodlet was added or refreshed. Published by M1. Consumed by M8.</summary>
    public struct MoodletAdded
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>The moodlet (live object; do not modify).</summary>
        public readonly Moodlet Moodlet;
        /// <summary>Creates the event.</summary>
        public MoodletAdded(int residentId, Moodlet moodlet) { ResidentId = residentId; Moodlet = moodlet; }
    }

    /// <summary>A moodlet ran out or its condition ended. Published by M1. Consumed by M8.</summary>
    public struct MoodletRemoved
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>Kind that was removed.</summary>
        public readonly MoodletId Id;
        /// <summary>Creates the event.</summary>
        public MoodletRemoved(int residentId, MoodletId id) { ResidentId = residentId; Id = id; }
    }

    /// <summary>A resident thinks of a need below <see cref="GameConstants.ThoughtThreshold"/> (periodically, not while asleep or talking). Published by M1. M4 shows a cloud bubble.</summary>
    public struct ThoughtShown
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>The need on their mind.</summary>
        public readonly NeedType Need;
        /// <summary>Icon key to show (<see cref="IconKeys.Need"/>).</summary>
        public readonly string IconKey;
        /// <summary>How long to show it, in game minutes.</summary>
        public readonly float Minutes;
        /// <summary>Creates the event.</summary>
        public ThoughtShown(int residentId, NeedType need, string iconKey, float minutes) { ResidentId = residentId; Need = need; IconKey = iconKey; Minutes = minutes; }
    }

    /// <summary>A resident's queue changed in any way. Published by M1. Consumed by M8 (queue strip).</summary>
    public struct QueueChanged
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public QueueChanged(int residentId) { ResidentId = residentId; }
    }

    /// <summary>An action became current (state Moving). Published by M1 from <see cref="IResident.BeginNextAction"/>. Consumed by M9 (telemetry) and M8.</summary>
    public struct ActionStarted
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>The action.</summary>
        public readonly ActionItem Action;
        /// <summary>Creates the event.</summary>
        public ActionStarted(int residentId, ActionItem action) { ResidentId = residentId; Action = action; }
    }

    /// <summary>
    /// A current or queued action ended (Completed, Failed or Cancelled). Published by M1. M3 reacts for its resident:
    /// release the slot, stand up, stop walking. Also consumed by M8 and M9 (telemetry).
    /// </summary>
    public struct ActionEnded
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>The action (its State equals <see cref="State"/>).</summary>
        public readonly ActionItem Action;
        /// <summary>Final state.</summary>
        public readonly ActionState State;
        /// <summary>True when it was the current action (Moving or Performing) rather than a queued one.</summary>
        public readonly bool WasCurrent;
        /// <summary>Creates the event.</summary>
        public ActionEnded(int residentId, ActionItem action, ActionState state, bool wasCurrent) { ResidentId = residentId; Action = action; State = state; WasCurrent = wasCurrent; }
    }

    /// <summary>A neighbour went away or came back. Published by M1 from <see cref="IResident.SetAway"/>. Consumed by M5 (drop selection), M8.</summary>
    public struct ResidentAwayChanged
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>True = now away.</summary>
        public readonly bool IsAway;
        /// <summary>Creates the event.</summary>
        public ResidentAwayChanged(int residentId, bool isAway) { ResidentId = residentId; IsAway = isAway; }
    }

    /// <summary>A smart object was registered. Published by M1. Consumed by M8 (optional).</summary>
    public struct SmartObjectRegistered
    {
        /// <summary>Smart-object id.</summary>
        public readonly int SmartObjectId;
        /// <summary>Creates the event.</summary>
        public SmartObjectRegistered(int smartObjectId) { SmartObjectId = smartObjectId; }
    }

    /// <summary>A smart object was removed. Published by M1. Consumed by M8 (close a menu that points at it).</summary>
    public struct SmartObjectUnregistered
    {
        /// <summary>Smart-object id.</summary>
        public readonly int SmartObjectId;
        /// <summary>Creates the event.</summary>
        public SmartObjectUnregistered(int smartObjectId) { SmartObjectId = smartObjectId; }
    }

    // ------------------------------------------------------------------ conversations

    /// <summary>Two residents began to talk. Published by M1. M4 arranges them face to face; M9 counts it.</summary>
    public struct ConversationStarted
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Who came over.</summary>
        public readonly int InitiatorId;
        /// <summary>Who was approached.</summary>
        public readonly int TargetId;
        /// <summary>Creates the event.</summary>
        public ConversationStarted(int conversationId, int initiatorId, int targetId) { ConversationId = conversationId; InitiatorId = initiatorId; TargetId = targetId; }
    }

    /// <summary>A resident joined a running conversation. Published by M1. M4 gives them a spot in the circle.</summary>
    public struct ConversationJoined
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Who joined.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public ConversationJoined(int conversationId, int residentId) { ConversationId = conversationId; ResidentId = residentId; }
    }

    /// <summary>A resident left a conversation (goodbye, cancelled, pre-empted). Published by M1. M4 plays a wave and hides their bubble.</summary>
    public struct ConversationLeft
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Who left.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public ConversationLeft(int conversationId, int residentId) { ConversationId = conversationId; ResidentId = residentId; }
    }

    /// <summary>A conversation is over (published after the ConversationLeft of the last participants). Published by M1. M4 cleans up.</summary>
    public struct ConversationEnded
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Creates the event.</summary>
        public ConversationEnded(int conversationId) { ConversationId = conversationId; }
    }

    /// <summary>
    /// A speaker says a line (spec 5.3). Published by M1 at the start of each turn. M4 shows a speech bubble (topic icon +
    /// line) above the speaker for <see cref="Minutes"/>, turns the others towards the speaker and plays the Talk gesture.
    /// </summary>
    public struct SpeechSpoken
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Who speaks.</summary>
        public readonly int SpeakerId;
        /// <summary>Who is addressed (will react).</summary>
        public readonly int ListenerId;
        /// <summary>Topic of the line.</summary>
        public readonly TopicId Topic;
        /// <summary>Icon key of the topic.</summary>
        public readonly string IconKey;
        /// <summary>One short English line.</summary>
        public readonly string Line;
        /// <summary>Bubble time in game minutes (<see cref="GameConstants.SpeechMinutes"/>).</summary>
        public readonly float Minutes;
        /// <summary>Creates the event.</summary>
        public SpeechSpoken(int conversationId, int speakerId, int listenerId, TopicId topic, string iconKey, string line, float minutes)
        { ConversationId = conversationId; SpeakerId = speakerId; ListenerId = listenerId; Topic = topic; IconKey = iconKey; Line = line; Minutes = minutes; }
    }

    /// <summary>
    /// The listener reacts (spec 5.3). Published by M1 when the speech time is over, together with the relationship and need
    /// changes. M4 shows a reaction bubble above the listener for <see cref="Minutes"/>.
    /// </summary>
    public struct ReactionShown
    {
        /// <summary>Conversation id.</summary>
        public readonly int ConversationId;
        /// <summary>Who reacts.</summary>
        public readonly int ResidentId;
        /// <summary>Whose line it answers.</summary>
        public readonly int SpeakerId;
        /// <summary>The reaction.</summary>
        public readonly ReactionType Reaction;
        /// <summary>Icon key of the reaction.</summary>
        public readonly string IconKey;
        /// <summary>Relationship change of this turn (−5…+8).</summary>
        public readonly float RelationshipDelta;
        /// <summary>Bubble time in game minutes (<see cref="GameConstants.ReactionMinutes"/>).</summary>
        public readonly float Minutes;
        /// <summary>Creates the event.</summary>
        public ReactionShown(int conversationId, int residentId, int speakerId, ReactionType reaction, string iconKey, float relationshipDelta, float minutes)
        { ConversationId = conversationId; ResidentId = residentId; SpeakerId = speakerId; Reaction = reaction; IconKey = iconKey; RelationshipDelta = relationshipDelta; Minutes = minutes; }
    }

    /// <summary>A relationship value changed. Published by M1. Consumed by M8 (relationships panel, level-up notification is posted by M1).</summary>
    public struct RelationshipChanged
    {
        /// <summary>One resident.</summary>
        public readonly int ResidentA;
        /// <summary>The other resident.</summary>
        public readonly int ResidentB;
        /// <summary>New value.</summary>
        public readonly float Value;
        /// <summary>Signed change.</summary>
        public readonly float Delta;
        /// <summary>Band before.</summary>
        public readonly RelationshipLevel OldLevel;
        /// <summary>Band now.</summary>
        public readonly RelationshipLevel NewLevel;
        /// <summary>Creates the event.</summary>
        public RelationshipChanged(int residentA, int residentB, float value, float delta, RelationshipLevel oldLevel, RelationshipLevel newLevel)
        { ResidentA = residentA; ResidentB = residentB; Value = value; Delta = delta; OldLevel = oldLevel; NewLevel = newLevel; }
    }

    // ------------------------------------------------------------------ scene views

    /// <summary>M3 created the scene object of a resident. Published by M3. M4 creates its bubble anchor; M5 can follow it.</summary>
    public struct ResidentViewSpawned
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public ResidentViewSpawned(int residentId) { ResidentId = residentId; }
    }

    /// <summary>M3 is about to destroy the scene object of a resident. Published by M3. M4 and M5 drop their references.</summary>
    public struct ResidentViewRemoved
    {
        /// <summary>Resident.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public ResidentViewRemoved(int residentId) { ResidentId = residentId; }
    }

    // ------------------------------------------------------------------ input, selection, menu

    /// <summary>A hotkey was pressed (not while a text field has focus; blocked ones are not published). Published by M5. Handlers: see <see cref="Hotkey"/>.</summary>
    public struct HotkeyPressed
    {
        /// <summary>Which command.</summary>
        public readonly Hotkey Key;
        /// <summary>Creates the event.</summary>
        public HotkeyPressed(Hotkey key) { Key = key; }
    }

    /// <summary>
    /// A mouse button was clicked on the world (released without dragging, pointer not over UI, input not blocked).
    /// Published by M5 in every mode. M7 uses it while build mode is active; in live mode M5 itself turns primary clicks
    /// into selection and <see cref="ContextMenuRequested"/>.
    /// </summary>
    public struct PointerClicked
    {
        /// <summary>Which button.</summary>
        public readonly PointerButton Button;
        /// <summary>Screen position in pixels.</summary>
        public readonly Vector2 ScreenPosition;
        /// <summary>Creates the event.</summary>
        public PointerClicked(PointerButton button, Vector2 screenPosition) { Button = button; ScreenPosition = screenPosition; }
    }

    /// <summary>
    /// The player clicked something with a household resident selected (live mode only). Published by M5. M8 asks
    /// <see cref="IInteractionMenu.BuildOptions"/> and shows the menu.
    /// </summary>
    public struct ContextMenuRequested
    {
        /// <summary>What was clicked.</summary>
        public readonly ContextMenuRequest Request;
        /// <summary>Creates the event.</summary>
        public ContextMenuRequested(ContextMenuRequest request) { Request = request; }
    }

    /// <summary>The selected resident changed. Published by M5. Consumed by M8 (resident panel) and M3 (selection marker).</summary>
    public struct SelectionChanged
    {
        /// <summary>Selected resident id, 0 = none.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public SelectionChanged(int residentId) { ResidentId = residentId; }
    }

    /// <summary>The thing under the pointer changed. Published by M5. Consumed by M8 (tooltip).</summary>
    public struct HoverChanged
    {
        /// <summary>Kind under the pointer (None = nothing).</summary>
        public readonly ClickTargetKind TargetKind;
        /// <summary>Resident or smart-object id.</summary>
        public readonly int TargetId;
        /// <summary>Name for the tooltip, or null.</summary>
        public readonly string DisplayName;
        /// <summary>Creates the event.</summary>
        public HoverChanged(ClickTargetKind targetKind, int targetId, string displayName) { TargetKind = targetKind; TargetId = targetId; DisplayName = displayName; }
    }

    // ------------------------------------------------------------------ home, build, heat

    /// <summary>Home view was switched. Published by M6. Consumed by M8 (button state), M5 (zoom limits), M3 (optional).</summary>
    public struct HomeViewChanged
    {
        /// <summary>True = home view on.</summary>
        public readonly bool Active;
        /// <summary>Creates the event.</summary>
        public HomeViewChanged(bool active) { Active = active; }
    }

    /// <summary>The wall display changed. Published by M6. Consumed by M8.</summary>
    public struct WallModeChanged
    {
        /// <summary>New mode.</summary>
        public readonly WallViewMode Mode;
        /// <summary>Creates the event.</summary>
        public WallModeChanged(WallViewMode mode) { Mode = mode; }
    }

    /// <summary>Build mode was entered or left. Published by M7. Consumed by M8 (catalogue panel), M5 (no selection/context clicks while active).</summary>
    public struct BuildModeChanged
    {
        /// <summary>True = build mode on.</summary>
        public readonly bool Active;
        /// <summary>Creates the event.</summary>
        public BuildModeChanged(bool active) { Active = active; }
    }

    /// <summary>The build tool, item or finish changed. Published by M7. Consumed by M8.</summary>
    public struct BuildToolChanged
    {
        /// <summary>Current tool.</summary>
        public readonly BuildTool Tool;
        /// <summary>Item of the Place tool, or null.</summary>
        public readonly string ItemId;
        /// <summary>Finish of the paint tools, or null.</summary>
        public readonly string FinishId;
        /// <summary>Creates the event.</summary>
        public BuildToolChanged(BuildTool tool, string itemId, string finishId) { Tool = tool; ItemId = itemId; FinishId = finishId; }
    }

    /// <summary>The undo/redo stacks changed. Published by M7. Consumed by M8 (button states).</summary>
    public struct BuildHistoryChanged
    {
        /// <summary>A step can be undone.</summary>
        public readonly bool CanUndo;
        /// <summary>A step can be redone.</summary>
        public readonly bool CanRedo;
        /// <summary>Creates the event.</summary>
        public BuildHistoryChanged(bool canUndo, bool canRedo) { CanUndo = canUndo; CanRedo = canRedo; }
    }

    /// <summary>Placed objects or finishes changed. Published by M6. Consumed by M7 and M8.</summary>
    public struct HomeLayoutChanged { }

    /// <summary>A room's décor score changed. Published by M1 (IDecorService). Consumed by M8.</summary>
    public struct RoomDecorChanged
    {
        /// <summary>Room id.</summary>
        public readonly int RoomId;
        /// <summary>New score −10…+10.</summary>
        public readonly float Score;
        /// <summary>Creates the event.</summary>
        public RoomDecorChanged(int roomId, float score) { RoomId = roomId; Score = score; }
    }

    /// <summary>The sun/shade overlay was switched. Published by M2. Consumed by M8.</summary>
    public struct HeatOverlayChanged
    {
        /// <summary>True = overlay shown.</summary>
        public readonly bool Visible;
        /// <summary>Creates the event.</summary>
        public HeatOverlayChanged(bool visible) { Visible = visible; }
    }

    // ------------------------------------------------------------------ flow, notifications

    /// <summary>Start menu ↔ playing. Published by M9 (GameFlow). M8 shows or hides the start screen.</summary>
    public struct GamePhaseChanged
    {
        /// <summary>New phase.</summary>
        public readonly GamePhase Phase;
        /// <summary>Creates the event.</summary>
        public GamePhaseChanged(GamePhase phase) { Phase = phase; }
    }

    /// <summary>
    /// A game is ready to play: the simulation and the home layout are in place. Published by M9 after NewGame or Load.
    /// M3 spawns the resident views; M5 selects the first household member and focuses the flat; M8 refreshes everything;
    /// M7 clears its undo history.
    /// </summary>
    public struct GameStarted
    {
        /// <summary>True for a new game, false after loading.</summary>
        public readonly bool IsNewGame;
        /// <summary>Creates the event.</summary>
        public GameStarted(bool isNewGame) { IsNewGame = isNewGame; }
    }

    /// <summary>A save was written (or failed). Published by M9. M8 shows a notification.</summary>
    public struct GameSaved
    {
        /// <summary>Slot name.</summary>
        public readonly string Slot;
        /// <summary>True when the file was written.</summary>
        public readonly bool Success;
        /// <summary>Creates the event.</summary>
        public GameSaved(string slot, bool success) { Slot = slot; Success = success; }
    }

    /// <summary>Settings changed. Published by M9 (ISettingsService.Apply). Consumed by M5 (camera speed), M4 (blips), M8.</summary>
    public struct SettingsChanged
    {
        /// <summary>The live settings object.</summary>
        public readonly GameSettings Settings;
        /// <summary>Creates the event.</summary>
        public SettingsChanged(GameSettings settings) { Settings = settings; }
    }

    /// <summary>
    /// A line for the notification feed. Published by any module (M1: income, friendships, failed orders; M7: purchases;
    /// M9: saves). M8 shows it and plays <see cref="UiSound.Notify"/>.
    /// </summary>
    public struct NotificationPosted
    {
        /// <summary>English text, one short sentence.</summary>
        public readonly string Text;
        /// <summary>Style.</summary>
        public readonly NotificationKind Kind;
        /// <summary>Icon key, or null.</summary>
        public readonly string IconKey;
        /// <summary>Resident it is about (clicking the notification selects them), 0 = none.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public NotificationPosted(string text, NotificationKind kind, string iconKey = null, int residentId = 0) { Text = text; Kind = kind; IconKey = iconKey; ResidentId = residentId; }
    }
}
