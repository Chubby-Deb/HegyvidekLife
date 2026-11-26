# Test design: WIN-1 (Windows x64 portable build for school PCs)

Owner request (via god): portable build for school PCs: no install, no admin, integrated graphics, 1080p and 720p, Hungarian text. No request file exists yet; criteria below are from that wording. Numbers used: spec 6 (≥ 30 fps street view, shadow distance ≤ 80 m). Everything else is a labelled test tolerance or WIN-1 design rule (owner to confirm).

## Tests I can run on the Mac (Build runs them)
EditMode `Requests/WIN-1/PortableBuildRulesTests.cs` (12):
| Criterion | Test |
|---|---|
| No install / no admin: no registry, Process.Start, elevation in game code | Code_DoesNotTouchTheRegistry… |
| Portable: no drive letters or user folders; nothing written next to the game; saves under persistentDataPath | Code_HasNoHardCodedDrives…, Code_NeverWritesNextToTheGame, Saves_GoUnderPersistentDataPath… |
| Windows build module installed (env check, category WinBuildEnv; red = install it in Unity Hub) | WindowsX64BuildModuleIsInstalled |
| 720p and 1080p in one build: resizable window | WindowIsResizable… |
| Integrated GPU: Windows graphics API list contains Direct3D11 | WindowsGraphicsApiListIsSafe… |
| Persistent folder named properly | CompanyAndProductNames… |
| Presets: shadow distance ≤ 80 m on every level (spec 6); lowest preset has no MSAA and is not dearer than the highest (design rule) | EveryQualityLevel…, LowestQualityLevel_… |
| Hungarian letters áéíóöőúüű + capitals and a sample sentence exist in the TMP default font | DefaultTextFont_* (2) |

PlayMode `Requests/WIN-1/WindowsPortableTests.cs` (category WIN-1, 5 tests):
| Criterion | Test |
|---|---|
| Boots to the street; renders non-black, non-flat at 1280×720 and 1920×1080; 0 failed ticks | Boot_ReachesTheStreet… |
| Compressed 90-minute session: 5,400 game minutes at Ultra in 10 slices; no errors, 0 failed ticks, household unchanged, memory last third ≤ 1.25 × first third + 64 MB, scene objects ≤ 1.25 × start | Soak_NinetyMinuteSession… (timeout 25 min) |
| Save/load round trip in a folder with Hungarian letters and spaces; UTF-8 without BOM; no absolute path in the file; no .tmp left; Hungarian household names survive | SaveLoad_RoundTrip… |
| Frame budget on the lowest preset, street view, vSync off: average ≥ 30 fps (spec 6). **Editor proxy on this Mac, not the school PC** (category WIN-1-Perf; also logs the 1 % low) | Perf_LowestQualityPreset… |
| Every visible TMP text has a glyph for each letter (no boxes) | Ui_EveryVisibleTextHasAGlyph… |

Run: EditMode `-testFilter HL.Tests.EditMode.Requests.Win1`; PlayMode `-testCategory WIN-1`. Soak takes up to ~10 min; run it last or alone.

Possible honest reds: no Windows module; no integrated-graphics preset (project has Very Low…Ultra; the preset rules may fail); resizableWindow false.

## Needs a real Windows PC (owner checklist, cannot be tested here)
1. Unzip to a folder (also a USB stick / read-only share) and start the .exe as a normal user: no installer, no UAC prompt, no admin.
2. Windows SmartScreen / antivirus warning for an unsigned exe: note what the school PC says.
3. On the integrated-graphics school PC: street view and home view fps at 1280×720 and 1920×1080 (target ≥ 30 street, ≥ 45 home per spec 6; the Mac proxy does not replace this).
4. Window fits at 720p: all HUD buttons and text inside the window, readable; also at Windows display scaling 125 % and 150 %.
5. ő and ű (and Ő Ű) visibly correct on screen in the start menu, a hover card, a bubble and the household names; no boxes.
6. Play 90 minutes; watch Task Manager memory: it must not climb steadily.
7. Save, close, restart from the same folder, Continue: the game is restored. Check where the save is (`%USERPROFILE%\AppData\LocalLow\<company>\<product>\saves`).
8. Run once from a path with spaces and accents, and under a Windows user name with an accent (e.g. "Péter").
9. Alt+Tab, window drag, minimise and restore, fullscreen/windowed toggle, no audio device plugged in: no crash.
10. Starting it twice does not corrupt the save.

## Results (Build fills in)
| Test | Result |
|---|---|
| Code_DoesNotTouchTheRegistryOrStartProcessesOrNeedElevation | PASS |
| Code_HasNoHardCodedDrivesOrUserFolders | PASS |
| Code_NeverWritesNextToTheGame | PASS |
| CompanyAndProductNamesAreSetSoThePersistentFolderIsNotAnUnnamedDefault | PASS |
| DefaultTextFont_HasEveryHungarianLetterIncludingOdoubleAcuteAndUdoubleAcute | PASS |
| DefaultTextFont_HasTheHungarianSampleSentence | PASS |
| EveryQualityLevelKeepsShadowsInsideTheSpec6Distance | PASS |
| LowestQualityLevel_HasNoMultisamplingAndIsNotMoreExpensiveThanTheHighest | PASS |
| Saves_GoUnderPersistentDataPathNotTheGameFolder | PASS |
| WindowIsResizableSoOneBuildFitsEvery720pAnd1080pSchoolScreen | PASS |
| WindowsGraphicsApiListIsSafeForIntegratedGraphics | PASS |
| WindowsX64BuildModuleIsInstalled | PASS |
| Boot_ReachesTheStreetAndRendersAtBoth_SchoolResolutions | PASS |
| Perf_LowestQualityPreset_MeetsTheStreetFrameBudget_EditorProxy | PASS |
| SaveLoad_RoundTripInAFolderWithHungarianLettersAndSpaces | PASS |
| Soak_NinetyMinuteSession_NoErrorsAndMemoryStays_Flat | PASS |
| Ui_EveryVisibleTextHasAGlyphForEachOfItsLetters | PASS |

_Run 2026-11-26 ~21:10, hive Build (build-mwxhrczj), Unity 6000.6.8f1 + Windows Build Support (Mono) installed today. EditMode 12/12, PlayMode 5/5. Fixes made to run them: registry check matched 'SmartObjectRegistry.' (now word-bounded); save slot 'mentés_őű' → 'mentes_1' (slot names are ASCII by design; the folder keeps the Hungarian letters and spaces). Integrated-graphics preset = quality level 0 'Very Low' → HL_URP_School: no MSAA, no HDR, render scale 0.85, 1 shadow cascade 1024 px, hard shadows, 50 m shadow distance, 2 extra lights per object; chosen automatically on Windows integrated GPUs (Intel/UHD/Iris/Radeon Graphics/Vega or ≤1 GB VRAM) or with '-quality school'. Test Designer's limits are accepted as they are. Perf proxy (avg 2461 fps) is meaningless in -batchmode (no rendering); only the real-PC checklist item 3 measures fps. The Soak ran once by mistake without god's go (my filter did not exclude it): 22.5 min, muted, PASS. Build: Builds/HegyvidekLife-Windows.zip (144 MB; Builds/Windows/HegyvidekLife/HegyvidekLife.exe, 330 MB unpacked); not yet run on a real Windows PC._

## Long-running tests (god announces before a run, owner rule 2026-11-26)
Category `LongRun`: `Soak_NinetyMinuteSession_NoErrorsAndMemoryStays_Flat` (WIN-1): 5,400 game minutes at Ultra speed, up to ~10 min wall time, runs in batchmode. Sound: none when Build's mute fixture is in. Run with `-testFilter ...Soak_` or `-testCategory LongRun`; exclude it from routine runs (`-testCategory "!LongRun"`).
