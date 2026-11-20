# Round 1 roads: PM decision on the Gemini critique (2026-11-18 18:45)

Critic: Gemini 4 Hydrogen XHigh via tools/ext/gemini_task.sh. Source: `critique.md` (screenshots in `before/`).

**Correction to the critic's frame:** the game models Böszörményi út in its **planned, greened state** (GAME_SPEC line 3).
The central tram slab, the cycle lane and the planters come from the planned redesign. Present-day OSM tags
(`cycleway:both=no`, asphalt over the tracks, 2 car lanes) describe today's street, so critic fixes #1, #2, #4 (deleting the cycleway)
and #8 (parking) are REJECTED as written. They stay open only if the build session cannot point to the planned-design source
for those elements. In that case it must say so, and present-day OSM wins.

**Accepted (continuity and consistency, independent of plan vs. present), in this order:**
1. Overview shot 01 is blank (street culled or camera clipping), so whole-street continuity cannot be checked. Fix the camera/culling first.
2. Side streets end flat against unbroken sidewalks (Királyhágó tér, Beethoven u., Ugocsa u.). Add junction aprons, corner kerb radii and lowered kerbs.
3. Zebra crossings stop short of a kerb or cover only the tram slab. Span them kerb to kerb; remove the stray red boxes and the detached white slabs on the grass/sidewalk.
4. The cycle lane breaks: its stub tapers into the kerb past the crossing (shot 02) and it jumps across the tramway at Királyhágó tér (05). Make it one continuous lane on one side, with defined ends.
5. Sidewalk paving mixes warm-beige brick, large beige-grey squares and grey asphalt. Use one paving per the photos (small cool-grey pavers; OSM `sidewalk:both:surface=paving_stones`) with continuous kerbs on both sides, including the missing right sidewalk in shot 04.
6. Planters overlap the white edge line (03, 04). Move them behind a continuous kerb.
7. Asphalt specular glare (03, 04): make it matte.
8. Kerb/curb tiling mismatch (1.2 m vs 1.5 m) and asphalt maps reused on the bike lane and roof (Textures review).

Round 2 = the same 6 shots in `after/`, then the critic again, judging against this decision and the planned-design source.
