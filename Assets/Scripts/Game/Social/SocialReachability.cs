using HL.Contracts;
using UnityEngine;
using UnityEngine.AI;

namespace HL.Game.Social
{
    /// <summary>
    /// Scene implementation of <see cref="SocialGates.ConversationReachable"/> (review round 1, CROSS #5): two residents can
    /// talk when no flat wall stands between them at chest height, or when the NavMesh walk between them is short (around a
    /// door jamb). Lowered/cut-away walls keep their full-height colliders, so a wall that is only drawn low still blocks.
    /// Installed by <see cref="SocialRoot"/>.
    /// </summary>
    public static class SocialReachability
    {
        /// <summary>Height above the feet of the line that must be free of walls.</summary>
        public const float ChestHeight = 1.1f;
        /// <summary>The walk around a wall may be at most this many times <see cref="GameConstants.ConversationRange"/>.</summary>
        public const float DetourFactor = 1.5f;
        private const float SampleRadius = 0.6f;
        private static NavMeshPath path;
        private static readonly Vector3[] corners = new Vector3[32];

        /// <summary>Points the gate at <see cref="Reachable"/>.</summary>
        public static void Install() { SocialGates.ConversationReachable = Reachable; }

        /// <summary>Restores the default gate when it is still ours.</summary>
        public static void Uninstall()
        {
            if (SocialGates.ConversationReachable == (System.Func<Vector3, Vector3, bool>)Reachable) SocialGates.Reset();
        }

        /// <summary>True when residents with feet at <paramref name="a"/> and <paramref name="b"/> can talk.</summary>
        public static bool Reachable(Vector3 a, Vector3 b)
        {
            Vector3 up = Vector3.up * ChestHeight;
            if (!Physics.Linecast(a + up, b + up, 1 << Layers.HomeWall, QueryTriggerInteraction.Ignore)) return true;

            // a wall is in the straight line: fine only when walking around it is short (both ends next to a doorway)
            NavMeshHit ha, hb;
            if (!NavMesh.SamplePosition(a, out ha, SampleRadius, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(b, out hb, SampleRadius, NavMesh.AllAreas)) return false;
            if (path == null) path = new NavMeshPath();
            if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path)) return false;
            if (path.status != NavMeshPathStatus.PathComplete) return false;
            return PathLength(path) <= GameConstants.ConversationRange * DetourFactor;
        }

        private static float PathLength(NavMeshPath p)
        {
            int n = p.GetCornersNonAlloc(corners);
            float length = 0f;
            for (int i = 1; i < n; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }
    }
}
