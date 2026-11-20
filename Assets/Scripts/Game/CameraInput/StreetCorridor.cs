using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// The modelled street area as a corridor around the street centre line (the polyline of
    /// <see cref="IWorldData.Stations"/> widened by a radius), intersected with <see cref="IWorldData.PlayBounds"/>.
    /// The street runs diagonally, so the axis-aligned bounds alone would let the camera drift over unmodelled land.
    /// Plain C#; built once from the world data; queries allocate nothing.
    /// </summary>
    internal sealed class StreetCorridor
    {
        private readonly Vector2[] points;   // centre line (x, z)
        private readonly float[] heights;    // centre-line world y
        private readonly Bounds bounds;
        private readonly bool hasBounds;

        private StreetCorridor(Vector2[] points, float[] heights, Bounds bounds, bool hasBounds)
        {
            this.points = points;
            this.heights = heights;
            this.bounds = bounds;
            this.hasBounds = hasBounds;
        }

        /// <summary>Number of centre-line points.</summary>
        public int PointCount => points.Length;

        /// <summary>Highest y of the street plus the bounds, for downward ground rays.</summary>
        public float TopY { get; private set; }

        /// <summary>Builds the corridor; null when the world data has neither stations nor usable bounds.</summary>
        public static StreetCorridor Create(IWorldData world)
        {
            if (world == null) return null;
            IReadOnlyList<StreetStation> stations = world.Stations;
            int n = stations != null ? stations.Count : 0;
            var pts = new List<Vector2>(n);
            var hs = new List<float>(n);
            float top = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var st = stations[i];
                if (st == null) continue;
                var p = new Vector2(st.Position.x, st.Position.z);
                if (pts.Count > 0 && (p - pts[pts.Count - 1]).sqrMagnitude < 1e-6f) continue;
                pts.Add(p);
                hs.Add(st.Position.y);
                if (st.Position.y > top) top = st.Position.y;
            }

            Bounds b = world.PlayBounds;
            bool hasBounds = b.size.x > 1f && b.size.z > 1f;
            if (pts.Count == 0 && !hasBounds) return null;
            if (hasBounds && b.max.y > top) top = b.max.y;
            if (float.IsNegativeInfinity(top)) top = 0f;

            var corridor = new StreetCorridor(pts.ToArray(), hs.ToArray(), b, hasBounds);
            corridor.TopY = top;
            return corridor;
        }

        /// <summary>
        /// Moves a horizontal position into the corridor (radius <paramref name="halfWidth"/> around the centre line) and
        /// into the play bounds. Returns the clamped point (y untouched) and the centre-line height nearest to it.
        /// </summary>
        public Vector3 Clamp(Vector3 position, float halfWidth, out float streetY)
        {
            streetY = position.y;
            var p = new Vector2(position.x, position.z);

            if (points.Length == 1)
            {
                streetY = heights[0];
                p = ClampToDisc(p, points[0], halfWidth);
            }
            else if (points.Length > 1)
            {
                float bestSq = float.PositiveInfinity;
                Vector2 bestPoint = points[0];
                float bestY = heights[0];
                for (int i = 0; i < points.Length - 1; i++)
                {
                    Vector2 a = points[i];
                    Vector2 ab = points[i + 1] - a;
                    float lenSq = ab.sqrMagnitude;
                    float t = lenSq > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                    Vector2 c = a + ab * t;
                    float dSq = (p - c).sqrMagnitude;
                    if (dSq < bestSq)
                    {
                        bestSq = dSq;
                        bestPoint = c;
                        bestY = Mathf.Lerp(heights[i], heights[i + 1], t);
                    }
                }
                streetY = bestY;
                p = ClampToDisc(p, bestPoint, halfWidth);
            }

            if (hasBounds)
            {
                p.x = Mathf.Clamp(p.x, bounds.min.x, bounds.max.x);
                p.y = Mathf.Clamp(p.y, bounds.min.z, bounds.max.z);
            }
            return new Vector3(p.x, position.y, p.y);
        }

        private static Vector2 ClampToDisc(Vector2 p, Vector2 centre, float radius)
        {
            Vector2 d = p - centre;
            float sq = d.sqrMagnitude;
            if (sq <= radius * radius || sq < 1e-8f) return p;
            return centre + d * (radius / Mathf.Sqrt(sq));
        }
    }
}
