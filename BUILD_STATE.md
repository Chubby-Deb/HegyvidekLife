# Hegyvidék Life — build state (read this first when resuming)

**Goal:** Unity life-sim on the Böszörményi út model: residents with needs + heat comfort, moods, conversation
bubbles, and the salmon house (Böszörményi út 16) whose flat the player furnishes. Full spec: `docs/GAME_SPEC.md`.

**Owner session:** "Böszörményi út 3D environment" (`local_f01aba8c-46f7-4660-ad17-032baa59a270`). It runs the
build as a Workflow (multi-agent). The user asked for the work to keep going unattended and to restart
whenever the usage limit resets.

**Status:** IN PROGRESS   <!-- set to COMPLETE only when every acceptance criterion in the spec is verified -->

## Plan to playable (revised 2026-11-17)
Priorities, from the user's requests: (1) the required features on the real street: conversation bubbles, moods
(needs + heat), Böszörményi út 16 with a furnishable flat; (2) a game the user can launch on this Mac; (3) no mistakes:
compile clean, tests, playtest telemetry, visual check of in-game screenshots, adversarial review; (4) efficiency:
resumable stages, one watchdog. Model polish (critic round 5: taller trees, backdrop roads, stair, Town Hall) is deferred.

Remaining stages (stage key -> what done means):
1. `module_M4`, `module_M8` -> social bubbles/conversations and the full HUD/menus written, check.sh passes.
2. `integrate` -> real Unity compile clean, BuildAll OK, EditMode + PlayMode tests pass, screenshots + Logs/playtest.json.
3. `playable` -> Builds/HegyvidekLife.app launches into the street with residents, HUD and camera, no exceptions in
   Player.log; PLAYING.md explains how to play. The user is told at this point.
4. `review_1`, `review_2` -> 5 reviewer lenses (incl. a visual critic on in-game screenshots) + skeptical verification,
   confirmed findings fixed, integration green again.
5. `final` -> app rebuilt, AC1-AC14 checked in docs/ACCEPTANCE.md, README.md, Status COMPLETE.

## How to resume
1. Read `docs/GAME_SPEC.md` (binding) and the stage files in `docs/state/*.json` (each finished stage writes one).
2. Stages, in order. A stage is done when its state file says `"status": "done"`:
   - `assets`        CC0 packs downloaded into `Assets/ThirdParty/`, manifest `docs/ASSETS.md`
   - `architecture`  asmdefs + `Assets/Scripts/Contracts/` + `docs/ARCHITECTURE.md`, compiles
   - `module_M1` … `module_M9`  the nine modules of spec section 7
   - `integrate`     real Unity compile clean, `ProjectBuilder.BuildAll` OK, EditMode + PlayMode tests pass, screenshots in `Logs/screens/`
   - `review_round_<n>`  reviewers' confirmed findings fixed and re-verified (repeat until a round finds nothing)
   - `final`         macOS build in `Builds/`, acceptance criteria AC1–AC14 checked one by one
3. Continue with the first stage that is not done. Stages are idempotent: an agent that finds its state file done returns it.
4. Rules that matter most: only one Unity at a time (`tools/unity.sh`), fast checks with `tools/check.sh`,
   no hand-written scene/prefab YAML, stay inside your module's folders, download CC0 packs instead of
   hand-building content, nothing copied from The Sims.

## Workflow (owner session only)
- Current script (v2, streamlined): `/Users/csabadebreceni/.claude/projects/-Users-csabadebreceni-Cool-Commons---DUT-PhD-Project-Proposal/c15b6e37-28ef-4487-8d06-370c8ab04187/workflows/scripts/hegyvidek-life-build-v2-wf_7b888884-242.js`
- Latest run: `wf_b41692ba-7ef` (2026-11-26: reviews + final; playable done 2026-11-25 incl. USER-001 verified). Before: `wf_91f064a6-bcf` stopped when the session ended after finishing playable. (2026-11-25: redo playable, which was reopened as partial for the USER-001 Play Mode check, then reviews + final). Before: `wf_44b8083c-a89` stopped when the session ended. (2026-11-24, review rounds + final; playable done 2026-11-20, Builds/HegyvidekLife.app + PLAYING.md). Before: `wf_00084d79-2e8` failed at the weekly limit in review fix r1. (2026-11-18 evening, relaunch at playable after wf_f327f5a2-21a stopped near the end of playable: Mac build + smoke OK, PLAYING.md missing). Before: `wf_f327f5a2-21a`. Before: `wf_539564ca-004` (stopped when the session process ended, after finishing integrate; relaunch at integrate after wf_acdf0e99-0e7 died silently 2026-11-17 14:24 during integrate #2; all modules done). Before: `wf_acdf0e99-0e7` (2026-11-17 12:47, finished M4+M8). Previous: (launched 2026-11-17 ~10:15 CET, modules in batches of 3 on Opus). Earlier: `wf_7b888884-242` halted at the 5-hour limit after 2 resets (done: architecture, assets, M5).
- **Relaunch after a halt:** `python3 tools/resume_args.py` prints `{"done": [...], "reviewDry": ...}` from `docs/state/`;
  launch the v2 script with exactly that as `args` (fresh run). Finished stages are skipped without spawning agents.
  Never relaunch while a workflow is still running (agents write to `.../subagents/workflows/<run>/` continuously).
- The workflow runtime itself restarts agents killed by the 5-hour limit when the window resets; the agents then
  continue from `docs/progress/<stage>.md`. A whole-run halt happens at a weekly limit or a real blocker.
- Watchdogs: scheduled task `hegyvidek-life-watchdog` (hourly, cheap fresh session; nudges the owner session only
  when nothing in the build changed for 45 min) and an in-session cron every 3 h as backup.

## Efficiency notes (check-up 2026-11-16)
- v1 spent ~670k output tokens without finishing a stage: agents cut off by the 5-hour limit were restarted from
  scratch twice, then the weekly Fable limit stopped them. v2 fixes this with progress files + resume instructions.
- v2 sets effort explicitly (medium for assets/verification, high elsewhere, never the session's max), skips done
  stages via `args`, uses 5 reviewer lenses and at most 2 review rounds (low findings only fixed alongside confirmed
  ones), and caps integration attempts at 6 (initial) / 4 (after a review round).
- The old hourly in-session watchdog was removed: each fire re-read this session's ~570k-token context even while the
  build was healthy.

## Environment (verified 2026-11-16)
- Unity 6000.6.8f1 at `/Applications/Unity/Hub/Editor/6000.6.8f1`, licence resolves in batch mode.
- Packages resolved; first import of `Assets/World` (126 MB, 134 chunk objects) done.
- World export can be regenerated: `Blender -b --python "~/Blender Projects/hegyvidek_generator/export_unity.py" -- "<project>/Assets/World"`.
- A `caffeinate -i -m -s -t 604800` process keeps the Mac awake (stop with `pkill caffeinate`).
- Scheduled task `hegyvidek-life-watchdog` nudges the owner session hourly while Status is not COMPLETE.

## Log
- 2026-11-16 Project created, packages added, world exported and imported, tools and spec written. Workflow started.
- 2026-11-16 ~11:30 v1 halted at the weekly Fable limit (no stage finished; contracts + downloads salvaged). Efficiency check-up done; v2 workflow launched on Opus 5.5 from the salvaged state.
- 2026-11-17 ~10:15 World re-exported into Assets/World after visual-critic round 3 (rails along the whole street, real backdrop buildings, new trees; same object names, world.json keys and selected house; new materials curb, crown, plaster_redbrown, rail redefined). Workflow relaunched as wf_eba44d40-528 with module batches of 3.
- 2026-11-17 ~11:00 World re-exported again after the critic's round-4 regression fixes (slab tone, grass colour and sheen, cafe chairs). Same structure and selected house.
- 2026-11-17 12:45 Weekly limit reset early. Done: architecture, assets, M1, M2, M3, M5, M6, M7, M9. check.sh NUnit path fixed (requests M1/M9). Added the 'playable' milestone. Relaunching.

- 2026-11-18: USER-001 (camera zooms in only at the home): GodCamera now ignores occlusion hits off the home footprint (HomeOcclusion). check.sh OK. Play Mode verification left to the next integration pass, because wf_f327f5a2-21a holds Unity.
