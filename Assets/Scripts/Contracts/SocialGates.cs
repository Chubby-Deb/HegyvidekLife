using System;
using UnityEngine;

namespace HL.Contracts
{
    /// <summary>
    /// Scene-side gates for conversations that Core cannot evaluate itself (review round 1, CROSS #5: "chatting through a
    /// wall"). Core's conversation engine and M4's encounter finder ask <see cref="Reachable"/> after the 2 m distance check.
    /// The default answers true (plain C# simulation, EditMode tests); M4's <c>SocialRoot</c> installs a wall/NavMesh test
    /// while the scene runs and restores the default when it is destroyed.
    /// </summary>
    public static class SocialGates
    {
        /// <summary>
        /// True when two residents standing at these world positions can talk: no wall between them, or a short walk
        /// around it. Never null; assign <see cref="AlwaysReachable"/> (or call <see cref="Reset"/>) to switch the gate off.
        /// </summary>
        public static Func<Vector3, Vector3, bool> ConversationReachable = AlwaysReachable;

        /// <summary>Evaluates <see cref="ConversationReachable"/>; a null or throwing gate counts as reachable.</summary>
        public static bool Reachable(Vector3 a, Vector3 b)
        {
            Func<Vector3, Vector3, bool> gate = ConversationReachable;
            if (gate == null) return true;
            try { return gate(a, b); }
            catch (Exception e) { HLLog.Exception("SocialGates.ConversationReachable", e); return true; }
        }

        /// <summary>The default gate: always true.</summary>
        public static bool AlwaysReachable(Vector3 a, Vector3 b) { return true; }

        /// <summary>Restores the default gate.</summary>
        public static void Reset() { ConversationReachable = AlwaysReachable; }
    }
}
