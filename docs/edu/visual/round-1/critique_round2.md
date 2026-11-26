# Roads round 2: critic results (2026-11-24)

Critic: nvidia/nemotron-3.5-super-vl:free (OpenRouter, vision), one call per camera position with the before and after images (1024 px). Gemini was out of quota. Shots 02 and 04 failed upstream first time (503 / no output); re-run 2026-11-25 with the same critic, before + after images (1024 px JPEG), same prompt style. Art & visual QA added a human-eye check of the after images (marked QA) because this model mislabels sides and misses things. Judged against PM_DECISION.md points 1-8.

## PM summary
- Fixed: 1 (overview renders), 3 (zebras kerb to kerb, red boxes gone), 5 (one cool-grey paving, continuous kerbs), 6 (planters behind the kerb), 7 (matte asphalt). Each was confirmed in 2 or more views.
- Partly: 2 (aprons present at Királyhágó tér; Beethoven u. corner still a sharp 90° with no radius).
- Not judged: 4 (cycle-lane continuity), 8 (tiling). Shot 04 now shows the lane on the right as a dashed-yellow strip behind a low kerb, continuous to the far junction (critic said "left": wrong side). Still needs a close-up shot to confirm the lane surface, its ends and the kerb tiling.
- Shot 02 (re-run): no carriageway, planters or cycle lane in frame (curved tram stop at the Alkotás end), so 4 and 6 are NOT a fault there. QA: planters/cycle lane absent in this view, to be checked where the street widens.
- New (from 02/04 re-run): flat dark square under the tree trunk in 02 (tree pit as a plain quad, no grating or kerb); tram slab and dark asphalt meet with no kerb or joint in 04 (also 03, 05); QA: tram slab surface has a large blotchy texture.
- New: hard seam between tram slab and asphalt with no transition (03, 05); planter base gap (03); dark asphalt patch over paving at Beethoven u. (06); untextured grey slab south of the street (01); road width kink at a central junction (01).

## 01_topdown_whole_street
1. Blank overview: **FIXED** — Image 2 shows the full street; no culling or camera clipping.
2. Junction aprons, corner radii, lowered kerbs: **CANNOT JUDGE** — not resolvable at overview scale.
3. Zebra crossings kerb-to-kerb; stray red boxes/detached slabs: **CANNOT JUDGE** — markings too small to verify.
4. Continuous cycle lane with defined ends: **CANNOT JUDGE** — lane not separable from road at this resolution.
5. Single sidewalk paving; continuous kerbs; missing right sidewalk: **CANNOT JUDGE** — paver materials not visible.
6. Planters behind continuous kerb: **CANNOT JUDGE** — planter positions indiscernible.
7. Matte asphalt (no specular glare): **CANNOT JUDGE** — orthographic top-down view shows no shading cues.
8. Kerb tiling consistency; no asphalt map reuse on bike lane/roof: **CANNOT JUDGE** — texture detail invisible.

New road problems visible in image 2:
- Large untextured grey rectangular slab south of the main street, left of centre.
- Main road width shifts/kinks at the central side-street junction.
- Side streets terminate as sharp T-intersections with no visible apron or corner radius.

## 02_street_alkotas_end (re-run 2026-11-25)
Critic: 1 FIXED (renders). 2 CANNOT JUDGE (no junction in view). 3 FIXED (zebra kerb to kerb, clean). 4 NOT FIXED per critic, but no carriageway/cycle lane is in this view: CANNOT JUDGE. 5 FIXED (cool-grey pavers, continuous kerb). 6 NOT FIXED per critic (no planters in view): CANNOT JUDGE. 7 FIXED (matte). 8 FIXED per critic, weak (it only compared roof and road colours).
QA notes: tree trunk stands on a flat dark-blue square (tree pit); slab-to-sidewalk edge at the stop is a hard line; sidewalk paving left of the tree has a ragged edge at the grass.
Original 503 error: {'status': 'ERROR', 'http': 503, 'body': '{"error":{"message":"Provider returned error","code":503,"metadata":{"raw":"{\\"error\\": {\\"message\\": \\"content safety screening is temporarily unavailab

## 03_street_house_ugocsa
1. CANNOT JUDGE (shot 01 not shown).
2. CANNOT JUDGE (no side streets visible).
3. FIXED: Distant crossing spans kerb to kerb; no red boxes or detached slabs visible.
4. FIXED: Right asphalt lane is continuous through this view.
5. FIXED: Uniform cool-grey pavers on both sidewalks with continuous kerbs.
6. FIXED: Right planter sits behind a continuous kerb, clear of the white edge line.
7. FIXED: Asphalt surface is matte.
8. CANNOT JUDGE (roof not visible; kerb tiling unresolvable).

New problems:
1. Hard seam between central tram slab and right asphalt lane lacks a kerbed transition.
2. Right foreground planter base shows a visible gap against the sidewalk paving.
3. Distant zebra crossing appears as a flat decal rather than integrated geometry.

## 04_street_upper_end (re-run 2026-11-25)
Critic: 1 FIXED. 2 CANNOT JUDGE (junction far). 3 FIXED (far zebra, no artefacts). 4 FIXED (lane runs foreground to junction; critic wrote "left", it is on the RIGHT: QA confirms continuity). 5 FIXED (pavers, kerbs both sides). 6 FIXED (planters behind kerb, QA confirms lavender planters clear of the white line). 7 FIXED (matte; QA agrees). 8 FIXED per critic, weak.
Critic's new problems: carriageway now dark vs. light slab (real: hard seam, no kerb); "black railing missing" (WRONG: the fence is on the right). QA adds: yellow dashes are correct (planned design p.9 shows a yellow-dashed two-way lane); the clipped hedge blocks look like plain boxes.
Original failure: no output

## 05_junction_kiralyhago_ter
1. Overview shot 01 blank: CANNOT JUDGE.
2. Side streets/junction aprons: FIXED. Corner kerb radii visible where side streets meet the main road.
3. Zebra crossings: FIXED. Stripes span kerb to kerb; stray red boxes replaced by painted crossing markings.
4. Cycle lane: CANNOT JUDGE.
5. Sidewalk paving: FIXED. Uniform small cool-grey pavers; continuous kerbs on both sides.
6. Planters: FIXED. Trees sit behind the kerb line; no overlap with edge lines.
7. Asphalt glare: FIXED. Surface appears matte.
8. Kerb tiling/asphalt maps: CANNOT JUDGE.

New road problems visible in image 2:
1. Dedicated cycle lane not visible; asphalt carries traffic markings only.
2. Left sidewalk terminates abruptly at the frame edge.
3. Visible seam where the tram slab meets the asphalt at the crossing threshold.

## 06_junction_beethoven
1. CANNOT JUDGE (this is shot 06, not overview 01).
2. PARTLY / bottom right apron visible but corner kerb radius appears missing.
3. FIXED / center zebra spans kerb to kerb; stray red boxes removed.
4. FIXED / left lane continuous through this frame; no break visible.
5. FIXED / cool-grey pavers and continuous kerbs visible both sides.
6. FIXED / left planters sit behind kerb; no white line overlap.
7. FIXED / asphalt surfaces appear matte.
8. CANNOT JUDGE / kerb tiling and roof texture reuse unresolvable at this resolution.

New problems:
- Bottom right side street meets sidewalk with a sharp 90° corner, no kerb radius.
- Yellow dashed lines on left lane end abruptly at frame bottom without defined terminus.
- Bottom right dark asphalt patch overlaps sidewalk paving without edge kerb.

