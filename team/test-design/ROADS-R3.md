# Test design: roads round 3 → round 4 (testable items)

Source: docs/edu/visual/round-1/critique_round3.md, PM_DECISION_round2.md, BUILD_REPLY_r3.md. Evidence cards: none (geometry/continuity; real-street facts are in team/art-textures/road-spec.md, which gives no widths, so no width is hard-coded).

## Item by item
| Critique item | Testable? | Test / owner |
|---|---|---|
| Continuity: no gaps/jumps in the street | yes | EditMode RoadContinuityTests Centreline_* (2), Crossings_* (1): world.json stations 0…length, ≤ 4.5 m apart, no jump, slope ≤ 6 %, turn ≤ 8° per step |
| Continuity of the walkable/ground surface along the street | yes | PlayMode Street_CentrelineHasGroundEverywhere… (rays every 1 m, no hole, no step > 0.45 m) |
| Continuity at junctions (Beethoven u. s 409, Királyhágó tér s 612) | yes | PlayMode Junctions_HaveNoHolesAndNoVerticalBreaks… (20 × 18 m grid per junction) |
| Item 4 / round-4 #1: cycle lane swing-out behind the tram stop (shot 09) | partly (mesh) | EditMode LaneEdgeLines_NeverStepSidewaysInARightAngleJog (Category RoadsMesh). **Revised 2026-11-26** (the first version read `bike_red`, which the lane does not use outside crossings, so it could not see the jog and passed). Measured on the exported mesh in Blender: the yellow lane edge moves 2.5 m over ~12 m (worst slope 0.25), the car-lane asphalt edge 2.3 m over ~9 m (worst 0.33), in 3 m segments: a taper, not a right-angle step. **Revised again 2026-12-10** (Change Review 1: it passed when it should fail): limit now 0.5 m/m (9-12 m tapers, 0.2-0.33, still pass) plus a staircase rule (a line that moves, stays flat 1-3 bins = up to 4.5 m, and moves the same way again fails: the right-angle corners of shot 09). The detector is self-tested on synthetic lines (3 tests, no mesh needed: 9 m and 12 m tapers pass, a one-bin step and a staircase of small steps fail). Against the real export the result is unknown until Build runs it; if it goes red, that is the shot-09 jog. The test proves "no step" (limit 0.5 m/m). Whether the taper looks smooth enough is **Art QA's call** (round-4 item 1), not testable as pass/fail without a card for taper length. |
| Item 1 slab/asphalt seam is flush (0.20 m strip) | not reliably | visual → Art QA. A ray test cannot find the seam without the slab edge; `tramSlabHalfWidth` 3.1 is in world.json but the strip position is not. |
| Item 2 Beethoven mouth rounded (4 m radius), car park gravel colour | visual → Art QA (close-up at 12 m height requested by the critique) |
| Item 3 tree pits readable (mulch, dip, frame) | visual → Art QA |
| Item 4 planter plinth, item 6 edges, 8 kerb tiling | visual → Art QA |

## Notes for Build
- `CycleLane_…` uses `SourceMeshes.ByMaterial`; if `world_street.fbx` is not readable it falls back to `WorldColliders.ReadObjects`, which makes the model readable, then restores it and reimports (same as BuildAll). Run it separately (`-testCategory RoadsMesh`).
- PlayMode step limit 0.45 m is a tolerance (kerb 0.30 m + 4 % slope). If a junction fails with a kerb-sized step, tell me the position; I will decide whether the test or the mesh is wrong.

## Results (Build fills in)
| Test | Result |
|---|---|
| Centreline_NoJumpsInPositionHeightOrDirection | PASS |
| Centreline_StationsRunFromZeroToTheStreetLengthWithoutGaps | PASS |
| Crossings_AreInsideTheStreetAndApartFromEachOther | PASS |
| CycleLane_NeverStepsSidewaysInABlockyJog (old name, replaced) | PASS |
| LaneEdgeLines_NeverStepSidewaysInARightAngleJog | PASS (rerun 2026-11-26 20:20 UTC+1, commit b2e7d9a; replaces the blind CycleLane test) |
| Junctions_HaveNoHolesAndNoVerticalBreaksAcrossTheMouth | PASS |
| Street_CentrelineHasGroundEverywhereAndNoVerticalBreak | PASS |

_Run: 2026-11-26, hive Build (build-mwxhrczj), commit after 1fb37bf. EditMode 4/4, PlayMode RoadsSurface 2/2. NOTE: CycleLane_NeverStepsSidewaysInABlockyJog (old name, replaced) was expected RED (known jog in shot 09) but PASSES: either the round-3 export already tapers the lane within 0.35 m per 0.5 m, or the test does not see the jog. Needs Test Designer / Art QA to compare with shot 09 before it counts as proof. No kerb-sized step failure, so the uncalibrated 0.45 m tolerance did not trigger._
