# CROSS (review round 1): contract additions for the integrator / ARCH

Both are additive; nothing existing changed signature. Already coded against and compile-checked (tools/check.sh --tests).

1. **`FailReasons.Moved = "moved"`** (Contracts/GameConstants.cs). Used when furniture a resident is using (or walking
   to) is moved or rotated in build mode, including undo/redo of moves (`HomeRoot.MoveObject` ->
   `HomeRoot.InterruptOccupants`) and by the M3 safety net in `ResidentAgent.TickPerforming` (slot pose changed under
   a seated resident). `Simulation.ReasonText` maps it to "it was moved". Please add it to ARCHITECTURE's fail-reason list.
2. **`SocialGates`** (new Contracts/SocialGates.cs): `Func<Vector3, Vector3, bool> ConversationReachable` (default always
   true) and `Reachable(a, b)` (null/throwing gate = true). Core's `ConversationEngine.TryStart` returns `TooFar` when it
   is false (before the join and already-talking branches). M4's `SocialRoot` installs `SocialReachability.Reachable`
   (chest-height Linecast on `Layers.HomeWall`; if blocked, a NavMesh walk of at most 1.5 x ConversationRange) in Awake
   and restores the default in OnDestroy. M4's `SocialEncounters` (pairs and joins) and M3's social chase use the same
   gate. Please document it under spec 5.3 / ARCHITECTURE section 8 (conversations).
