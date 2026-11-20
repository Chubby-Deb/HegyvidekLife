# Hegyvidék Life: third-party assets (manifest)

Owner: ASSETS stage. Every file under `Assets/ThirdParty/` is listed here. Everything is **CC0 1.0** (public domain): no attribution needed, no non-commercial clause. Each pack folder keeps its licence file. The raw downloads live in `Downloads/` (outside `Assets/`, so Unity ignores them) and are not part of the game. `Downloads/polypizza` (no licence files; Poly Pizza mixes CC0 and CC-BY) and `Downloads/samples` (incomplete temporary files) are **excluded** and must not be used.

Measurements were taken headless with Blender 5.3 (`tools/blender_inspect.py`, `tools/blender_pose_probe.py`). Unity was not launched in this stage, so every Unity-side number below is what the files imply. The module that writes the importer (M3 or M7) must check it once after import (see "verify" notes).

| Folder (`Assets/ThirdParty/…`) | Pack | Page | Licence line (quoted from the licence file) | Used for |
|---|---|---|---|---|
| `Kenney_AnimatedCharacters/` | Kenney Animated Characters 1, 2, 3 | https://kenney.nl/assets/animated-characters-1 (also -2, -3) | "License: (Creative Commons Zero, CC0)" | resident bodies and skins |
| `Quaternius_UAL/` | Quaternius Universal Animation Library 1 and 2 (Standard) | https://quaternius.com/packs/universalanimationlibrary.html and …/universalanimationlibrary2.html | "CC0 1.0 Universal (CC0 1.0) Public Domain Dedication" | all resident animations (Humanoid retargeting) |
| `Kenney_FurnitureKit/` | Kenney Furniture Kit 2.0 | https://kenney.nl/assets/furniture-kit | "License: (Creative Commons Zero, CC0)" | build-mode catalogue, starter furnishing |
| `Kenney_Emotes/` | Kenney Emotes Pack | https://kenney.nl/assets/emotes-pack | "License (Creative Commons Zero, CC0)" | reaction and thought bubbles, feeling icons |
| `Kenney_GameIcons/` | Kenney Game Icons | https://kenney.nl/assets/game-icons | "License (CC0)" | HUD buttons, some topic icons |
| `Kenney_BoardGameIcons/` | Kenney Board Game Icons | https://kenney.nl/assets/board-game-icons | "License: (Creative Commons Zero, CC0)" | need and topic icons |
| `HL_SupplementIcons/` | drawn for this project (`tools/make_supplement_icons.py`) | n/a | CC0 (see README.txt) | 7 pictograms no CC0 pack here has |
| `Kenney_UIPack/` | Kenney UI Pack (2.0) | https://kenney.nl/assets/ui-pack | "License: (Creative Commons Zero, CC0)" | panels, buttons, sliders, checkboxes, fonts |
| `Kenney_InterfaceSounds/` | Kenney Interface Sounds | https://kenney.nl/assets/interface-sounds | "License: (Creative Commons Zero, CC0)" | UI feedback, speech blips |
| `Kenney_UIAudio/` | Kenney UI Audio | https://kenney.nl/assets/ui-audio | "License (Creative Commons Zero, CC0)" | clicks, hover |
| `Kenney_ImpactSounds/` | Kenney Impact Sounds | https://kenney.nl/assets/impact-sounds | "License: (Creative Commons Zero, CC0)" | furniture placement, footsteps |
| `OpenGameArt_ParkAmbience/` | "Park Ambiences" by Thimras | https://opengameart.org/content/park-ambiences | page: "License(s): CC0" | day-time ambience loop |
| `ambientCG_Interior/` | ambientCG materials, 1K JPG | https://ambientcg.com (one page per id: `https://ambientcg.com/view?id=<id>`) | "Creative Commons CC0 License You can copy, modify, distribute and perform the assets, even for commercial purposes, all without asking permission." | floor and wall finishes |

Not used: **Quaternius Universal Base Characters (free "Standard" edition)**. Its only bodies are `Superhero_Male_FullBody` / `Superhero_Female_FullBody` in underwear (the clothed outfits are in the paid edition), so they cannot serve as street civilians. Kenney blocky-characters and mini-characters were also dropped: they are toy-like (0.7 m chibi, 6-bone rig) and their rigs cannot take the Quaternius clips.

---

## 1. Characters

### 1.1 Choice
Bodies come from **Kenney `characterMedium.fbx`**, dressed civilians with near-human proportions. The file is byte-identical in Animated Characters 1, 2 and 3. There are 9 skins. Animations come from **Quaternius UAL1 + UAL2**, retargeted through Unity **Humanoid** avatars. Both rigs are standard humanoid skeletons, checked bone by bone below. Kenney's own two clips (`idle`, `run`) are kept as a native fallback.

### 1.2 Files kept
| File | Content |
|---|---|
| `Kenney_AnimatedCharacters/Model/characterMedium.fbx` | binary FBX, 1 skinned mesh (1,604 tris), 1 material `skin`, armature `Root`, 58 bones, no animation |
| `Kenney_AnimatedCharacters/Animations/idle.fbx` | take `Root\|Idle` (frames 1–33, 30 fps) plus `Root\|0.Targeting Pose` (1–2, ignore) |
| `Kenney_AnimatedCharacters/Animations/run.fbx` | take `Root\|Run` (1–17, 30 fps) plus `Root\|0.Targeting Pose` (ignore) |
| `Kenney_AnimatedCharacters/Skins/*.png` | 256×256 skin textures (one per person, below) |
| `Kenney_AnimatedCharacters/License_AnimatedCharacters{1,2,3}.txt` | licences of the three packs |
| `Quaternius_UAL/UAL1_Standard.fbx` | 43 takes, in place (no root motion), 30 fps, plus a grey mannequin mesh (13,744 tris; it is only the avatar source, never render it) |
| `Quaternius_UAL/UAL2_Standard.fbx` | 43 more takes, same rig, same set-up |
| `Quaternius_UAL/License_UAL1.txt`, `License_UAL2.txt` | licences |

The `_RM` (root-motion) versions, glb copies and UAL2's female mannequin were left out on purpose: NavMeshAgent moves the residents, so the in-place clips are the right ones.

### 1.3 People (skins), 11 looks (9 clean civilian outfits + 2 worn)
| Skin file | Look | Suggested use |
|---|---|---|
| `humanMaleA.png` | man, brown hair and beard, white T-shirt, jeans, white trainers | household member |
| `humanFemaleA.png` | woman, long dark hair, white top, grey trousers | household member |
| `humanMaleB.png` | as humanMaleA with a **green** T-shirt (made here by tinting, `tools/recolor_skin.py`) | neighbour |
| `humanMaleC.png` | as humanMaleA with a **navy-blue** T-shirt (tinted here) | neighbour |
| `humanFemaleB.png` | as humanFemaleA with a **coral-red** top (tinted here) | neighbour |
| `humanFemaleC.png` | as humanFemaleA with a **mustard-yellow** top (tinted here) | neighbour |
| `skaterMaleA.png` | young man, dark hair, red T-shirt with a small skull print, blue jeans | neighbour |
| `skaterFemaleA.png` | young woman, dark hair, black-and-red top with a green heart, black trousers | neighbour |
| `criminalMaleA.png` | man with a moustache in a white 1970s suit with green trim (the name is Kenney's; nothing criminal is visible) | neighbour (retired dandy) |
| `survivorFemaleA.png` | woman, darker skin, dark red hair, light-blue vest, tan trousers; the clothes have **dirt/stain patches** | at most one neighbour (for example a gardener coming from work), or leave out |
| `survivorMaleB.png` | man, brown hair, light-blue shirt, dark trousers, also **stained** | same as above |

Left out: cyborgFemaleA and the zombie skins, which do not fit the setting. For 10–14 neighbours, reuse the skins and vary them with a small uniform scale (0.95–1.05) and different traits and names. The `B`/`C` variants change only the shirt colour, so give them different hair or skin through the residents' names and traits, and do not place two variants of the same base side by side.

### 1.4 Rig facts
**Kenney `characterMedium.fbx`**
- Height in the file: **3.765 m** (top of head; head bone at 2.70 m, hips at 1.24 m). Arm span in T-pose: 3.62 m. Armature object scale 1, no rotation. Bind pose is a T-pose.
- Facing: toes point to Blender **−Y**, the usual Blender "front". After Unity's FBX conversion this should be **+Z (forward)**. Verify: in Unity the `LeftToes` bone must sit at a larger z than `LeftFoot`.
- Bones (58): `Hips` (child of `HipsCtrl`), `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`; `LeftShoulder`, `LeftArm`, `LeftForeArm`, `LeftHand`, `LeftHandIndex1-3`, `LeftHandThumb1-2` (and the Right ones); `LeftUpLeg`, `LeftLeg`, `LeftFoot`, `LeftToes` (and the Right ones). Non-deforming control bones (`HipsCtrl`, `Left/RightFootCtrl`, `…HeelRoll`, `…ToeRoll`, `…FootIK`, `…KneeCtrl`, `*_end`) are not humanoid bones.
- Humanoid map: Hips→`Hips`, Spine→`Spine`, Chest→`Chest`, UpperChest→`UpperChest`, Neck→`Neck`, Head→`Head`, LeftShoulder→`LeftShoulder`, LeftUpperArm→`LeftArm`, LeftLowerArm→`LeftForeArm`, LeftHand→`LeftHand`, LeftUpperLeg→`LeftUpLeg`, LeftLowerLeg→`LeftLeg`, LeftFoot→`LeftFoot`, LeftToes→`LeftToes`, and the same for Right. Fingers: Index1-3 and Thumb1-2 only (optional). Make sure Hips maps to `Hips`, not `HipsCtrl`.

**Quaternius UAL1/UAL2** (same skeleton in both files)
- Armature `Armature`, 65 bones, root bone `root`. The armature object is rotated 180° about Z in the file. Mannequin height 1.83 m, pelvis at 0.88 m when standing. Clips are in place: the `root` bone stays at (0,0) in every probed clip.
- Humanoid map (Unreal-mannequin names; Unity's auto-mapper recognises them): Hips→`pelvis`, Spine→`spine_01`, Chest→`spine_02`, UpperChest→`spine_03`, Neck→`neck_01`, Head→`Head`, LeftShoulder→`clavicle_l`, LeftUpperArm→`upperarm_l`, LeftLowerArm→`lowerarm_l`, LeftHand→`hand_l`, LeftUpperLeg→`thigh_l`, LeftLowerLeg→`calf_l`, LeftFoot→`foot_l`, LeftToes→`ball_l`, Right = `_r`. Five fingers per hand (`thumb_01_l`…`pinky_03_l`), optional.
- Unity take names have the form `Armature|<Name>` (for example `Armature|Idle_Loop`).

### 1.5 Clips to use (all 30 fps; frames as Blender counts them, 1-based)
| Game action | Clip (file → take) | Frames | Loop | Notes |
|---|---|---|---|---|
| idle | UAL1 `Armature\|Idle_Loop` | 1–76 | yes | default standing |
| idle variant | UAL2 `Armature\|Idle_FoldArms_Loop` | 1–76 | yes | grumpy or waiting |
| walk | UAL1 `Armature\|Walk_Loop` | 1–41 | yes | in place; match NavMeshAgent speed ≈ 1.3–1.4 m/s at 1.75 m |
| walk (formal) | UAL1 `Armature\|Walk_Formal_Loop` | 1–41 | yes | optional variety |
| run / jog | UAL1 `Armature\|Jog_Fwd_Loop` (UAL1 `Sprint_Loop` 1–21 for hurry) | 1–29 | yes | |
| sit down | UAL1 `Armature\|Sitting_Enter` | 1–40 | no | pelvis goes 0.88 → 0.54 m (mannequin) |
| sit (idle) | UAL1 `Armature\|Sitting_Idle_Loop` | 1–51 | yes | pelvis 0.54 m above the feet plane |
| sit and talk | UAL1 `Armature\|Sitting_Talking_Loop` | 1–89 | yes | bench, café, sofa conversations |
| stand up | UAL1 `Armature\|Sitting_Exit` | 1–32 | no | |
| talk / gesture | UAL1 `Armature\|Idle_Talking_Loop` | 1–89 | yes | standing conversation speaker |
| phone call / gossip | UAL2 `Armature\|Idle_TalkingPhone_Loop` | 1–89 | yes | optional |
| agree (nod) | UAL2 `Armature\|Yes` | 1–76 | no | listener reaction: nod / compliment |
| disagree | UAL2 `Armature\|Idle_No_Loop` | 1–76 | no | annoyed / shrug reaction |
| wave / greet | **no clip in UAL1/UAL2.** Use UAL2 `Yes` as the greeting, or a code-driven right-arm raise | — | — | listed in notDone |
| lie / sleep | UAL2 `Armature\|LayToIdle`, **first frame only** (frames 1–1 as a looping 1-frame clip) | 1 | yes | pelvis 0.04 m above the floor plane: lying on the back. On a bed, put the root on the mattress top (Kenney bedDouble ≈ 0.75 m at real scale) |
| get up | UAL2 `Armature\|LayToIdle` | 1–47 | no | from lying to standing |
| interact (use object) | UAL1 `Armature\|Interact` | 1–61 | no | switch TV or computer on, shower, toilet flush |
| pick up / put down | UAL1 `Armature\|PickUp_Table` | 1–26 | no | |
| open fridge / cupboard | UAL2 `Armature\|Chest_Open` | 1–42 | no | |
| eat / drink | UAL2 `Armature\|Consume` | 1–41 | no or loop | snack, cold drink, ice cream, café |
| cook / work at counter | UAL1 `Armature\|Interact`, looped | 1–61 | yes | |
| water plants (gardening) | UAL2 `Armature\|Farm_Watering` | 1–115 | yes | |
| repair / kneel | UAL1 `Armature\|Fixing_Kneeling` | 1–157 | yes | optional |
| fun / dance | UAL1 `Armature\|Dance_Loop` | 1–31 | yes | radio, music |
| carry | UAL2 `Armature\|Walk_Carry_Loop` | 1–61 | yes | optional (shopping) |
| laugh / clap | **no clip**; use `Dance_Loop` (short) or `Yes` together with the laugh reaction bubble | — | — | listed in notDone |
| fallback (Kenney native) | `idle.fbx` → `Root\|Idle` (1–33), `run.fbx` → `Root\|Run` (1–17) | | yes | Generic or Humanoid on the Kenney avatar |

Do not use the weapon, zombie, swim, shield or sword clips.

### 1.6 Recommended Unity import set-up (for M3's editor builder; not run in this stage)
1. `characterMedium.fbx`: `ModelImporter.animationType = Human`, `avatarSetup = CreateFromThisModel` (auto-map, then force the bone map in 1.4 if auto-mapping misses one), `importAnimation = false`, `isReadable = false`, `importBlendShapes = false`, `materialImportMode = None` (build one URP Lit material per skin, `_BaseMap` = skin PNG, smoothness ≈ 0.2). Scale: the file is 3.765 m tall, so use `globalScale ≈ 0.465` for a 1.75 m adult, or keep 1 and scale the instance root by `targetHeight / renderer.bounds.size.y`. Verify once in Unity: renderer bounds height ≈ 1.75 m.
2. Skin textures: `TextureImporter` default, sRGB, `maxTextureSize 256`, mipmaps on, `filterMode Bilinear`, `wrapMode Clamp`.
3. `UAL1_Standard.fbx`, `UAL2_Standard.fbx`: `animationType = Human`, `avatarSetup = CreateFromThisModel` (their own avatar; UAL's T-pose is take `Armature|A_TPose`), `importAnimation = true`, `materialImportMode = None`. In `clipAnimations`, keep only the takes in 1.5 (dropping unused takes saves memory). Per clip: `loopTime` as in the table; `lockRootRotation = true`, `lockRootHeightY = true`, `lockRootPositionXZ = true` (bake into pose; `keepOriginalOrientation/PositionY/PositionXZ = true`); `loopPose = true` for loops. For the 1-frame lie pose, copy the `defaultClipAnimations` entry of take `Armature|LayToIdle` and set `lastFrame = firstFrame + 1`, keeping its own `firstFrame` (do not hard-code 0 or 1: Blender shows the takes as frames 1–N, and Unity's numbering was not checked here). Do the same for any other frame range you derive from the table.
4. Animator: one controller (built in code) on the Kenney avatar, `applyRootMotion = false` (NavMeshAgent drives movement), parameters such as `Speed` (float), `Sitting`, `Lying`, `Talking` (bools), triggers for one-shots. Retargeting through Humanoid scales the UAL motion to the Kenney proportions automatically. Expect some arm-through-belly clipping on the chunky Kenney body; the "Arm stretch"/"Upper arm twist" muscle settings or a few degrees more shoulder abduction (Humanoid muscle "Arm Down-Up") help.
5. Seated height: the mannequin pelvis is at 0.54 m while sitting (feet on the ground). Humanoid retargeting scales the hips height to the target, so the sit target is the seat-front edge; snap the root to the seat slot and check that the hips do not sink into the seat.

---

## 2. Furniture (Kenney Furniture Kit)

Kept: `Kenney_FurnitureKit/Models/*.fbx` (123 files). This is the whole kit except the modular building pieces `wall*`, `floor*`, `stairs*`, `paneling`, because M6 generates walls and floors in code. Also kept: `Kenney_FurnitureKit/Thumbnails/<model>.png`, Kenney's own isometric render of each kept model (south-east view, about 76×96 px), ready as catalogue thumbnails. `License.txt` is kept. The GLTF/OBJ/DAE/STL duplicates are not copied.

**Format and scale (important).** The FBX files are **ASCII FBX 7.x** (Unity reads them; Blender 5.3 cannot), Y-up, `UnitScaleFactor = 100` (1 unit = 1 m). The kit is modelled at **half real size**: a doorway is 1.01 m and a double bed 0.96 × 1.12 m in the GLB copies. The FBX coordinates are 10× the GLB coordinates (bedDouble main mesh: 9.53 × 3.75 × 11.25 units). So:
- **real size = 2 × GLB size = 0.2 × FBX units**. Use `ModelImporter.globalScale = 0.2` (with `useFileScale = true`) and verify that `bedDouble` ends up ≈ 1.91 (x) × 0.75 (y) × 2.25 (z) m in Unity. If Unity reports a different file scale, scale every model uniformly so that its bounds match the table.
- Pivots sit at a model corner, not at the centre: the GLB minimum is at (0,0,0) and the FBX x runs from −9.53 to −0.03. Re-centre with a parent object from `renderer.bounds` when building the catalogue prefabs.
- Materials are flat colours named `wood`, `metal`, `carpet`, `carpetWhite`, … (no textures). Remap them to URP Lit materials by name.
- Front direction: not measured (furniture has no bones to tell it). Check one model (sofa or bed) once in Unity and use the same yaw offset for the whole kit.

Sizes below are measured in Blender on the GLB copy (same geometry) and multiplied by 2: W = x width, D = depth, H = height, in real metres. Category names follow GAME_SPEC 5.5.

| Model file (Models/) | Suggested catalogue name | Category | Real size W x D x H (m) |
|---|---|---|---|
| `bathroomCabinet.fbx` | Bathroom cabinet | bathroom | 0.46 x 0.26 x 0.78 |
| `bathroomCabinetDrawer.fbx` | Bathroom cabinet drawer | bathroom | 0.86 x 0.64 x 0.94 |
| `bathroomMirror.fbx` | Bathroom mirror | bathroom | 0.60 x 0.29 x 0.87 |
| `bathroomSink.fbx` | Bathroom sink | bathroom | 0.68 x 0.58 x 1.12 |
| `bathroomSinkSquare.fbx` | Bathroom sink square | bathroom | 0.86 x 0.60 x 1.16 |
| `bathtub.fbx` | Bathtub | bathroom | 2.38 x 1.12 x 0.84 |
| `dryer.fbx` | Dryer | bathroom | 0.78 x 0.76 x 0.94 |
| `shower.fbx` | Shower | bathroom | 1.12 x 1.16 x 2.19 |
| `showerRound.fbx` | Shower round | bathroom | 1.12 x 1.12 x 2.19 |
| `toilet.fbx` | Toilet | bathroom | 0.63 x 0.95 x 0.90 |
| `toiletSquare.fbx` | Toilet square | bathroom | 0.61 x 0.77 x 0.90 |
| `washer.fbx` | Washer | bathroom | 0.78 x 0.78 x 0.94 |
| `washerDryerStacked.fbx` | Washer-dryer stack | bathroom | 0.78 x 0.78 x 1.88 |
| `bedBunk.fbx` | Bed bunk | beds | 1.14 x 2.19 x 1.70 |
| `bedDouble.fbx` | Bed double | beds | 1.91 x 2.25 x 0.75 |
| `bedSingle.fbx` | Bed single | beds | 1.14 x 2.25 x 0.75 |
| `cabinetBed.fbx` | Bedside cabinet | beds | 0.53 x 0.43 x 0.47 |
| `cabinetBedDrawer.fbx` | Bedside drawers | beds | 0.53 x 0.43 x 0.53 |
| `cabinetBedDrawerTable.fbx` | Bedside table with drawer | beds | 0.53 x 0.43 x 0.53 |
| `bear.fbx` | Teddy bear | decor | 0.78 x 0.50 x 0.90 |
| `books.fbx` | Stack of books | decor | 0.30 x 0.19 x 0.21 |
| `pillow.fbx` | Pillow | decor | 0.46 x 0.18 x 0.44 |
| `pillowBlue.fbx` | Pillow blue | decor | 0.46 x 0.13 x 0.26 |
| `pillowBlueLong.fbx` | Pillow blue long | decor | 1.03 x 0.18 x 0.44 |
| `pillowLong.fbx` | Pillow long | decor | 0.77 x 0.18 x 0.44 |
| `computerKeyboard.fbx` | Computer keyboard | electronics | 0.56 x 0.24 x 0.06 |
| `computerMouse.fbx` | Computer mouse | electronics | 0.10 x 0.17 x 0.05 |
| `computerScreen.fbx` | Computer screen | electronics | 0.79 x 0.21 x 0.59 |
| `laptop.fbx` | Laptop | electronics | 0.53 x 0.48 x 0.32 |
| `radio.fbx` | Radio | electronics | 0.63 x 0.20 x 0.46 |
| `speaker.fbx` | Speaker | electronics | 0.30 x 0.30 x 1.27 |
| `speakerSmall.fbx` | Speaker small | electronics | 0.30 x 0.27 x 0.60 |
| `televisionAntenna.fbx` | TV antenna | electronics | 0.53 x 0.16 x 0.21 |
| `televisionModern.fbx` | Flat-screen TV | electronics | 1.37 x 0.26 x 0.91 |
| `televisionVintage.fbx` | Retro TV | electronics | 0.82 x 0.54 x 0.54 |
| `hoodLarge.fbx` | Hood large | kitchen | 0.86 x 0.57 x 0.74 |
| `hoodModern.fbx` | Hood modern | kitchen | 0.86 x 0.57 x 0.80 |
| `kitchenBar.fbx` | Kitchen bar | kitchen | 0.86 x 0.42 x 0.84 |
| `kitchenBarEnd.fbx` | Kitchen bar end | kitchen | 0.20 x 0.42 x 0.84 |
| `kitchenBlender.fbx` | Kitchen blender | kitchen | 0.27 x 0.22 x 0.46 |
| `kitchenCabinet.fbx` | Kitchen cabinet | kitchen | 0.86 x 0.90 x 0.90 |
| `kitchenCabinetCornerInner.fbx` | Kitchen cabinet corner inner | kitchen | 0.92 x 0.92 x 0.90 |
| `kitchenCabinetCornerRound.fbx` | Kitchen cabinet corner round | kitchen | 0.90 x 0.90 x 0.90 |
| `kitchenCabinetDrawer.fbx` | Kitchen cabinet drawer | kitchen | 0.86 x 0.90 x 0.90 |
| `kitchenCabinetUpper.fbx` | Kitchen cabinet upper | kitchen | 0.86 x 0.44 x 0.78 |
| `kitchenCabinetUpperCorner.fbx` | Kitchen cabinet upper corner | kitchen | 0.43 x 0.42 x 0.78 |
| `kitchenCabinetUpperDouble.fbx` | Kitchen cabinet upper double | kitchen | 0.86 x 0.44 x 0.78 |
| `kitchenCabinetUpperLow.fbx` | Kitchen cabinet upper low | kitchen | 0.86 x 0.44 x 0.39 |
| `kitchenCoffeeMachine.fbx` | Kitchen coffee machine | kitchen | 0.38 x 0.48 x 0.35 |
| `kitchenFridge.fbx` | Fridge | kitchen | 0.86 x 0.58 x 1.84 |
| `kitchenFridgeBuiltIn.fbx` | Built-in fridge | kitchen | 0.86 x 0.90 x 1.74 |
| `kitchenFridgeLarge.fbx` | Large fridge | kitchen | 1.04 x 0.81 x 1.84 |
| `kitchenFridgeSmall.fbx` | Small fridge | kitchen | 0.86 x 0.58 x 1.20 |
| `kitchenMicrowave.fbx` | Kitchen microwave | kitchen | 0.58 x 0.46 x 0.36 |
| `kitchenSink.fbx` | Kitchen sink | kitchen | 0.86 x 0.90 x 0.98 |
| `kitchenStove.fbx` | Gas cooker | kitchen | 0.86 x 0.90 x 0.90 |
| `kitchenStoveElectric.fbx` | Electric cooker | kitchen | 0.86 x 0.90 x 0.90 |
| `toaster.fbx` | Toaster | kitchen | 0.38 x 0.20 x 0.26 |
| `ceilingFan.fbx` | Ceiling fan | lighting | 0.91 x 1.05 x 0.27 |
| `lampRoundFloor.fbx` | Lamp round floor | lighting | 0.30 x 0.35 x 1.72 |
| `lampRoundTable.fbx` | Lamp round table | lighting | 0.30 x 0.35 x 0.63 |
| `lampSquareCeiling.fbx` | Lamp square ceiling | lighting | 0.24 x 0.24 x 0.46 |
| `lampSquareFloor.fbx` | Lamp square floor | lighting | 0.24 x 0.24 x 1.72 |
| `lampSquareTable.fbx` | Lamp square table | lighting | 0.24 x 0.24 x 0.58 |
| `lampWall.fbx` | Lamp wall | lighting | 0.45 x 0.30 x 0.19 |
| `plantSmall1.fbx` | Plant small 1 | plants | 0.19 x 0.19 x 0.28 |
| `plantSmall2.fbx` | Plant small 2 | plants | 0.19 x 0.19 x 0.28 |
| `plantSmall3.fbx` | Plant small 3 | plants | 0.20 x 0.17 x 0.29 |
| `pottedPlant.fbx` | Potted plant | plants | 0.42 x 0.48 x 1.31 |
| `rugDoormat.fbx` | Rug doormat | rugs | 0.86 x 0.47 x 0.02 |
| `rugRectangle.fbx` | Rug rectangle | rugs | 3.14 x 1.84 x 0.02 |
| `rugRound.fbx` | Rug round | rugs | 1.84 x 1.84 x 0.02 |
| `rugRounded.fbx` | Rug rounded | rugs | 3.14 x 1.84 x 0.02 |
| `rugSquare.fbx` | Rug square | rugs | 1.81 x 1.84 x 0.02 |
| `bench.fbx` | Bench | seating | 0.80 x 0.40 x 0.94 |
| `benchCushion.fbx` | Bench cushion | seating | 0.80 x 0.40 x 0.92 |
| `benchCushionLow.fbx` | Bench cushion low | seating | 0.84 x 0.44 x 0.40 |
| `chair.fbx` | Chair | seating | 0.40 x 0.40 x 0.94 |
| `chairCushion.fbx` | Chair cushion | seating | 0.40 x 0.40 x 0.92 |
| `chairDesk.fbx` | Chair desk | seating | 0.67 x 0.63 x 1.22 |
| `chairModernCushion.fbx` | Chair modern cushion | seating | 0.40 x 0.40 x 0.92 |
| `chairModernFrameCushion.fbx` | Chair modern frame cushion | seating | 0.40 x 0.40 x 0.92 |
| `chairRounded.fbx` | Chair rounded | seating | 0.40 x 0.40 x 0.91 |
| `loungeChair.fbx` | Armchair | seating | 0.98 x 0.82 x 0.92 |
| `loungeChairRelax.fbx` | Recliner | seating | 0.98 x 1.35 x 1.26 |
| `loungeDesignChair.fbx` | Design armchair | seating | 1.46 x 0.82 x 0.80 |
| `loungeDesignSofa.fbx` | Design sofa | seating | 2.24 x 0.82 x 0.80 |
| `loungeDesignSofaCorner.fbx` | Design corner sofa | seating | 2.70 x 2.70 x 0.80 |
| `loungeSofa.fbx` | Sofa | seating | 1.96 x 0.82 x 0.92 |
| `loungeSofaCorner.fbx` | Corner sofa | seating | 1.96 x 1.96 x 0.92 |
| `loungeSofaLong.fbx` | Long sofa | seating | 1.96 x 1.64 x 0.92 |
| `loungeSofaOttoman.fbx` | Ottoman | seating | 0.88 x 0.90 x 0.46 |
| `stoolBar.fbx` | Stool bar | seating | 0.53 x 0.46 x 0.87 |
| `stoolBarSquare.fbx` | Stool bar square | seating | 0.31 x 0.30 x 0.81 |
| `bookcaseClosed.fbx` | Bookcase closed | storage | 0.80 x 0.50 x 1.70 |
| `bookcaseClosedDoors.fbx` | Bookcase closed doors | storage | 0.80 x 0.50 x 1.70 |
| `bookcaseClosedWide.fbx` | Bookcase closed wide | storage | 1.60 x 0.50 x 1.58 |
| `bookcaseOpen.fbx` | Bookcase open | storage | 0.80 x 0.50 x 1.76 |
| `bookcaseOpenLow.fbx` | Bookcase open low | storage | 0.80 x 0.50 x 0.80 |
| `cabinetTelevision.fbx` | Cabinet television | storage | 1.60 x 0.50 x 0.62 |
| `cabinetTelevisionDoors.fbx` | Cabinet television doors | storage | 1.60 x 0.52 x 0.62 |
| `cardboardBoxClosed.fbx` | Cardboard box closed | storage | 0.42 x 0.42 x 0.56 |
| `cardboardBoxOpen.fbx` | Cardboard box open | storage | 0.74 x 0.42 x 0.56 |
| `coatRack.fbx` | Coat rack | storage | 0.90 x 0.27 x 0.56 |
| `coatRackStanding.fbx` | Coat rack standing | storage | 0.55 x 0.55 x 1.54 |
| `trashcan.fbx` | Trashcan | storage | 0.42 x 0.47 x 0.86 |
| `doorway.fbx` | Doorway | structure (optional door frame) | 0.97 x 0.23 x 2.02 |
| `doorwayFront.fbx` | Doorway front | structure (optional door frame) | 0.97 x 0.23 x 2.02 |
| `doorwayOpen.fbx` | Doorway open | structure (optional door frame) | 0.97 x 0.18 x 2.02 |
| `desk.fbx` | Desk | tables | 1.47 x 0.78 x 0.77 |
| `deskCorner.fbx` | Desk corner | tables | 1.95 x 1.95 x 0.77 |
| `sideTable.fbx` | Side table | tables | 1.07 x 0.44 x 0.77 |
| `sideTableDrawers.fbx` | Side table drawers | tables | 1.07 x 0.44 x 0.77 |
| `table.fbx` | Table | tables | 1.68 x 0.89 x 0.65 |
| `tableCloth.fbx` | Table cloth | tables | 1.68 x 0.89 x 0.65 |
| `tableCoffee.fbx` | Table coffee | tables | 1.32 x 0.80 x 0.46 |
| `tableCoffeeGlass.fbx` | Table coffee glass | tables | 1.32 x 0.80 x 0.46 |
| `tableCoffeeGlassSquare.fbx` | Table coffee glass square | tables | 0.80 x 0.80 x 0.46 |
| `tableCoffeeSquare.fbx` | Table coffee square | tables | 0.80 x 0.80 x 0.46 |
| `tableCross.fbx` | Table cross | tables | 1.70 x 0.89 x 0.69 |
| `tableCrossCloth.fbx` | Table cross cloth | tables | 1.70 x 0.89 x 0.69 |
| `tableGlass.fbx` | Table glass | tables | 1.68 x 0.89 x 0.65 |
| `tableRound.fbx` | Table round | tables | 1.39 x 1.60 x 0.73 |

Notes: `bear` (teddy bear) is 0.9 m tall at kit scale. Show it at 0.5× (a normal plush) or leave it out. Tiny desk items (`computerMouse`, `computerKeyboard`, `books`, `plantSmall*`, `kitchenBlender`, `toaster`, `kitchenCoffeeMachine`, `kitchenMicrowave`, `laptop`, `radio`) are surface items. `doorway*` can serve as door frames in M6's walls. Spec needs and the objects that serve them: bed → `bedDouble`/`bedSingle`; sofa/armchair → `loungeSofa*`/`loungeChair*`/`loungeDesign*`; TV → `televisionModern`; fridge → `kitchenFridge*`; cooker + counter → `kitchenStove*` + `kitchenCabinet*`; dining table + chairs → `table*` + `chair*`; toilet → `toilet*`; shower or bath → `shower*`/`bathtub`; washbasin → `bathroomSink*`; bookshelf → `bookcase*`; desk + computer → `desk*` + `computerScreen`/`laptop` + `chairDesk`; plants → `pottedPlant`/`plantSmall*`; lamps → `lamp*`; wardrobe → `bookcaseClosedDoors` (no real wardrobe in the kit: show it as "Wardrobe" at 1.2× height, or list the gap); rugs → `rug*`; pictures → **none in the kit** (see notDone; M7 can make a framed-picture quad with a CC0 ambientCG texture).

---

## 3. Icons

Files and resolutions: `Kenney_Emotes/Reaction/*.png` = Style 3 (round speech balloon with icon), 32×38 px. `Kenney_Emotes/Thought/*.png` = Style 5 (thought balloon with trailing dots), 32×38 px. `Kenney_Emotes/Glyph/*.png` = Style 8 (glyph only, transparent), 32×38 canvas. 32 px is the pack's only raster size, so display bubbles at ≤ 64 px on screen and import with `filterMode Point` to keep them crisp, or Bilinear with mipmaps off. `Kenney_GameIcons/*.png`: white, 100×100. `Kenney_BoardGameIcons/*.png`: white with dark outline, 128×128. `HL_SupplementIcons/*.png`: white, 128×128. All import as `TextureImporterType.Sprite`, single, no compression artefacts (use `TextureImporterCompression.Uncompressed` or high quality), mipmaps off for UI.

`Kenney_Emotes/{Reaction,Thought}/emote__.png` is the **empty balloon**. Use it as the background when you combine a need or topic icon into a bubble.

| Meaning | Kind | Sprite |
|---|---|---|
| Hunger | need | `Kenney_BoardGameIcons/resource_apple.png` |
| Energy | need | `Kenney_Emotes/Glyph/emote_sleep.png` (thought: `Thought/emote_sleeps.png`) |
| Social | need | `Kenney_BoardGameIcons/pawns.png` (thought: `Thought/emote_dots3.png`) |
| Fun | need | `Kenney_GameIcons/star.png` (thought: `Thought/emote_stars.png`) |
| Hygiene | need | `Kenney_Emotes/Glyph/emote_drops.png` (thought: `Thought/emote_drops.png`) |
| Comfort | need | `HL_SupplementIcons/icon_armchair.png` |
| Heat comfort | need | `HL_SupplementIcons/icon_sun.png` (thought: `Thought/emote__.png` + sun) |
| The heat | topic | `HL_SupplementIcons/icon_sun.png` |
| Shade and trees | topic | `HL_SupplementIcons/icon_tree.png` |
| The tram | topic | `HL_SupplementIcons/icon_tram.png` |
| The street renovation | topic | `Kenney_GameIcons/wrench.png` |
| Food and cafés | topic | `HL_SupplementIcons/icon_cup.png` |
| Pets | topic | `HL_SupplementIcons/icon_paw.png` |
| Football | topic | `HL_SupplementIcons/icon_football.png` |
| Music | topic | `Kenney_GameIcons/musicOn.png` |
| Books | topic | `Kenney_BoardGameIcons/book_open.png` |
| Gardening | topic | `Kenney_BoardGameIcons/resource_wheat.png` |
| Gossip | topic | `Kenney_GameIcons/phone.png` |
| A joke | topic | `Kenney_Emotes/Glyph/emote_laugh.png` |
| A compliment | topic | `Kenney_BoardGameIcons/award.png` |
| A complaint | topic | `Kenney_Emotes/Glyph/emote_anger.png` |
| Family | topic | `Kenney_BoardGameIcons/structure_house.png` |
| Weekend plans | topic | `Kenney_BoardGameIcons/hourglass.png` |
| Laugh | reaction | `Kenney_Emotes/Reaction/emote_laugh.png` |
| Heart | reaction | `Kenney_Emotes/Reaction/emote_heart.png` |
| Nod | reaction | `Kenney_Emotes/Reaction/emote_faceHappy.png` |
| Shrug | reaction | `Kenney_Emotes/Reaction/emote_question.png` |
| Annoyed | reaction | `Kenney_Emotes/Reaction/emote_anger.png` |
| Shocked | reaction | `Kenney_Emotes/Reaction/emote_exclamations.png` |
| Overheated | feeling | `HL_SupplementIcons/icon_sun.png` (tint red) |
| Starving | feeling | `Kenney_BoardGameIcons/resource_apple.png` |
| Exhausted | feeling | `Kenney_Emotes/Glyph/emote_sleeps.png` |
| Lonely | feeling | `Kenney_Emotes/Glyph/emote_heartBroken.png` |
| Bored | feeling | `Kenney_Emotes/Glyph/emote_dots3.png` |
| Grubby | feeling | `Kenney_Emotes/Glyph/emote_drops.png` |
| Cheerful | feeling | `Kenney_Emotes/Glyph/emote_faceHappy.png` |
| Amused | feeling | `Kenney_Emotes/Glyph/emote_laugh.png` |
| Relaxed | feeling | `Kenney_Emotes/Glyph/emote_music.png` |
| Annoyed | feeling | `Kenney_Emotes/Glyph/emote_faceAngry.png` |
| Embarrassed | feeling | `Kenney_Emotes/Glyph/emote_swirl.png` |
| Inspired | feeling | `Kenney_Emotes/Glyph/emote_idea.png` |
| Miserable / sad (mood face) | feeling | `Kenney_Emotes/Glyph/emote_faceSad.png` |
| New friend / love | moodlet | `Kenney_Emotes/Glyph/emote_hearts.png` |
| Money (HUD) | HUD | `Kenney_BoardGameIcons/dollar.png` or `Kenney_Emotes/Glyph/emote_cash.png` |
| Temperature, sun / shade (HUD) | HUD | `HL_SupplementIcons/icon_sun.png` / `HL_SupplementIcons/icon_tree.png` |

Other emote glyphs available (all three styles): `emote_alert`, `emote_bars`, `emote_circle`, `emote_cloud`, `emote_cross`, `emote_dots1`, `emote_dots2`, `emote_drop`, `emote_exclamation`, `emote_star`, `emote_stars`, `emote_heartBroken`.

Other board icons kept: `book_closed`, `fire`, `notepad_write`, `character`, `suit_hearts`, `suit_hearts_broken`, `hand`, `flask_full`, `puzzle`, `timer_CW_75`, `lock_open`.

HUD and build-mode icons (`Kenney_GameIcons/`): pause `pause`, play 1× `right`, 2× `fastForward`, 4× `next`, settings `gear`, home/flat view `home`, save `save`, sell `trashcan`, confirm `checkmark`, cancel/close `cross`, `plus`/`minus`, zoom `zoomIn`/`zoomOut`, sound `audioOn`/`audioOff`, music `musicOn`/`musicOff`, help `information`/`question`, quit `exit`, lists `menuList`/`menuGrid`, buy/catalogue `shoppingCart`/`shoppingBasket`, build mode `wrench`, `star`, notifications `warning`, undo `return`, arrows `arrowLeft/Right/Up/Down`, `larger`/`smaller`, TV `movie`, `locked`/`unlocked`, `trophy`, `target`, load/save `import`/`export`.

---

## 4. UI and audio

**UI pack** (`Kenney_UIPack/`, PNG "Default" resolution; button 192×64, square 64×64; set 9-slice borders ≈ 16 px in the sprite importer). Colour folders `Grey` (neutral panels, bars background), `Blue` (primary buttons, selected tab), `Green` (positive: confirm, need bars high), `Red` (negative: cancel, sell, need bars low), `Yellow` (money, warnings). Each folder has `button_rectangle_flat` (default button), `button_rectangle_depth_flat` (pressed or raised variant), `button_rectangle_border` (outlined secondary button), `button_round_flat`/`button_round_depth_flat` (round speed and mode buttons), `button_square_flat`/`button_square_depth_flat` (panel backgrounds and catalogue tiles; 9-slice), `button_square_border` (selection frame), `check_square_color_checkmark`/`check_square_grey` (toggles: autonomy on/off), `slide_horizontal_color`/`slide_horizontal_grey`/`slide_horizontal_color_section` (need bars and volume slider fill/background), `slide_hangle` (slider knob; Kenney's spelling), `arrow_basic_e/w/n/s`, `icon_checkmark`, `icon_cross`, `star`, `star_outline`. `Extra/`: `divider`, `divider_edges`, `input_rectangle`, `input_outline_rectangle` (save-name field), `icon_play_light`, `icon_arrow_up_light`, `icon_arrow_down_light`. Fonts: `Font/Kenney Future.ttf` (titles) and `Font/Kenney Future Narrow.ttf` (body). Checked with fontTools: both fonts have 214 glyphs and include á é í ó ö ú ü Á É, but **not ő ű Ő Ű**, which Hungarian names need (for example "Kővári", "Szűcs"). Give the TMP font asset a fallback that has them: LiberationSans SDF, which ships with TextMeshPro. Or use LiberationSans for names and body text.

**Audio** (all `.ogg` except the ambience `.wav`):
| Purpose | File(s) |
|---|---|
| Button click | `Kenney_UIAudio/click1.ogg` (alt `click2`, `click3`, `Kenney_InterfaceSounds/click_001-003.ogg`) |
| Hover / rollover | `Kenney_UIAudio/rollover1.ogg`, `rollover2.ogg` |
| Toggle / tab switch | `Kenney_UIAudio/switch1-3.ogg`, `Kenney_InterfaceSounds/toggle_001-002.ogg`, `switch_001-002.ogg` |
| Select a resident / object | `Kenney_InterfaceSounds/select_001.ogg`, `select_002.ogg` |
| Open / close a panel or menu | `Kenney_InterfaceSounds/open_001.ogg`, `close_001.ogg`, `maximize_001.ogg`, `minimize_001.ogg` |
| Confirm / buy | `Kenney_InterfaceSounds/confirmation_001.ogg` (buy), `confirmation_002.ogg` (action queued), `confirmation_003.ogg` (income at 18:00) |
| Invalid placement / error | `Kenney_InterfaceSounds/error_004.ogg` (alt `error_006`) |
| Back / cancel queue item | `Kenney_InterfaceSounds/back_001.ogg` |
| Notification | `Kenney_InterfaceSounds/bong_001.ogg` |
| Scroll catalogue | `Kenney_InterfaceSounds/scroll_001.ogg` |
| Pick up furniture | `Kenney_InterfaceSounds/drop_001.ogg` |
| Place furniture | `Kenney_ImpactSounds/impactWood_light_000-002.ogg` (wood), `impactWood_medium_000-001.ogg` (big items), `impactSoft_medium_000-001.ogg` (sofa, bed, rug), `impactPlate_light_000-001.ogg` (kitchen/bath), `impactGlass_light_000.ogg`, `impactGeneric_light_000.ogg` |
| Sell | `Kenney_InterfaceSounds/drop_003.ogg` then `confirmation_001.ogg` |
| Rotate | `Kenney_InterfaceSounds/tick_001.ogg`, `tick_002.ogg` |
| Speech blips (conversation) | `Kenney_InterfaceSounds/pluck_001.ogg`, `pluck_002.ogg`, `question_001-004.ogg`, `glass_001-003.ogg` (pitch-shift 0.9–1.3 per resident) |
| Reaction pop | `Kenney_InterfaceSounds/drop_002.ogg` |
| Footsteps outdoor | `Kenney_ImpactSounds/footstep_concrete_000-004.ogg` (sidewalk), `footstep_grass_000-002.ogg` |
| Footsteps indoor | `Kenney_ImpactSounds/footstep_wood_000-004.ogg` (wood floors), `footstep_carpet_000-002.ogg` (carpets) |
| Day ambience | `OpenGameArt_ParkAmbience/ambience_park_birds_loop.wav`: 90 s seamless loop, mono 22.05 kHz (import as Vorbis, quality ≈ 0.5, `loadType = CompressedInMemory` or Streaming). Fade it down after sunset |

---

## 5. Interior finishes (ambientCG, 1K)

Folder `ambientCG_Interior/<id>/` holds `<id>_1K-JPG_Color.jpg` (sRGB), `<id>_1K-JPG_NormalGL.jpg` (import as Normal map; OpenGL convention = Unity's), `<id>_1K-JPG_Roughness.jpg` (linear; URP Lit uses smoothness, so invert it: smoothness = 1 − roughness. Bake it into the metallic map alpha in the builder, or use a constant smoothness). All 1024×1024, tileable. Real-world tile size where ambientCG lists it, otherwise a suggestion.

| Set id | Use | Looks like | Tile size (m) |
|---|---|---|---|
| `WoodFloor051` | floor | light-brown modern plank parquet, clean | 1.8 (listed) |
| `WoodFloor064` | floor | dark warm-brown wide planks | ≈ 2.0 |
| `WoodFloor007` | floor | mixed light/dark brown short-plank parquet | ≈ 1.5 |
| `Tiles139` | floor | beige/cream square stone tiles, classic (bathroom, hall) | 2.0 (listed) |
| `Tiles109` | floor | beige speckled stone tiles (kitchen) | 1.85 (listed) |
| `Tiles138` | floor | black square stone tiles, fine grid | ≈ 1.0 |
| `Carpet016` | floor | beige wool carpet | 1.7 (listed) |
| `Carpet012` | floor | dark navy plain carpet | ≈ 1.0 |
| `Plaster001` | wall | off-white matte plaster with soft clouding | ≈ 2.0 |
| `PaintedPlaster017` | wall | smooth light-grey/white painted plaster (best base for tinted paints) | ≈ 2.0 |
| `Plaster004` | wall | medium grey plaster, slightly mottled | ≈ 2.0 |
| `Wallpaper001A` | wall | near-white woodchip wallpaper (classic Budapest flat; tintable) | ≈ 1.0 |
| `Wallpaper002A` | wall | white woodchip wallpaper, finer grain | ≈ 1.0 |
| `Tiles010` | wall | white glazed wall tiles in a brick bond (bathroom, kitchen splash-back) | ≈ 1.0 |

For ≥ 12 wall paints: tint `PaintedPlaster017`, `Plaster001`, `Wallpaper001A`/`002A` with `_BaseColor` (for example white, cream, salmon, sage, sky blue, mint, terracotta, lavender, pale yellow, warm grey) plus the untinted `Plaster004` and `Tiles010`. That gives 12 or more finishes from 6 sets. Floors: the 8 sets above, optionally with a tinted variant.

---

## 6. Helper scripts (in `tools/`)
- `blender_inspect.py`: meshes, triangles, bounds, armature, bones, actions with frame ranges.
- `blender_pose_probe.py`: pelvis height and root travel at the start, middle and end of chosen actions.
- `recolor_skin.py`: tints the shirt UV block of a Kenney skin (made `humanMaleB/C`, `humanFemaleB/C`).
- `gen_furniture_table.py`: furniture table above from the Blender measurements.
- `make_supplement_icons.py`: the 7 HL supplement pictograms.
- `make_ambience_loop.py`: the 90 s ambience loop.
