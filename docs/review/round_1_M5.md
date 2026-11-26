# Review round 1: M5 fixes

## 1. [high] God camera goes inside other buildings after USER-001: FIXED in code (Play Mode check pending)
Root cause: `GodCamera.PlaceCamera` ignored every non-home occlusion hit and nothing else kept the camera out of building
volumes. A plain `Physics.CheckSphere` (as the finding suggested) is not enough: building colliders are non-convex
MeshColliders, so an overlap test only sees points within the radius of a wall, not a camera deep inside a 10-20 m block.
Change (Assets/Scripts/Game/CameraInput/GodCamera.cs):
- New `CameraClearance` static class: `IsInsideBuilding(p, r)` = CheckSphere on `Layers.Buildings` OR a downward ray from
  p+200 m finds a building surface above p (roof, slab, balcony, eave); `RoofAbove(p, out y)` gives the top surface.
- PlaceCamera: `endInside = IsInsideBuilding(pivot + back*distance, 0.5)`. When true, every sphere-cast hit counts and the
  nearest face wins (pull-in to wanted - 0.5). When false, only home hits count, as USER-001 wants (a building between the
  pivot and a camera standing in the street still causes no zoom-in).
- The occlusion smoothing never leaves the camera inside a building: if the lerped distance is inside one, it jumps to the
  target (avoids a few frames inside while pulling in, or while easing out through a building between pivot and street).
- Final safety net (street view only): if camPos is still inside a building (2 m minimum pull-in behind the near face),
  raise it to roof + groundClearance.
- tools/check.sh (Contracts, Core, CameraInput): OK.
Not done here (needs Unity, or folders M5 does not own): the regression test/assert in
`Assets/Scripts/Tests/PlayMode/ScreenshotTests.cs` (M9), re-running the Screenshots category, reviewing shots 05 and 10,
and rebuilding Builds/HegyvidekLife.app. Requested in docs/requests/M5.md (item 3).
Optional item 3 (fade non-home buildings on the line of sight): not done; the street buildings are one merged FBX mesh, so
per-building fading would need M2 to split renderers.
