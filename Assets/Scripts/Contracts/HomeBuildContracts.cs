using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    // Home (M6) and build mode (M7), spec 5.5.
    //
    // HOME-LOCAL SPACE. The flat is a rectangle inscribed in the footprint of the selected house, which is not aligned
    // with the world axes. M6 defines one frame: origin at the minimum corner of the flat rectangle on the floor surface,
    // +X and +Z along the rectangle's edges, +Y up, yaw only. All layout data (rooms, walls, doors, placed items, the
    // 0.25 m grid) is expressed in this frame as (x, z) in metres; convert with IHomeService.LocalToWorld / WorldToLocal.
    //
    // ITEM CONVENTION. A catalogue prefab has its pivot at the centre of its footprint on the floor, +Z is its front
    // (the side a resident uses or that faces into the room), scale 1 = metres. Rot counts 90° clockwise steps seen from
    // above (0…3); for odd steps the footprint's width and depth swap.

    /// <summary>A room of the flat. Created by M6; read by M7 (validation, paint), M3 (room of a resident), M8 (names).</summary>
    [Serializable]
    public sealed class RoomInfo
    {
        /// <summary>Room id = index in <see cref="IHomeService.Rooms"/>.</summary>
        public int Id;
        /// <summary>Function of the room.</summary>
        public RoomKind Kind;
        /// <summary>English name, e.g. "Living room".</summary>
        public string Name;
        /// <summary>Inner floor rectangle in home-local metres (x = local X, y = local Z).</summary>
        public Rect LocalRect;
        /// <summary>Centre of the floor in the world.</summary>
        public Vector3 WorldCentre;
        /// <summary>Floor area in m².</summary>
        public float AreaM2;
    }

    /// <summary>A straight wall segment. Created by M6; read by M7 (wall snapping, overlap).</summary>
    [Serializable]
    public sealed class WallInfo
    {
        /// <summary>Wall id = index in <see cref="IHomeService.Walls"/>.</summary>
        public int Id;
        /// <summary>Start of the centre line, home-local (x, z).</summary>
        public Vector2 LocalA;
        /// <summary>End of the centre line, home-local (x, z).</summary>
        public Vector2 LocalB;
        /// <summary>Thickness in metres.</summary>
        public float Thickness;
        /// <summary>Full height in metres.</summary>
        public float Height;
        /// <summary>Room on one side, −1 = outside.</summary>
        public int RoomA = -1;
        /// <summary>Room on the other side, −1 = outside.</summary>
        public int RoomB = -1;
    }

    /// <summary>A door opening in a wall. Created by M6; read by M7 (items must not block it) and M3.</summary>
    [Serializable]
    public sealed class DoorInfo
    {
        /// <summary>Door id = index in <see cref="IHomeService.Doors"/>.</summary>
        public int Id;
        /// <summary>Wall the opening is in.</summary>
        public int WallId;
        /// <summary>Centre of the opening on the wall's centre line, home-local (x, z).</summary>
        public Vector2 LocalCentre;
        /// <summary>Clear width in metres (at least 0.9).</summary>
        public float Width;
        /// <summary>True for the flat's entrance door to the street.</summary>
        public bool IsEntrance;
        /// <summary>
        /// Rectangle that must stay free of floor items, home-local (x, z): the opening widened by 0.1 m and extended
        /// 0.75 m into each adjoining room.
        /// </summary>
        public Rect LocalClearance;
    }

    /// <summary>Where a resident stands or sits to use an item, relative to the item's pivot. Part of <see cref="CatalogItem"/> (M7); turned into <see cref="SmartSlot"/> by M6.</summary>
    [Serializable]
    public struct SlotDef
    {
        /// <summary>Item-local NavMesh approach point (y = 0), outside the footprint.</summary>
        public Vector3 Approach;
        /// <summary>Item-local feet position while using.</summary>
        public Vector3 Use;
        /// <summary>Item-local heading in degrees while using (0 = facing the item's +Z).</summary>
        public float UseYaw;
        /// <summary>Posture while using.</summary>
        public Posture Posture;
    }

    /// <summary>
    /// A purchasable object (spec 5.5). Created by M7's BuildModeBuilder from the CC0 furniture pack and stored in M7's
    /// catalogue asset; read by M6 (instantiate, smart object), M7 (tools) and M8 (catalogue panel).
    /// </summary>
    [Serializable]
    public sealed class CatalogItem
    {
        /// <summary>Unique id (lower-case, underscores). The ids of <see cref="CatalogIds"/> must exist.</summary>
        public string Id;
        /// <summary>English name.</summary>
        public string DisplayName;
        /// <summary>Catalogue tab.</summary>
        public CatalogCategory Category;
        /// <summary>Price in Ft.</summary>
        public int Price;
        /// <summary>Décor value (0…10).</summary>
        public int Decor;
        /// <summary>Footprint at Rot 0 in metres, multiples of <see cref="GameConstants.GridCell"/> (x = width, y = depth along +Z).</summary>
        public Vector2 Footprint;
        /// <summary>Height in metres.</summary>
        public float Height;
        /// <summary>How it is placed.</summary>
        public PlacementKind Placement;
        /// <summary>Kind of smart object it becomes (<see cref="SmartObjectKind.None"/> = décor only).</summary>
        public SmartObjectKind Kind;
        /// <summary>Use positions (empty for décor).</summary>
        public SlotDef[] Slots;
        /// <summary>True when the item lights the room at night.</summary>
        public bool IsLight;
        /// <summary>Prefab following the item convention above (renderers and colliders, no scripts required).</summary>
        public GameObject Prefab;
        /// <summary>Thumbnail for the catalogue.</summary>
        public Sprite Thumbnail;
    }

    /// <summary>A wall paint/wallpaper or a floor (spec 5.5: at least 12 wall and 8 floor finishes). Created by M7; applied by M6; listed by M8.</summary>
    [Serializable]
    public sealed class FinishDef
    {
        /// <summary>Unique id.</summary>
        public string Id;
        /// <summary>English name.</summary>
        public string DisplayName;
        /// <summary>Wall or floor.</summary>
        public FinishKind Kind;
        /// <summary>Price in Ft per m² of wall (walls) or floor (floors); M7 charges price × area of the room, rounded to 100 Ft.</summary>
        public int Price;
        /// <summary>Décor value (0…3).</summary>
        public int Decor;
        /// <summary>URP Lit material to put on the room's walls or floor (world-space tiling 1 m).</summary>
        public Material Material;
        /// <summary>Swatch for the build panel.</summary>
        public Sprite Thumbnail;
    }

    /// <summary>A placed object in a save file and in every placement call. Home-local coordinates. Written by M7; applied by M6.</summary>
    [Serializable]
    public struct PlacedItemSave
    {
        /// <summary>Instance id (stable across save/load); 0 = let M6 assign the next free one.</summary>
        public int InstanceId;
        /// <summary>Catalogue item id.</summary>
        public string ItemId;
        /// <summary>Home-local X of the pivot.</summary>
        public float X;
        /// <summary>Height of the pivot above the floor (0 for floor items and rugs; mounting height for wall items).</summary>
        public float Y;
        /// <summary>Home-local Z of the pivot.</summary>
        public float Z;
        /// <summary>Rotation in 90° clockwise steps, 0…3.</summary>
        public int Rot;
        /// <summary>Price paid in Ft (0 for starter furnishing; −1 = unknown/old save, treated as the catalogue price). Selling refunds SellRefund of it.</summary>
        public int Paid;
    }

    /// <summary>Finishes of one room in a save file.</summary>
    [Serializable]
    public struct RoomFinishSave
    {
        /// <summary>Room id.</summary>
        public int RoomId;
        /// <summary>Wall finish id.</summary>
        public string WallFinishId;
        /// <summary>Floor finish id.</summary>
        public string FloorFinishId;
    }

    /// <summary>The whole home layout (spec 5.5, 5.7). Captured and restored by M7 (<see cref="IBuildService"/>); stored by M9 in <see cref="SaveGame.Home"/>.</summary>
    [Serializable]
    public sealed class HomeLayoutSave
    {
        /// <summary>Every placed object.</summary>
        public PlacedItemSave[] Items = new PlacedItemSave[0];
        /// <summary>Finishes per room.</summary>
        public RoomFinishSave[] Rooms = new RoomFinishSave[0];
    }

    /// <summary>A placed object at runtime. Created by M6; read by M7 (tools, capture) and M8.</summary>
    public sealed class PlacedObjectInfo
    {
        /// <summary>Position, rotation and ids as saved.</summary>
        public PlacedItemSave Data;
        /// <summary>Catalogue entry.</summary>
        public CatalogItem Item;
        /// <summary>Room the pivot is in.</summary>
        public int RoomId;
        /// <summary>Instance in the scene.</summary>
        public GameObject GameObject;
        /// <summary>Id of its smart object, 0 for décor.</summary>
        public int SmartObjectId;
    }

    /// <summary>Component interface on the root of a placed object's GameObject. Implemented by M6. M7 finds it with <c>collider.GetComponentInParent&lt;IPlacedObject&gt;()</c>.</summary>
    public interface IPlacedObject
    {
        /// <summary>Instance id (<see cref="PlacedItemSave.InstanceId"/>).</summary>
        int InstanceId { get; }
    }

    /// <summary>A placement to test or perform. Built by M7's tools and by M6's starter furnishing.</summary>
    public struct PlacementQuery
    {
        /// <summary>Catalogue item id.</summary>
        public string ItemId;
        /// <summary>Wanted home-local X (any value; the validator snaps it).</summary>
        public float X;
        /// <summary>Wanted home-local Z.</summary>
        public float Z;
        /// <summary>Rotation steps 0…3 (wall items: ignored, the wall decides).</summary>
        public int Rot;
        /// <summary>Instance to leave out of the overlap test (the item being moved), 0 = none.</summary>
        public int IgnoreInstanceId;
    }

    /// <summary>Outcome of <see cref="IBuildService.Validate"/>. Produced by M7.</summary>
    public struct PlacementResult
    {
        /// <summary>True when the item may be placed at <see cref="Snapped"/>.</summary>
        public bool IsValid;
        /// <summary>Why not (None when valid).</summary>
        public PlacementIssue Issue;
        /// <summary>Snapped placement to pass to <see cref="IHomeService.AddObject"/> (grid for floor items, wall face and mounting height for wall items).</summary>
        public PlacedItemSave Snapped;
        /// <summary>Room the item would be in, −1 if none.</summary>
        public int RoomId;
    }

    /// <summary>
    /// The flat in the selected house (spec 5.5). Implemented by M6 (HL.Game.Home.HomeRoot registers it in Awake; all
    /// geometry members are valid after Awake). Called by M3 (inside test, door points), M5 (focus), M7 (geometry and
    /// object primitives), M8 (wall-mode buttons), M9 (new game).
    /// </summary>
    public interface IHomeService
    {
        // frame and geometry
        /// <summary>Home-local point (x, y above floor, z) → world.</summary>
        Vector3 LocalToWorld(Vector3 local);
        /// <summary>World point → home-local (x, y above floor, z).</summary>
        Vector3 WorldToLocal(Vector3 world);
        /// <summary>Yaw of the home frame in degrees: world heading of local +Z.</summary>
        float YawDegrees { get; }
        /// <summary>Size of the flat rectangle in metres (x = local X extent, y = local Z extent).</summary>
        Vector2 LocalSize { get; }
        /// <summary>World y of the floor surface.</summary>
        float FloorY { get; }
        /// <summary>Rooms; index = room id.</summary>
        IReadOnlyList<RoomInfo> Rooms { get; }
        /// <summary>Wall segments; index = wall id.</summary>
        IReadOnlyList<WallInfo> Walls { get; }
        /// <summary>Door openings; index = door id.</summary>
        IReadOnlyList<DoorInfo> Doors { get; }
        /// <summary>Pavement point in front of the entrance (on the NavMesh).</summary>
        Vector3 EntryOutside { get; }
        /// <summary>Point just inside the entrance, in the hall (on the NavMesh).</summary>
        Vector3 EntryInside { get; }
        /// <summary>Free floor point where a guest walks to (living room).</summary>
        Vector3 VisitPoint { get; }
        /// <summary>Centre of the flat at floor level; camera focus for home view.</summary>
        Vector3 FocusPoint { get; }
        /// <summary>Free floor point for household member number <paramref name="index"/> at a new game.</summary>
        Vector3 GetSpawnPoint(int index);
        /// <summary>True when the world point is within the flat rectangle and no more than 3 m above or 1 m below the floor.</summary>
        bool IsInside(Vector3 world);
        /// <summary>Room id at a world point, −1 when not in a room.</summary>
        int RoomAt(Vector3 world);

        // view
        /// <summary>True while home view is on (shell hidden, flat shown).</summary>
        bool IsHomeView { get; }
        /// <summary>Switches home view; hides/shows the shell through <see cref="IWorldView"/>; publishes <see cref="HomeViewChanged"/>.</summary>
        void SetHomeView(bool on);
        /// <summary>Current wall display.</summary>
        WallViewMode WallMode { get; }
        /// <summary>Sets the wall display; publishes <see cref="WallModeChanged"/>.</summary>
        void SetWallMode(WallViewMode mode);

        // placed objects (primitives: no money, no validation, no undo; those are M7's job)
        /// <summary>Every placed object.</summary>
        IReadOnlyList<PlacedObjectInfo> PlacedObjects { get; }
        /// <summary>The placed object with that instance id, or null.</summary>
        PlacedObjectInfo GetPlaced(int instanceId);
        /// <summary>
        /// Instantiates the catalogue prefab at the given placement, registers its smart object, makes it a NavMesh obstacle,
        /// refreshes décor and "watch TV" availability, publishes <see cref="HomeLayoutChanged"/>. Returns the instance id
        /// (the given one when non-zero), or 0 when the item id is unknown.
        /// </summary>
        int AddObject(PlacedItemSave item);
        /// <summary>Removes a placed object (unregisters its smart object); publishes <see cref="HomeLayoutChanged"/>. False for an unknown id.</summary>
        bool RemoveObject(int instanceId);
        /// <summary>Moves a placed object, keeping its instance id and smart-object id; publishes <see cref="HomeLayoutChanged"/>. False for an unknown id.</summary>
        bool MoveObject(int instanceId, PlacedItemSave newPlacement);
        /// <summary>Removes every placed object.</summary>
        void ClearObjects();

        // finishes
        /// <summary>Wall finish id of a room.</summary>
        string GetWallFinish(int roomId);
        /// <summary>Floor finish id of a room.</summary>
        string GetFloorFinish(int roomId);
        /// <summary>Applies a wall finish from <see cref="ICatalogue"/> to a room; publishes <see cref="HomeLayoutChanged"/>.</summary>
        void SetWallFinish(int roomId, string finishId);
        /// <summary>Applies a floor finish from <see cref="ICatalogue"/> to a room; publishes <see cref="HomeLayoutChanged"/>.</summary>
        void SetFloorFinish(int roomId, string finishId);

        /// <summary>
        /// Clears the flat and furnishes it so that every need can be met on day one: default finishes, then the items of
        /// <see cref="CatalogIds.Required"/> placed with <see cref="IBuildService.TryPlace"/> (free of charge), searching
        /// along the walls of the fitting room for a valid spot. Called by M9's GameFlow.NewGame.
        /// </summary>
        void FurnishStarter();
    }

    /// <summary>The catalogue of items and finishes. Implemented by M7 (registered by BuildModeRoot in Awake). Read by M6, M7, M8.</summary>
    public interface ICatalogue
    {
        /// <summary>Every item.</summary>
        IReadOnlyList<CatalogItem> Items { get; }
        /// <summary>The item with that id, or null.</summary>
        CatalogItem Find(string itemId);
        /// <summary>Adds the items of a category to <paramref name="into"/> (does not clear it).</summary>
        void GetByCategory(CatalogCategory category, List<CatalogItem> into);
        /// <summary>Wall paints and wallpapers (at least 12).</summary>
        IReadOnlyList<FinishDef> WallFinishes { get; }
        /// <summary>Floors (at least 8).</summary>
        IReadOnlyList<FinishDef> FloorFinishes { get; }
        /// <summary>The finish with that id, or null.</summary>
        FinishDef FindFinish(string finishId);
        /// <summary>Wall finish every room starts with.</summary>
        string DefaultWallFinishId { get; }
        /// <summary>Floor finish every room starts with.</summary>
        string DefaultFloorFinishId { get; }
    }

    /// <summary>
    /// Build mode (spec 5.5): tools, validation, money, undo/redo, layout capture/restore. Implemented by M7 (registered by
    /// BuildModeRoot in Awake). Called by M8 (build panel and mode button), M6 (starter furnishing) and M9 (save/load).
    /// </summary>
    public interface IBuildService
    {
        /// <summary>True while build mode is on.</summary>
        bool IsActive { get; }
        /// <summary>
        /// Enters or leaves build mode. Entering: turns home view on, focuses the camera on the flat, holds the clock
        /// ("build"). Leaving: drops the tool and releases the hold. Publishes <see cref="BuildModeChanged"/>.
        /// </summary>
        void SetActive(bool active);
        /// <summary>Current tool.</summary>
        BuildTool Tool { get; }
        /// <summary>Switches the tool; publishes <see cref="BuildToolChanged"/>.</summary>
        void SetTool(BuildTool tool);
        /// <summary>Item id of the Place tool, or null.</summary>
        string ActiveItemId { get; }
        /// <summary>Finish id of the paint tools, or null.</summary>
        string ActiveFinishId { get; }
        /// <summary>Selects an item and the Place tool (ghost follows the pointer); publishes <see cref="BuildToolChanged"/>.</summary>
        void BeginPlacement(string itemId);
        /// <summary>Selects a finish and the matching paint tool; publishes <see cref="BuildToolChanged"/>.</summary>
        void BeginPaint(string finishId);

        /// <summary>Tests a placement against all rules (inside one room, grid, overlap, doors, wall snapping) without doing it. Money is not checked.</summary>
        PlacementResult Validate(PlacementQuery query);
        /// <summary>
        /// Validates, charges the price unless <paramref name="free"/>, places through <see cref="IHomeService.AddObject"/>
        /// and records an undo step unless free. Returns the instance id, or 0 with <paramref name="issue"/> set.
        /// </summary>
        int TryPlace(PlacementQuery query, bool free, out PlacementIssue issue);
        /// <summary>Removes the object and refunds <see cref="GameConstants.SellRefund"/> of its price; records an undo step.</summary>
        bool Sell(int instanceId);

        /// <summary>True when there is a step to undo.</summary>
        bool CanUndo { get; }
        /// <summary>True when there is a step to redo.</summary>
        bool CanRedo { get; }
        /// <summary>Reverts the last step including its money; publishes <see cref="BuildHistoryChanged"/>.</summary>
        void Undo();
        /// <summary>Re-applies the last undone step; publishes <see cref="BuildHistoryChanged"/>.</summary>
        void Redo();

        /// <summary>Price in Ft of laying <paramref name="finishId"/> in a room (price per m² × wall or floor area, rounded to 100 Ft); 0 for unknown ids.</summary>
        int GetPaintCost(int roomId, string finishId);
        /// <summary>Why the ghost under the pointer cannot be placed (None when valid or when no ghost is shown). Poll for display.</summary>
        PlacementIssue CurrentIssue { get; }
        /// <summary>Room under the pointer while build mode is active, -1 when none. Poll for display (M8 shows its décor and paint cost).</summary>
        int HoverRoomId { get; }

        /// <summary>Snapshot of items and finishes from <see cref="IHomeService"/>. Called by M9's SaveLoadService.</summary>
        HomeLayoutSave CaptureLayout();
        /// <summary>
        /// Clears the flat and rebuilds it from a snapshot (no money involved), then clears the undo history.
        /// Unknown item or finish ids are skipped with an [HL] warning. Called by M9's SaveLoadService.
        /// </summary>
        void RestoreLayout(HomeLayoutSave layout);
    }
}
