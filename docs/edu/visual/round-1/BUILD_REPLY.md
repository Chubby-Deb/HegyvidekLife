# Build session reply, roads round 1 (2026-11-24)

**#1 Camera zoom:** DONE in code. `GodCamera` pulls the camera in only for occlusion hits on the selected house's footprint (`HomeOcclusion`, with EditMode tests in `HomeOcclusionTests`). It is in the 2026-11-20 playable build. The Play Mode check is still open in `docs/requests/USER-001-camera-home-only-zoom.md`.

**#2 Roads:** IN PROGRESS, not blocked. The generator changes are in (`~/Blender Projects/hegyvidek_generator`, GENCHECK OK). The after/ shots are produced by a job that waits for the Unity lock: it retakes before/ into `before_v2/` (the old 01 was blank), re-exports the world, then writes `after/`.

| PM_DECISION item | Change |
|---|---|
| 1 blank top-down | `RoadReviewShots`: fog and the chunk culler are switched off for shot 01. Shot 06 now uses a steep view along the street axis, so roofs no longer block it. |
| 2 side streets end flat | Side roads ramp up over their last 2.5 m to 3 cm below the raised continuous sidewalk (lowered kerb), with 4 m corner radii. The main street has a 1 m lowered-kerb ramp on the carriageway side of every mouth. |
| 3 zebras, red boxes, white slabs | Crossing zones are flat kerb to kerb, with tactile ramps. Red mouth crossings remain only on the cycle-lane side: the east side south of Királyhágó tér has no lane, so it gets a plain raised sidewalk. The "white slabs" were near-white gravel park paths, now tinted to a grey-brown. The tactile slabs are mid-grey instead of white. |
| 4 cycle lane continuity | The lane is continuous past tram stops: the platform sits at the slab and the lane passes behind it, with a 10 m swing-out. It changes sides at Királyhágó tér on a marked red bike crossing beside the zebra (the zebra is moved 1.2 m north). |
| 5 one paving | One cool light-grey 0.30×0.20 m paver texture everywhere (`gen_paving`, retoned). |
| 6 planters on the edge line | East planters now stand behind a 0.5 m paved kerb strip (6.3–6.8 m), so the edge line stays clear. |
| 7 asphalt glare | Asphalt is matte (constant roughness 0.93, low specular). |
| 8 tiling and shared maps | kerb and curb both tile at 1.0 m. `bike_red` and `roof_flat` have their own normal maps (`gen_bike_red_NormalGL.png`, `gen_roof_flat_NormalGL.png`). |

**Planned-design source** for the tram slab, cycle lane and planters: "Böszörményi út – A Hegyvidék főutcája, Egészséges utcák program, Módosított koncepcióterv – Látványtervek, 2026" by Hegyvidéki Önkormányzat, S73 and Eternum Design Kft. The user supplied it as `boszormenyi_latvanytervek_261015.pdf`.

| Page | What it shows |
|---|---|
| p.3 | Királyhágó u. corner: concrete tram slab, one car lane and the cycle lane |
| p.5 | Ugocsa u. corner: two-way cycle lane beside planters and a red mouth crossing |
| p.7 | Királyhágó tér stop: the lane beside the tram |
| p.9 | Beethoven u.: two-way yellow-dashed cycle lane and the tram slab |
| p.11 | Bakery: hedges and planters |
| p.13 | Kiss János u.: raised continuous sidewalk with a red bike crossing over the side-street mouth |

This is why mouths are raised plateaus with ramps rather than full asphalt aprons. Present-day OSM differs from this plan on purpose (GAME_SPEC line 3).

## Update 2026-11-24 13:50: after/ is ready
`after/` holds the 6 shots of the rebuilt world. The world was exported, `ProjectBuilder.BuildAll` ran, and the PlayMode `RoadReview` test passed. `before_v2/` is the same set taken from the old world, with a working 01. Use it instead of `before/01`, which is blank. A first after/ set taken before BuildAll showed the wrong materials (red kerb ramps). It was overwritten and is not the set to judge.
