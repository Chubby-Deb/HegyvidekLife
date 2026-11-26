# Agents the owner asked for (beyond the 5 area agents)

Written 2026-11-26 by Agent Designer. Sources: `docs/edu/USER_INSTRUCTIONS.md` §A–C, `team/README.md` §1–2, `team/SETUP.md`, `team/*/BUZZ-INSTRUCTIONS.md`, `team/STATUS.md`. Buzz messages not read (no gaps found). No keys or tokens in this file.
Five area agents = Build, Reality & species, Mechanics, Art & visual QA, Code-reuse scout. Edu PM / Michael coordinate.
Kind: **lasting** = persistent agent; **temp** = short job started by PM; **tool** = a script/API call, no session.
Status as of 2026-11-26 (Gemini quota to ~1 Dec, Codex to ~18 Dec, OpenRouter free models only, Copilot needs `goose configure`).

| # | Agent | Owner's words (source) | Engine / model asked | Current route and status | Kind |
|---|---|---|---|---|---|
| 1 | Project Manager | "Add a project manager agent (Claude Opus 5.5 Medium Ultracode enhanced by Zapier)… fewer changes that are meaningful" (B; A step 825) | Claude Opus 5.5 medium, Zapier | Munder Difflin manager "Michael" (Claude). **ready**; Zapier part BLOCKED (needs owner's Zapier MCP URL; nothing depends on it) | lasting |
| 2 | Perplexity grounding | "Set up a Perplexity agent for making a reality-based grounding" (B) | Perplexity | `call_model.py --role grounding` = sonar-deep-research. **BLOCKED**: owner chose free OpenRouter only, no free model for it. Stand-in: Claude with scite/PubMed (Reality lane), checked by free reviewer | tool |
| 3 | Mechanics coder | "best possible high-end DeepSeek model for writing code for game mechanics" (B) | DeepSeek V4 Pro | `--role coder` now routed to free Nemotron 3 Ultra. **ready (free model)**; DeepSeek paid **BLOCKED** (no credit) | tool |
| 4 | Tester | "tester agent in Grok 4.7 Build that tests the game mechanics" (B) | Grok 4.7 / Grok Build | `--role tester` now free Gemma 4 31B. **ready (free model)**; Grok paid **BLOCKED** (no credit) | tool |
| 5 | Visual critic | "visual critic agent in Claude Opus 5.5 Medium that sends me pictures… after every 5 significant additions" (B); "rates 1–10, consistent 9" (A) | Claude Opus 5.5 | Now Nemotron 3.5 Super VL free (`--role critic --image`) + human-eye check by Art & visual QA. **ready**; known weak (wrong species calls) | tool, run by Art & QA |
| 6 | Logic / code reviewer | "Get Codex to double-check your work" (A) | Codex | **BLOCKED** (Codex to ~18 Dec). Replaced by `--role reviewer` Nemotron 3 Ultra free; reviewer ≠ author rule | tool |
| 7 | Asset scout | "Gemini 4 Hydrogen Max agent to search the web for assets… always the preferred way" (B) | Gemini (now 3.8 Flash High) | `tools/ext/gemini_task.sh`. **BLOCKED** until ~1 Dec (quota). Stand-in: Claude scout, CC0 first | tool |
| 8 | Props generator | "Leonardo agent for making props not available freely" (B) | Leonardo → Nano Banana Pro (owner, 2026-11-18) | Via Antigravity `agy`. **BLOCKED** until ~1 Dec (Gemini quota); pilot A5 parked | tool |
| 9 | Agent designer (me) | "#agent-design" Copilot Goose agent (SETUP step 5; ROLE.md) | GitHub Copilot via Goose | Now Claude copy in this hive (Claude only). **ready** for Claude; Copilot route **BLOCKED** (`goose configure`) | lasting |
| 10 | Code-reuse scout | "finds and fetches widely used GitHub code… share of reused code" (README §1; created 2026-11-24) | GitHub Copilot via Goose | Area agent 5; Claude stand-in doing scouting; reuse metric 0 reused. Copilot **BLOCKED** (`goose configure`) | lasting (area agent) |
| 11 | Assembly watcher | "have an agent watch and make notes of these two recent assemblies" (YouTube links, B) | not named | Not started per STATUS. **ready** as a one-off (needs transcript access; check first) | temp |
| 12 | Literature reviewers | "A thorough literature review… strictly on the literature" (A, B) | Claude + scite/Consensus/PubMed | Done through Reality lane (cards). **ready** | temp (inside Reality) |
| 13 | Low-cost innovator | "low-cost innovator subagent that runs the brainstorming skill constantly… through caffeine" (A step 829) | low-cost model, always on | Not set up. Conflicts with the no-polling / 60-min rule. Not requested again in B; Claude, on demand only | temp, on demand |
| 14 | Translator | "translator agent that translates the entire project into Hungarian… no mix" (A step 831) | not named | Not set up. Player text is Hungarian (README §6); A4 hover text already HU+EN. Gemini drafts BLOCKED; Claude **ready** | temp |
| 15 | Change manager | "reviews this entire conversation… 6 rounds with the PM… after each 12 changes" (A step 833) | not named | Not set up; `docs/edu/CHANGES.json` count 0. A later audit exists (`REQUEST_AUDIT*.md`). Claude **ready** | temp (run each 12 changes) |
| 16 | "Caffeinated" workflow / watchdog | "caffeinate that workflow so it restarts when usage limits are restored" (B) | — | Mac LaunchAgents + hourly heartbeat from the Buzz era. Replaced by "no polling" rule (MD_PM_BRIEF). Do not rebuild | tool |

Notes
- Rows 1, 9, 10 are the owner's lasting agents; the Buzz area PMs (Reality, Mechanics-research, Mechanics-code, QA, Characters, Textures) became the 5 area agents and are not listed.
- Rows 2–8 are model routes, not sessions. All non-Claude routes are free OpenRouter or parked; any paid model needs owner credit.
- Rule for all: Claude only until the owner says otherwise; reviewer ≠ author; only the Build session touches `Assets/`.
