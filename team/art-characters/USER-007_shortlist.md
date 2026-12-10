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

## Update 2026-11-26 (god's go: zip check, couple shot, age gaps)
**Blocked: Quaternius Drive zips.** Modular Women (#1), Animated Men (#2), Animated Women (#3) are hosted on Google Drive folders; every
file returns "Quota exceeded" (checked FBX and License.txt, 2 URL forms). Not bypassed. Folder ids for Build/owner to click by hand:
Modular Women `1720N9IGyQHXYvtvZJzazhxtTTlz-y2Vf` (has a "Humanoid Rigs" folder), Animated Men `17LibivOaUidsQhSkcxP3YYvDr0n7wIwu`
(Male_Casual/LongSleeve/Shirt/Suit + Smooth_ variants, 8 FBX), Animated Women `1c13R--fMqdR6r2MRlcKKsbPky0__T-yJ`
(Female_Alternative/Casual/Dress/TankTop + Smooth_, 8 FBX). Each folder has License.txt (CC0 per pack page). Rig/clips of these stay **unverified**.
No side-by-side couple render: Blender is not on the PATH (only Blender.app present, not driven) and #1/#2 files are not downloadable.

**What I could verify (files in `candidates/`, outside `Assets/`)**
| Source | Licence | Rig / clips (read from file) | Files |
|---|---|---|---|
| Quaternius Ultimate Animated Character Pack, 14 civilian FBX | CC0 (OpenGameArt page; no licence file in zip) | clips baked in each FBX; skeleton has Hips; clip list only partly read (Walk_Carry, Shoot_OneHanded seen) | `candidates/quaternius_ultimate_animated/` Casual 1-3 M/F, OldClassy M/F (elderly), Suit M/F, Worker M/F, Doctor old M/F |
| **Gobkit** civilians (new; chibi, big heads, hair/clothes carry gender) | **CC0 1.0** (api + itch page) | all 13-joint shared skeleton; clips `Idle Walk Run Attack Death Hit Special` (capital, 30 fps), one atlas texture each; facing +Z | `candidates/gobkit/`: GrandmaShopper (elderly woman), Schoolkid, Schoolboy, Schoolgirl, BackpackPupil, BallKid, PinwheelGirl, TeddyGirl (children), Student, OfficeLady, Cashier, MarketVendor, Waitress, ClassTeacher; preview `candidates/gobkit_preview.jpg` |
| Gobkit fauna (same licence, clips `idle attack dead walk`, 16 joints) | CC0 1.0 | verified | `candidates/gobkit/` WildBoar, Fox, Squirrel, Hedgehog, Bee. **Useful to Reality/Build for the ecology layer** (boar, fox, pollinator) |

Gobkit also lists more civilian sets (office, school staff, restaurant, medical, farm, construction, police) at https://gobkit.com/api/free ;
all CC0, direct .glb, no login. Wide fit for residents of every age. Limit: one chibi style, 13-joint skeleton, not Unity Humanoid-mapped yet.

## Import list for Build (proposed; Build decides; nothing here is in Assets/)
1. **Residents, all ages, both genders (chibi style, single coherent set):** `candidates/gobkit/*.glb` civilians above. Import glTF
   (Unity needs a glTF importer; or convert to FBX in Blender), one skeleton -> one Animator controller with `Idle/Walk` (+`Run`).
   Gender by name (USER-008): women = GrandmaShopper, OfficeLady, Cashier(?), Schoolgirl, PinwheelGirl, TeddyGirl, Waitress; men = Schoolboy, Student(?), BallKid(?); check each model visually before mapping (some are ambiguous at distance).
2. **Alternative residents/couple in the less chibi flat style:** Quaternius Ultimate Animated Pack FBX in `candidates/quaternius_ultimate_animated/` (M/F pairs, elderly included, black faces).
3. **Couple (USER-009):** god/Art QA ranked Modular Women white-tee + Animated Men light-blue tee, but their zips are not obtainable (Drive quota). Options (owner/god): (a) wait for the quota to reset and re-fetch; (b) owner downloads the two Drive folders by hand; (c) take the couple from the Quaternius Ultimate pack (Casual_Female + Casual_Male, same author, same rig, so they match side by side) or Gobkit.
4. Licence file beside every import and a row in `docs/ASSETS.md`.

## Not done
Side-by-side render; Humanoid-rig check of #1; 20 m gender readability test (needs Unity or Blender; Build/Art QA). Teen (non-chibi) and a non-chibi elderly woman still unsourced; Universal Base Characters (#4) has teen bodies but nude bases.

## Decision 2026-12-08 (owner: "neither, keep searching; everyone from one realistic pack; implement, don't ask")
Searched again (CC0 + realistic + all ages + one pack): **no such pack exists.** The only all-age sets found are chibi (Gobkit, Quaternius Ultimate) or
paid/unclear-licence (City People Mega-Pack: licence unconfirmed, sold on Fab, not usable). Quaternius Universal Base Characters has teens but nude bases and no children.
**Plan (one pack for everyone): Quaternius Ultimate Modular Women + Ultimate Modular Men (+ Animated Men/Women), flat low-poly adults, same author/style as the couple.**
- Residents = adults of both genders, gender by name from these two packs (USER-008 mapping: women pack / men pack).
- Age variety by Build via material tint: grey/white hair colour for elderly. Teens/children: NOT in the pack; use scaled-down adult (0.75 / 0.6) only if the owner accepts it, else leave out of v1.
- Chibi Gobkit/Ultimate files in `candidates/` are now fallback only; do not import.
Still blocked: Modular Women/Men and Animated Women/Men zips on Google Drive ("Quota exceeded", re-tested 2026-12-08). Owner/Build must download the folders by hand
(ids above; Modular Men folder id not yet located: Modular Men has no page on quaternius.com, only the women page was found).

## Source links and owner import checklist (2026-12-10)
**Men: Quaternius "Ultimate Modular Men" has no page on quaternius.com (all URL variants return the site shell). Use Animated Men instead.**
- Animated Men page https://quaternius.com/packs/animatedmen.html -> Drive folder `17LibivOaUidsQhSkcxP3YYvDr0n7wIwu`
  (https://drive.google.com/drive/folders/17LibivOaUidsQhSkcxP3YYvDr0n7wIwu). Contents: Blends/FBX/OBJ, License.txt, Preview.jpg.
- Women (matching style): Modular Women https://quaternius.com/packs/ultimatemodularwomen.html -> `1720N9IGyQHXYvtvZJzazhxtTTlz-y2Vf`;
  Animated Women https://quaternius.com/packs/animatedwomen.html -> `1c13R--fMqdR6r2MRlcKKsbPky0__T-yJ`.
Drive limits are not bypassed; the owner downloads in the browser (right-click folder -> Download).

### Checklist (one page)
1. **Unzip to** `/Users/csabadebreceni/Unity Projects/HegyvidekLife/team/art-characters/candidates/quaternius/{animated_men,modular_women,animated_women}/` (NOT `Assets/`). Keep each pack's `License.txt` beside its files.
2. **Files to keep (FBX only):**
   - Men: `Male_Casual`, `Male_LongSleeve`, `Male_Shirt`, `Male_Suit` (+ `Smooth_` variants = same character, smoother shading; pick one set).
   - Women: Modular Women `Individual Characters/FBX` (Casual, Formal, Suit, Worker; skip Adventurer/Medieval/Punk/SciFi/Soldier/Witch) and
     `Humanoid Rigs/Individual Characters/FBX` copy of the same; Animated Women `Female_Casual`, `Female_Dress`, `Female_TankTop`, `Female_Alternative` (+ Smooth).
   - Couple (USER-009): woman = Modular Women Casual (white tee/trousers), man = Animated Men light-blue tee model (likely `Male_Casual`; confirm on Preview.jpg).
3. **Check, then tell Characters (file a note in this folder):**
   - Rig: Humanoid-mappable skeleton (Hips, Spine, Head, arms/legs) in each FBX; do the men's and women's skeletons match? Only the Modular Women has a separate "Humanoid Rigs" copy; the others may be Generic.
   - Clips: names for Idle and Walk (the Animated packs bake clips into each FBX; expect names like Idle, Walk, Run); note if Idle/Walk are missing.
   - Scale (height ~1.7 m) and facing; textures present (one palette PNG per FBX).
4. **Then** Characters writes the final import list; Build imports (assets only by Build) and adds a row to `docs/ASSETS.md`.

## FINAL import list for Build (2026-12-10; files verified from the owner's Drive downloads)
Files now in `team/art-characters/candidates/quaternius/` (outside `Assets/`; licence CC0 per pack pages, each pack's `License.txt` copied beside its FBX).
Rig/clip names read from the FBX files (strings in the binary; not opened in Unity):

| Pack | Files | Rig | Clips |
|---|---|---|---|
| `animated_men/` | Male_Casual, Male_LongSleeve, Male_Shirt, Male_Suit (+ `Smooth_` twins) | `HumanArmature`, 44 nodes, Hips/Abdomen/Torso/Neck/Head/UpperArm.L... | `Man_Idle, Man_Walk, Man_Run, Man_Sitting, Man_Standing, Man_Clapping, Man_Jump, Man_RunningJump, Man_Punch, Man_SwordSlash, Man_Death` |
| `animated_women/` | Female_Casual, Female_Dress, Female_TankTop, Female_Alternative (+ `Smooth_`) | **identical skeleton** to the men | `Female_Idle, Female_Walk, Female_Run, ...` same 11 names with `Female_` prefix |
| `modular_women/generic` / `humanoid` | Casual, Formal, Suit, Worker | **different rig**: `CharacterArmature`, 84 nodes (fingers); `humanoid/` copy has 56 nodes and no clips (for retargeting) | 24 clips: `Idle, Walk, Run, Wave, Interact, ...` |

**Recommendation (changes my earlier pick):** use **Animated Men + Animated Women for everyone, including the couple.** They share one skeleton and clip set, so one Animator controller
(Idle/Walk/Run/Sitting) serves every resident and both player characters; Modular Women needs a second controller or Humanoid retargeting. Same flat low-poly style and 2019 author.
- Couple (USER-009): woman = `Female_Casual` (light-blue top / shorts model; Female_Dress as the alternative), man = `Male_Casual` (check Preview.jpg for the light-blue tee). Modular Women white tee/trousers is a fallback if the owner prefers it; then retarget Animated clips via Humanoid.
- Gender by name (USER-008): women = Female_* models, men = Male_* models; models differ in skin tone and hair (the preview shows dark, light, blonde, bob), pick 4+4, use `Smooth_` or plain consistently.
- Elderly (owner): grey/white hair by tinting the hair material (hair is a separate colour in the palette texture; Build checks).
- **Children (owner: include):** no child models exist in any CC0 realistic-style pack found. v1 approach: the same Animated models scaled to 0.65 (age ~8-10) and 0.85 (teen) on the root; tell the owner heads/hands will look proportionally big for adults. Real child models need a different, non-matching pack (Gobkit chibi ones are in `candidates/gobkit/` but clash in style).
- Import steps for Build: FBX in `Assets/` (Build only), Rig = Humanoid (or Generic with the shared avatar), loop Idle/Walk/Run, apply `Man_`/`Female_` clips by name, copy `License.txt` beside the asset, row in `docs/ASSETS.md`.
- Not checked: Unity import (Humanoid mapping of `Shoulder/Palm/MiddleHand` bones), real height, texture embedding. 20 m readability: test in Unity by Art QA.
