# Integration log

## Pass "initial", attempt 1 (2026-11-17)

### Step 1: contract requests
- check.sh NUnit glob (M1/M9 requests): already `net4*` in tools/check.sh; `tools/check.sh --tests` OK.
- M7/M8 requests: added `GetPaintCost(int,string)`, `CurrentIssue`, `HoverRoomId` to `IBuildService`
  (HomeBuildContracts.cs); `FinishDef.Price` comment now says per m². Only `BuildService` implements it (already had them).
  M8's reflection binder (BuildServiceExtras) keeps working unchanged.
- M2 request 1: SceneBuilder calls `WorldBuilder.ApplySceneLighting()` (try/catch) before M9's lighting settings.
- Not applied: M8 item 4 (IClock has no hold query; harmless double action), M8 item 5 (optional settings fields).
- M5 item 1 already satisfied (ContextMenuView closes on Secondary PointerClicked); M3 ships SelectionMarker.
- Step 2: real compile clean (0 errors, 0 warnings) after the contract change.
- Step 3, BuildAll #1: `[HL] BUILDALL OK` but with real defects in the warnings:
  - `world_ground.fbx has no object 'ground'`, `world_collision.fbx has no object 'col_buildings'` -> no building
    colliders, no ground collider, selected-house prism missing. Root cause: single-object FBX files are collapsed by
    the importer (mesh on the root, named after the file). Fix: SourceMeshes.ByMaterial accepts the collapsed root.
  - TMP Essential Resources never imported (TMP's Package.Import is queued and never runs in batch executeMethod; its
    path lookup `Packages/com.unity.ugui` also does not exist on disk). Fix: UIBuilder unpacks the .unitypackage
    (gzip tar) itself from PackageInfo.resolvedPath, GUIDs kept; TMP importer remains the fallback.
- BuildAll #2/#3: BUILDALL OK, 0 problems, 0 exceptions; buildings 5193 tris, ground 192704 tris, selected prism 12 tris, NavMesh 11554 tris; UI font LiberationSans SDF. (Social bubble font: TMP default at runtime, which is now LiberationSans via TMP Settings.)
- Step 4: EditMode 98/98 passed.
- Step 5, PlayMode run #1 (stopped early after the screenshots/playtest, root causes known):
  - Clock never advanced (playtest: 0 game minutes in 418 s). Root cause: the first-run "How to play" window
    (HelpOverlay.ShowIfFirstRun on GameStarted) is a modal with HoldReasons.Menu; tests start with default settings
    (ShowHelpOnStart = true) so time stays stopped in every test. Fix: GameTestUtil.LoadAndStartNewGame turns
    ShowHelpOnStart off before NewGame and asserts the clock is not held afterwards. (Game behaviour unchanged.)
  - 01_street_overview: GodCamera's (correct) occlusion avoidance pulled the camera in front of a facade because the
    pose looked across the houses. Fix: the test pose goes along the street (yaw +20, pitch 55).
  - Residents not visible in any shot (selection ring visible, no body); 11/12 neighbours log "no NavMesh within 3 m".
    Diagnosing with a temporary ZzDiagTests (removed afterwards).
  - Neighbours "no NavMesh within 3 m": only 67 of 217 OSM doors have NavMesh within 3 m (others open onto lawns/yards
    or lie outside the bake). Fix: ResidentsRoot.CacheWorldPoints keeps only doors with NavMesh within NavSnapDistance
    (falls back to all doors when none qualify). Warnings gone.
  - Residents invisible (ring and bubbles shown, no body). Diagnosed at runtime: Animator.humanScale was 74.68 instead
    of ~0.75 -> hips posed ~55 m above the resident, body stretched out of view (the real game was affected, not only
    the batch screenshots). Root cause: characterMedium.fbx kept a stale humanDescription.skeleton across re-imports.
    Fix: CharacterImport.ConfigureKenneyModel measures the avatar's human scale and, when outside 0.2-3, lets Unity
    regenerate the skeleton (NoAvatar -> CreateFromThisModel, explicit bone map re-applied); now 0.747.
    Regression test: EditMode Project/ResidentAvatarTests (human scale, head height, body bounds after an update).
    (A first attempt renaming the skeleton root broke avatar creation - "Parent for 'Root' differs" - and is repaired by
    FixRootNameClash, which only neutralises a non-root entry named like the model.)
  - Also changed while diagnosing, kept because they are correct and cheap: resident Animators use AlwaysAnimate
    (CullUpdateTransforms leaves batch-mode/offscreen residents in bind pose); CPU skinning (PlayerSettings.gpuSkinning
    false, 14 x ~1k vertices); ScreenshotUtil sets updateWhenOffscreen on skinned renderers and does a warm-up render.
- Rerun: compile clean, BUILDALL OK (avatar human scale 0.747), EditMode 99/99 passed (incl. ResidentAvatarTests).
- PlayMode run #2: 10/11 passed. Residents now visible and animated in every shot (no T-pose), HUD/bubbles/flat OK,
  playtest 480 game min, 10 conversations, 0 errors, avg 1648 fps. Remaining:
  - SmokeTests.MainSceneLoadsWithEveryServiceAndNoErrors: calls NewGame itself, so the first-run help hold stopped
    the clock. Fix: GameTestUtil.DisableFirstRunHelp() shared helper, called there and in LoadAndStartNewGame.
  - 03_conversation: bubbles above the heads were cut off at the top edge (near-horizontal close-up). Fix: test pose
    looks down on the pair from 8.5 m, pitch 32.
  - Playtest: most neighbours sat at Heat comfort 0 for hours (strolling in the 35 C sun; AC6 "residents seek shade").
    Fix (NeighbourRoutine): below heat 35 on a hot sunny day strolling weight x0.4, shelter/bench x2, and a
    neighbour that is already in shade lingers 15-25 min to cool off instead of picking a new walk.
  - Follow-up: with spec rates (sun ~-1/min at 35 C, shade +0.15/min above 30 C) shade alone cannot recover heat, so a neighbour below heat 15 on a hot day (09:00 to bedtime-2h) takes a 1.25 h cool-down break at home (indoors +1/min, like the energy nap), and hot-day strolls are capped at 60 m.
- ResidentAgent: added a progress-based stuck check (remaining path must shrink 0.5 m per 20 s/game min, else repath
  once, then Fail(Stuck)); the old check only caught agents that moved < 5 cm in 4 s, so jittering agents never failed.
- Final verified state of this attempt: check.sh --tests OK; real compile 0 errors/0 warnings; BUILDALL OK (0 problems,
  avatar human scale 0.747); EditMode 99/99; PlayMode 11/11; 10 screenshots reviewed (textured street, animated
  residents, bubbles, HUD, flat in home view, build mode, heat overlay, night). Playtest 480 game min, 13
  conversations, 0 errors/warnings, avg 1716 fps (worst second 924), household needs all >= 79 at the end.
- NOT GREEN, remaining (M3 NeighbourRoutine/ResidentAgent behaviour):
  1. 5 of 12 neighbours (ids 5, 9, 10, 11, 13 with seed 4242) end the 08:00-16:00 playtest with Heat comfort 0-5 that
     never recovered, and they spend 180-385 consecutive game minutes in a single Moving action (e.g. id 10: 5 actions
     started, 0 completed, 516 m walked). Walking is ~1.3 m per game minute by design (1 game min = 1 real s), so a
     150-230 m stroll / walk home takes 2-5 game hours in the sun. The idle-time fixes above (cool-off in shade,
     heat break, 60 m hot-day strolls) never trigger for them because they never become idle. Next step: find which
     action they are in (add the current action kind/target distance to PlaytestTelemetry), then bound neighbour walk
     lengths (e.g. LiveBandMetres 230 -> ~60, stroll 15-60 m, doors near the home band) or cancel a routine walk when
     heat drops below ~25 and redirect to the nearest shade/café.
  2. Minor: night shot (10) - street lamps give almost no light pools; thought bubbles of the household show through
     the house shell when home view is off.

## Integration pass "initial", attempt 2
- Resumed from attempt 1's remaining item (neighbour heat never recovers).
- PlaytestTelemetry: per resident now also `LongestMovingAction` (label, source, straight-line distance at start),
  `MovingMinutesByAction`, `HeatLowMinutes` and `LongestHeatLowMinutes` (heat < 20, unbroken). The moving timer now
  restarts when one moving action replaces another.
- Root cause (code review + telemetry): Core autonomy (decides every game minute, before the routine's 1.5-6.5 min idle
  grace) advertised every street object regardless of distance (0.05 score/m), and the routine's own ranges were
  bench 140 m, shelter 220 m, café 260 m, strolls 150 m in a 230 m band, tram arrivals up to 400 m from home. At
  ~1.3 m per game minute these are 2-5 hour walks in the sun; the routine's heat fixes only ran when idle.
- Fix 1 (M1 Core): Balance.ObjectSearchRadius 90 m (objects further away not advertised) and
  Balance.NeighbourHomeRadius 90 m (street objects further than that from a neighbour's door not advertised to them).
  EditMode tests: AutonomyTests.ObjectsBeyondTheSearchRadiusAreNotAdvertised, NeighboursStayNearTheirOwnDoor.
- Fix 2 (M3 NeighbourRoutine): band 80 m, strolls <= 60 m (hot: 35 m, also capped by straight-line distance), bench
  70 m, shelter/café 90 m and within the band; ResidentsRoot tram arrivals within 120 m. Below heat 20 on a hot sunny
  day the routine now drops any non-player action that brings no relief (also autonomy ones, also while moving) and
  takes a 1.25 h cool-down break: home if within 60 m, else ducks into the nearest reachable door within 45 m (cool
  stairwell/shop; away like a home visit, +1/min), else an ice cream within 100 m, else the walk home.
- Run after fixes 1-2 (before duck-in): EditMode 100/100, PlayMode 11/11; heat better but 4 neighbours still ended at
  heat 3-7, and neighbour 14 failed 442 actions with no_path (walked 2 m).
- Fix 3 (M3 ResidentsRoot): doors and tram stops must have a complete NavMesh path to the street in front of the
  selected house (some door NavMesh patches are islands); TryDoorNear for the duck-in uses all reachable doors.
- Run after fix 3 (2026-11-17 14:24): EditMode 101/101; PlayMode 10/11; playtest 480 game min, 19 conversations,
  0 errors, avg 1712 fps; every neighbour's heat recovers (end heat 34-86, longest heat<20 stretch 107 min), no
  resident ends at 0 in any need.
  Failing: SmokeTests.SaveThenLoadRestoresTheGame, household resident 1 restored 0.81 m from its saved position.

## Integration pass "initial", attempt 3 (2026-11-18)
- SaveThenLoad root cause: Load publishes GameStarted synchronously -> ResidentsRoot.PlaceHousehold/PlaceNeighbour ->
  ResidentAgent.PlaceAt snapped the saved position onto the NavMesh (EnableNavAt) and reported it back to Core. A
  resident saved while using an object (sofa/chair slot, off the NavMesh) came back up to ~1 m away (AC11 "exactly").
  Fix (M3): PlaceAt(position, yaw, exact) - for restored residents the saved position is kept and the NavMeshAgent
  stays off; the next walk snaps onto the NavMesh through EnsureOnNavMesh (all nav calls already go through it).
- check.sh --tests OK; real compile 0 errors; BUILDALL OK; EditMode 101/101.
- PlayMode after the SaveThenLoad fix: 11/11. Screenshot review found 03_conversation with an empty, see-through
  bubble box. Root cause: bubbles fade/pop in over 0.15 s REAL time; the shot waited 3 frames (~2 ms at ~1500 fps).
  Fix (test): ScreenshotTests.ConversationShot waits 0.5 s realtime before the shot (game paused, bubbles stay).
- Playtest still had neighbours ending at heat 2-18 with 75-143 min unbroken below 20. Root causes (M3
  NeighbourRoutine): (a) a shaded seat counted as heat relief even above 30 C, where shade gives +0.15/min against
  ~1/min in the sun; (b) a long walk home counted as relief, so a neighbour 100+ m from home walked 60-110 min in the
  sun. Fixes: shaded seats count as relief only up to 30 C; SeekHeatRelief after the duck-in (45 m) and ice cream
  (100 m) tries any reachable door clearly (20 m) closer than the own one; GoHome counts as relief only when home is
  within 60 m or no door is clearly closer (HomeIsBestShelter).
- Final verified state (attempt 3): check.sh --tests OK; real compile 0 errors / 0 warnings; BUILDALL OK (0 problems);
  EditMode 101/101; PlayMode 11/11; 10 screenshots reviewed (textured street, animated residents with rings, readable
  speech bubble in 03, tram stop, house facade, home cut-away with bubble, build catalogue, HUD with needs, heat
  overlay, night). Playtest 08:00-16:00 (480 game min): 15 conversations, 0 errors/warnings, sim-loop 1594 it/s (worst
  second 682; batch mode draws no frames, so this is NOT the rendered frame rate: see the built player's perf.json,
  review round 1 M9); every neighbour's heat recovers (end heat 12-100, no low stretch ongoing for more than 80 min at the end),
  no stuck residents (<= 1 stuck failure each), household needs >= 88 at the end.
- Known minor (not blocking): night shot street lamps give weak light pools; household thought bubbles show through
  the house shell when home view is off (may be intended: the player sees what the household thinks).

## Review round 1, CROSS fixes (2026-11-24)
- Correction to attempt 3: shot 05_home_shell.png was listed as "house facade" OK, but the camera (pitch 18, 38 m) and
  shot 10 (pitch 22, 45 m) sat inside the building across the street (floating balcony slabs, railings and glass in the
  foreground; scores 2 and 3). ScreenshotTests now uses 35 deg / 18 m for 05 and 40 deg / 22 m for 10, and every shot
  fails when the camera is inside a building other than the player's house. Not yet re-run.
- USER-001 (camera zooms only at the player's house): implemented, but NOT verified. The recorded Logs/editmode.xml
  (2026-11-18 01:05, 101 tests) predates HomeOcclusionTests, and Logs/playmode.xml (01:08) predates the GodCamera/Menus
  edits. Pending: full `tools/unity.sh editmode` and `tools/unity.sh playmode` runs on the current code (no filter;
  HomeOcclusionTests and FurnitureInUseTests must appear with failed="0"), then the Play Mode steps in
  docs/requests/USER-001-camera-home-only-zoom.md. docs/state/playable.json is set to "partial" with this in notDone
  until that run is logged here.

## Integration pass "after review 1", attempt 1 (2026-11-24)
- Requests applied: M7 5 (`PlacementIssue.BlocksPath = 8`; validator KeepsRoomConnected branch, IssueText "This would
  block the way", UiText, test WardrobeAcrossTheHall switched), M7 6 (`PlacedItemSave.Paid`; CaptureLayout writes 0 for
  starter items else the catalogue price, RestoreLayout marks Paid == 0 items free), M9 2 (unity.sh removes stray
  Assets/InitTestScene*.unity after taking the lock), M3 1 (playtest.json `NoPathTargets` per resident), M3 2
  (PlaytestTests asserts per resident StuckFailures and NoPathFailures <= 2 per 8 h). CROSS 1-2 and M7 1-3 documented in
  ARCHITECTURE 8.2 / 8.4 (already in the contracts). M9 1 and M5 1 were already in place.
- check.sh --tests OK.
- Real compile 0 errors; BUILDALL OK (10.6 s, scene 0 problems, NavMesh 11560 tris); EditMode 123/123 (HomeOcclusionTests 4, FurnitureInUseTests 2, PlacementValidatorTests 5).
- PlayMode run 1 (15:11): 10/13. Failing: (a) NightRoutineTests.NeighboursGoHomeAtNight: Gulyás Kinga (id 10) still on
  the street at Day 2 01:00 (queue 1, awake); (b) PlaytestTests: new AC10 check, Pintér Kinga 8 no_path failures, all
  to benches (#26, #31, #32, #35, #42); (c) ScreenshotTests 07: ghost at the "free spot" is OutsideRoom.
- (c) root cause: the test runner's Game view has no focus, so the Input System routes the test's queued Mouse events
  to the editor and the game's pointer action stays at (0, 0) (ghost drawn at the bottom-left corner, OutsideRoom).
  Fix (test): ScreenshotTests sets InputSystem.settings backgroundBehavior = IgnoreFocus and
  editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView while it drives the pointer (restored in TearDown);
  the failure text now includes the live pointer, the wanted point and the camera rect.
- (b) root cause: Core autonomy picks street objects without any NavMesh knowledge (M3's routine already filters with
  ResidentAgent.CanReachObject / IsRecentlyUnreachable); benches whose approach points lie on another NavMesh region
  were chosen again and again (8 no_path for one neighbour, 1-2 for four others). Fix: new contract gate
  `ObjectGates.ObjectReachable(residentId, SmartObject)` (Contracts/ObjectGates.cs, default true, same pattern as
  SocialGates); Core Autonomy.Choose checks the chosen UseObject candidate, remembers an unreachable one in the
  resident's fail memory (Resident.RememberUnreachable, 30 min) and takes the next candidate above the cut-off; M3
  ResidentsRoot installs `agent.CanReachObject` in Awake and resets the gate in OnDestroy.
- (a) root cause: night owls got bedHour up to 23:45, plus the 30 min "let it finish" grace, then up to ~60 game
  minutes of walking home inside the 80 m band: still walking at 01:00. Fix (M3 NeighbourRoutine): LatestBedHour 23:00,
  and after 00:45 a neighbour still walking (or queued) home slips in where they are (GoAwayNow(true), as for an
  unreachable door).
- EditMode 124/124 (new AutonomyTests.ObjectsTheSceneCannotReachAreNotChosen). PlayMode run 2: 12/13 (Night and
  Playtest green); 07 still failed: pointer (0, 0). Diagnostics: the native Mouse was already DISABLED (the unfocused
  editor applied BackgroundBehavior.ResetAndDisableNonBackgroundDevices before the test changed the setting), and a
  disabled device drops queued events. Fix (test): InputSystem.EnableDevice(mouse) when disabled.
- Then 07 passed but the shot showed no ghost: logged ghost bounds -> it stood on the bedroom floor behind the
  full-height bedroom/living-room wall (cut-away lowers only walls facing the camera on the outside). Fix (test):
  FindPlacementSpot only takes floor points the camera sees (no wall in between except the stub of a lowered wall).
  Now 07 shows a green armchair ghost in the living room and 07b a red ghost in the hall. The build panel hint polls
  every 0.1 s real time, so 07b still said "Looks good"; the test waits 0.5 s realtime before each build shot.
- PlayMode run 3 (full): 10/13, but environmental: the Mac stalled (34 min gap between two 1-second tests, load average 18, playtest 231 sim-loop fps vs ~1800 before); timing tests (NeedsChangeOverTime, Heat recovery, Playtest 389/480 min) failed. Re-run under caffeinate. Playtest itself: 0 no_path for every resident, <= 2 stuck, 19 conversations, 0 errors.

## Playable stage, USER-001 verification (2026-11-25)
- check.sh --tests OK; real compile 0 errors / 0 warnings; EditMode 124/124.
- USER-001 bug: the home prism is not on Layers.Buildings (SplitSelected -> Shade + ShellClick/Interactable), so the home
  never pulled the street camera in. Fix (M5 GodCamera): cast also against the HomeShell-tagged shell collider
  (HomeOccluder()), accept only that collider among non-Buildings hits. Details in docs/requests/USER-001-camera-home-only-zoom.md (DONE).
- PlayerSmokeCheck gained OcclusionProbe (USER-001 in the built player). Built player smoke: SMOKE RESULT OK (15 checks,
  0 errors, 0 exceptions, Player.log without warnings). PlayMode Screenshots+Smoke 11/11, Logs/screens refreshed.

## EDU-1 species hover (2026-11-26, hive Build agent build-mwxhrczj, continuing the desktop session's tree)
- Species re-imported from the 15:52 data (10 species, 94 street trees matched, 3 with species from tree_positions.json; String Table 'Species' hu).
- T06b fix (test): the count regex matched the decree number "269/2007." in sourced hover text; decree numbers are stripped before the check and words got \b boundaries ("pont" no longer matches "időpont").
- UiTooltip.Position: in camera-space canvases (screenshot capture) the pointer is converted with the canvas camera; before, the card was placed off-screen and hover_01.png showed no card. T11 now re-queues the pointer in capture pixels and asserts the card is shown at capture time.
- check.sh --tests OK; EditMode 173/173 (+4 WIN-1 tests red by design, not EDU-1); PlayMode EDU-1 9/9 (SpeciesHoverTests 6 + Requests.Edu1 3). Screens: docs/edu/visual/edu1/hover_01.png, hover_02_not_recorded.png, journal_01.png.
- Reviewer pass (--role reviewer) pending: free cap until 2026-11-27 00:00 UTC.

## 2026-12-10 ARCH-UU-1: adopt Unity-Utils @ a6416dda30 (Build)
- Packages/manifest.json: `com.gitamend.unityutils` from https://github.com/adammyhre/Unity-Utils.git#a6416dda307ebfcd0243c58876a101af9a6e5d14 (whole package, v1.0.23, pinned); packages-lock.json updated by Unity.
- asmdef reference `UnityUtils` added to HL.Game, HL.EditorTools, HL.Tests.EditMode, HL.Tests.PlayMode; not HL.Core or HL.Contracts.
- Unity compile: 0 errors, no CS0618 from our code; check.sh --editor --tests OK.
- Guard tests (Test Designer, Requests/ARCH-UU-1, category ArchUu1): 6/6. Full EditMode 346/346; PlayMode !LongRun 48/49 then 49/49 after a T11 listener-timing fix (separate commit).
- Not yet used by any code: Co-builder replaces duplicate helpers module by module.
