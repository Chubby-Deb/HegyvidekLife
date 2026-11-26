# USER-001: camera zooms in only at the player's own house

**From:** the user, 2026-11-18. Relayed verbatim by the edu PM session: "Remove zooming on every building and only zoom on the house the player possesses."

**Status:** DONE (verified 2026-11-25 in the built player by the playable stage; see docs/INTEGRATION_LOG.md "Playable stage, USER-001 verification").

## Cause
`GodCamera.PlaceCamera` pulled the street camera in whenever any collider on `Layers.Buildings` lay between the pivot and the camera. That layer covers every building prism and the tree trunks, so the view kept zooming in near every building.

## Change
- `GodCamera.PlaceCamera` now keeps only sphere-cast hits whose point lies on the selected house's footprint, using `HomeOcclusion.IsOnFootprint`. The footprint is `IWorldData.SelectedHouse.Footprint` in world XZ, with a 1.0 m wall margin.
- The hit buffer was raised from 8 to 16 so that the home can't be crowded out of the buffer.
- Home view, `HomeViewSwitch` and `FocusHome` are unchanged.
- Unit tests: `Assets/Scripts/Tests/EditMode/Project/HomeOcclusionTests.cs`.

## Verification, for the next integration pass (needs Unity)
1. Run the EditMode tests: `HomeOcclusionTests` must be green.
2. In Play Mode, orbit and pan along the street past several other buildings, including the Town Hall. The camera distance must not drop at buildings other than the home. Trees must not trigger it either.
3. With the home between the pivot and the camera, the camera must still pull in. Zooming onto the home must still enter home view.
4. Record the result in docs/INTEGRATION_LOG.md, then mark this file DONE.

## Verification result (2026-11-25, playable stage)
- EditMode 124/124 (HomeOcclusionTests green).
- Bug found and fixed: the player's house prism is not on `Layers.Buildings` (`WorldColliders.SplitSelected` moves it to
  the shade collider and the shell's `ShellClick` collider on `Layers.Interactable`), so the home never pulled the camera
  in. `GodCamera.PlaceCamera` now also casts against the enabled collider of the `HomeShell`-tagged shell
  (`GodCamera.HomeOccluder()`, looked up again every 2 s while missing) and accepts that hit; other hits on the shell's
  layer are ignored.
- Built-player smoke (`PlayerSmokeCheck.OcclusionProbe`, `-smoke`): camera behind 8 other buildings along the street kept
  its full distance (8/8, ratio 1.00); behind the player's house it pulled in (ratio 0.07 at 50 m). Shots
  `Logs/smoke/smoke_06_user001_other_building.png`, `smoke_07_user001_home_occludes.png`. 0 errors.
