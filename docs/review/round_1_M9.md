# Review round 1: M9 fixes

1. **[medium] fps in the playtest never included rendering: FIXED (measurement pending the next player run).**
   - `PlaytestTelemetry`: `AverageFps/WorstSecondFps` renamed to `SimLoopFps/WorstSecondSimLoopFps`, plus
     `RenderingIncluded` (= !Application.isBatchMode). PlaytestTests log line says "sim-loop fps (rendering NOT included, batch mode)".
     docs/state/integrate.json and docs/INTEGRATION_LOG.md no longer call that number a frame rate.
   - `PlayerSmokeCheck.PerfProbe()` (runs in the built player before quitting): vSync 0 / targetFrameRate -1, 2 s
     warm-up + 10 s each at street 60 m, street at the maximum distance (SetPose clamps to streetMaxDistance 320 m, flattest
     pitch) and home view; records avg fps, 1 %-low frame time/fps, worst frame, FrameTimingManager GPU/CPU ms; writes
     `perf.json` into the smoke folder; `Check(avg >= 30, "street perf")` x2 and `Check(avg >= 45, "home perf")`;
     restores the settings. `PlayerSettings.enableFrameTimingStats = true` in ProjectSettingsBuilder. The pure summary maths
     is unit-tested (Tests/EditMode/Project/PerfProbeSummaryTests.cs).
   - Step 3 (thinning: FXAA, shadowCasterDistance, height-based draw distance, GPU Resident Drawer) is conditional on the
     probe failing. This agent may not launch Unity, so the probe has not run yet: the integrator's next build + player
     smoke run produces perf.json; if a pose fails, apply step 3 in that order and record it in docs (spec 6).
2. **[medium] build-mode screenshot shows no ghost: FIXED.**
   ScreenshotTests.BuildModeShot now feeds the pointer in live screen pixels (`cam.WorldToScreenPoint` with the camera's own
   aspect, no aspect override); FindPlacementSpot uses the live aspect and keeps the spot at viewport y 0.38-0.85 (above the
   build panel). After MovePointer it asserts the ghost is really shown (active, enabled renderers under M7's
   `GhostPreview`) and has the valid tint (`CurrentIssue == None`), and again inside the capture (pointer re-queued in
   capture pixels after the retarget, state recorded just before the render). A second shot 07b puts the ghost over an
   occupied spot and asserts it is shown with an issue (invalid tint). "No valid armchair spot" is now a test failure, not
   a note. No contract change was needed: the test checks M7's real ghost renderers instead of a new `GhostVisible` flag.
3. **[low, optional] neighbours go home at night: FIXED.** New PlayMode test `NightRoutineTests.NeighboursGoHomeAtNight`
   (category Smoke): jumps to 20:00, plays at Ultra through the real routines to Day 2 01:00 (75 game min after the latest
   bedtime 23:45) and asserts every neighbour `IsAway`, listing stragglers with position/queue. PlaytestTelemetry gained
   per-resident `AwayAt23` (-1 not reached / 0 out / 1 away) and `DistanceToNearestDoorAt23`, and report-level
   `ReachedNight23` / `NeighboursOutAt23`; the night test writes Logs/night.json. Not yet run (no Unity launch allowed).
4. **[low, optional] leftover InitTestScene: FIXED (file) / REQUESTED (script).** Deleted
   `Assets/InitTestScene46c40100-….unity` and its .meta by hand (no Unity instance or lock present). tools/unity.sh is not
   an M9 folder: the pre-playmode cleanup line is requested in docs/requests/M9.md item 2.
5. **[low, optional] world bubbles drawn over the HUD in captures: FIXED.** ScreenshotUtil sets the switched canvases'
   planeDistance to `camera.nearClipPlane + 0.02`, so the HUD always sorts in front of world-space bubble canvases, as live.

Verification: `tools/check.sh --tests` on Contracts, Core, Game, Editor, Tests/PlayMode, Tests/EditMode/Project: OK (no errors).
Unity compile, PlayMode tests and the player perf probe were not run by this agent (not allowed to launch Unity).
