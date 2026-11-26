# Owner request audit: how well has each request been implemented? (2026-11-24)

Every owner request since 2026-11-17 (USER_INSTRUCTIONS.md §B, §C and the owner's prompts to the edu PM session). Evidence is
given as paths and facts on disk. Raters: **reviewer** (Nemotron 3 Ultra free, via `call_model.py --role reviewer`,
independent of the author) and **Buzz Project Manager** (Claude). Scale: 0 = not done, 1 = started, 2 = partly, 3 = done
but unverified, 4 = done and verified, 5 = done, verified and better than asked.

| ID | Owner request (short) | Evidence on disk (2026-11-24) |
|---|---|---|
| R1 | Buzz set up; one workflow led by a Claude PM; connect to the build workflow, reduce redundancy (§B) | Buzz team `team/`, 9 channels, PM + 6 area PMs + agent designer. PM ran on Codex 11-18…11-24 (owner asked for Claude Opus 5.5 medium). **Correction 16:30: the switch to Claude has not taken effect; the PM still answers 'Codex could not start' (16:06, 16:24).** One watchdog, one Unity lock. |
| R2 | PM "enhanced by Zapier" (§B) | Not connected: needs the owner's Zapier MCP URL. Nothing records it as BLOCKED in STATUS. |
| R3 | Fewer meaningful changes, reality → logic (Codex) → code; PM argues with the visual critic, realism first (§B) | CHARTER §2, BACKLOG §2 loop, PM_DECISION.md for roads (critic suggestions rejected/accepted with reasons). Codex out until 18 Dec; reviewer = Nemotron free. No mechanic is implemented yet (MECHANICS.md absent). |
| R4 | Perplexity grounding agent (§B) | BLOCKED: OpenRouter has no free Perplexity model; owner chose free only. `docs/edu/state/perplexity_grounding.json` = BLOCKED. |
| R5 | Best DeepSeek model for mechanics code (§B) | Owner chose free models: coder = Nemotron 3 Ultra free. DeepSeek V4 Pro kept as `role_coder_paid`. No coder task run yet. |
| R6 | Grok 4.7 Build tester (§B) | Free tester = Gemma 4 31B (rate-limited on first test). No test run yet. |
| R7 | Visual critic in Claude Opus 5.5 medium that **sends the owner pictures** after every 5 significant additions (§B; 6a: pictures to Buzz channel, kept in docs/edu/visual/round-n until then) | Round-1 road critique done by **Gemini Flash/Hydrogen, not Claude Opus**. The CHANGES.json counter is still 0 (never incremented). **No pictures have been posted to the owner or Buzz.** |
| R8 | Gemini asset scout (§B; later Nano Banana Pro images and "high-quality animations within limits, do use them") | Gemini CLI works via `tools/ext/gemini_task.sh` (Flash; Hydrogen gone). Species inventory A1 + fauna A2 done by Gemini. **The Nano Banana image pilot has never run; no species illustrations or textures; no animation plan executed.** |
| R9 | Leonardo props, secondary (§B) → replaced by Nano Banana Pro (owner 11-18) | See R8; not run. |
| R10 | Evidence strictly from literature, hierarchy CLIMAAX/Minerva first (§B) | Phase R done: 319 verified cards (L1 165), EVIDENCE.md, PHASE_R_SUMMARY.md. Perplexity cross-check missing. |
| R11 | Audience/goals: notice species, native vs invasive, plant/insect populations, large animals; never tell the student what to do (§B) | Species work A1/A2 done (13 plants, 30 links, 6 large mammals). Species cards (A3), hover text (A4) and hover mechanic (A7/A8) not started. |
| R12 | Separate continuous workflow, caffeinated, auto-restarts after usage limits (§B) | Phase R workflow ran 6 relaunches and finished. caffeinate LaunchAgent at login; PM heartbeat hourly. Owner later (11-24) said: don't start Claude/Buzz at login → open-apps agent disabled. |
| R13 | Head of Green Office + household; assemblies watched; City of Budapest partner; accuracy to the smallest detail (§B) | 3 verified assembly notes, policy-notes audit, EVIDENCE §11. Not yet in the game (Phase D). |
| R14 | Ask further questions (§B) | QUESTIONS.md: 9 mechanics questions with suggested answers; **unanswered**, and Phase D is blocked on them. |
| R15 | 6a: real names + verbatim quotes, Hungarian-only, episodes now/2040/2060/2080 over SSP1-2.6/2-4.5/5-8.5 | Verifier enforced verbatim quotes; cards have `names.hu` (12 missing); SSP table built (local SSP split is a gap). |
| R16 | Phase R summary to PHASE_R_SUMMARY.md + 5 lines in Buzz #reality, then hand over (11-18) | Done 11-24. |
| R17 | "Show me the game I hear the sounds of in a window, don't run it loudly in the background" (11-18) | Investigated: the sound was Safari (Duolingo tab); no game build was running. Nothing changed. |
| R18 | Buzz agents functional? → start development (11-18) | Posted start-development tasks; most stayed blocked (Gemini from Codex sandbox; Codex quota). C1 fun audit done. |
| R19 | Equalise work Claude/Codex/Gemini; keep Codex bounded (11-18) | Routing rule posted; Codex since exhausted until 18 Dec; Gemini and free OpenRouter now carry non-Claude work. Buzz agents could not launch Gemini (sandbox) → Claude sessions run Gemini jobs. |
| R20 | Camera: zoom only on the player's own house (11-18) | `docs/requests/USER-001-camera-home-only-zoom.md`: implemented with EditMode tests; **Play Mode verification pending**. |
| R21 | Roads continuous, reality-based, consistent; use a visual critic; coordinate and prioritise requests (11-18) | road-spec.md, critique round 1, PM_DECISION.md, PRIORITIES.md. After-screenshots arrived 11-24 13:40; **critic round 2 not yet run**. |
| R22 | Pre-assigned tasks; constant improvement; exact street species with ecological functions on hover, literature-based (11-18) | BACKLOG.md tracks A–D. A1, A2 done. A3–A8 open. Improvement loop defined; one cycle partly run (roads). |
| R23 | Don't start Claude and Buzz at login (11-24) | `com.hegyvidek.open-apps` LaunchAgent disabled (moved to LaunchAgents.disabled). caffeinate agent still starts at login. |
| R24 | Flash is fine (11-24) | All routes moved to gemini-3.8-flash-high. **team/README.md §2 still names Hydrogen XHigh.** |
| R25 | Copilot code-reuse agent; success = reused share; converse with coders + PM (11-24) | team/code-reuse/ ROLE, REGISTRY, SHELF (empty), reuse_metric.py baseline (36,005 own / 0 reused). Owner says the agent is approved; **it has not posted or worked yet; the shelf is empty; the metric is still 0.** |
| R26 | OpenRouter key; switch Codex agents to Claude or else, if smoother (11-24) | Key in Keychain (account has no credits, so free models only); **the PM still runs on Codex (switch not effective)**; area PMs idle; reviewer = Nemotron free. |
| R27 | Stay on free (11-24) | models.json free mapping; STATUS rule. |
| R28 | Pollination data plan with the "data principle" (§C, another session) | `docs/edu/POLLINATION_DATA_PLAN.md` exists; implementation status not checked here. |
