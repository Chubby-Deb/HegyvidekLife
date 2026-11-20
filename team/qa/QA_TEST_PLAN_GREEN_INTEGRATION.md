# QA test plan — green integration build

**Scope:** Current integration candidate for Hegyvidék Life, from `docs/GAME_SPEC.md` and `BUILD_STATE.md`.
**Candidate baseline (reported, not rerun by QA):** compile clean; `ProjectBuilder.BuildAll` succeeds; EditMode 101/101; PlayMode 11/11. The team status also reports 10 screenshots, 480 simulated game minutes, and zero logged errors. Preserve the exact source logs and candidate revision when available; do not treat this report as proof of the interactive acceptance criteria.
**Constraint:** Do not start Unity while the build session holds its lock. This plan is documentation only. Run runtime checks after the build owner releases the lock and identifies the candidate revision/artifact.

## 1. Repeatable setup

1. Record date/time, tester, machine/OS, Unity version, candidate git revision (or build identifier), and whether testing uses `Main.unity` or the macOS app. Keep one candidate for a whole run.
2. Confirm with the build owner that the Unity lock is released. Do not run Unity or modify `Assets/` before that. For a reproducible clean-build check, use the project’s documented clean-checkout/`Assets/` procedure and capture the exact commands and exit codes; do not delete or regenerate the active owner’s assets.
3. Preserve baseline artifacts: `Logs/compile.log`, `Logs/build.log`, `Logs/editmode.xml`, `Logs/playmode.xml`, `Logs/playtest.json`, and `Logs/screens/` (or their copies from the candidate run). Verify they correspond to the recorded candidate before citing them.
4. Start the candidate through the approved route. Use a new game for first-run checks; use a separate disposable save for persistence/build-mode checks. Record resolution and graphics settings. Keep the same settings for performance measurements.
5. For deterministic comparisons, record starting clock, temperature, resident, location and needs. Repeat a scenario from the same starting save/state. Do not infer absent telemetry: mark it **Instrumentation gap**.
6. Capture evidence as described below. Keep originals unedited; use filenames `AC##_short-description_<candidate>_<run>.<ext>` and include a timestamp or a manifest mapping each filename to test step.

## 2. Acceptance coverage and expected results

| AC | Check and expected result | Evidence / status rule |
|---|---|---|
| AC1 | Clean-checkout compile has zero errors; `BuildAll` completes; EditMode and PlayMode suites pass. Current reported baseline is compile clean, BuildAll succeeds, 101/101 and 11/11. | Preserve command transcript, revision, exit codes, full test XML/logs. Current = **reported pass**, awaiting QA confirmation on candidate. |
| AC2 | Run `Main.unity`/app in street view. Textured Böszörményi út, correct materials, alpha-tested leaves, sky, sun and shadows render; dev Mac sustains ≥30 fps in street view. | Screenshots at fixed camera positions plus 60-second frame-time/FPS capture, resolution/settings/device. Screenshot alone cannot establish FPS. |
| AC3 | Pan end-to-end with WASD/arrows and edge-drag; orbit with Q/E and middle-drag; zoom; right-drag pan; jump/follow home. Camera remains within modeled area and controls respond smoothly. | Short video or timestamped screenshots at start/end and control notes; list each input tried. |
| AC4 | Select either household member, issue a valid ground/object interaction, observe sidewalk NavMesh travel and correct walk/idle/use animation; queue is visible and cancellation stops/removes the chosen action. | Video plus before/after queue and resident screenshots; record destination and action. |
| AC5 | Observe all seven needs; each decays while applicable and is restored by its appropriate object/action. Mood, dominant feeling and moodlets respond and appear in HUD/above-head indicator. | Start/end values and screenshots/video for each need/action pair; note any need not exposed or not instrumented. |
| AC6 | Over a controlled hot-afternoon interval, direct sun reduces heat comfort; tree shade, shelter and home recover it; temperature follows game clock; autonomous resident seeks shade. | Same-state before/after needs, clock, temperature, resident position, shade condition and video; include overlay if available. Compare measured direction with spec, not unsupported inferred rates. |
| AC7 | Trigger autonomous and directed conversations. Speech, reaction and low-need thought bubbles show icon/text above heads, remain readable without head overlap, and conversation changes relationship/social need and sometimes moodlets. | Video showing complete turns; before/after relationship and social need, text/icon legibility screenshots at default zoom. |
| AC8 | Enter selected house (Böszörményi út 16); shell hides in home view; flat shows rooms/furniture. Test walls-up, camera-facing cut-away and walls-down; use furniture and move residents through door. | Screens/video for shell, each wall mode and door transition; note any inaccessible room/object. |
| AC9 | In Build mode, pause clock; buy/place on 0.25 m grid, rotate, move, sell (80% refund), undo/redo, paint/floor by room. Check invalid overlap/outside-room/door-block placement; verify budget and immediate object usability. | Video plus before/after money, placement coordinates/state, undo/redo and validity screenshots. Verify clock remains paused. |
| AC10 | Observe autonomous neighbours walking, sitting, waiting, café use, chatting and going home at night. No stuck, T-pose, floating or building penetration. | Record a representative 480 game-minute run or equivalent time coverage; `Logs/playtest.json`, video/screenshots, Player.log and incident locations. Baseline reports 480 minutes / zero logged errors; QA must inspect matching artifacts. |
| AC11 | Save with known clock, money, residents/needs/relationships and home layout; change them, load; restored values/layout match saved state. | Save identifier, before/after screenshots and serialized save copy with sensitive/local data handled per project practice; compare each specified field. |
| AC12 | Inspect HUD at target resolution and default zoom: all specified panels/tabs/mode controls readable, no overlap; help overlay exposes controls. Exercise pause/settings and key controls. | Screenshots at fixed resolution and zoom, help overlay, control checklist; log clipped, hidden or overlapping elements. |
| AC13 | Audit shipped assets and names against `docs/ASSETS.md` and project sources: no copied Sims assets or naming; every third-party asset is CC0 and listed. | Asset manifest review with file/path, source/licence and result; record unknown provenance as **blocked**, not pass or assumed failure. |
| AC14 | Build macOS app to `Builds/` and launch it; confirm it starts into the intended playable street without startup exceptions. This is a later release/build check, not established by integration baseline. | Build command/log, app identifier/path, startup video/screenshot and Player.log. Keep **not run** until the candidate reaches the build stage. |

## 3. Run order and exit criteria

1. **Artifact integrity:** bind logs/screenshots to candidate revision; resolve missing/mismatched artifacts before accepting the baseline.
2. **Automated baseline:** after lock release, repeat compile, BuildAll and full EditMode/PlayMode suite using `BUILD_STATE.md` commands. Pass only with zero compile errors, successful build, and all tests passing; retain totals and failures.
3. **Interactive smoke and functional checks:** AC2–AC9 and AC12 on a fresh game, then AC11 on a disposable save. Capture evidence while exercising each criterion.
4. **Autonomy/long run:** AC10 over the reported 480 simulated minutes or a documented equivalent. Review telemetry and Player.log, not just the summary count.
5. **Provenance and release gate:** AC13 audit; AC14 only when a macOS candidate is produced. Do not mark `BUILD_STATE.md` complete from the integration baseline alone.
6. Overall result is **Pass** only when every in-scope criterion has evidence and meets its measurable expectation. Use **Fail** for a reproduced mismatch, **Blocked** for a dependency/ownership constraint, and **Not run** for deferred scope. AC14 remains deferred until a macOS build exists.

## 4. Evidence and failure recording

For every criterion keep: candidate/revision, run ID, tester/date, setup and starting state, exact steps/inputs, expected result, observed result, pass/fail/blocked/not-run, evidence filenames, relevant log/test case, and follow-up owner. Keep original logs and media; redact only copies if needed and state that a copy was redacted.

Copy this record for each failure:

```text
ID: QA-<date>-<sequence>
AC / test:
Candidate revision or build:
Environment (OS, Unity/build, resolution/settings):
Starting state / save:
Repro steps (numbered, exact inputs):
Expected:
Actual:
Reproducibility (x/y attempts):
Evidence (paths; screenshot/video/log/XML line or test name):
Severity / player impact:
Workaround:
Owner / status:
```

A failure needs copy-pasteable steps and evidence. Separate observed facts from interpretation; attach the smallest useful log excerpt and retain the full source log. For intermittent faults record each attempt and state. If measurement data is unavailable, write **Instrumentation gap** and the missing instrument; do not invent a value. Do not edit game assets or restart Unity to investigate while the build lock is held; record the blocker and route it to the build owner.
