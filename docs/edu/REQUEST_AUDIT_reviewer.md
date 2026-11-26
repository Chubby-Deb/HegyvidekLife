# Reviewer ratings (Nemotron 3 Ultra free, 2026-11-24)

nvidia/nemotron-3-ultra-550b-a55b:free
| ID | Rating | One-sentence reason | Most valuable next action |
|---|---|---|---|
| R1 | 4 | Buzz team structure with PM and area PMs exists and PM runs on Claude after Codex switch. | Verify Unity lock prevents concurrent edits and watchdog restarts PM on crash. |
| R2 | 0 | Zapier MCP URL not provided and status not marked BLOCKED. | Add Zapier URL to Keychain and update STATUS.md with BLOCKED until connected. |
| R3 | 2 | Process loop defined in CHARTER/BACKLOG and PM_DECISION.md exists for roads, but no mechanic implemented (MECHANICS.md absent). | Create MECHANICS.md with first mechanic spec and assign to coder role. |
| R4 | 0 | Perplexity grounding blocked by no free model on OpenRouter; recorded as BLOCKED. | Evaluate free Perplexity alternatives or accept gap and document in EVIDENCE.md. |
| R5 | 1 | Nemotron 3 Ultra free assigned as coder; DeepSeek V4 Pro kept as paid fallback; no coder task executed. | Queue first mechanic coding task to Nemotron coder role. |
| R6 | 1 | Gemma 4 31B assigned as free tester but rate-limited; no test run executed. | Run first build test with Gemma and document results in TEST_LOG.md. |
| R7 | 1 | Round-1 critique done by Gemini not Claude Opus; CHANGES.json counter at 0; zero pictures sent to owner/Buzz. | Configure Claude Opus 5.5 medium as visual critic and post round-1 pictures to #visual channel. |
| R8 | 2 | Gemini CLI works and species inventory (A1/A2) complete; Nano Banana pilot, illustrations, textures, animations never run. | Run Nano Banana Pro pilot for one species illustration and commit to docs/edu/visual/. |
| R9 | 0 | Leonardo props replaced by Nano Banana Pro per owner; no execution. | Delete Leonardo references; ensure Nano Banana Pro pipeline in R8 covers prop needs. |
| R10 | 4 | Phase R complete: 319 verified cards (165 L1), EVIDENCE.md, PHASE_R_SUMMARY.md; Perplexity cross-check missing. | Schedule Perplexity cross-check if free access appears; otherwise mark gap in EVIDENCE.md. |
| R11 | 2 | Species inventory (13 plants, 30 links, 6 mammals) done; species cards (A3), hover text (A4), hover mechanic (A7/A8) not started. | Implement species card UI (A3) with hover text (A4) for one pilot species. |
| R12 | 4 | Phase R workflow completed 6 relaunches; caffeinate LaunchAgent and PM heartbeat hourly; open-apps agent disabled per owner. | Confirm caffeinate agent does not launch Claude/Buzz at login; document in OPS.md. |
| R13 | 2 | Three verified assembly notes and policy audit in EVIDENCE §11; not yet integrated into game (Phase D). | Create Phase D task to embed assembly mechanics using verified notes. |
| R14 | 1 | QUESTIONS.md lists 9 mechanics questions with suggested answers; all unanswered; Phase D blocked. | Owner answers 9 questions in QUESTIONS.md; PM unblocks Phase D tasks. |
| R15 | 3 | Verifier enforced verbatim quotes; 12 cards missing names.hu; SSP table built but local SSP split gap remains. | Fill 12 missing names.hu; implement local SSP split logic in data pipeline. |
| R16 | 4 | PHASE_R_SUMMARY.md written and 5 lines posted to Buzz #reality; hand-over completed 11-24. | Archive Phase R artifacts; confirm Buzz #reality post visible. |
| R17 | 0 | Sound traced to Safari Duolingo tab; no game build running; no changes made. | Implement headless game window with audio routing per USER-001 if still needed. |
| R18 | 1 | Start-development tasks posted; most blocked by Gemini sandbox/Codex quota; only C1 fun audit done. | Move Gemini tasks to Claude-run Gemini CLI; re-post unblocked tasks. |
| R19 | 3 | Routing rule posted; Codex exhausted; Gemini/OpenRouter carry load; Buzz agents run Gemini via Claude sessions. | Automate Gemini CLI invocation from Buzz without manual Claude session. |
| R20 | 3 | Camera home-only zoom implemented with EditMode tests; Play Mode verification pending. | Run Play Mode test and record result in USER-001-camera-home-only-zoom.md. |
| R21 | 2 | Road spec, critique round 1, PM_DECISION.md, PRIORITIES.md exist; screenshots arrived 11-24; critic round 2 not run. | Run visual critic round 2 on new screenshots and update PM_DECISION.md. |
| R22 | 2 | BACKLOG tracks A–D; A1/A2 done; A3–A8 open; improvement loop defined and partly run for roads. | Prioritize A3 (species cards) in BACKLOG and assign to PM. |
| R23 | 3 | open-apps LaunchAgent disabled; caffeinate agent still starts at login. | Disable or modify caffeinate LaunchAgent to not start Claude/Buzz. |
| R24 | 3 | All routes use gemini-3.8-flash-high; team/README.md §2 still names Hydrogen XHigh. | Update team/README.md §2 to reflect Flash model. |
| R25 | 1 | Code-reuse agent structure (ROLE, REGISTRY, SHELF, metric) exists; shelf empty; metric 0; agent never posted/worked. | Populate SHELF with first reusable component and trigger agent to propose reuse. |
| R26 | 4 | OpenRouter key in Keychain; PM switched to Claude; area PMs paused; reviewer is Nemotron free. | Confirm area PMs remain paused until owner re-enables. |
| R27 | 4 | models.json free mapping and STATUS rule enforce free-only. | Audit next model request to verify free-only enforcement. |
| R28 | 1 | POLLINATION_DATA_PLAN.md exists; implementation status unverified. | Review plan against data principle and create first implementation task. |

**Top 5 IDs whose next action most improves the project**  
1. R14 – Answer 9 mechanics questions to unblock Phase D.  
2. R7 – Activate Claude Opus visual critic and post pictures to close the realism feedback loop.  
3. R3 – Write MECHANICS.md and assign first mechanic to coder to start gameplay implementation.  
4. R11 – Build species card UI with hover text for one pilot species to deliver core educational value.  
5. R21 – Run visual critic round 2 on new road screenshots to advance the highest-priority visual feature.
