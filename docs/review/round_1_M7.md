# Review round 1 — M7 Build mode: fixes

1. **[medium] Furniture can wall off the hall — FIXED.** `PlacementValidator.KeepsRoomConnected` (called in `ValidateFloor`
   right after the door-clearance check; rugs exempt): 0.05 m raster of the receiving room, cells free when ≥ AgentRadius
   from the walls and outside every floor footprint grown by AgentRadius (candidate included, moved item ignored); flood
   fill from the first door target; every door target, one use position of every slotted item and the candidate's own use
   positions must be reached. Layouts that were already blocked do not refuse unrelated placements. Grids are reused fields.
   Reported as `BlocksDoor` (text now "Keep the doorways and the way between them clear") because `BlocksPath` needs a
   contract change: requested in docs/requests/M7.md, request 5. EditMode tests in
   `Assets/Scripts/Tests/EditMode/Build/PlacementValidatorTests.cs` (wardrobe across the hall refused, along the wall
   valid; moving the blocker away allowed). The optional NavMesh safety net in HomeRoot is M6's folder: not done.
2. **[medium] Surface items used the floor-plane hit — FIXED.** `BuildService.UpdatePointer`: when the active/moved item
   is a Surface item (`WantsSurfacePoint`), the single per-frame furniture ray (shared with hover) picks the nearest
   placed object other than the moved one; `AimAtSurfaceTop` intersects the ray with that host's top plane (or with the
   top of the host a hit surface item stands on) and uses that point. Wall hits in front still win. Optional preferred
   host id in `PlacementQuery`: not done (needs a contract field; the top-plane point already lies over the right host).
3. **[low, optional] AC9 mostly untested — PARTLY.** Added EditMode tests (M7 placement rules): rotation swaps the
   footprint and normalises rot 5 → 1; a second item on the same spot is `Overlap`; an item in a door clearance is
   `BlocksDoor`; walkability and height-aware overlap (below). Undo/redo, sell buy-back, paint charging and the
   07_build_mode.png ghost need the PlayMode smoke test, which is M9's folder (`Tests/PlayMode`): not done here.
4. **[low, optional] Floor vs wall items not checked against each other — FIXED.** `ValidateFloor` treats Wall items as
   blocking when [0, Height] intersects [Y, Y+Height]; `ValidateWall` checks Floor items the same way (both → `Overlap`).
   Test `TallFloorItemCannotStandUnderAWallItem_LowOneCan`.
5. **[low, optional] Free starter furniture sells for ~1.6 M Ft — FIXED (in memory).** `BuildService` keeps the instance
   ids placed with `free: true` and refunds 80 % of the price paid, i.e. 0 Ft for starter items (with an info
   notification). Survives undo/redo (ids are stable); cleared on `RestoreLayout`, so after a load starter items sell at
   80 % again until the save has a purchase price (request 6). Decision recorded in docs/modules/M7.md.
6. **[low, optional] Catalogue gaps — FIXED (needs BuildAll to regenerate Catalogue.asset).** `ItemTable.cs`: retro TV
   scaled 0.9 (0.75 × 0.5 m) and made a Surface item, so it stands on the TV cabinet (Tv pairing in HomeRoot works for
   any placement); bathtub scaled (0.72, 1, 0.67) → ~1.75 × 0.75 m; dining table y × 1.15 → 0.75 m; laptop and monitor
   are décor priced 49,000 / 29,000 Ft (work/browse come with the desk items). Not verified in Unity.

Check: `tools/check.sh --tests Assets/Scripts/Contracts Assets/Scripts/Core Assets/Scripts/Game/Build Assets/Scripts/Game/Home
Assets/Scripts/Editor/Build Assets/Scripts/Tests/EditMode/Build` → OK. EditMode tests not run (Unity not launched).
Risk to watch in the next BuildAll: the stricter floor rules may make StarterFurnisher fall back to other candidate
spots (it already tries alternatives); check the "[HL]" starter log for skipped items.
