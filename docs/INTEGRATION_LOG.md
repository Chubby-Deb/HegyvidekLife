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
  overlay, night). Playtest 08:00-16:00 (480 game min): 15 conversations, 0 errors/warnings, avg 1594 fps (worst
  second 682); every neighbour's heat recovers (end heat 12-100, no low stretch ongoing for more than 80 min at the end),
  no stuck residents (<= 1 stuck failure each), household needs >= 88 at the end.
- Known minor (not blocking): night shot street lamps give weak light pools; household thought bubbles show through
  the house shell when home view is off (may be intended: the player sees what the household thinks).
