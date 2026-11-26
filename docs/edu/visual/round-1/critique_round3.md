# Roads round 3: critique (Art & visual QA, 2026-11-26)

Method: critic nvidia/nemotron-3.5-super-vl:free on shots 01–04 (round-2 `after/` vs round-3 `after_r3/`), then a human-eye check of ALL of `after_r3/` 01–11. The critic was unreliable this round: it said "no edge strip" and "tree pit unchanged" where the close-ups 07, 10, 11 show a granite edge strip, and it saw "orange blocks" in the overview (they are the red bike crossings). Its output on 05–11 timed out (free-tier slowness), so those rest on the human-eye check. Where they disagree, the verdict below follows the image. Pairs: `pairs_r3/` (left = round 2, right = round 3).

## Round-2 items

| # | Item | Verdict | Where and why |
|---|---|---|---|
| 1 | Tram slab / asphalt seam | **FIXED** | 07, 10, 11: a flush grey granite strip separates slab and asphalt, and the zebras run across it. (Critic: "not fixed", wrong.) |
| 2 | Beethoven u. corner | **PARTLY; pushback accepted for the dark patch** | 06: the dark patch is a crisp-edged shadow that matches the building outline, not asphalt. Accepted. The side-street mouth at the bottom right of 06 is still a square-cut rectangle with a hard corner, and the radius is hard to read at that height. 05 shows the side streets with flared mouths. |
| 3 | Tree pits | **PARTLY** | 02: the flat dark square is gone; there is now a thin granite frame. Inside it the soil or mulch does not read (the frame looks empty and flush with the paving). In 09 the pit is only a hairline outline. |
| 4 | Planter base gap | **FIXED** | 10, 11: the planters stand on a granite plinth with no gap. |
| 5a | Grey slab in the overview | **Pushback accepted, small note** | 01: the large pale-grey rectangle south of the street is the Beethoven u. car park, tagged `fine_gravel`. Fine. It is still drawn the same grey as concrete, so it reads as a slab. A gravel tone would show the tag. |
| 5b | Road-width "kink" | **Pushback accepted** | 01 and 05: the narrowing sits at Királyhágó tér, where the building lines move and the plan changes the cross-section. The change is visible in 05 at the junction. |
| 6 | Tram-stop and sidewalk edges | **FIXED** | 02: the platform has a granite edge stone and the sidewalk meets the grass with a clean edging line. |

## Round-1 points that were still unverified
- **4 Cycle lane:** PARTLY. It is one continuous lane with bike pictograms, red crossings and defined ends (07, 08, 11). 08 ends at a zebra, 11 shows a clean red patch. **Known defect confirmed in 09:** behind the tram-stop platform the lane steps sideways in a blocky jog with right-angle corners instead of a smooth taper. This is not realistic.
- **8 Kerb tiling / texture reuse:** FIXED. 10 and 11: kerb, plinth and paving read at one scale. The red bike surface is a distinct texture, not recoloured asphalt.

## Verdict
Roads are close to done. 4 of 6 round-2 items are fixed or accepted as pushbacks; 2 are partly done; the cycle lane has one visible defect.

## Round 4 (at most 3, realism first)
1. **Cycle-lane jog in 09.** Replace the stepped swing-out behind the tram-stop platform with a smooth 10 m taper (curved edge, no right angles), keeping kerb and marking continuous.
2. **Tree pits.** Make the pit readable: visible mulch or gravel infill (or a grating), a slight dip, and a small kerb or frame upstand. Check 02 and 09.
3. **Beethoven u. mouth.** Round the bottom-right corner of the side-street mouth (4 m radius) and give a close-up at about 12 m height to prove it. Optional, same pass: colour the car park as gravel, not concrete grey.
