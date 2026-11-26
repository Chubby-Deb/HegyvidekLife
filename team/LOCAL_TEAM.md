# Hegyvidék Life: local agent team in Claude Code (replaces Buzz, 2026-11-25)

Owner, 2026-11-25: "Buzz doesn't work with Claude, will have to resort to create a chat-with-agents workflow here."
Buzz stays installed but idle. Its Codex agents are out until 18 Dec and its Claude harness doesn't run. Everything below
runs in the Claude desktop app (Code tab). Each agent is a **Claude Code session in the sidebar** that the owner can open and
chat with directly. Rules from CHARTER.md, BACKLOG.md §1 and PRIORITIES.md stay binding.

## Agents (one session each; group "Hegyvidék Life" in the sidebar)

| Agent (session title) | Area | Owns (writes) | Uses these models |
|---|---|---|---|
| **HL · Edu PM** (this session, "Hegyvidék Life: educational PM") | coordination, priorities, evidence decisions | `docs/edu/`, `team/STATUS.md` | Claude; reviewer via free OpenRouter |
| **HL · Build** (existing "Böszörményi út 3D environment") | Unity code, scenes, screenshots | `Assets/`, `docs/state/`, `BUILD_STATE.md` | Claude; Unity lock |
| **HL · Reality & species** | evidence cards, species work (A1–A4), Perplexity gap | `research/`, `team/reality/` | Claude + scite/PubMed; Gemini Flash (after ~1 Dec) |
| **HL · Mechanics** | MECHANICS.md rules from cards, EDU requests, logic review | `docs/edu/MECHANICS.md`, `docs/edu/requests/`, `team/mechanics-*/` | Claude drafts; review = Nemotron free (`--role reviewer`); coder drafts = `--role coder` |
| **HL · Art & visual QA** | assets (CC0 first), Nano Banana, visual + fun critic rounds, pictures to the owner | `team/art-*/`, `team/qa/`, `docs/edu/visual/` | critic = Nemotron VL free (`--role critic --image`); Gemini Flash/Nano Banana after ~1 Dec |
| **HL · Code-reuse scout** | GitHub reuse for every coding task; success = `tools/ext/reuse_metric.py` | `team/code-reuse/`, `Assets/ThirdParty/` (with LICENSE) | GitHub Copilot via `goose run --provider github_copilot` once the owner signs in; until then, Claude does the scouting and says so |

## How the agents talk
- **Owner ↔ agent:** open the session in the sidebar and type. Each agent answers in plain words and keeps its own task list.
- **Agent ↔ agent:** `SendMessage` to the other session's `local_…` id (listed in `team/SESSIONS.md`). One message per handover:
  goal, input paths, output path, done test. No chit-chat and no "are you done?" messages.
- **Shared board:** `team/STATUS.md` (one line per finished task, with the harness and model used). Large hand-over notes go in
  the shared notes folder of this session group.
- **Order of work:** PRIORITIES.md → BACKLOG.md. The Edu PM dispatches; agents may pull the next open task in their own area.

## Saving usage (Claude is the scarce resource)
- No timers, no polling, no heartbeats. An agent works when messaged, finishes, writes STATUS, and stops.
- Bounded non-Claude jobs go first: free OpenRouter (`tools/ext/call_model.py --role reviewer|coder|tester|critic`); Gemini
  (`tools/ext/gemini_task.sh`, parked until about 2026-12-01); Copilot (`goose run`) for code search. Codex returns about 2026-12-18.
- Reviewer ≠ author: Claude's work is reviewed by Nemotron (free); Gemini's and Nemotron's work is checked by Claude or the
  other free model.
- One Unity at a time: only HL · Build starts Unity.

## Update 2026-11-26: coordination moved to Munder Difflin
Owner decision: only the coordinator moves; area agents stay here. The Project Manager is Munder Difflin's manager agent
(Michael), briefed by `team/MD_PM_BRIEF.md`. It dispatches through `team/dispatch/<agent>/` files. **Every area session: when
opened or woken, first read your `team/dispatch/<your area>/` folder, do the open tasks, and move each file to `done/`.**
The edu PM session forwards urgent dispatches by SendMessage.
