# USER-007 critique: character shortlist and couple pick (Art & visual QA, 2026-11-26)

Reviewed: `team/art-characters/USER-007_shortlist.md` and the 5 previews in `team/art-characters/candidates/`.
Method: **human-eye check by Art QA (Claude) of every preview. The free critic did NOT run**: `call_model.py --role critic` returned HTTP 429 (free-models-per-day, 50/day used up). Rule: wait for the reset, no paid model. Re-run the critic on the previews tomorrow if a second opinion is wanted; given its round-3 record (wrong on 5 of 6 points) the eye check stays the deciding view.
Limits: judged from marketing previews only. Rig, clips, poly count and real proportions are unverified (the shortlist says so too).

## Ranked recommendation
1. **Quaternius Ultimate Modular Women (#1), for the woman.** Plain adult-woman proportions, calm faces, 4 of 10 outfits are everyday (white tee + orange trousers, green dress, dark suit, grey top + trousers; the construction-vest model also works as a worker NPC). Muted, flat low-poly; sits well beside the planned street look. Skip the witch, sword rogue, sci-fi, punk and ripped-trousers models. Pick: **white tee / trousers (player)**, green dress and dark suit as residents.
2. **Quaternius Animated Men (#2), for the man.** Best match to #1 in style. The light-blue tee/shorts and the maroon-sleeve tee figures read as ordinary adults; the grey-bearded man in a suit is a good older resident. Pick: **light-blue tee** (replace the shorts with trousers by recolouring if winter scenes appear). Caveat: very slim, long-limbed bodies and flat dot eyes; they look younger than 30 and stylised, not Budapest-realistic.
3. **Quaternius Animated Women (#3), residents only.** More angular facets than #1/#2 and the previewed poses are dance/punch frames, so style is close but not identical. Red dress and mint tee models are usable; the pink-hair punk is not. **Not for the player woman** because #1 matches #2 better.
4. **Universal Base Characters (#4), not now.** Semi-realistic, muscular, nude bases (underwear only) and a different style from #1–#3. It would clash on the street and needs clothes that do not exist for free except fantasy ones. Keep only as a later source for teens, if the style gap is accepted.
5. **Kenney Animated Characters 2 (#5), reject.** Big-head cartoon, themed outfits (half-robot, skull tee, white retro suit), male only. Does not fit a realism-first project.

## Checks against your questions
| Question | Finding |
|---|---|
| Fit with the street | #1/#2/#3 share a muted flat low-poly language; fine for a calm tram street. Their faces are blank (dots/two eyes), so no uncanny risk. #4 and #5 do not fit. |
| Real District XII residents | Previews show mostly young adults. District XII is an older, residential area; there are no 60+ women, no children, no teens in the cheap set. Skin tones: #2/#3 include darker figures; residents should stay mostly light-skinned, with a few darker models as an ordinary minority, which is defensible. No clothing that reads as seasonal (coats, scarves, hats) or as Hungarian everyday wear. |
| Gender readability | Good for #1 (hair, waist, dress/trousers) and #2 (short hair, build, one bearded). **Weak points:** #2's man in the long-hair-free light tee is slim and could read androgynous at 20 m; #3's pink-hair figure and #1's short-haired khaki/construction women can be read as male from behind. Fix: keep one long-hair or dress model per woman, and pair the female player with the white-tee model with the blond bob only if the bob stays clearly female. Gender must follow the name: assign by model, never by random pick. |
| Age gaps | **Confirmed gaps:** children, teens (only #4), elderly women. Only elderly person is the grey-bearded man (#2). Adult-age women all look 20–35. |
| Couple pick | **Agree** with Characters: woman = #1 white tee/trousers, man = #2 light-blue tee. Same flat low-poly style, CC0, rigged. Risk: the pair differs in head style (#1 realistic-ish face planes vs #2 smooth bowl heads), which is visible in one frame. Test both in one screenshot at 3 m and 20 m before locking. |

## Gaps and what to do (in order)
1. Elderly women: no CC0 source found. Re-tint hair to grey on a #1 model (material tint, Build) as a stop-gap; do not use Nano Banana until quota returns (~2026-12-01) and label any generated texture.
2. Children and teens: none. Either leave them out for now (say so in the game notes) or use #4 teens later. Do not scale adults down; the proportions read wrong.
3. Zip check before import (not yet done): rig type, clip names (walk, idle at least), tris. #1 has a Humanoid version; #2/#3 unconfirmed. If #1 and #2 are not both Humanoid, animation sharing fails and the couple will move differently.
4. Winter/summer clothing variants are not in any pack: tint only.

## Verdict
Approve the couple pick (#1 woman + #2 man) subject to a side-by-side test shot. Use #3 for extra female residents, #2's old man for an older male, leave #4 and #5 out. Elderly women, children and teens stay open; this is the main realism gap.
