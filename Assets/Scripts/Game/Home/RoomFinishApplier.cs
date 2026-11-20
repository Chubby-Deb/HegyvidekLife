using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Per-room wall and floor finish slots. Puts a <see cref="FinishDef"/>'s material on the room's floor renderer and on
    /// every wall face that looks into the room (wall submesh A or B); outer faces keep the exterior material and wall tops
    /// the cap material. Owned by <see cref="HomeRoot"/>; finishes come from M7's <see cref="ICatalogue"/>.
    /// </summary>
    public sealed class RoomFinishApplier
    {
        private readonly HomeLayoutData data;
        private readonly MeshRenderer[] floors;
        private readonly WallSegment[] walls;
        private readonly string[] wallIds;
        private readonly string[] floorIds;
        private readonly int[] wallDecor;
        private readonly int[] floorDecor;

        /// <summary>Creates the applier and puts the generated default materials on every surface.</summary>
        public RoomFinishApplier(HomeLayoutData layout, MeshRenderer[] floorRenderers, WallSegment[] wallSegments,
                                 Material defaultWall, Material defaultFloor, Material exterior, Material cap)
        {
            data = layout;
            floors = floorRenderers ?? new MeshRenderer[0];
            walls = wallSegments ?? new WallSegment[0];
            int n = layout.Rooms.Count;
            wallIds = new string[n];
            floorIds = new string[n];
            wallDecor = new int[n];
            floorDecor = new int[n];
            for (int i = 0; i < n; i++) { wallIds[i] = ""; floorIds[i] = ""; }

            for (int i = 0; i < floors.Length; i++) if (floors[i] != null && defaultFloor != null) floors[i].sharedMaterial = defaultFloor;
            for (int i = 0; i < walls.Length; i++)
            {
                WallSegment w = walls[i];
                if (w == null) continue;
                w.SetMaterial(HomeMeshBuilder.SideA, w.RoomA < 0 ? exterior : defaultWall);
                w.SetMaterial(HomeMeshBuilder.SideB, w.RoomB < 0 ? exterior : defaultWall);
                w.SetMaterial(HomeMeshBuilder.Cap, cap);
            }
        }

        /// <summary>Wall finish id of a room ("" until one is applied).</summary>
        public string GetWall(int roomId) { return roomId >= 0 && roomId < wallIds.Length ? wallIds[roomId] : ""; }
        /// <summary>Floor finish id of a room ("" until one is applied).</summary>
        public string GetFloor(int roomId) { return roomId >= 0 && roomId < floorIds.Length ? floorIds[roomId] : ""; }
        /// <summary>Sum of the décor values of the room's two finishes.</summary>
        public int DecorOf(int roomId) { return roomId >= 0 && roomId < wallDecor.Length ? wallDecor[roomId] + floorDecor[roomId] : 0; }

        /// <summary>Applies a wall finish to every wall face of the room.</summary>
        public void SetWall(int roomId, FinishDef finish)
        {
            if (finish == null || roomId < 0 || roomId >= wallIds.Length) return;
            wallIds[roomId] = finish.Id ?? "";
            wallDecor[roomId] = finish.Decor;
            if (finish.Material == null) { HLLog.Warn("wall finish '" + finish.Id + "' has no material"); return; }
            for (int i = 0; i < walls.Length; i++)
            {
                WallSegment w = walls[i];
                if (w == null) continue;
                if (w.RoomA == roomId) w.SetMaterial(HomeMeshBuilder.SideA, finish.Material);
                if (w.RoomB == roomId) w.SetMaterial(HomeMeshBuilder.SideB, finish.Material);
            }
        }

        /// <summary>Applies a floor finish to the room's floor.</summary>
        public void SetFloor(int roomId, FinishDef finish)
        {
            if (finish == null || roomId < 0 || roomId >= floorIds.Length) return;
            floorIds[roomId] = finish.Id ?? "";
            floorDecor[roomId] = finish.Decor;
            if (finish.Material == null) { HLLog.Warn("floor finish '" + finish.Id + "' has no material"); return; }
            if (roomId < floors.Length && floors[roomId] != null) floors[roomId].sharedMaterial = finish.Material;
        }

        /// <summary>Number of rooms.</summary>
        public int RoomCount { get { return data.Rooms.Count; } }
    }
}
