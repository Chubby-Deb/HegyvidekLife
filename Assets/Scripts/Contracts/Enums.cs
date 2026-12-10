namespace HL.Contracts
{
    // All enums of the game. Values are stable: they are written into save files and assets. Append only.

    /// <summary>The seven needs (spec 5.1, 5.2). Index into need arrays; count is <see cref="GameConstants.NeedCount"/>. Used by all modules.</summary>
    public enum NeedType
    {
        /// <summary>Food. Decays 4.5 per game hour.</summary>
        Hunger = 0,
        /// <summary>Rest. Decays 3.5 per game hour; sleeping restores it.</summary>
        Energy = 1,
        /// <summary>Company. Decays 3.0 per game hour; conversations restore it.</summary>
        Social = 2,
        /// <summary>Entertainment. Decays 4.0 per game hour.</summary>
        Fun = 3,
        /// <summary>Cleanliness. Decays 3.0 per game hour.</summary>
        Hygiene = 4,
        /// <summary>Bodily comfort. Decays 5.0 per game hour while standing or walking.</summary>
        Comfort = 5,
        /// <summary>Heat comfort (100 = comfortable). Driven by sun exposure and temperature.</summary>
        Heat = 6
    }

    /// <summary>Mood bands from the mood value −100…100 (spec 5.2). Computed by M1; shown by M3 (ring) and M8 (HUD).</summary>
    public enum MoodState
    {
        /// <summary>Below −40.</summary>
        Miserable = 0,
        /// <summary>−40 … below −10.</summary>
        Uncomfortable = 1,
        /// <summary>−10 … below 25.</summary>
        Fine = 2,
        /// <summary>25 … below 60.</summary>
        Happy = 3,
        /// <summary>60 and above.</summary>
        Delighted = 4
    }

    /// <summary>Dominant feeling shown next to the mood (spec 5.2). Computed by M1 from the strongest moodlet or the lowest need.</summary>
    public enum Feeling
    {
        /// <summary>Nothing stands out.</summary>
        Fine = 0,
        /// <summary>Heat need lowest.</summary>
        Overheated = 1,
        /// <summary>Hunger need lowest.</summary>
        Starving = 2,
        /// <summary>Energy need lowest.</summary>
        Exhausted = 3,
        /// <summary>Social need lowest.</summary>
        Lonely = 4,
        /// <summary>Fun need lowest.</summary>
        Bored = 5,
        /// <summary>Hygiene need lowest.</summary>
        Grubby = 6,
        /// <summary>Comfort need lowest.</summary>
        Sore = 7,
        /// <summary>Positive moodlet feeling.</summary>
        Cheerful = 8,
        /// <summary>Positive moodlet feeling (jokes, TV).</summary>
        Amused = 9,
        /// <summary>Positive moodlet feeling (rest, shade, nice room).</summary>
        Relaxed = 10,
        /// <summary>Negative moodlet feeling.</summary>
        Annoyed = 11,
        /// <summary>Negative moodlet feeling (awkward chat).</summary>
        Embarrassed = 12,
        /// <summary>Positive moodlet feeling (books, good talk).</summary>
        Inspired = 13
    }

    /// <summary>Personality traits (spec 5.2); each resident has three. Assigned and interpreted by M1; listed by M8.</summary>
    public enum Trait
    {
        /// <summary>Likes talking; social decays faster, chats score higher.</summary>
        Chatty = 0,
        /// <summary>Avoids starting chats.</summary>
        Shy = 1,
        /// <summary>Reacts worse to small talk.</summary>
        Grumpy = 2,
        /// <summary>Reacts better; mood bonus.</summary>
        Cheerful = 3,
        /// <summary>Loves plants, trees and gardening topics.</summary>
        GreenThumb = 4,
        /// <summary>Loves food topics and cafés; hunger matters more.</summary>
        Foodie = 5,
        /// <summary>Loves football; energy decays slower.</summary>
        Sporty = 6,
        /// <summary>Loves books and reading.</summary>
        Bookish = 7,
        /// <summary>Heat comfort loss ×1.5.</summary>
        HeatSensitive = 8,
        /// <summary>Goes to bed late.</summary>
        NightOwl = 9,
        /// <summary>Hygiene and tidy rooms matter more.</summary>
        Neat = 10,
        /// <summary>Negative moodlets weigh less.</summary>
        EasyGoing = 11
    }

    /// <summary>Kinds of moodlet (spec 5.2). Defined and applied by M1; shown by M8.</summary>
    public enum MoodletId
    {
        /// <summary>No moodlet.</summary>
        None = 0,
        /// <summary>+10 for 4 h after a good conversation.</summary>
        NiceChat = 1,
        /// <summary>−8 for 3 h after a bad conversation.</summary>
        AwkwardChat = 2,
        /// <summary>−15 while heat is below 25.</summary>
        Overheated = 3,
        /// <summary>+6 while in shade and the air is above 30 °C.</summary>
        CoolInTheShade = 4,
        /// <summary>+10 after a full sleep.</summary>
        WellRested = 5,
        /// <summary>+8 after a meal.</summary>
        GoodMeal = 6,
        /// <summary>+2…+10 while in a room with a good décor score.</summary>
        LovelyRoom = 7,
        /// <summary>Negative, while in a room with a bad décor score.</summary>
        FilthySurroundings = 8,
        /// <summary>+12 when a relationship reaches Friend.</summary>
        NewFriend = 9,
        /// <summary>Positive, after a shower, bath or cold drink.</summary>
        Refreshed = 10,
        /// <summary>Positive, after a joke or TV.</summary>
        Amused = 11,
        /// <summary>Positive, after reading or a compliment.</summary>
        Inspired = 12,
        /// <summary>Negative, after a joke that fell flat.</summary>
        Embarrassed = 13,
        /// <summary>Negative, after a complaint or being interrupted.</summary>
        Annoyed = 14,
        /// <summary>Positive, after relaxing on a seat.</summary>
        Relaxed = 15,
        /// <summary>EDU-2: helped a neighbour together (both sides).</summary>
        HelpedEachOther = 16,
        /// <summary>EDU-2: a neighbour's wish is met (while the state lasts).</summary>
        Finally = 17,
        /// <summary>EDU-2: the opposite of a neighbour's wish is visible (while the state lasts).</summary>
        Bothered = 18
    }

    /// <summary>Relationship bands for a value −100…100 (spec 5.3). Computed by M1 (see <see cref="GameConstants.LevelFor"/>); shown by M8.</summary>
    public enum RelationshipLevel
    {
        /// <summary>Below −30.</summary>
        Disliked = 0,
        /// <summary>−30 … below 10.</summary>
        Stranger = 1,
        /// <summary>10 … below 40.</summary>
        Acquaintance = 2,
        /// <summary>40 … below 75.</summary>
        Friend = 3,
        /// <summary>75 and above.</summary>
        CloseFriend = 4
    }

    /// <summary>The sixteen conversation topics (spec 5.3). Lines and tastes live in M1; icons in M4 via <see cref="IconKeys.Topic"/>.</summary>
    public enum TopicId
    {
        /// <summary>The heat.</summary>
        Heat = 0,
        /// <summary>Shade and trees.</summary>
        ShadeAndTrees = 1,
        /// <summary>The tram.</summary>
        Tram = 2,
        /// <summary>The street renovation.</summary>
        StreetRenovation = 3,
        /// <summary>Food and cafés.</summary>
        FoodAndCafes = 4,
        /// <summary>Pets.</summary>
        Pets = 5,
        /// <summary>Football.</summary>
        Football = 6,
        /// <summary>Music.</summary>
        Music = 7,
        /// <summary>Books.</summary>
        Books = 8,
        /// <summary>Gardening.</summary>
        Gardening = 9,
        /// <summary>Gossip.</summary>
        Gossip = 10,
        /// <summary>A joke.</summary>
        Joke = 11,
        /// <summary>A compliment.</summary>
        Compliment = 12,
        /// <summary>A complaint.</summary>
        Complaint = 13,
        /// <summary>Family.</summary>
        Family = 14,
        /// <summary>Weekend plans.</summary>
        WeekendPlans = 15
    }

    /// <summary>Listener reactions shown in a reaction bubble (spec 5.3). Chosen by M1; drawn by M4.</summary>
    public enum ReactionType
    {
        /// <summary>Laughing.</summary>
        Laugh = 0,
        /// <summary>Loves it.</summary>
        Heart = 1,
        /// <summary>Agrees.</summary>
        Nod = 2,
        /// <summary>Indifferent.</summary>
        Shrug = 3,
        /// <summary>Irritated.</summary>
        Annoyed = 4,
        /// <summary>Taken aback.</summary>
        Shocked = 5
    }

    /// <summary>Directed social interactions from the click menu on another resident (spec 5.3). Offered by M1's menu, shown by M8, executed by M3 + M1.</summary>
    public enum SocialKind
    {
        /// <summary>Open conversation, free topics.</summary>
        Chat = 0,
        /// <summary>First turn uses the Joke topic.</summary>
        TellJoke = 1,
        /// <summary>First turn uses the Compliment topic.</summary>
        Compliment = 2,
        /// <summary>First turn uses the Heat topic as a complaint.</summary>
        ComplainAboutHeat = 3,
        /// <summary>First turn asks about the listener's day.</summary>
        AskAboutDay = 4,
        /// <summary>Asks a neighbour to visit the flat; on success M1 queues <see cref="ActionKind.VisitHome"/> for them.</summary>
        InviteIn = 5,
        /// <summary>Ends the conversation the actor is in.</summary>
        SayGoodbye = 6,
        /// <summary>EDU-2: ask a situation neighbour how they are (they tell their situation).</summary>
        AskSituation = 7,
        /// <summary>EDU-2: help a situation neighbour with their wish (queues the EDU-3 action for both).</summary>
        HelpNeighbour = 8,
        /// <summary>EDU-2: invite a neighbour to a District XII scheme.</summary>
        InviteScheme = 9
    }

    /// <summary>Result of <see cref="IConversationService.TryStart"/>. Produced by M1; read by M3.</summary>
    public enum SocialStartResult
    {
        /// <summary>A new conversation began.</summary>
        Started = 0,
        /// <summary>The initiator joined the target's running conversation.</summary>
        Joined = 1,
        /// <summary>The target is doing something the player ordered, or is otherwise not interruptible.</summary>
        TargetBusy = 2,
        /// <summary>The target is asleep.</summary>
        TargetAsleep = 3,
        /// <summary>The target is away (inside their own building).</summary>
        TargetAway = 4,
        /// <summary>The target's conversation already has four participants.</summary>
        ConversationFull = 5,
        /// <summary>The two residents are more than <see cref="GameConstants.ConversationRange"/> apart.</summary>
        TooFar = 6,
        /// <summary>Unknown resident id or initiator equals target.</summary>
        Invalid = 7
    }

    /// <summary>What an action queue item does (spec 5.2). Created by M1 (menu, autonomy) and M3 (routines); executed by M3.</summary>
    public enum ActionKind
    {
        /// <summary>Walk to <see cref="ActionRequest.Position"/>.</summary>
        GoTo = 0,
        /// <summary>Use interaction <see cref="ActionRequest.InteractionId"/> of smart object <see cref="ActionRequest.SmartObjectId"/>.</summary>
        UseObject = 1,
        /// <summary>Walk to resident <see cref="ActionRequest.TargetResidentId"/> and start or join a conversation.</summary>
        Social = 2,
        /// <summary>Household: walk into the flat. Neighbour: walk to their own door and become away.</summary>
        GoHome = 3,
        /// <summary>Walk out of the flat to the pavement in front of the door.</summary>
        GoOutside = 4,
        /// <summary>Neighbour walks into the household's flat as a guest (after "Invite in").</summary>
        VisitHome = 5
    }

    /// <summary>Life cycle of an action queue item. Owned by M1; M3 drives Moving → Performing; M8 displays it.</summary>
    public enum ActionState
    {
        /// <summary>Waiting in the queue.</summary>
        Queued = 0,
        /// <summary>Current action; the resident is walking to the place (M3).</summary>
        Moving = 1,
        /// <summary>Current action; M1 runs the timer and applies gains while M3 plays the animation.</summary>
        Performing = 2,
        /// <summary>Finished normally.</summary>
        Completed = 3,
        /// <summary>Could not be done; see <see cref="ActionItem.FailReason"/>.</summary>
        Failed = 4,
        /// <summary>Removed by the player, by a pre-empting critical need, or by a new game/load.</summary>
        Cancelled = 5
    }

    /// <summary>Who asked for an action. Player orders are never interrupted by autonomy or by other residents.</summary>
    public enum ActionSource
    {
        /// <summary>Chosen in the context menu or HUD.</summary>
        Player = 0,
        /// <summary>Chosen by M1's utility AI.</summary>
        Autonomy = 1,
        /// <summary>Daily routine queued by M3 (neighbours going home, coming out).</summary>
        Routine = 2,
        /// <summary>Inserted by M1 itself (being talked to, accepted invitation).</summary>
        System = 3
    }

    /// <summary>Body posture. Set by M3 through <see cref="IResident.SetPosture"/>; read by M1 for comfort maths.</summary>
    public enum Posture
    {
        /// <summary>Standing or walking.</summary>
        Standing = 0,
        /// <summary>Sitting on a seat.</summary>
        Sitting = 1,
        /// <summary>Lying on a bed or sofa.</summary>
        Lying = 2
    }

    /// <summary>Logical animations. M3 maps each to a clip of the character pack (with a fallback); requested by M1 data and M4 choreography.</summary>
    public enum ResidentAnim
    {
        /// <summary>Standing idle.</summary>
        Idle = 0,
        /// <summary>Walking.</summary>
        Walk = 1,
        /// <summary>Seated idle.</summary>
        Sit = 2,
        /// <summary>Lying or sleeping.</summary>
        Lie = 3,
        /// <summary>Talking gesture.</summary>
        Talk = 4,
        /// <summary>Generic standing interaction (fridge, cooker, washbasin, watering).</summary>
        Use = 5,
        /// <summary>Eating or drinking.</summary>
        Eat = 6,
        /// <summary>Waving (greeting, goodbye).</summary>
        Wave = 7
    }

    /// <summary>Where a resident or object is relative to the sun (spec 5.1). Sampled by M2/M3; consumed by M1 heat maths.</summary>
    public enum SunExposure
    {
        /// <summary>Inside the home: always shaded, heat +1.0 per game minute.</summary>
        Indoors = 0,
        /// <summary>Outdoors and not lit by the sun (shade, or night).</summary>
        Shade = 1,
        /// <summary>Outdoors in direct sun.</summary>
        Sun = 2
    }

    /// <summary>Clock speeds (spec 5.1). The numeric value is the time-scale multiplier. Set through <see cref="IClock.SetSpeed"/>.</summary>
    public enum GameSpeed
    {
        /// <summary>Stopped.</summary>
        Paused = 0,
        /// <summary>1 game minute per real second.</summary>
        Normal = 1,
        /// <summary>2×.</summary>
        Fast = 2,
        /// <summary>4×.</summary>
        Ultra = 4
    }

    /// <summary>
    /// What a usable object is. M1 maps each kind to its default interactions (<see cref="IInteractionLibrary.DefaultsFor"/>),
    /// so M2 (street) and M7 (catalogue) only have to pick a kind and provide slots.
    /// </summary>
    public enum SmartObjectKind
    {
        /// <summary>Not usable (pure décor).</summary>
        None = 0,
        /// <summary>Street bench: sit.</summary>
        Bench = 1,
        /// <summary>Tram-stop pergola: wait in the shade.</summary>
        TramShelter = 2,
        /// <summary>Café table: coffee and pastry, cold drink, ice cream.</summary>
        CafeTable = 3,
        /// <summary>Bed: sleep, nap.</summary>
        Bed = 10,
        /// <summary>Sofa: relax, nap, watch TV when a TV faces it.</summary>
        Sofa = 11,
        /// <summary>Armchair: relax, watch TV when a TV faces it.</summary>
        Armchair = 12,
        /// <summary>Television: makes "watch TV" available on seats facing it.</summary>
        Tv = 13,
        /// <summary>Fridge: snack, cold drink.</summary>
        Fridge = 14,
        /// <summary>Cooker: cook a meal.</summary>
        Cooker = 15,
        /// <summary>Kitchen counter (no interaction of its own).</summary>
        Counter = 16,
        /// <summary>Dining table (no interaction of its own; chairs carry "eat").</summary>
        DiningTable = 17,
        /// <summary>Dining chair: eat a meal, sit.</summary>
        DiningChair = 18,
        /// <summary>Toilet.</summary>
        Toilet = 19,
        /// <summary>Shower.</summary>
        Shower = 20,
        /// <summary>Bath tub.</summary>
        Bath = 21,
        /// <summary>Washbasin: wash hands.</summary>
        Washbasin = 22,
        /// <summary>Bookshelf: read.</summary>
        Bookshelf = 23,
        /// <summary>Desk with computer: browse, work from home.</summary>
        Desk = 24,
        /// <summary>Plant: water it.</summary>
        Plant = 25,
        /// <summary>Wardrobe: change clothes.</summary>
        Wardrobe = 26,
        /// <summary>EDU-3 grass strip of a plot: mow all, mosaic, leave it.</summary>
        GrassStrip = 40,
        /// <summary>EDU-3 paved yard of a plot: unseal to gravel or grass-grid.</summary>
        YardSurface = 41,
        /// <summary>EDU-3 roof gutter of a plot: rain barrel, water the garden from it.</summary>
        Gutter = 42,
        /// <summary>EDU-3 boar attractant on a plot (fallen fruit, green waste, pet bowl).</summary>
        Attractant = 43
    }

    /// <summary>Kinds of point of interest exported from world.json. Filled by M2; used by M3 (spawning, routines) and M5 (camera).</summary>
    public enum PoiKind
    {
        /// <summary>Street bench (also a smart object).</summary>
        Bench = 0,
        /// <summary>Litter bin.</summary>
        LitterBin = 1,
        /// <summary>Street lamp.</summary>
        Lamp = 2,
        /// <summary>Tram-stop pergola (also a smart object).</summary>
        Shelter = 3,
        /// <summary>Café table (also a smart object).</summary>
        CafeTable = 4,
        /// <summary>Tram stop (platform point on a pavement).</summary>
        TramStop = 5,
        /// <summary>Pedestrian crossing (pavement point where it starts).</summary>
        Crossing = 6,
        /// <summary>Traffic or tram sign.</summary>
        Sign = 7,
        /// <summary>Street door of a building (position is on the pavement in front of it).</summary>
        BuildingDoor = 8
    }

    /// <summary>Side of Böszörményi út, looking north along increasing station.</summary>
    public enum StreetSide
    {
        /// <summary>West pavement.</summary>
        West = 0,
        /// <summary>East pavement (the selected house is here).</summary>
        East = 1
    }

    /// <summary>Rooms of the flat (spec 5.5). Created by M6.</summary>
    public enum RoomKind
    {
        /// <summary>Entrance hall.</summary>
        Hall = 0,
        /// <summary>Living room.</summary>
        Living = 1,
        /// <summary>Kitchen with dining area.</summary>
        KitchenDining = 2,
        /// <summary>Bedroom.</summary>
        Bedroom = 3,
        /// <summary>Bathroom.</summary>
        Bathroom = 4
    }

    /// <summary>Wall display in home view (spec 5.5). Applied by M6; chosen in M8's HUD or with <see cref="Hotkey.CycleWallMode"/>.</summary>
    public enum WallViewMode
    {
        /// <summary>All walls at full height.</summary>
        Up = 0,
        /// <summary>Walls between the camera and the rooms are lowered.</summary>
        CutAway = 1,
        /// <summary>All walls lowered to a stub.</summary>
        Down = 2
    }

    /// <summary>Catalogue tabs in build mode (spec 5.5). Assigned by M7; shown by M8.</summary>
    public enum CatalogCategory
    {
        /// <summary>Sofas, armchairs, chairs.</summary>
        Seating = 0,
        /// <summary>Beds.</summary>
        Beds = 1,
        /// <summary>Tables and desks.</summary>
        Tables = 2,
        /// <summary>Kitchen appliances and counters.</summary>
        Kitchen = 3,
        /// <summary>Bathroom fixtures.</summary>
        Bathroom = 4,
        /// <summary>Shelves and wardrobes.</summary>
        Storage = 5,
        /// <summary>TV, computer.</summary>
        Electronics = 6,
        /// <summary>Lamps.</summary>
        Lighting = 7,
        /// <summary>Plants.</summary>
        Plants = 8,
        /// <summary>Pictures and ornaments.</summary>
        Decor = 9,
        /// <summary>Rugs.</summary>
        Rugs = 10
    }

    /// <summary>How a catalogue item is placed (spec 5.5). Set by M7 per item; enforced by M7's validator.</summary>
    public enum PlacementKind
    {
        /// <summary>Stands on the floor, blocks other floor items.</summary>
        Floor = 0,
        /// <summary>Hangs on a wall; snaps to the nearest wall face.</summary>
        Wall = 1,
        /// <summary>Lies on the floor under furniture; only blocks other rugs.</summary>
        Rug = 2,
        /// <summary>Sits on top of a table or counter (optional feature).</summary>
        Surface = 3
    }

    /// <summary>Why a placement is not allowed. Returned by <see cref="IBuildService.Validate"/> (M7); shown by M8.</summary>
    public enum PlacementIssue
    {
        /// <summary>Placement is valid.</summary>
        None = 0,
        /// <summary>The item id is not in the catalogue.</summary>
        UnknownItem = 1,
        /// <summary>The footprint is not fully inside one room.</summary>
        OutsideRoom = 2,
        /// <summary>The footprint overlaps another item of a blocking kind.</summary>
        Overlap = 3,
        /// <summary>The footprint covers the clearance in front of a door.</summary>
        BlocksDoor = 4,
        /// <summary>A wall item is not on a wall.</summary>
        NeedsWall = 5,
        /// <summary>A surface item is not on a surface.</summary>
        NeedsSurface = 6,
        /// <summary>The household cannot afford it.</summary>
        NotEnoughMoney = 7,
        /// <summary>The footprint would cut a room's doors or an item's use position off from the rest of the flat.</summary>
        BlocksPath = 8
    }

    /// <summary>Whether a finish covers walls or the floor of a room.</summary>
    public enum FinishKind
    {
        /// <summary>Paint or wallpaper.</summary>
        Wall = 0,
        /// <summary>Flooring.</summary>
        Floor = 1
    }

    /// <summary>Active tool in build mode. Owned by M7; switched from M8's build panel.</summary>
    public enum BuildTool
    {
        /// <summary>Pick up and move placed items.</summary>
        Select = 0,
        /// <summary>Place the active catalogue item.</summary>
        Place = 1,
        /// <summary>Sell the clicked item for 80 %.</summary>
        Sell = 2,
        /// <summary>Copy the clicked item into the Place tool.</summary>
        Eyedropper = 3,
        /// <summary>Paint the walls of the clicked room with the active finish.</summary>
        PaintWall = 4,
        /// <summary>Lay the active floor in the clicked room.</summary>
        PaintFloor = 5
    }

    /// <summary>What the pointer hit. Resolved by M5 from <see cref="IClickTarget"/> and layers.</summary>
    public enum ClickTargetKind
    {
        /// <summary>Nothing usable.</summary>
        None = 0,
        /// <summary>A walkable or ground point.</summary>
        Ground = 1,
        /// <summary>A resident; target id is the resident id.</summary>
        Resident = 2,
        /// <summary>A smart object; target id is the smart-object id.</summary>
        SmartObject = 3,
        /// <summary>The shell of the selected house.</summary>
        HomeShell = 4
    }

    /// <summary>Mouse buttons reported in <see cref="PointerClicked"/>.</summary>
    public enum PointerButton
    {
        /// <summary>Left button.</summary>
        Primary = 0,
        /// <summary>Right button.</summary>
        Secondary = 1,
        /// <summary>Middle button.</summary>
        Middle = 2
    }

    /// <summary>
    /// Keyboard commands. M5 detects the keys and publishes <see cref="HotkeyPressed"/>; the handler of each is fixed in
    /// docs/ARCHITECTURE.md ("Hotkey routing"). Bindings: see each member.
    /// </summary>
    public enum Hotkey
    {
        /// <summary>Space. Handled by M9 (GameFlow).</summary>
        TogglePause = 0,
        /// <summary>1. Handled by M9.</summary>
        SpeedNormal = 1,
        /// <summary>2. Handled by M9.</summary>
        SpeedFast = 2,
        /// <summary>3. Handled by M9.</summary>
        SpeedUltra = 3,
        /// <summary>B. Handled by M7.</summary>
        ToggleBuildMode = 4,
        /// <summary>F1 or Home. Handled by M6.</summary>
        ToggleHomeView = 5,
        /// <summary>V. Handled by M6.</summary>
        CycleWallMode = 6,
        /// <summary>H. Handled by M2.</summary>
        ToggleHeatOverlay = 7,
        /// <summary>F. Handled by M5 itself.</summary>
        FollowSelected = 8,
        /// <summary>Tab. Handled by M5 itself.</summary>
        CycleHousehold = 9,
        /// <summary>R. Handled by M7 while build mode is active.</summary>
        Rotate = 10,
        /// <summary>Ctrl+Z (Cmd+Z). Handled by M7 while build mode is active.</summary>
        Undo = 11,
        /// <summary>Ctrl+Shift+Z (Cmd+Shift+Z). Handled by M7 while build mode is active.</summary>
        Redo = 12,
        /// <summary>Delete or Backspace. Handled by M7 while build mode is active.</summary>
        SellOrDelete = 13,
        /// <summary>Escape. Build mode active: M7 (cancel tool, else leave build mode). Otherwise M8 (close menu, else open pause menu).</summary>
        Cancel = 14,
        /// <summary>F2. Handled by M8.</summary>
        ToggleHelp = 15,
        /// <summary>F5. Handled by M9 (saves to <see cref="GameConstants.ManualSaveSlot"/>).</summary>
        QuickSave = 16,
        /// <summary>J. Opens or closes the seen-species journal "Látott fajok" (EDU-1 §5). Handled by M8.</summary>
        ToggleJournal = 17
    }

    /// <summary>Style of a notification. Published by anyone in <see cref="NotificationPosted"/>; drawn by M8.</summary>
    public enum NotificationKind
    {
        /// <summary>Neutral information.</summary>
        Info = 0,
        /// <summary>Good news.</summary>
        Good = 1,
        /// <summary>Something needs attention.</summary>
        Warning = 2,
        /// <summary>Money earned or spent.</summary>
        Money = 3,
        /// <summary>Relationship or conversation news.</summary>
        Social = 4
    }

    /// <summary>Short non-speech sounds. Played by M8 through <see cref="IAudioService.Play"/>; requested by M7, M5, M8.</summary>
    public enum UiSound
    {
        /// <summary>Button click.</summary>
        Click = 0,
        /// <summary>Panel opens.</summary>
        Open = 1,
        /// <summary>Panel closes.</summary>
        Close = 2,
        /// <summary>Item placed.</summary>
        Place = 3,
        /// <summary>Item rotated.</summary>
        Rotate = 4,
        /// <summary>Item sold.</summary>
        Sell = 5,
        /// <summary>Invalid action.</summary>
        Error = 6,
        /// <summary>Notification arrives.</summary>
        Notify = 7,
        /// <summary>Money received.</summary>
        Coin = 8,
        /// <summary>Resident selected or order accepted.</summary>
        Select = 9
    }

    /// <summary>Top-level state of the session. Owned by M9 (<see cref="IGameFlow"/>); read by M8 and M5.</summary>
    public enum GamePhase
    {
        /// <summary>Start screen (Continue / New game) is up; the clock is held.</summary>
        StartMenu = 0,
        /// <summary>A game is running.</summary>
        Playing = 1
    }
}
