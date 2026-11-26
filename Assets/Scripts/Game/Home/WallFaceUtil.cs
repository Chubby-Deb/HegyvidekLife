using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Shared wall-face geometry in flat-local XZ (x, z as Vector2). Used by <see cref="HomeRoot"/> to find the host wall of a
    /// wall-mounted item; same test as the placement validator's "wall on face" check so Build and Home agree.
    /// </summary>
    public static class WallFaceUtil
    {
        /// <summary>Thickness assumed when a wall reports none.</summary>
        public const float DefaultWallThickness = 0.15f;
        /// <summary>Extra slack between a face and the wall's surface.</summary>
        public const float FaceSlack = 0.12f;
        private const float AlongEps = 0.02f;

        /// <summary>
        /// True when <paramref name="w"/> runs along X (<paramref name="alongX"/>) or Z and its centre line lies at most half its
        /// thickness + <see cref="FaceSlack"/> from the face coordinate <paramref name="face"/>. Returns the wall's span along the face.
        /// </summary>
        public static bool IsWallOnFace(WallInfo w, bool alongX, float face, out float min, out float max)
        {
            min = max = 0f;
            if (w == null) return false;
            float dx = Mathf.Abs(w.LocalB.x - w.LocalA.x), dz = Mathf.Abs(w.LocalB.y - w.LocalA.y);
            bool wallAlongX = dx >= dz;
            if (wallAlongX != alongX) return false;
            float line = alongX ? (w.LocalA.y + w.LocalB.y) * 0.5f : (w.LocalA.x + w.LocalB.x) * 0.5f;
            float half = (w.Thickness > 0f ? w.Thickness : DefaultWallThickness) * 0.5f;
            if (Mathf.Abs(line - face) > half + FaceSlack) return false;
            float a = alongX ? w.LocalA.x : w.LocalA.y, b = alongX ? w.LocalB.x : w.LocalB.y;
            min = Mathf.Min(a, b);
            max = Mathf.Max(a, b);
            return true;
        }

        /// <summary>Flat-local horizontal front direction of an item with quarter-turn rotation <paramref name="rot"/> (0..3).</summary>
        public static Vector2 FrontLocal(int rot)
        {
            switch (((rot % 4) + 4) % 4)
            {
                case 1: return new Vector2(1f, 0f);
                case 2: return new Vector2(0f, -1f);
                case 3: return new Vector2(-1f, 0f);
                default: return new Vector2(0f, 1f);
            }
        }

        /// <summary>
        /// Finds the wall a wall-mounted item hangs on: the wall parallel to the item's back whose centre line is closest to the
        /// back-face point (centre − front × depth/2), behind or at the item, within the face tolerance, and whose span contains
        /// the item's centre. Returns the wall's <see cref="WallInfo.Id"/>, or −1 when none qualifies.
        /// </summary>
        public static int FindHostWall(IReadOnlyList<WallInfo> walls, Vector2 centre, int rot, float depth)
        {
            if (walls == null) return -1;
            Vector2 front = FrontLocal(rot);
            bool alongX = Mathf.Abs(front.y) > 0.5f;           // facing ±Z → back wall runs along X
            Vector2 back = centre - front * (Mathf.Max(0f, depth) * 0.5f);
            float face = alongX ? back.y : back.x;
            float along = alongX ? centre.x : centre.y;
            float centreAxis = alongX ? centre.y : centre.x;
            float frontAxis = alongX ? front.y : front.x;
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < walls.Count; i++)
            {
                WallInfo w = walls[i];
                float min, max;
                if (!IsWallOnFace(w, alongX, face, out min, out max)) continue;
                if (along < min - AlongEps || along > max + AlongEps) continue;
                float line = alongX ? (w.LocalA.y + w.LocalB.y) * 0.5f : (w.LocalA.x + w.LocalB.x) * 0.5f;
                if ((line - centreAxis) * frontAxis > 0.01f) continue;   // wall in front of the item, not behind it
                float dist = Mathf.Abs(line - face);
                if (dist < bestDist) { bestDist = dist; best = w.Id; }
            }
            return best;
        }
    }
}
