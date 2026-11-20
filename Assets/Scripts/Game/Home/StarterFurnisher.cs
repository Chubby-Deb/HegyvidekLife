using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Places <see cref="StarterLayout.Entries"/> in the flat. For every entry it generates candidate spots in the fitting
    /// room according to the entry's <see cref="StarterAnchor"/>, ranks them, asks M7's
    /// <see cref="IBuildService.Validate"/> for each in turn and places the first valid one with
    /// <see cref="IBuildService.TryPlace"/> (free). A first pass also keeps <see cref="StarterEntry.Clearance"/> free around
    /// the item; a second pass drops that; as a last resort the other rooms are tried. Called by
    /// <see cref="HomeRoot.FurnishStarter"/> only (new game, so allocation is acceptable here).
    /// </summary>
    internal static class StarterFurnisher
    {
        private struct Candidate
        {
            public float X, Z, Score;
            public int Rot;
        }

        private const float Step = GameConstants.GridCell;
        private const int MaxValidationsPerPass = 900;
        private static readonly RoomKind[] FallbackRooms = { RoomKind.Living, RoomKind.Bedroom, RoomKind.KitchenDining, RoomKind.Hall, RoomKind.Bathroom };
        private static readonly List<Candidate> candidates = new List<Candidate>(4096);

        /// <summary>Places every starter entry; returns how many were placed.</summary>
        public static int Furnish(HomeRoot home, IBuildService build, ICatalogue catalogue)
        {
            var lastPlacedOf = new Dictionary<string, int>();
            int placedCount = 0;
            StarterEntry[] entries = StarterLayout.Entries;
            IReadOnlyList<RoomInfo> rooms = home.Rooms;
            if (rooms.Count == 0) { HLLog.Error("starter furnishing: the flat has no rooms"); return 0; }

            for (int e = 0; e < entries.Length; e++)
            {
                StarterEntry entry = entries[e];
                CatalogItem item = catalogue.Find(entry.ItemId);
                if (item == null) { HLLog.Warn("starter furnishing: catalogue has no item '" + entry.ItemId + "'"); continue; }
                PlacedObjectInfo reference = null;
                int refId;
                if (!string.IsNullOrEmpty(entry.RelativeTo) && lastPlacedOf.TryGetValue(entry.RelativeTo, out refId)) reference = home.GetPlaced(refId);

                int room = Mathf.Clamp((int)entry.Room, 0, rooms.Count - 1);
                int id = TryRoom(home, build, item, entry, reference, room, true);
                if (id == 0) id = TryRoom(home, build, item, entry, reference, room, false);
                for (int f = 0; id == 0 && f < FallbackRooms.Length; f++)
                {
                    int other = (int)FallbackRooms[f];
                    if (other == room || other >= rooms.Count) continue;
                    id = TryRoom(home, build, item, entry, null, other, false);
                    if (id != 0) HLLog.Warn("starter furnishing: '" + item.Id + "' did not fit in the " + rooms[room].Name + "; placed in the " + rooms[other].Name);
                }
                if (id == 0) { HLLog.Warn("starter furnishing: no valid spot for '" + item.Id + "' anywhere in the flat"); continue; }
                lastPlacedOf[item.Id] = id;
                placedCount++;
            }
            HLLog.Info("starter furnishing: placed " + placedCount + " of " + entries.Length + " items");
            return placedCount;
        }

        private static int TryRoom(HomeRoot home, IBuildService build, CatalogItem item, StarterEntry entry, PlacedObjectInfo reference,
                                   int roomId, bool keepClearance)
        {
            RoomInfo room = home.Rooms[roomId];
            candidates.Clear();
            StarterAnchor anchor = entry.Anchor;
            if (reference == null && (anchor == StarterAnchor.FacingItem || anchor == StarterAnchor.AroundItem || anchor == StarterAnchor.BesideItem))
                anchor = anchor == StarterAnchor.AroundItem ? StarterAnchor.Centre : StarterAnchor.WallCorner;
            if (item.Placement == PlacementKind.Wall && anchor != StarterAnchor.WallCorner) anchor = StarterAnchor.WallCentre;

            switch (anchor)
            {
                case StarterAnchor.WallCentre:
                case StarterAnchor.WallCorner:
                case StarterAnchor.BesideItem:
                    AddWallCandidates(room.LocalRect, item, anchor, reference);
                    break;
                case StarterAnchor.Centre:
                    AddCentreCandidates(room.LocalRect, item);
                    break;
                case StarterAnchor.FacingItem:
                    AddFacingCandidates(room.LocalRect, item, reference);
                    break;
                case StarterAnchor.AroundItem:
                    AddAroundCandidates(home, item, reference);
                    break;
            }
            candidates.Sort((a, b) => a.Score.CompareTo(b.Score));

            int validations = 0;
            float clearance = keepClearance ? entry.Clearance : 0f;
            int ignoreForClearance = anchor == StarterAnchor.AroundItem && reference != null ? reference.Data.InstanceId : 0;
            for (int i = 0; i < candidates.Count && validations < MaxValidationsPerPass; i++)
            {
                Candidate c = candidates[i];
                var query = new PlacementQuery { ItemId = item.Id, X = c.X, Z = c.Z, Rot = c.Rot, IgnoreInstanceId = 0 };
                validations++;
                PlacementResult result = build.Validate(query);
                if (!result.IsValid || result.RoomId != roomId) continue;
                if (clearance > 0f && !HasClearance(home, item, result.Snapped, clearance, ignoreForClearance)) continue;
                PlacementIssue issue;
                int id = build.TryPlace(query, true, out issue);
                if (id != 0) return id;
            }
            return 0;
        }

        // ------------------------------------------------------------------ candidate generators

        private static void AddWallCandidates(Rect r, CatalogItem item, StarterAnchor anchor, PlacedObjectInfo reference)
        {
            bool wallItem = item.Placement == PlacementKind.Wall;
            Vector2 refPos = reference != null ? new Vector2(reference.Data.X, reference.Data.Z) : Vector2.zero;
            int refRot = reference != null ? reference.Data.Rot : 0;
            for (int side = 0; side < 4; side++)
            {
                // side 0: zMin wall (item faces +Z, rot 0); 1: zMax (rot 2); 2: xMin (rot 1); 3: xMax (rot 3)
                int rot = side == 0 ? 0 : side == 1 ? 2 : side == 2 ? 1 : 3;
                Vector2 ext = Extent(item, rot);
                bool alongX = side < 2;
                float alongSize = alongX ? ext.x : ext.y;
                float depthSize = alongX ? ext.y : ext.x;
                float start = (alongX ? r.xMin : r.yMin) + alongSize * 0.5f;
                float end = (alongX ? r.xMax : r.yMax) - alongSize * 0.5f;
                if (end < start - 1e-3f) continue;
                float sideLength = alongX ? r.width : r.height;
                float mid = alongX ? r.center.x : r.center.y;
                int depthSteps = wallItem ? 1 : 3;
                for (int k = 0; k < depthSteps; k++)
                {
                    float inset = wallItem ? 0.05f : depthSize * 0.5f + k * Step * 0.5f;
                    float across;
                    switch (side)
                    {
                        case 0: across = r.yMin + inset; break;
                        case 1: across = r.yMax - inset; break;
                        case 2: across = r.xMin + inset; break;
                        default: across = r.xMax - inset; break;
                    }
                    for (float along = start; along <= end + 1e-3f; along += Step)
                    {
                        float x = alongX ? along : across;
                        float z = alongX ? across : along;
                        float score;
                        if (anchor == StarterAnchor.WallCentre) score = Mathf.Abs(along - mid) - sideLength * 0.3f;
                        else if (anchor == StarterAnchor.WallCorner) score = Mathf.Min(along - start, end - along);
                        else score = (new Vector2(x, z) - refPos).magnitude + (rot != refRot ? 1.5f : 0f);
                        score += k * 0.05f;
                        candidates.Add(new Candidate { X = x, Z = z, Rot = rot, Score = score });
                    }
                }
            }
        }

        private static void AddCentreCandidates(Rect r, CatalogItem item)
        {
            Vector2 centre = r.center;
            for (int rot = 0; rot < 2; rot++)
            {
                Vector2 ext = Extent(item, rot);
                for (float x = r.xMin + ext.x * 0.5f; x <= r.xMax - ext.x * 0.5f + 1e-3f; x += Step)
                {
                    for (float z = r.yMin + ext.y * 0.5f; z <= r.yMax - ext.y * 0.5f + 1e-3f; z += Step)
                    {
                        // prefer the long side of the item along the long side of the room
                        bool aligned = (ext.x >= ext.y) == (r.width >= r.height);
                        float score = (new Vector2(x, z) - centre).magnitude + (aligned ? 0f : 0.3f);
                        candidates.Add(new Candidate { X = x, Z = z, Rot = rot, Score = score });
                    }
                }
            }
        }

        private static void AddFacingCandidates(Rect r, CatalogItem item, PlacedObjectInfo reference)
        {
            var target = new Vector3(reference.Data.X, 0f, reference.Data.Z);
            Vector2 tf2 = FrontLocal(reference.Data.Rot);
            var targetFront = new Vector3(tf2.x, 0f, tf2.y);
            for (int rot = 0; rot < 4; rot++)
            {
                Vector2 ext = Extent(item, rot);
                Vector2 f2 = FrontLocal(rot);
                var front = new Vector3(f2.x, 0f, f2.y);
                float depth = (rot & 1) == 0 ? ext.y : ext.x;
                for (float x = r.xMin + ext.x * 0.5f; x <= r.xMax - ext.x * 0.5f + 1e-3f; x += Step)
                {
                    for (float z = r.yMin + ext.y * 0.5f; z <= r.yMax - ext.y * 0.5f + 1e-3f; z += Step)
                    {
                        var p = new Vector3(x, 0f, z);
                        float align = TvFacing.Score(p, front, target, targetFront, 0.92f, 0.75f);
                        if (align < 0f) continue;
                        float distance = new Vector2(target.x - x, target.z - z).magnitude;
                        // back of the seat against a wall is nicer
                        Vector2 back = new Vector2(x, z) - f2 * (depth * 0.5f);
                        float wallGap = Mathf.Min(Mathf.Min(back.x - r.xMin, r.xMax - back.x), Mathf.Min(back.y - r.yMin, r.yMax - back.y));
                        float score = Mathf.Abs(distance - 2.6f) * 0.8f - align + (wallGap < 0.3f ? -0.6f : 0f);
                        candidates.Add(new Candidate { X = x, Z = z, Rot = rot, Score = score });
                    }
                }
            }
        }

        private static void AddAroundCandidates(HomeRoot home, CatalogItem item, PlacedObjectInfo table)
        {
            Rect t = FootprintRect(table.Data, table.Item);
            Vector2 tc = t.center;
            for (int side = 0; side < 4; side++)
            {
                // chair on the table's −Z side faces +Z (rot 0), +Z side faces −Z (rot 2), −X side rot 1, +X side rot 3
                int rot = side == 0 ? 0 : side == 1 ? 2 : side == 2 ? 1 : 3;
                Vector2 ext = Extent(item, rot);
                bool alongX = side < 2;
                float tableSide = alongX ? t.width : t.height;
                for (int g = 0; g < 2; g++)
                {
                    float gap = g * Step * 0.5f;
                    for (int o = -2; o <= 2; o++)
                    {
                        float offset = o * Step;
                        if (Mathf.Abs(offset) > tableSide * 0.5f) continue;
                        float x, z;
                        switch (side)
                        {
                            case 0: x = tc.x + offset; z = t.yMin - ext.y * 0.5f - gap; break;
                            case 1: x = tc.x + offset; z = t.yMax + ext.y * 0.5f + gap; break;
                            case 2: x = t.xMin - ext.x * 0.5f - gap; z = tc.y + offset; break;
                            default: x = t.xMax + ext.x * 0.5f + gap; z = tc.y + offset; break;
                        }
                        float score = -tableSide + Mathf.Abs(offset) * 0.5f + gap;
                        float nearest = NearestSameItem(home, item.Id, x, z);
                        if (nearest < 1.5f) score += (1.5f - nearest) * 2f;
                        candidates.Add(new Candidate { X = x, Z = z, Rot = rot, Score = score });
                    }
                }
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Footprint extent in home-local (x, z) for a rotation (odd steps swap width and depth).</summary>
        private static Vector2 Extent(CatalogItem item, int rot)
        {
            Vector2 f = item.Footprint;
            return (rot & 1) == 0 ? f : new Vector2(f.y, f.x);
        }

        /// <summary>Home-local (x, z) front direction for a rotation: 0 → +Z, 1 → +X, 2 → −Z, 3 → −X.</summary>
        private static Vector2 FrontLocal(int rot)
        {
            switch (((rot % 4) + 4) % 4)
            {
                case 1: return new Vector2(1f, 0f);
                case 2: return new Vector2(0f, -1f);
                case 3: return new Vector2(-1f, 0f);
                default: return new Vector2(0f, 1f);
            }
        }

        private static Rect FootprintRect(PlacedItemSave s, CatalogItem item)
        {
            Vector2 ext = Extent(item, s.Rot);
            return new Rect(s.X - ext.x * 0.5f, s.Z - ext.y * 0.5f, ext.x, ext.y);
        }

        private static bool HasClearance(HomeRoot home, CatalogItem item, PlacedItemSave snapped, float clearance, int ignoreInstanceId)
        {
            if (item.Placement == PlacementKind.Wall || item.Placement == PlacementKind.Rug) return true;
            Rect mine = FootprintRect(snapped, item);
            Rect grown = Rect.MinMaxRect(mine.xMin - clearance, mine.yMin - clearance, mine.xMax + clearance, mine.yMax + clearance);
            IReadOnlyList<PlacedObjectInfo> placed = home.PlacedObjects;
            for (int i = 0; i < placed.Count; i++)
            {
                PlacedObjectInfo p = placed[i];
                if (p.Item == null || p.Data.InstanceId == ignoreInstanceId) continue;
                if (p.Item.Placement == PlacementKind.Wall || p.Item.Placement == PlacementKind.Rug) continue;
                Rect other = FootprintRect(p.Data, p.Item);
                if (grown.xMin < other.xMax - 1e-3f && grown.xMax > other.xMin + 1e-3f && grown.yMin < other.yMax - 1e-3f && grown.yMax > other.yMin + 1e-3f) return false;
            }
            return true;
        }

        private static float NearestSameItem(HomeRoot home, string itemId, float x, float z)
        {
            float best = float.MaxValue;
            IReadOnlyList<PlacedObjectInfo> placed = home.PlacedObjects;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].Data.ItemId != itemId) continue;
                float d = new Vector2(placed[i].Data.X - x, placed[i].Data.Z - z).magnitude;
                if (d < best) best = d;
            }
            return best;
        }
    }
}
