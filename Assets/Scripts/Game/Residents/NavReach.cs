using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;
using UnityEngine.AI;

namespace HL.Game.Residents
{
    /// <summary>
    /// Cached NavMesh reachability test shared by the resident scripts: a target counts as reachable from a point when both
    /// snap onto the NavMesh within <see cref="GameConstants.NavSnapDistance"/> and the path between them is complete (or
    /// partial but ending within the tolerance, exactly as <see cref="ResidentAgent"/> plans its walks). Routines filter their
    /// targets with it so a neighbour never picks a pavement point, seat or door it cannot walk to (review round 1, M3 #1).
    /// </summary>
    public static class NavReach
    {
        private const int MaxEntries = 4096;
        /// <summary>Cached answers expire (real seconds): build mode or the home may change carved obstacles.</summary>
        private const float EntrySeconds = 20f;

        private struct Entry { public bool Reachable; public float At; }
        private static readonly Dictionary<(long, long, int), Entry> cache = new Dictionary<(long, long, int), Entry>();
        private static readonly Vector3[] corners = new Vector3[64];
        private static NavMeshPath path;

        /// <summary>Forgets every cached answer (new game, NavMesh rebuilt).</summary>
        public static void Clear() { cache.Clear(); }

        /// <summary>True when there is NavMesh within the snap distance of <paramref name="position"/>.</summary>
        public static bool TrySnap(Vector3 position, out Vector3 snapped)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(position, out hit, GameConstants.NavSnapDistance, NavMesh.AllAreas)) { snapped = hit.position; return true; }
            snapped = position;
            return false;
        }

        /// <summary>
        /// True when <paramref name="to"/> can be walked to from <paramref name="from"/>. False when either end has no NavMesh
        /// nearby, the path is invalid, or a partial path ends more than <paramref name="partialTolerance"/> metres short.
        /// </summary>
        public static bool IsReachable(Vector3 from, Vector3 to, float partialTolerance = 2.5f, int areaMask = NavMesh.AllAreas)
        {
            Vector3 a, b;
            if (!TrySnap(from, out a) || !TrySnap(to, out b)) return false;
            var key = (Key(a, 2f), Key(b, 1f), Mathf.RoundToInt(partialTolerance * 10f) * 31 + areaMask);
            Entry e;
            float now = Time.unscaledTime;
            if (cache.TryGetValue(key, out e) && now - e.At < EntrySeconds) return e.Reachable;

            bool ok = Compute(a, b, partialTolerance, areaMask);
            if (cache.Count >= MaxEntries) cache.Clear();
            cache[key] = new Entry { Reachable = ok, At = now };
            return ok;
        }

        private static bool Compute(Vector3 a, Vector3 b, float partialTolerance, int areaMask)
        {
            if (path == null) path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, areaMask, path)) return false;
            if (path.status == NavMeshPathStatus.PathComplete) return true;
            if (path.status == NavMeshPathStatus.PathInvalid) return false;
            int count = path.GetCornersNonAlloc(corners);
            Vector3 last;
            if (count <= 0) return false;
            if (count < corners.Length) last = corners[count - 1];
            else { Vector3[] all = path.corners; last = all[all.Length - 1]; }
            Vector3 d = last - b;
            float dy = d.y;
            d.y = 0f;
            return d.magnitude <= partialTolerance && Mathf.Abs(dy) <= 1.5f;
        }

        /// <summary>Quantised cell key of a position (x, z at <paramref name="cell"/> metres, y at 0.5 m).</summary>
        private static long Key(Vector3 p, float cell)
        {
            long x = Mathf.FloorToInt(p.x / cell) & 0xFFFFF;
            long z = Mathf.FloorToInt(p.z / cell) & 0xFFFFF;
            long y = Mathf.FloorToInt(p.y / 0.5f) & 0x3FF;
            return (x << 30) | (z << 10) | y;
        }
    }
}
