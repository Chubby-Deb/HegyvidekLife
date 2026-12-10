# EDU-3 street objects: critique (Art & visual QA, 2026-12-08)

Looked at all 6 `docs/edu/visual/round-1/edu3_*.png` by eye. Critic (`--role critic`, Nemotron VL free) ran on `grass_after` and `yard_storm`; the third call (`attractants_after`) failed with a network read error. The critic saw only single images, so it could not judge change. Its two useful points (blocks read as abstract geometry; add labels) match my own view; its remark about a "blue flow line" on `grass_after` is wrong (that line is only in `yard_storm`). Verdict follows the images.

## Is standing on the pavement acceptable?
**Yes for now, with a condition.** In the frames the pavement is a continuous grey surface and the objects sit on it without z-fighting or floating; nothing looks broken. Realism cost: a grass strip, a barrel and a fruit pile on paving in front of a facade read as props left on the footpath, not as a garden. That does not teach "your plot", and the owner's realism rule (CHARTER) is bent. Accept it as a placeholder **only if** it is marked as such in the request/status and the garden polygons are queued. Cheap mitigation now: give each object a visible edge so it reads as a bed, not a mat (see fixes 1-2).

## Clarity (what a student sees)
- **Grass strip: works partly.** `grass_after` shows flower dots (yellow, white, violet) and black insect specks on the strip; this is the clearest state change. But the slab is a flat, untextured green box, the dots are very small at this camera height, and the before frame shows the same slab with no dots at all, so the contrast is only visible if you zoom in. Mow-all vs mosaic vs leave must look different: the shots only show one state.
- **Yard and gutter: weakest.** The dark slab before the storm is an unexplained black rectangle. In `yard_storm` it turns blue (water) and a blue line runs south, but the line stops in the middle of the pavement: **no drain, grate or end point is visible**, so "flow to drain" is not shown. The barrel is a dark-green cylinder half hidden under the character; at this size it looks like a bin, not a rain barrel, and no fill level is visible.
- **Boar attractants: not readable.** A small dark-green box with five red dots, identical in `attractants_before` and `attractants_after` (no turf rooting, no tracks visible in the delivered frame). A student cannot tell fruit from green waste from a pet bowl, nor see a consequence. This is the main gap against the request's "world changes, not text".
- **Interaction affordance.** The green ring/icon over the character and the blue ring are readable and consistent; the small music-note-like glyph on the grass frame is unexplained (looks like a sound icon, not a gardening action). No radial menu is shown in any shot, so action wording could not be judged.
- **Camera.** All shots use the same top-down view with a large lamp-post foreground and tram wire cutting the left third; it hides the street and has been in every frame since round 1. Use a camera with no pole in front.

## Fun / learning notes
- State change by day is invisible in single frames; add a small 3-step visual language: grass height + flower density + insects, water depth + flow, and rooted ground.
- No label or evidence hover is shown on the objects. Hover with the state words and card ids is promised in §2.1; confirm it works at the pole-free camera.
- Neutral colours: green for grass, blue for water look "good" by convention; the dark slab is the only "unknown". Keep colours neutral so nothing says "right choice" (CHARTER 1.3).

## Concrete fixes for Build (ordered by value)
1. **Drain:** put a visible drain grate at the end of the blue flow line and show the water reaching it; fall back to a short label if no model exists.
2. **Edging:** add a 10 cm kerb or soil border to grass strip, yard patch and attractant spot so they read as beds on paving.
3. **Rain barrel:** use a recognisable barrel (ribbed cylinder, downpipe link, visible level 0/½/full) and place it so the character does not cover it.
4. **Attractants:** three distinct small props (fruit pile with red/yellow dots, green-waste heap, bowl) plus **visible rooted turf and tracks** after a boar night; show a before/after pair for it.
5. **Grass states:** deliver three shots (mowed, mosaic, left) with larger flower heads; scale insect particles up ~2x.
6. **Evidence frames:** the next test shot per object must show the "before" and "after" from the same camera and state (blind comparison, QA rule). Current pairs use a different camera (facade vs cutaway).
7. **Camera:** move out of the lamp-post line for QA shots.
8. **Unexplained icon:** the note-like glyph on the grass frame needs a tooltip or removal.
9. **Longer term:** garden polygons so the plot is visibly grass/soil, not paving; until then the strip should be drawn as an inset bed.

## Verdict
Function is in; legibility is not yet. Pavement placement is acceptable as a temporary state. Highest-value fixes: drain end point, rooted-turf visual, barrel and attractant props, pole-free camera.
