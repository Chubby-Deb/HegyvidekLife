using System;

namespace HL.Contracts
{
    /// <summary>
    /// Scene-side gate for autonomous object use that Core cannot evaluate itself (review round 1, M3 request 2: residents
    /// failed with no_path again and again on street benches their NavMesh region does not reach). Core's autonomy asks
    /// <see cref="Reachable"/> for the object it is about to choose and picks another candidate when it is false. The default
    /// answers true (plain C# simulation, EditMode tests); M3's <c>ResidentsRoot</c> installs a NavMesh test while the scene
    /// runs and restores the default when it is destroyed.
    /// </summary>
    public static class ObjectGates
    {
        /// <summary>(residentId, object) → can that resident walk to a free slot of the object. Never null.</summary>
        public static Func<int, SmartObject, bool> ObjectReachable = AlwaysReachable;

        /// <summary>Evaluates <see cref="ObjectReachable"/>; a null or throwing gate counts as reachable.</summary>
        public static bool Reachable(int residentId, SmartObject smartObject)
        {
            Func<int, SmartObject, bool> gate = ObjectReachable;
            if (gate == null || smartObject == null) return true;
            try { return gate(residentId, smartObject); }
            catch (Exception e) { HLLog.Exception("ObjectGates.ObjectReachable", e); return true; }
        }

        /// <summary>The default gate: everything is reachable.</summary>
        public static bool AlwaysReachable(int residentId, SmartObject smartObject) { return true; }

        /// <summary>Switches the gate off.</summary>
        public static void Reset() { ObjectReachable = AlwaysReachable; }
    }
}
