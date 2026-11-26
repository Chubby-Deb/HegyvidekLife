# Import the Hegyvidék Life agents into Munder Difflin, continuing their work (owner request, 2026-11-26)

For Michael (god). Owner: "Fix the constant stopping problem of Munder Difflin with my agent always being idle … ideally continue
all the work as it's already been going, but have the agents appear in Munder Difflin."

## Why you keep going idle
1. Nothing inside Munder Difflin wakes you. The area agents are Claude Code desktop sessions, so their results never arrive in your
   inbox. You only wake when the owner types.
2. The built-in "Floor heartbeat" mission is disabled (`config.json` → missions → heartbeat, enabled: false, every 2 min).
3. Fix: hire the five agents below as **lasting agents of this hive**. Their `done`/`inform` messages then wake you. Also add one
   gentle heartbeat (step 3). Keep the other rules in `team/MD_PM_BRIEF.md`.

## Step 1: hire them as lasting agents that RESUME their existing Claude Code sessions (full context, no restart)
Each row is an existing Claude Code session. Resuming it keeps everything it already knows and has done. Use exactly this cwd: the
sessions were started there, and `claude --resume` only finds a session from its own project folder. The agents work on the Unity
project through absolute paths, as they did before.

cwd for all: `/Users/csabadebreceni/Cool Commons - DUT PhD Project Proposal`
Command pattern: `claude --resume <session id> --model <model> --permission-mode bypassPermissions`
Isolation: none (no worktree). They share the main checkout, as now.

| Agent name (on the floor) | Session id to resume | Model | Role (one line for the roster) |
|---|---|---|---|
| Build (Böszörményi út 3D) | `c15b6e37-28ef-4487-8d06-370c8ab04187` | claude-opus-5-5 | The only agent that edits `Assets/` and runs Unity (`tools/unity.sh` lock). Builds, tests, screenshots. |
| Reality & species | `80aeb0e3-6aa3-4508-8a80-2a5e430be321` | claude-opus-5-5 | Evidence cards, species work (A1–A4, tree positions), `research/`, `team/reality/`. |
| Mechanics | `c6419bb9-5743-4d09-910e-285d27ea5f06` | claude-opus-5-5 | MECHANICS.md rules from cards and owner answers, EDU requests, logic review via the free reviewer. |
| Art & visual QA | `210de3eb-3b8e-45f8-911a-6ed43666a12b` | claude-sonnet-5-5 | Assets (CC0 first), visual and fun critic rounds (free vision model), pictures to the owner. |
| Code-reuse scout | `5295cad1-8803-443f-b7ca-6bd0007bb9d5` | claude-sonnet-5-5 | GitHub reuse for every coding task; success = `tools/ext/reuse_metric.py`; Copilot via goose once signed in. |

**Order and safety (one process per session):** a session must never run in Munder Difflin and in the Claude desktop app at the
same time. Hire an agent only when its desktop session is idle. Build and Art & visual QA are mid-task right now
(EDU-1, roads round 3): hire them after they report. When each hired agent has confirmed its first turn, tell the owner on the ASK ME
card that its desktop session can be archived. The edu PM session ("Hegyvidék Life: educational PM", `5c8d79d1-…`) stays in the
desktop app as the evidence lead. Don't hire it.

**First message to each hired agent:** "You are now a lasting agent in the Munder Difflin hive (`~/HarnessAgents/hive`). Read its
`PROTOCOL.md` once. From now on take tasks from your hive inbox instead of `team/dispatch/`, and finish each with a `done` message
to god. Continue the work you were doing." Then move any open `team/dispatch/<area>/` files into their inbox as requests.

## Step 2: route work through the hive
- Dispatch with hive messages (`request`), not dispatch files. Keep `team/STATUS.md` as the project's board of record.
- Unity rule: only Build runs Unity. Never give a temp a Unity task. Temps' worktrees are for docs and research only.

## Step 3: one gentle heartbeat, so you never stall
Add a scheduled mission through your own connections folder (`connections/requests/`, op `mission.add`):
`{"label":"Hegyvidék board check","to":"god","body":"Check fleet.json, team/STATUS.md and PRIORITIES.md. Re-engage any stalled agent, unblock or dispatch the next task, update the board. If nothing changed, end the turn at once.","intervalMs":3600000}`
Hourly, not the 2-minute default: Claude usage is the scarce resource. Leave the built-in floor heartbeat off.

## Step 4: tell the edu PM
When all five are on the floor, write one line to `team/STATUS.md`. The edu PM stops forwarding dispatches.
