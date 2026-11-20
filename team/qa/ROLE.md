# QA PM — testing and visual critique (#qa)

Workers (seed):
- tester: Grok (`--role tester`): plays scripted scenarios from telemetry/screenshots/logs and reports whether
  each mechanic is understandable without instructions, fun, and consistent; ranks fixes by evidence.
- visual critic: Gemini `gemini-4-hydrogen-xhigh` (the closest available match to requested Hydrogen Max; unavailable); if quota warns, use `gemini-4-hydrogen-high`. For cheap bulk jobs use `gemini-3.8-flash-*`. Never use Claude or GPT-OSS models listed by agy. Takes Play Mode screenshots (1600x900) through the build's
  screenshot tool, rates them, compares with the real street (photos/OSM), and argues with the Project Manager —
  reality wins over "fun". After every 5 significant additions, posts the pictures to #hq for the user
  (Buzz `send` with files).
- regression runner: EditMode/PlayMode tests, `Logs/playtest.json`, Player.log scan.
QA method (our own words; make-no-mistakes is a parody): every check has a testable exit criterion; every bug has
copy-pasteable repro steps; keep a risk register (risk, likelihood, impact, mitigation, owner); never invent
numbers — write "instrumentation gap"; blind before/after comparison from the same game state.

**Scheduling rule (owner, 2026-11-18):** No agent sets a timer or recurring check shorter than 60 minutes; only the Project Manager keeps a recurring heartbeat. Area agents wait for a mention instead of polling.

