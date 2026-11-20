using System;
using HL.Contracts;

namespace HL.Game.Home
{
    /// <summary>How the starter furnisher looks for a spot for an item.</summary>
    public enum StarterAnchor
    {
        /// <summary>Back against a wall, as close to the middle of a long wall as possible.</summary>
        WallCentre = 0,
        /// <summary>Back against a wall, as close to a corner as possible.</summary>
        WallCorner = 1,
        /// <summary>Free-standing near the middle of the room.</summary>
        Centre = 2,
        /// <summary>Facing the item named in <see cref="StarterEntry.RelativeTo"/> (seat → TV).</summary>
        FacingItem = 3,
        /// <summary>Pushed up to one side of the item named in <see cref="StarterEntry.RelativeTo"/>, facing it (chair → table).</summary>
        AroundItem = 4,
        /// <summary>Against a wall next to the item named in <see cref="StarterEntry.RelativeTo"/> (kitchen run).</summary>
        BesideItem = 5,
    }

    /// <summary>One item of the starter furnishing.</summary>
    [Serializable]
    public struct StarterEntry
    {
        /// <summary>Catalogue id (<see cref="CatalogIds"/>).</summary>
        public string ItemId;
        /// <summary>Room it belongs in.</summary>
        public RoomKind Room;
        /// <summary>Search strategy.</summary>
        public StarterAnchor Anchor;
        /// <summary>Item id the anchor refers to (the most recent placement of that id), or null.</summary>
        public string RelativeTo;
        /// <summary>Free margin wanted around the footprint on the first search pass, metres.</summary>
        public float Clearance;

        /// <summary>Creates an entry.</summary>
        public StarterEntry(string itemId, RoomKind room, StarterAnchor anchor, string relativeTo = null, float clearance = 0f)
        {
            ItemId = itemId;
            Room = room;
            Anchor = anchor;
            RelativeTo = relativeTo;
            Clearance = clearance;
        }
    }

    /// <summary>
    /// The starter furnishing of the flat as data (spec 5.5: every need can be met on day one): hunger (fridge, cooker,
    /// counter, table + 2 chairs), energy (double bed), fun (TV, bookshelf, desk), hygiene (shower, washbasin, toilet),
    /// comfort (sofa, armchair, chairs), décor (rug, plant, lamp, picture), wardrobe. Placed in this order by
    /// <see cref="StarterFurnisher"/> through <see cref="IBuildService.TryPlace"/> (free of charge). Every id of
    /// <see cref="CatalogIds.Required"/> appears at least once.
    /// </summary>
    public static class StarterLayout
    {
        /// <summary>Entries in placement order (large and anchoring items first).</summary>
        public static readonly StarterEntry[] Entries =
        {
            new StarterEntry(CatalogIds.Shower, RoomKind.Bathroom, StarterAnchor.WallCorner),
            new StarterEntry(CatalogIds.Toilet, RoomKind.Bathroom, StarterAnchor.WallCorner),
            new StarterEntry(CatalogIds.Washbasin, RoomKind.Bathroom, StarterAnchor.WallCentre),

            new StarterEntry(CatalogIds.BedDouble, RoomKind.Bedroom, StarterAnchor.WallCentre, null, 0.6f),
            new StarterEntry(CatalogIds.Wardrobe, RoomKind.Bedroom, StarterAnchor.WallCorner, null, 0.5f),
            new StarterEntry(CatalogIds.Desk, RoomKind.Bedroom, StarterAnchor.WallCorner, null, 0.5f),

            new StarterEntry(CatalogIds.Fridge, RoomKind.KitchenDining, StarterAnchor.WallCorner, null, 0.6f),
            new StarterEntry(CatalogIds.Counter, RoomKind.KitchenDining, StarterAnchor.BesideItem, CatalogIds.Fridge, 0.6f),
            new StarterEntry(CatalogIds.Cooker, RoomKind.KitchenDining, StarterAnchor.BesideItem, CatalogIds.Counter, 0.6f),
            new StarterEntry(CatalogIds.DiningTable, RoomKind.KitchenDining, StarterAnchor.Centre, null, 0.75f),
            new StarterEntry(CatalogIds.DiningChair, RoomKind.KitchenDining, StarterAnchor.AroundItem, CatalogIds.DiningTable),
            new StarterEntry(CatalogIds.DiningChair, RoomKind.KitchenDining, StarterAnchor.AroundItem, CatalogIds.DiningTable),

            new StarterEntry(CatalogIds.Tv, RoomKind.Living, StarterAnchor.WallCentre, null, 0.5f),
            new StarterEntry(CatalogIds.Sofa, RoomKind.Living, StarterAnchor.FacingItem, CatalogIds.Tv, 0.4f),
            new StarterEntry(CatalogIds.Armchair, RoomKind.Living, StarterAnchor.FacingItem, CatalogIds.Tv, 0.3f),
            new StarterEntry(CatalogIds.Bookshelf, RoomKind.Living, StarterAnchor.WallCorner, null, 0.5f),
            new StarterEntry(CatalogIds.LampFloor, RoomKind.Living, StarterAnchor.WallCorner),
            new StarterEntry(CatalogIds.PlantFloor, RoomKind.Living, StarterAnchor.WallCorner),
            new StarterEntry(CatalogIds.Rug, RoomKind.Living, StarterAnchor.Centre),
            new StarterEntry(CatalogIds.Picture, RoomKind.Living, StarterAnchor.WallCentre),
        };
    }
}
