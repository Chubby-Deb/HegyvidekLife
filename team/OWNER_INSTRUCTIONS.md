# Owner instruction tracker (OI)

Built 2026-11-26 by Agent Designer for the hourly board check. Sources: `docs/edu/USER_INSTRUCTIONS.md` §A–C, `docs/edu/CHARTER.md` §1 6a, `docs/edu/PRIORITIES.md`, `team/README.md`, `team/LOCAL_TEAM.md`, `team/MD_IMPORT.md`, `team/STATUS.md`, `team/AGENT_ROSTER_REQUESTED.md`, and the owner's user lines to the edu PM session (2026-11-17…26). Evidence = files I opened; "not checked" = I did not verify the file's content.
**Conflict rule: newest instruction wins.** Where it does, the older row says "superseded by OI-xx".
Channels: AG = Antigravity (§A), CC = Claude Code (§B, §C, edu PM chat), MD = Munder Difflin (2026-11-26).
Areas: Build, Reality, Mechanics, Art-QA, Code-reuse, PM (Michael), Designer (me).

## Standing rules (ongoing)
| ID | Date | Ch | Owner's words | State | Evidence |
|---|---|---|---|---|---|
| OI-01 | 11-17 | AG/CC | "Make no mistakes." Codex-style double-check of work | ongoing rule; reviewer is now free Nemotron (see OI-33) | Charter; `--role reviewer` lines in STATUS |
| OI-02 | 11-17 | AG/CC | "Don't let the workflow stop until the task is finished" / "caffeinate… restarts when limits are restored" | ongoing rule; mechanism superseded by OI-34/OI-36 (no polling, hourly board check) | MD_IMPORT Step 3 |
| OI-03 | 11-17 | AG | Audience: 14–18 y, 1.5 h, solo | ongoing rule | CHARTER §1 |
| OI-04 | 11-17 | AG | District XII, places must look like real equivalents; model them well | ongoing rule | CHARTER; Build |
| OI-05 | 11-17 | AG | "The game should never tell the student what to do… lead them logically… through the mechanics" | ongoing rule | CHARTER |
| OI-06 | 11-17 | AG | Ecological changes "strictly on the literature. Nothing exaggerated, nothing understated"; hierarchy District XII (CLIMAAX, Minerva) > Budapest > Central Hungary > Hungary > Central Europe; LIFE/Biodiversa+/Horizon/DUT secondary | ongoing rule | CHARTER §1.4; 26 cards in research/cards |
| OI-07 | 11-17 | AG | PM principle: "fewer changes that are meaningful"; start from reality → logic → code; realism beats fun | ongoing rule | CHARTER §2; MD_PM_BRIEF |
| OI-08 | 11-17 | AG/CC | Prefer downloaded assets (CC0) first, generated second, hand-built last | ongoing rule | README §7 |
| OI-09 | 11-17 | CC | Real politicians with real names, verbatim quotes and votes only; Hungarian transcript wording with video id + timestamp | ongoing rule (binding, Charter 6a) | CHARTER 6a; `research/assemblies/*` |
| OI-10 | 11-17 | CC | Hungarian-only in play, English copy kept; species/place names in Hungarian | ongoing rule; translation is OI-23 | CHARTER 6a; `hover_text_hu/en.json` |
| OI-11 | 11-24 | CC | "dig into existing, but not readily usable data… do the processing work" (data principle) | ongoing rule | USER_INSTRUCTIONS §C |
| OI-12 | 11-24 | CC | "Stay on free" (OpenRouter free models only); "Flash is fine" | ongoing rule | STATUS 11-24 |
| OI-13 | 11-18 | CC | "Don't start Claude and Buzz whenever I turn on my computer" | open: unverified that LaunchAgents were removed; low | not checked (`~/Library/LaunchAgents/com.hegyvidek.*`) |
| OI-14 | 11-26 | MD | Claude only; no polling; one scheduled board check a day max (PM brief) / hourly (MD_IMPORT Step 3). **Conflict:** brief says "at most one a day", MD_IMPORT says hourly; newest (MD_IMPORT, same day, later written) wins = hourly | ongoing rule | MD_PM_BRIEF; MD_IMPORT |

## Instructions with a deliverable
| ID | Date | Ch | Owner's words | State | Evidence | Next step / area |
|---|---|---|---|---|---|---|
| OI-20 | 11-17 | AG | Editable Unity version of The Sims; adopt Hegyvidék.blend as one map object | done (playable) | docs/state/playable.json done; BUILD_STATE.md still IN PROGRESS | Build: close BUILD_STATE review/final acceptance |
| OI-21 | 11-17 | AG | Critic takes screenshots, rates 1–10, "consistent 9 on average" | open | visual rounds 1–3 exist; round 3 judged 4/6 fixed (STATUS 11-26) | Art-QA: round 4 (cycle-lane jog 09, tree pits, Beethoven mouth); PM decides |
| OI-22 | 11-17 | AG/CC | Literature review (Phase R) | done | PHASE_R_SUMMARY.md; 26 cards (23 true, 3 false) | Reality: more cards only on demand |
| OI-23 | 11-17 | AG | Translator agent: whole project Hungarian, no EN/HU mix | open | player-text HU only partly (A4 hover HU+EN); no mix audit found | Designer: translator temp spec; PM: after `playable` EDU request |
| OI-24 | 11-17 | AG | Two district assemblies watched and noted | done in Phase R, redo requested 11-26 | `research/assemblies/` (3 videos incl. SDxODelnBdU) ; assembly-watcher temp started 11-26 | PM: read `team/reality/progress/assembly_notes.md` when it lands |
| OI-25 | 11-17 | CC | Budapest city/mayor as partner in developments; "entire project should strive to be this accurate… down to the smallest of details" (video SDxODelnBdU) | open (partly: video in assemblies) | research/assemblies/SDxODelnBdU.md | Mechanics: reflect Budapest partner in Green Office rules (after Q5/Q6) |
| OI-26 | 11-17 | CC | Episodes: present + 2040/2060/2080; SSP1-2.6/2-4.5/5-8.5 | open | blocked on QUESTIONS Q1–Q3 | Owner answers Q1 first; Mechanics writes rules |
| OI-27 | 11-17 | AG | Players: household design + Head of Green Office, private vs public spaces | open | MECHANICS.md rules partly; QUESTIONS Q5, Q6 | Owner Q5/Q6 → Mechanics |
| OI-28 | 11-18 | CC | "Show me the game… in a window, don't run it loudly in the background" | open, unverified | no evidence line | Build: run windowed on request only |
| OI-29 | 11-18 | CC | "Remove zooming on every building and only zoom on the house the player possesses" | open?: PRIORITIES said in progress 11-18; no done line found | PRIORITIES #1 | Build: confirm in Play Mode, add STATUS line |
| OI-30 | 11-18 | CC | Roads "continuous, reality-based and consistent" | ongoing; round 3 judged | critique_round3.md; USER-001 DONE | Art-QA/Build: round 4 (see OI-21) |
| OI-31 | 11-18 | CC | Species on hover, "exact street species with literature-based ecological functions" (track A) | partly done | EDU-1 READY; A3/A4 files; tree_positions 3/94 | Build: implement EDU-1; Reality: per-tree species needs owner D1 / BP Fatár |
| OI-32 | 11-18 | CC | Use Nano Banana Pro / high-quality animations within limits | open, blocked | Gemini quota to ~12-01 | Art-QA: A5 pilot after ~12-01 |
| OI-33 | 11-18 | CC | Balance Claude / Codex / Gemini | superseded by OI-12 and OI-14 (Claude + free OpenRouter only) | MD_PM_BRIEF | none |
| OI-34 | 11-18 | CC | Reality PM 10-min watch removed; no timer <60 min | done as a rule | PRIORITIES 11-18 | none |
| OI-35 | 11-24 | CC | GitHub Copilot agent to fetch widely used repos; success = share of code reused | open, blocked | reuse_metric 0 reused; SHELF.md filled by Claude stand-in | Owner: `goose configure`; Code-reuse: keep SHELF current |
| OI-36 | 11-24 | CC | "Review all previous prompts and have the PM and reviewer rate how well implemented, then implement changes" | partly done | REQUEST_AUDIT*.md exist; implementation of agreed actions not checked | PM: change-manager temp review (started 11-26) → `docs/edu/CHANGE_REVIEW_2026-11-26.md` |
| OI-37 | 11-24 | CC | Pollination data plan, start implementation with PM | open | `docs/edu/POLLINATION_DATA_PLAN.md` exists; n8n conversation needs owner sign-in; implementation not seen in STATUS | PM: ask owner for n8n export; Reality |
| OI-38 | 11-25 | CC | Buzz doesn't work with Claude → "chat-with-agents workflow here" | done, then superseded by OI-39 | LOCAL_TEAM.md | none |
| OI-39 | 11-26 | MD | Fix constant stopping; hire the five agents in Munder Difflin continuing their work | done (11 Claude hive agents; hourly check m_god_mwxpxwdh; nightly cloud routine; desktop sessions kept per HAG-7) | MD_IMPORT Steps 1–4; this hive has 9 agents | PM: Build and Art-QA only after their tasks; one STATUS line when all five are on the floor |
| OI-40 | 11-26 | MD | Helper agents: Assembly watcher + Change manager chosen | in progress (temps requested) | spawn-requests | Designer: relay results to PM |
| OI-41 | 11-17 | AG | Innovator agent, "runs constantly through caffeine" | superseded by OI-14 (no polling); on demand only | AGENT_ROSTER row 13 | none |
| OI-42 | 11-17 | AG | Change manager: runs after each 12 changes | open | CHANGES.json count 0 (log not updated) | PM: have areas log in CHANGES.json |
| OI-43 | 11-17 | CC | Pictures to the owner after every 5 significant additions | ongoing; sent for roads rounds 2–3 | STATUS 11-25/26 | Art-QA |
| OI-44 | 11-26 | MD | Answer QUESTIONS.md Q1–Q9, one at a time on ASK ME | ongoing: Q1–Q5 answered 11-26, CLIM-O1 then Q6 asked next | QUESTIONS.md | PM: ask Q1 first (blocks OI-26, 27) |
| OI-45 | 11-18 | CC | Perplexity grounding, DeepSeek coder, Grok tester, Leonardo props, Zapier for PM | superseded by OI-12 for models; Zapier BLOCKED (needs MCP URL) | AGENT_ROSTER_REQUESTED.md | none |

## Open rows (for the hourly check)
OI-13, OI-21, OI-23, OI-24 (awaiting temp), OI-25, OI-26, OI-27, OI-28, OI-29, OI-31, OI-32, OI-35, OI-36, OI-37, OI-39, OI-40, OI-42, OI-44.
Biggest unblocker: owner answers QUESTIONS Q1 (OI-44 → OI-26, OI-27, OI-25).

## Limits of this file
Built from files and the edu PM chat's user lines only; the Antigravity and Buzz chats were not re-read, and Buzz channels were not queried. Rows marked "not checked"/"unverified" need one file check by their area.

| OI-46 | 11-26 | MD | Play-test: keep roofs, status signals, NPC status; starting money to 1% (USER-002); deepen NPC interactions (USER-003); more non-NPC interaction (USER-004); later trams (USER-005); then objectives + work as a puzzle (USER-006) | open | team/REFINEMENT_LOOP.md | queued in REFINEMENT_LOOP order |
| OI-47 | 11-26 | MD | Play-test 2: map great, mechanics poor -> focus on enjoyable mechanics; better character designs (USER-007); gender follows the name (USER-008); the two playable characters a woman-and-man couple (USER-009) | open | team/REFINEMENT_LOOP.md | queued |
