using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HL.Contracts
{
    /// <summary>
    /// Numbers that more than one module must agree on (spec section 5). Balancing values that only M1 needs live in HL.Core.
    /// Implemented here (ARCH). Read by all modules.
    /// </summary>
    public static class GameConstants
    {
        /// <summary>Number of <see cref="NeedType"/> values; length of every need array.</summary>
        public const int NeedCount = 7;
        /// <summary>Maximum number of items in an action queue, including the current one.</summary>
        public const int QueueMax = 6;
        /// <summary>Distance in metres within which two residents can form a conversation.</summary>
        public const float ConversationRange = 2f;
        /// <summary>Maximum participants of one conversation.</summary>
        public const int ConversationMaxParticipants = 4;
        /// <summary>Length of a speech turn in game minutes (= real seconds at speed 1).</summary>
        public const float SpeechMinutes = 2.5f;
        /// <summary>Length of a reaction in game minutes.</summary>
        public const float ReactionMinutes = 1.5f;
        /// <summary>Shortest real time in seconds a bubble stays readable, whatever the game speed (M4).</summary>
        public const float BubbleMinRealSeconds = 0.9f;
        /// <summary>Below this need value M1 emits thought bubbles.</summary>
        public const float ThoughtThreshold = 30f;
        /// <summary>Below this need value autonomy pre-empts the current autonomous action.</summary>
        public const float CriticalNeed = 15f;
        /// <summary>Build grid cell in metres (home-local space).</summary>
        public const float GridCell = 0.25f;
        /// <summary>Hour at which a new game starts (08:00 on day 1).</summary>
        public const int StartHour = 8;
        /// <summary>Household money at the start of a new game, in Ft: fallback when Resources/HL/balance.json is missing.
        /// USER-002 (owner, 2026-11-26): 1 % of the former 2,500,000 Ft.</summary>
        public const int StartMoney = 25000;
        /// <summary>
        /// USER-008: the character library alternates women and men, so an appearance's gender is its parity:
        /// even = woman, odd = man (HL.EditorTools.ResidentsBuilder keeps the library count even).
        /// </summary>
        public static bool AppearanceIsFemale(int appearance) { return (appearance & 1) == 0; }
        /// <summary>Daily household income in Ft, paid at <see cref="DailyIncomeHour"/>.</summary>
        public const int DailyIncome = 18000;
        /// <summary>Hour of day at which the daily income is paid.</summary>
        public const int DailyIncomeHour = 18;
        /// <summary>Share of the price refunded when an item is sold.</summary>
        public const float SellRefund = 0.8f;
        /// <summary>Autosave interval in game hours (M9).</summary>
        public const int AutosaveHours = 6;
        /// <summary>Interval in scaled seconds at which M3 samples sun exposure per resident.</summary>
        public const float ExposureSampleSeconds = 0.5f;
        /// <summary>Height of the chest above a resident's feet, origin of the sun ray, in metres.</summary>
        public const float ChestHeight = 1.2f;
        /// <summary>Standing height every character prefab is scaled to, in metres.</summary>
        public const float ResidentHeight = 1.75f;
        /// <summary>NavMesh agent radius in metres (doors are at least 0.9 m wide).</summary>
        public const float AgentRadius = 0.25f;
        /// <summary>Distance in metres a "go here" click may be from the NavMesh and still be accepted (M3).</summary>
        public const float NavSnapDistance = 3f;
        /// <summary>Number of directable household residents.</summary>
        public const int HouseholdCount = 2;
        /// <summary>Default number of neighbours (spec: 10–14).</summary>
        public const int NeighbourCount = 12;
        /// <summary>Version written into <see cref="SaveGame.Version"/>.</summary>
        public const int SaveVersion = 1;
        /// <summary>Slot name of the autosave (file autosave.json).</summary>
        public const string AutoSaveSlot = "autosave";
        /// <summary>Slot name of the manual save (file save1.json).</summary>
        public const string ManualSaveSlot = "save1";

        /// <summary>Relationship band for a value −100…100. Called by M1 and M8.</summary>
        public static RelationshipLevel LevelFor(float value)
        {
            if (value < -30f) return RelationshipLevel.Disliked;
            if (value < 10f) return RelationshipLevel.Stranger;
            if (value < 40f) return RelationshipLevel.Acquaintance;
            if (value < 75f) return RelationshipLevel.Friend;
            return RelationshipLevel.CloseFriend;
        }

        /// <summary>Mood band for a mood value −100…100. Called by M1; M3 and M8 read <see cref="IResident.MoodState"/> instead.</summary>
        public static MoodState MoodStateFor(float mood)
        {
            if (mood >= 60f) return MoodState.Delighted;
            if (mood >= 25f) return MoodState.Happy;
            if (mood >= -10f) return MoodState.Fine;
            if (mood >= -40f) return MoodState.Uncomfortable;
            return MoodState.Miserable;
        }

        /// <summary>Formats an amount as Hungarian forints, e.g. "2 500 000 Ft". Called by M7, M8 and M1 (notifications).</summary>
        public static string FormatMoney(int amount)
        {
            string digits = Math.Abs((long)amount).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
            return (amount < 0 ? "-" : "") + digits + " Ft";
        }

        /// <summary>Formats a minute of day (0…1440) as "HH:MM". Called by M8 and M1.</summary>
        public static string FormatClock(float minuteOfDay)
        {
            int total = Mathf.FloorToInt(Mathf.Repeat(minuteOfDay, 1440f));
            return (total / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Physics layers: indices are fixed here and written into the TagManager by M9's ProjectBuilder (from <see cref="Names"/>)
    /// before any module builder runs. Use these constants, never LayerMask.NameToLayer. Read by all scene modules.
    /// </summary>
    public static class Layers
    {
        /// <summary>Unity's built-in default layer.</summary>
        public const int Default = 0;
        /// <summary>Unity's built-in UI layer (screen-space canvases).</summary>
        public const int UI = 5;
        /// <summary>All outdoor ground meshes with colliders (carriageway, pavements, parks). Camera and click ray target. Set by M2.</summary>
        public const int Ground = 6;
        /// <summary>Colliders that define where residents may walk outdoors (pavements, crossings, the home entrance ramp). NavMesh source. Set by M2 and M6.</summary>
        public const int Walkable = 7;
        /// <summary>Building prisms: block the sun and are not walkable. Set by M2.</summary>
        public const int Buildings = 8;
        /// <summary>Extra shade casters: tree crowns (spheres) and tram shelters. Set by M2.</summary>
        public const int Shade = 9;
        /// <summary>Resident click colliders (kinematic capsules). Set by M3.</summary>
        public const int Residents = 10;
        /// <summary>Click colliders of street smart objects and of the home shell. Set by M2.</summary>
        public const int Interactable = 11;
        /// <summary>Colliders of placed home objects. Set by M6.</summary>
        public const int Furniture = 12;
        /// <summary>Floor colliders of the flat: walkable, click target, placement ray target. Set by M6.</summary>
        public const int HomeFloor = 13;
        /// <summary>Wall colliders of the flat: not walkable, wall-snap ray target. Set by M6.</summary>
        public const int HomeWall = 14;
        /// <summary>Placement ghost; collides with nothing. Set by M7.</summary>
        public const int Ghost = 15;
        /// <summary>World-space bubbles and mood rings. Set by M4 and M3.</summary>
        public const int Bubbles = 16;
        /// <summary>Heat overlay geometry. Set by M2.</summary>
        public const int Overlay = 17;

        /// <summary>Layer names by index (empty = unused), for M9's ProjectBuilder to write into the TagManager.</summary>
        public static readonly string[] Names =
        {
            "Default", "TransparentFX", "Ignore Raycast", "", "Water", "UI",
            "Ground", "Walkable", "Buildings", "Shade", "Residents", "Interactable",
            "Furniture", "HomeFloor", "HomeWall", "Ghost", "Bubbles", "Overlay"
        };

        /// <summary>Mask for the sun ray (M2): building prisms, tree crowns, shelters.</summary>
        public const int ShadeMask = (1 << Buildings) | (1 << Shade);
        /// <summary>Mask of every surface a "go here" click can land on (M5).</summary>
        public const int GroundMask = (1 << Ground) | (1 << Walkable) | (1 << HomeFloor);
        /// <summary>Mask of clickable things in live mode (M5): residents, street objects, furniture, ground.</summary>
        public const int ClickMask = (1 << Residents) | (1 << Interactable) | (1 << Furniture) | GroundMask;
        /// <summary>Mask the camera uses to find the ground height under its pivot (M5).</summary>
        public const int CameraGroundMask = (1 << Ground) | (1 << Walkable);
        /// <summary>Mask of colliders the NavMeshSurface collects (M9 bake): walkable sources plus the not-walkable volumes.</summary>
        public const int NavMeshMask = (1 << Walkable) | (1 << HomeFloor) | (1 << Buildings) | (1 << HomeWall);
        /// <summary>Mask for build-mode rays (M7): floor, walls and placed items.</summary>
        public const int BuildMask = (1 << HomeFloor) | (1 << HomeWall) | (1 << Furniture);
    }

    /// <summary>Tags written into the TagManager by M9's ProjectBuilder. Use for quick checks only; identity comes from <see cref="IClickTarget"/>.</summary>
    public static class Tags
    {
        /// <summary>Root of every resident view (M3).</summary>
        public const string Resident = "Resident";
        /// <summary>Root of every placed home object (M6).</summary>
        public const string Furniture = "Furniture";
        /// <summary>The exported shell of the selected house (M2).</summary>
        public const string HomeShell = "HomeShell";

        /// <summary>All custom tags, for M9's ProjectBuilder.</summary>
        public static readonly string[] All = { Resident, Furniture, HomeShell };
    }

    /// <summary>
    /// Asset paths that cross module borders. Each path is written only by the named builder and read by others through
    /// AssetDatabase (editor) or serialized references (runtime). Implemented here (ARCH).
    /// </summary>
    public static class GeneratedPaths
    {
        /// <summary>Root of everything editor builders generate (never edited by hand).</summary>
        public const string Root = "Assets/Generated";

        /// <summary>M2 output folder.</summary>
        public const string WorldDir = "Assets/Generated/World";
        /// <summary>M2: ScriptableObject implementing <see cref="IWorldData"/> (world.json already converted to Unity coordinates). Read by M6's HomeBuilder.</summary>
        public const string WorldData = "Assets/Generated/World/WorldData.asset";
        /// <summary>M2: root prefab with component HL.Game.World.WorldRoot.</summary>
        public const string WorldRootPrefab = "Assets/Generated/World/WorldRoot.prefab";

        /// <summary>M6 output folder.</summary>
        public const string HomeDir = "Assets/Generated/Home";
        /// <summary>M6: root prefab with component HL.Game.Home.HomeRoot.</summary>
        public const string HomeRootPrefab = "Assets/Generated/Home/HomeRoot.prefab";

        /// <summary>M7 output folder.</summary>
        public const string BuildDir = "Assets/Generated/Build";
        /// <summary>M7: root prefab with component HL.Game.BuildMode.BuildModeRoot.</summary>
        public const string BuildModeRootPrefab = "Assets/Generated/Build/BuildModeRoot.prefab";

        /// <summary>M3 output folder.</summary>
        public const string ResidentsDir = "Assets/Generated/Residents";
        /// <summary>M3: root prefab with component HL.Game.Residents.ResidentsRoot.</summary>
        public const string ResidentsRootPrefab = "Assets/Generated/Residents/ResidentsRoot.prefab";

        /// <summary>M4 output folder.</summary>
        public const string SocialDir = "Assets/Generated/Social";
        /// <summary>M4: root prefab with component HL.Game.Social.SocialRoot.</summary>
        public const string SocialRootPrefab = "Assets/Generated/Social/SocialRoot.prefab";

        /// <summary>M8 output folder.</summary>
        public const string UIDir = "Assets/Generated/UI";
        /// <summary>M8: root prefab with component HL.Game.UI.UIRoot.</summary>
        public const string UIRootPrefab = "Assets/Generated/UI/UIRoot.prefab";

        /// <summary>M9: the game scene.</summary>
        public const string MainScene = "Assets/Scenes/Main.unity";
        /// <summary>M9: URP assets and other settings assets.</summary>
        public const string SettingsDir = "Assets/Settings";
        /// <summary>ASSETS: downloaded CC0 packs.</summary>
        public const string ThirdPartyDir = "Assets/ThirdParty";
        /// <summary>World export from Blender (read-only input for M2).</summary>
        public const string WorldSourceDir = "Assets/World";

        /// <summary>
        /// Full name of M5's root MonoBehaviour. M5 has no editor folder, so M9's scene builder adds it to the "CameraRig" object
        /// with HL.EditorTools.ModuleBuildRunner.AddGameComponent(go, CameraInputRootType).
        /// </summary>
        public const string CameraInputRootType = "HL.Game.CameraInput.CameraInputRoot";
    }

    /// <summary>Names of the root objects of Main.unity, in sibling order. Created by M9's scene builder.</summary>
    public static class SceneNames
    {
        /// <summary>M9: GameBootstrap, SimulationRunner, GameFlow, SaveLoadService, SettingsService.</summary>
        public const string Boot = "Boot";
        /// <summary>M2: instance of <see cref="GeneratedPaths.WorldRootPrefab"/>.</summary>
        public const string World = "World";
        /// <summary>M6: instance of <see cref="GeneratedPaths.HomeRootPrefab"/>.</summary>
        public const string Home = "Home";
        /// <summary>M7: instance of <see cref="GeneratedPaths.BuildModeRootPrefab"/>.</summary>
        public const string BuildMode = "BuildMode";
        /// <summary>M3: instance of <see cref="GeneratedPaths.ResidentsRootPrefab"/>.</summary>
        public const string Residents = "Residents";
        /// <summary>M4: instance of <see cref="GeneratedPaths.SocialRootPrefab"/>.</summary>
        public const string Social = "Social";
        /// <summary>M5: empty object with component <see cref="GeneratedPaths.CameraInputRootType"/> (it builds the camera in Awake).</summary>
        public const string CameraRig = "CameraRig";
        /// <summary>M8: instance of <see cref="GeneratedPaths.UIRootPrefab"/>.</summary>
        public const string UI = "UI";
        /// <summary>M9: NavMeshSurface with the baked NavMesh of street and flat.</summary>
        public const string NavMesh = "NavMesh";

        /// <summary>Every root name in sibling order, for M9's scene builder and the PlayMode smoke test.</summary>
        public static readonly string[] All = { Boot, World, Home, BuildMode, Residents, Social, CameraRig, UI, NavMesh };
    }

    /// <summary>
    /// Names of the module builder classes in HL.EditorTools (each has <c>public static void Build()</c>, idempotent), in the
    /// order M9's ProjectBuilder.BuildAll runs them through <c>ModuleBuildRunner.Run</c>. Implemented here (ARCH).
    /// Each class is written by the module named in its comment.
    /// </summary>
    public static class BuilderNames
    {
        /// <summary>M2: import settings, materials, WorldData.asset, WorldRoot.prefab.</summary>
        public const string World = "WorldBuilder";
        /// <summary>M7: catalogue item prefabs, thumbnails, finishes, Catalogue.asset, BuildModeRoot.prefab.</summary>
        public const string BuildMode = "BuildModeBuilder";
        /// <summary>M6: flat geometry from WorldData.asset, HomeRoot.prefab.</summary>
        public const string Home = "HomeBuilder";
        /// <summary>M3: character prefabs, animator controller, ResidentsRoot.prefab.</summary>
        public const string Residents = "ResidentsBuilder";
        /// <summary>M4: icon library, bubble prefabs, SocialRoot.prefab.</summary>
        public const string Social = "SocialBuilder";
        /// <summary>M8: UI sprites, fonts, UIRoot.prefab.</summary>
        public const string UI = "UIBuilder";

        /// <summary>Run order (World first: HomeBuilder reads WorldData.asset; UI last: it may read the icon library).</summary>
        public static readonly string[] Order = { World, BuildMode, Home, Residents, Social, UI };
    }

    /// <summary>
    /// Values for <c>[DefaultExecutionOrder]</c> so that Awake/Start run in a known order across root objects.
    /// Rule: register own services in Awake, resolve others in Start (cache them), start the game only in GameFlow.Start.
    /// Implemented here (ARCH). Used by M9 (Bootstrap, Runner, Flow) and by every module root.
    /// </summary>
    public static class ExecutionOrder
    {
        /// <summary>M9 GameBootstrap: creates EventHub use, HL.Core.Simulation, settings and save services in Awake.</summary>
        public const int Bootstrap = -1000;
        /// <summary>Module roots (WorldRoot, HomeRoot, BuildModeRoot, ResidentsRoot, SocialRoot, CameraInputRoot, UIRoot).</summary>
        public const int ModuleRoot = -500;
        /// <summary>M9 SimulationRunner: ticks the simulation in Update before the scene components read it.</summary>
        public const int SimulationRunner = -100;
        /// <summary>M9 GameFlow: its Start runs after every other Start (all subscriptions exist) and starts or continues the game.</summary>
        public const int GameFlow = 1000;
    }

    /// <summary>Reasons for <see cref="IClock.SetHold"/>. Implemented here (ARCH). Used by M7, M8 and M9.</summary>
    public static class HoldReasons
    {
        /// <summary>Build mode is open (M7).</summary>
        public const string Build = "build";
        /// <summary>Pause/settings menu or a modal dialog is open (M8).</summary>
        public const string Menu = "menu";
        /// <summary>Start screen before New game / Continue (M9).</summary>
        public const string Start = "start";
    }

    /// <summary>Canvas sorting orders so UI layers never fight. Read by M8, M4, M3.</summary>
    public static class CanvasOrders
    {
        /// <summary>Main HUD (screen-space overlay).</summary>
        public const int Hud = 0;
        /// <summary>Build catalogue panel.</summary>
        public const int BuildPanel = 2;
        /// <summary>Notification feed.</summary>
        public const int Notifications = 5;
        /// <summary>Context / radial menu.</summary>
        public const int ContextMenu = 10;
        /// <summary>Pause, settings, start and help overlays.</summary>
        public const int Modal = 20;
        /// <summary>Tooltips.</summary>
        public const int Tooltip = 30;
        /// <summary>World-space mood rings (M3).</summary>
        public const int MoodRing = 90;
        /// <summary>World-space speech, reaction and thought bubbles (M4).</summary>
        public const int Bubbles = 100;
        /// <summary>Reference resolution width of the CanvasScaler (Scale With Screen Size, match 0.5).</summary>
        public const int ReferenceWidth = 1920;
        /// <summary>Reference resolution height of the CanvasScaler.</summary>
        public const int ReferenceHeight = 1080;
    }

    /// <summary>
    /// Ids of the standard interactions. M1 defines each one's numbers in its interaction library and the defaults per
    /// <see cref="SmartObjectKind"/>; M2, M6 and M7 only refer to ids when they need to switch one on or off.
    /// </summary>
    public static class InteractionIds
    {
        /// <summary>Bench: sit (comfort, a little energy).</summary>
        public const string SitBench = "sit_bench";
        /// <summary>Tram shelter: wait in the shade.</summary>
        public const string WaitShelter = "wait_shelter";
        /// <summary>Café table: coffee and pastry, 1 200 Ft (hunger, fun; social if shared).</summary>
        public const string CoffeePastry = "coffee_pastry";
        /// <summary>Café table: ice cream (heat +25, fun).</summary>
        public const string IceCream = "ice_cream";
        /// <summary>Bed: sleep until rested.</summary>
        public const string Sleep = "sleep";
        /// <summary>Bed or sofa: short nap.</summary>
        public const string Nap = "nap";
        /// <summary>Sofa or armchair: relax.</summary>
        public const string Relax = "relax";
        /// <summary>Sofa or armchair facing a TV: watch TV. M6 switches availability on and off.</summary>
        public const string WatchTv = "watch_tv";
        /// <summary>Fridge: snack.</summary>
        public const string Snack = "snack";
        /// <summary>Fridge: cold drink (heat +25).</summary>
        public const string ColdDrink = "cold_drink";
        /// <summary>Cooker: cook a meal.</summary>
        public const string CookMeal = "cook_meal";
        /// <summary>Dining chair: eat a meal.</summary>
        public const string EatMeal = "eat_meal";
        /// <summary>Toilet.</summary>
        public const string UseToilet = "use_toilet";
        /// <summary>Shower.</summary>
        public const string Shower = "shower";
        /// <summary>Bath.</summary>
        public const string Bath = "bath";
        /// <summary>Washbasin: wash hands.</summary>
        public const string WashHands = "wash_hands";
        /// <summary>Bookshelf: read.</summary>
        public const string Read = "read";
        /// <summary>Desk: browse the web.</summary>
        public const string Browse = "browse";
        /// <summary>Desk: work from home (pays 6 000 Ft per session).</summary>
        public const string WorkFromHome = "work_from_home";
        /// <summary>Plant: water it.</summary>
        public const string WaterPlant = "water_plant";
        /// <summary>Wardrobe: change clothes.</summary>
        public const string ChangeClothes = "change_clothes";

        /// <summary>Every standard id. M1's library must define all of them; M4's icon library must have an icon for each.</summary>
        public static readonly string[] All =
        {
            SitBench, WaitShelter, CoffeePastry, IceCream, Sleep, Nap, Relax, WatchTv, Snack, ColdDrink, CookMeal, EatMeal,
            UseToilet, Shower, Bath, WashHands, Read, Browse, WorkFromHome, WaterPlant, ChangeClothes
        };
    }

    /// <summary>
    /// Catalogue item ids that must exist in M7's catalogue because M6's starter furnishing places them by id.
    /// M7 may add any number of further items with other ids.
    /// </summary>
    public static class CatalogIds
    {
        /// <summary>Double bed (kind Bed, two lying slots).</summary>
        public const string BedDouble = "bed_double";
        /// <summary>Sofa (kind Sofa, two sitting slots).</summary>
        public const string Sofa = "sofa";
        /// <summary>Armchair (kind Armchair).</summary>
        public const string Armchair = "armchair";
        /// <summary>Television on a stand (kind Tv).</summary>
        public const string Tv = "tv";
        /// <summary>Fridge (kind Fridge).</summary>
        public const string Fridge = "fridge";
        /// <summary>Cooker (kind Cooker).</summary>
        public const string Cooker = "cooker";
        /// <summary>Kitchen counter (kind Counter).</summary>
        public const string Counter = "counter";
        /// <summary>Dining table (kind DiningTable).</summary>
        public const string DiningTable = "dining_table";
        /// <summary>Dining chair (kind DiningChair).</summary>
        public const string DiningChair = "dining_chair";
        /// <summary>Toilet (kind Toilet).</summary>
        public const string Toilet = "toilet";
        /// <summary>Shower cabin (kind Shower).</summary>
        public const string Shower = "shower";
        /// <summary>Washbasin (kind Washbasin).</summary>
        public const string Washbasin = "washbasin";
        /// <summary>Bookshelf (kind Bookshelf).</summary>
        public const string Bookshelf = "bookshelf";
        /// <summary>Desk with computer and chair (kind Desk).</summary>
        public const string Desk = "desk";
        /// <summary>Floor plant (kind Plant).</summary>
        public const string PlantFloor = "plant_floor";
        /// <summary>Floor lamp (category Lighting, IsLight).</summary>
        public const string LampFloor = "lamp_floor";
        /// <summary>Wardrobe (kind Wardrobe).</summary>
        public const string Wardrobe = "wardrobe";
        /// <summary>Rug (placement Rug).</summary>
        public const string Rug = "rug";
        /// <summary>Picture (placement Wall).</summary>
        public const string Picture = "picture";

        /// <summary>Every required id, for M7's self-check and M6's starter furnishing.</summary>
        public static readonly string[] Required =
        {
            BedDouble, Sofa, Armchair, Tv, Fridge, Cooker, Counter, DiningTable, DiningChair, Toilet, Shower, Washbasin,
            Bookshelf, Desk, PlantFloor, LampFloor, Wardrobe, Rug, Picture
        };
    }

    /// <summary>Reasons passed to <see cref="IResident.FailCurrentAction"/> (M3) or set by M1; shown by M8 and counted by the playtest telemetry (M9).</summary>
    public static class FailReasons
    {
        /// <summary>No NavMesh path to the destination.</summary>
        public const string NoPath = "no_path";
        /// <summary>The resident made no progress for too long.</summary>
        public const string Stuck = "stuck";
        /// <summary>Every slot of the object is taken.</summary>
        public const string Occupied = "occupied";
        /// <summary>The object or resident no longer exists.</summary>
        public const string TargetGone = "target_gone";
        /// <summary>The other resident cannot talk now.</summary>
        public const string TargetBusy = "target_busy";
        /// <summary>The household cannot pay for it.</summary>
        public const string NoMoney = "no_money";
        /// <summary>The interaction is switched off on that object (for example no TV faces the sofa).</summary>
        public const string Unavailable = "unavailable";
        /// <summary>The object was moved or rotated in build mode while in use (review round 1, CROSS #2).</summary>
        public const string Moved = "moved";
    }

    /// <summary>
    /// Keys of every icon used in bubbles and HUD. M4's icon library must return a sprite for each key of <see cref="AddAll"/>
    /// (a fallback sprite plus an [HL] warning for a missing one). M1 writes keys into DTOs; M4 and M8 resolve them with
    /// <see cref="IIconService.GetSprite"/>.
    /// </summary>
    public static class IconKeys
    {
        private static readonly string[] needKeys = Build("need.", typeof(NeedType));
        private static readonly string[] feelingKeys = Build("feeling.", typeof(Feeling));
        private static readonly string[] moodKeys = Build("mood.", typeof(MoodState));
        private static readonly string[] topicKeys = Build("topic.", typeof(TopicId));
        private static readonly string[] reactionKeys = Build("reaction.", typeof(ReactionType));
        private static readonly string[] socialKeys = Build("social.", typeof(SocialKind));
        private static readonly string[] moodletKeys = Build("moodlet.", typeof(MoodletId));

        /// <summary>"Go here" menu entry.</summary>
        public const string GoHere = "action.gohere";
        /// <summary>"Go home" menu entry.</summary>
        public const string GoHome = "action.gohome";
        /// <summary>"Go outside" menu entry.</summary>
        public const string GoOutside = "action.gooutside";
        /// <summary>"Select" menu entry and generic resident icon.</summary>
        public const string Person = "ui.person";
        /// <summary>Money.</summary>
        public const string Money = "ui.money";
        /// <summary>In the sun.</summary>
        public const string Sun = "ui.sun";
        /// <summary>In the shade.</summary>
        public const string ShadeIcon = "ui.shade";
        /// <summary>Night.</summary>
        public const string Night = "ui.night";
        /// <summary>Indoors.</summary>
        public const string Indoors = "ui.indoors";
        /// <summary>Thermometer.</summary>
        public const string Temperature = "ui.temperature";
        /// <summary>Returned for unknown keys.</summary>
        public const string Fallback = "ui.fallback";

        private static readonly string[] miscKeys =
        {
            GoHere, GoHome, GoOutside, Person, Money, Sun, ShadeIcon, Night, Indoors, Temperature, Fallback
        };

        private static string[] Build(string prefix, Type enumType)
        {
            string[] names = Enum.GetNames(enumType);
            var keys = new string[names.Length];
            for (int i = 0; i < names.Length; i++) keys[i] = prefix + names[i].ToLowerInvariant();
            return keys;
        }

        /// <summary>Icon of a need, e.g. "need.hunger".</summary>
        public static string Need(NeedType need) { return needKeys[(int)need]; }
        /// <summary>Icon of a feeling, e.g. "feeling.overheated".</summary>
        public static string ForFeeling(Feeling feeling) { return feelingKeys[(int)feeling]; }
        /// <summary>Mood face, e.g. "mood.happy".</summary>
        public static string Mood(MoodState state) { return moodKeys[(int)state]; }
        /// <summary>Icon of a conversation topic, e.g. "topic.tram".</summary>
        public static string Topic(TopicId topic) { return topicKeys[(int)topic]; }
        /// <summary>Icon of a reaction, e.g. "reaction.laugh".</summary>
        public static string Reaction(ReactionType reaction) { return reactionKeys[(int)reaction]; }
        /// <summary>Icon of a directed social, e.g. "social.telljoke".</summary>
        public static string Social(SocialKind kind) { return socialKeys[(int)kind]; }
        /// <summary>Icon of a moodlet, e.g. "moodlet.nicechat".</summary>
        public static string Moodlet(MoodletId id) { return moodletKeys[(int)id]; }
        /// <summary>Icon of an interaction, e.g. "interaction.sleep". Allocates; M1 stores the result in <see cref="InteractionDef.IconKey"/>.</summary>
        public static string Interaction(string interactionId) { return "interaction." + interactionId; }

        /// <summary>Adds every key the game can ask for. Called by M4's SocialBuilder to build and verify the icon library.</summary>
        public static void AddAll(List<string> into)
        {
            into.AddRange(needKeys);
            into.AddRange(feelingKeys);
            into.AddRange(moodKeys);
            into.AddRange(topicKeys);
            into.AddRange(reactionKeys);
            into.AddRange(socialKeys);
            into.AddRange(moodletKeys);
            for (int i = 0; i < InteractionIds.All.Length; i++) into.Add(Interaction(InteractionIds.All[i]));
            into.AddRange(miscKeys);
        }
    }

    /// <summary>Shared colours so the mood ring (M3) and the HUD (M8) agree. Green → amber → red, never a diamond.</summary>
    public static class MoodPalette
    {
        /// <summary>Colour of a mood band.</summary>
        public static Color For(MoodState state)
        {
            switch (state)
            {
                case MoodState.Delighted: return new Color(0.22f, 0.78f, 0.35f);
                case MoodState.Happy: return new Color(0.55f, 0.82f, 0.30f);
                case MoodState.Fine: return new Color(0.96f, 0.80f, 0.22f);
                case MoodState.Uncomfortable: return new Color(0.96f, 0.55f, 0.18f);
                default: return new Color(0.88f, 0.24f, 0.20f);
            }
        }

        /// <summary>Colour of a need bar for a value 0…100 (red below 25, amber below 50, green above).</summary>
        public static Color ForNeed(float value)
        {
            if (value < 25f) return new Color(0.88f, 0.24f, 0.20f);
            if (value < 50f) return new Color(0.96f, 0.62f, 0.18f);
            return new Color(0.30f, 0.76f, 0.38f);
        }
    }
}
