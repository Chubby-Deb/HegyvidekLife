# USER-007 shortlist: CC0 animated characters for District XII residents

Date 2026-11-26. Author: Characters (hive). Reviewer: Art QA (pending). Scope: choices only; nothing downloaded into `Assets/`
(Build imports). Licence read from each pack page on 2026-11-26. Previews saved in `candidates/`.
Not yet verified: the actual zip contents (poly count, rig, clip names); the pack pages' download links are script-driven, so the
zips were not fetched this round. Build/Characters should open each zip before import.

## Shortlist (5)

| # | Pack | Licence | URL | Preview | Fits |
|---|---|---|---|---|---|
| 1 | Quaternius **Ultimate Modular Women** (10 women, 24 animations, 4 swappable parts each, humanoid-rig version, FBX/glTF/Blend) | CC0 (page: "License CC0") | https://quaternius.com/packs/ultimatemodularwomen.html | `candidates/quaternius_modularwomen.jpg` | Adult women in everyday clothes (white tee, green dress, trousers, suit). A few fantasy/sci-fi outfits to skip. Best fit for the female player and female residents. |
| 2 | Quaternius **Animated Men** (4 men, many animations, FBX/OBJ/Blend) | CC0 | https://quaternius.com/packs/animatedmen.html | `candidates/quaternius_animatedmen.jpg` | Casual young men plus an elderly bearded man in a suit: covers male player and an older male resident. Same flat low-poly look as #1/#3. |
| 3 | Quaternius **Animated Women** (4 women, many animations) | CC0 | https://quaternius.com/packs/animatedwomen.html | `candidates/quaternius_animatedwomen.jpg` | Matching sibling of #2 for more female residents. Contents not inspected beyond the preview. |
| 4 | Quaternius **Universal Base Characters** (6 bodies: superhero/regular/teen, male + female, 20 hairstyles, Humanoid rig; ~13k tris; works with Universal Animation Library, 120+ clips, also CC0) | CC0 | https://quaternius.com/packs/universalbasecharacters.html ; animations https://quaternius.com/packs/universalanimationlibrary.html | `candidates/quaternius_universalbasecharacters.jpg` | Only candidate with teen proportions and varied skin/hair; best animation set. But bodies are semi-realistic and nude bases: need clothes (its outfit pack is fantasy-only, `candidates/quaternius_modularcharacteroutfitsfantasy.jpg`). Style clashes with the flat low-poly pack. Free "Standard" zip; shader customisation is in the Source tier (paid), not needed. |
| 5 | Kenney **Animated Characters 2** (4 characters; sibling packs 1 and 3) | CC0 (preview states CC0 1.0) | https://kenney.nl/assets/animated-characters-2 ; mirror https://opengameart.org/content/animated-characters-2 | `candidates/kenney_animated-characters-2_preview.png` | Cartoon, big-head style, mostly male, themed (zombie-like, retro). Weakest fit for realistic residents; fallback only. |

Not found/verified: a CC0 pack of children or elderly women. Searched Quaternius and Kenney only; gap stays open (see below).

## Best pick for the couple (USER-009)
**Woman: Ultimate Modular Women (#1), the green-dress or white-tee/trouser model. Man: Animated Men (#2), the light-blue tee or green-hoodie model.**
Reason: all CC0, one flat low-poly look, everyday clothing, rigged and animated out of the box, no extra clothing work.
Gender-by-name (USER-008) is then simple: women from #1/#3, men from #2; the elderly man covers older male residents.

## Risks and gaps
- Skin tones: #2 and #1 include a few; Hungarian residents should mostly use the light-skinned models.
- Missing: children, teens (only in #4), elderly women, seasonal clothing (coats, hats). Options: recolour textures (Nano Banana is out of quota?—not checked), or tint materials in Unity (Build), or pair #4 for teens.
- Rig mismatch: #1 has a humanoid-rig version; #2/#3 rig not confirmed. If both are Unity Humanoid, animations can be shared; otherwise use each pack's own clips.
- Licence file must be copied beside each imported asset and a row added to `docs/ASSETS.md` at import (Build).

## Next
1. Art QA critique of the previews (reviewer != author).
2. Next queue item: download the zips for #1 and #2 into `candidates/` (outside `Assets/`), check rig/clips, then hand the import to Build via god.

## Addendum: zip actually opened (2026-11-26)
**Quaternius Ultimate Animated Character Pack** (CC0, 52 characters, FBX/OBJ/Blend, animations embedded per FBX, 48 MB):
https://opengameart.org/content/animated-characters-pack · preview `candidates/quaternius_ultimate-animated-character-pack_preview.png`.
Downloaded and inspected outside the repo (`hive/agents/characters-mwxhre5f/dl/`). Contains matched male/female pairs for residents:
Casual (3 variants), Casual_Bald, Doctor young/old, OldClassy (elderly), Suit, Worker, Chef. Clips are baked into each FBX
(e.g. Walk_Carry, Shoot_OneHanded; full clip list not checked); skeleton has Hips (not Mixamo-named).
Fit: fills the elderly + occupation gap, same-author pairs make gender-by-name trivial. Against: chibi proportions, **black faces with
white eyes** (reads as a silhouette, not a person), fantasy filler (52 incl. orcs, zombies). Use only the ~20 civilian models;
the owner should see the preview before choosing between this chibi style and the realistic-ish proportions of #1/#2.
Owner-only choice (style): chibi civilians (#6, full age range) vs flat low-poly adults (#1/#2, no elderly women/children).
