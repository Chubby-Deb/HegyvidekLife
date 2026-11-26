# Review round 1, module CROSS: fix log (2026-11-24)

Compile: `tools/check.sh --tests` OK (Contracts, Core, Game, Editor, Tests). Unity was not launched (brief), so no
EditMode/PlayMode run, no screenshots and no rebuild happened in this pass.

## 1. [medium] Stale test results, USER-001 unverified: PARTLY FIXED (bookkeeping only)
- Cannot run `tools/unity.sh editmode/playmode` or Play Mode checks: this fix pass must not launch Unity.
- Done: docs/state/playable.json status "done" -> "partial", notDone += "USER-001: Play Mode verification and fresh test
  run pending". docs/INTEGRATION_LOG.md has a dated 2026-11-24 entry stating USER-001 is unverified and what must run
  (full suites, no filter; HomeOcclusionTests, FurnitureInUseTests and SocialGateTests must appear with failed="0";
  then the steps in docs/requests/USER-001-camera-home-only-zoom.md). The USER-001 request file stays "pending".
- Still to do (integrator with Unity): steps 1, 2, 3 (totals) and 5 of the finding.

## 2. [medium] Moving/rotating furniture in use leaves the resident in mid-air: FIXED
- Game/Home/HomeRoot.cs: `MoveObject` calls new `public static InterruptOccupants(SmartObject)` before the transform and
  `UpdateSmartPose` change: for every slot with an occupant whose current action targets this object it calls
  `IResident.FailCurrentAction(FailReasons.Moved)`, and frees the slot at once. Covers commit move, rotate in place,
  surface children moved with a table and undo/redo (all go through MoveObject). Selling already went through Unregister.
- Contracts: new `FailReasons.Moved` ("it was moved" in Core/Simulation.ReasonText). Request in docs/requests/CROSS.md.
- Game/Residents/ResidentAgent.cs: safety net in TickPerforming's InSlot branch: if the slot's UsePosition moved by more
  than 1 cm from the cached pose, fail the action with Moved (normal stand-up path).
- Test: Tests/EditMode/Project/FurnitureInUseTests.cs (slot freed, action Failed/Moved; free/null objects are no-ops).
- Not done: refusing to place a new floor item on top of a standing resident (evidence only, not in the requested fix).

## 3. [medium] Lowered walls keep full-height colliders, paint/wall items hit invisible walls: FIXED
- Game/Build/BuildService.cs: `UpdatePointer` uses `NearestVisibleWallHit` (RaycastNonAlloc into `wallHits[16]`, nearest
  hit closer than the floor point). A hit on a lowered `WallSegment` counts only on its visible stub
  (`hit.y - FloorY <= HomeLayoutGenerator.StubHeight + 0.01`); otherwise the ray passes through to the floor of the far
  room, so hoverRoomId and paint/wall-item snapping use the room the player sees. WallSegment lookups are cached per
  collider. Colliders, WallSegment, NavMesh and occlusion untouched.
- Not done (optional): BuildValidator rejection of wall items on a lowered wall above stub height; no EditMode test
  (needs a built home scene with HomeRoot + colliders; cover in PlayMode next round).

## 4. [medium] Low-pitch street views put the camera inside the opposite building: FIXED (M5 part by M5, M9 part here)
- GodCamera.PlaceCamera was already changed by the M5 fix pass (round_1_M5.md #1: `CameraClearance.IsInsideBuilding`,
  inside-end pull-in, rise over the roof). Not touched again here.
- Tests/PlayMode/ScreenshotTests.cs: shot 05 pose 18 deg/38 m -> 35 deg/18 m; shot 10 22 deg/45 m -> 40 deg/22 m; new
  `CheckCameraOutsideBuildings` runs before every capture and adds "<shot>: camera inside building <name>" when the
  camera is inside a building other than the player's house (CameraClearance.IsInsideBuilding, home footprint skipped).
- INTEGRATION_LOG: attempt 3's "05 house facade OK" is corrected in the 2026-11-24 entry. Screenshots not re-run.

## 5. [medium] Conversations start and run through interior walls: FIXED
- Contracts: new `SocialGates` (ConversationReachable hook, default true; Reachable() treats null/throwing as true).
- Core/ConversationEngine.TryStart: after the 2 m check, `!SocialGates.Reachable(a, b)` -> TooFar, before the
  already-talking and join branches.
- Game/Social/SocialReachability.cs (new): chest-height Linecast on Layers.HomeWall; if blocked, NavMesh path (cached
  NavMeshPath, non-alloc corners) must be complete and <= 1.5 x ConversationRange. SocialRoot installs it in Awake and
  restores the default in OnDestroy.
- SocialEncounters: pair loop and join loop (against the nearest participant) skip unreachable candidates.
- ResidentAgent social chase: within 1.6 m but not reachable -> keeps walking, re-plans straight to the target (round
  through the door) instead of the point in front of it, which may snap to this side of the wall.
- ConversationChoreographer: a stage spot across a wall (HomeWall linecast from the centre) is invalid, so that member
  keeps its place and only turns to face the group.
- Test: Tests/EditMode/Project/SocialGateTests.cs (start and join refused through a wall, allowed without, throwing gate).

## 6. [low, optional] Autosave at 18:00 before the daily income: FIXED
- Game/Boot/SaveLoadService.cs: OnHourChanged only sets `autosavePending`; LateUpdate saves after SimulationRunner.Update
  has finished the tick (HourBegan income paid, needs up to date).

## 7. [low, optional] Seated resident hangs in mid-air when the seat is sold/moved while paused: FIXED
- ResidentAgent.ReleaseEverything: with `Time.timeScale <= 0` the exit is not animated (it would never advance); the
  resident snaps to the approach point and stands.

## 8. [low, optional] MSAA plus FXAA, unused post-processing: FIXED
- Game/CameraInput/CameraInputRoot.cs: renderPostProcessing = false, antialiasing = None; MSAA 2x in the URP asset kept.
