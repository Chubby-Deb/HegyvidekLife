# Review round 1 – M6 Home fixes

## 1. [medium] Wall-mounted items float when their wall is cut away / down – FIXED
- `PlacedObject`: visibility is now `viewVisible && wallVisible` (`SetVisible` = home view, new `SetWallVisible` = host wall); colliders stay on for build-mode picking. New `HostWallId` (−1 = none).
- `WallSegment`: keeps a `mounted` list (`Attach`/`Detach`); `Evaluate` hides mounted items while the wall is shown and lowered (cut-away or walls down), and shows them again when it rises.
- `HomeRoot`: `UpdateWallHost` runs after `AddObject` (also covers starter furnishing and save load) and `MoveObject` (move/rotate). It finds the host wall from the item's back face in flat-local XZ, detaches the item from its old wall and attaches it to the new one. `RemoveInternal` (remove/sell/clear) detaches it. Wall segments are looked up by `WallSegment.WallId`.
- New shared `Game/Home/WallFaceUtil.cs` (`IsWallOnFace`, same test as `PlacementValidator.IsWallOnFace`; `FrontLocal`; `FindHostWall`). `Game/Build/PlacementValidator` is not M6's folder, so it keeps its private copy for now. Its owner can switch to `WallFaceUtil.IsWallOnFace` (same signature and tolerances), so that Build and Home share one implementation.
- Test: not added. EditMode tests live in M9/M1 folders. Suggested test for M9: `WallFaceUtil.FindHostWall` should return the front wall for a Rot 0 item at z = depth/2, and −1 for an item in the middle of a room.

## 2. [low, optional] Flat sits on a bare footprint plate in home view – FIXED (cheap)
- `HomeMeshBuilder.BuildPlinth` ear-clips the house footprint (concave shapes are supported) into an upward slab with UVs in metres.
- `HomeBuilder` adds a `Plinth` child: concrete material `HomePlinth` from `Assets/World/Textures/Concrete034_Color.jpg`, no collider (so the NavMesh bake ignores it), no shadows. It sits at the house floor level, at most 1 cm below the flat floor, and stays above the ground. It is wired via `HomeRoot.ConfigurePlinth` and toggled with the floors in `ApplyInteriorVisibility`, so it shows only while the shell is hidden.
- Needs a HomeBuilder re-run (M9 BuildAll) to appear. It has not been checked visually, because Unity was not launched.

tools/check.sh --editor (Contracts, Core, Game/Home, Editor/Home): OK.
