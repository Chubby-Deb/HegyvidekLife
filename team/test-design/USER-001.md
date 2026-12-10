# Test design: USER-001 (camera zooms only at the player's own house)

Owner words (2026-11-18): "Remove zooming on every building and only zoom on the house the player possesses."
Evidence cards: none (a behaviour request). Request file: docs/requests/USER-001-camera-home-only-zoom.md. Verified once by hand in the built player (INTEGRATION_LOG "Playable stage, USER-001 verification"); these tests make it repeatable.

## Acceptance criteria → tests
| Criterion | Test | Kind |
|---|---|---|
| Existing: hit inside/near footprint counts, another building ignored, missing footprint never counts | HomeOcclusionTests (4, already there) | EditMode |
| A concave (L-shaped) home: a hit in the notch beyond the wall margin is another building | HomeOcclusionEdgeTests.ConcaveFootprint_* (3) | EditMode |
| Winding order of the footprint does not matter | WindingOrderDoesNotChangeTheDecision | EditMode |
| The 1.0 m wall margin is inclusive at 1.0 m and excludes 1.05 m; corners use true distance | WallMargin_*, Corner_* | EditMode |
| Hit height never matters; zero margin = polygon only; a neighbour 2 m from the home is ignored | HitHeight_*, ZeroMargin_*, NeighbouringWall_* | EditMode |
| In the street scene the camera keeps its distance behind other buildings and trees (≥ 90 % of 30 m at every 25 m along the street, both sides) | CameraHomeOnlyZoomTests.OtherBuildings_NeverPullTheStreetCameraIn | PlayMode |
| With the home between pivot and camera the camera pulls in (8 directions, closest < 90 %) | CameraHomeOnlyZoomTests.PlayersHouse_PullsTheStreetCameraIn | PlayMode |

| Close zoom anywhere away from the home never switches to home view; the same zoom at the home does (OI-29, added 2026-12-10) | HomeViewOnlyAtHomeTests (2) | PlayMode |

EditMode 9 new tests, PlayMode 4. **OI-29 verification status:** the first 11 tests PASSED in Build's run 2026-11-26 (results below), so the camera half was verified; Change Review 1 flagged it unverified because no STATUS line named OI-29. The 2 new tests cover the other half (home-view entry) and have not been run yet. Positions where the camera end point lies inside a building are skipped on purpose: GodCamera stops in front of that face by design (comment in `PlaceCamera`).

## Not testable here (Art QA / owner)
Whether the zoom *feels* right when orbiting; home-view entry by zooming onto the house (covered by the built-player smoke, not by these tests).

## Run
`tools/unity.sh editmode -testFilter HL.Tests.EditMode.Requests.User001` and `-runTests -testPlatform PlayMode -testCategory User001`.

## Results (Build fills in)
| Test | Result |
|---|---|
| ConcaveFootprint_HitInsideBothArmsCounts | PASS |
| ConcaveFootprint_HitInTheMissingBlockBeyondTheMarginIsAnotherBuilding | PASS |
| ConcaveFootprint_HitInTheNotchWithinTheMarginOfTheInnerWallCounts | PASS |
| Corner_UsesDistanceToTheVertexNotABoundingBox | PASS |
| HitHeight_NeverChangesTheDecision | PASS |
| NeighbouringWall_MoreThanTheMarginFromTheHomeIsIgnored | PASS |
| WallMargin_IsInclusiveAtExactlyTheMarginAndExcludedJustBeyond | PASS |
| WindingOrderDoesNotChangeTheDecision | PASS |
| ZeroMargin_MeansInsideThePolygonOnly | PASS |
| OtherBuildings_NeverPullTheStreetCameraIn | PASS |
| PlayersHouse_PullsTheStreetCameraIn | PASS |

_Run: 2026-11-26, hive Build (build-mwxhrczj), commit after 1fb37bf. EditMode 9/9, PlayMode 2/2. Two fixes to run it: [Category] renamed USER-001 → User001 (NUnit rejects '-' in category names); OtherBuildings_* now skips street positions whose full-distance end point (with pitch) is inside a building by GodCamera's own rule (CameraClearance.IsInsideBuilding: wall within 0.5 m OR a roof above). Before, it only skipped a 1 m wall sphere and failed at 15 positions where GodCamera stops in front of a building row by design (endInside). ≥10 positions still tested._
