# Improvement plan: the owner's last 5 process instructions (Michael, 2026-11-26)

Budget: Munder Difflin 200M tokens. Claude is the only engine (Codex out to ~18 Dec, Gemini quota out ~6 days).
Rule for every step: Claude coordinates and decides; bulk reading, checking and critique go to the free OpenRouter
models (`tools/ext/call_model.py`); one worker per area; no polling; each agent ends a task with one `done` to god.

| # | Owner instruction (edu PM session) | Plan | Owner | Est. tokens | State |
|---|---|---|---|---|---|
| 1 | 10:25 Can the whole process move to Munder Difflin? | Yes: 9 Claude lasting agents on the floor (5 desktop + Buzz roles, duplicates merged; PM = Michael). Desktop sessions archived one by one after each hive agent's first finished task. | god | 2M | **done** (agents hired) |
| 2 | 10:39 Make changes in the open Munder Difflin window so I can watch | All dispatch now goes through hive messages, the board and tasks.json; `team/dispatch/` only for desktop sessions still running. | god | 0 | **done** |
| 3 | 11:43 Fix the constant stopping; continue the work as it was going | Hourly mission "Hegyvidék board check" (ends at once when nothing changed); `done` messages from hive agents wake god; every blank agent briefed with its area's state files. | god | ~1.5M/day | **done** |
| 4 | 11:48 Edu PM leads until MD is up to speed; tell me when | `MD UP TO SPEED:` line in STATUS.md once 1-3 hold; edu PM then stops relaying. | god | 0 | **done** (line added) |
| 5 | 11:52 List every agent I asked for in Buzz and Claude, beyond the 5 | `team/AGENT_ROSTER_REQUESTED.md` by Agent Designer (Sonnet, <150k), then one ASK ME proposal: Claude-usable ones only. | agent-designer | 150k | dispatched |

## Build improvement (token-efficient, this week)
1. Reality: finish `tree_positions.json` (3 of 94). The free vision critic (`--role critic --image`) does the per-photo
   species call; Claude only checks disagreements and writes the file. Est. 3M.
2. Build: wire `tree_positions.json` into EDU-1 species hover as data (no new code path) once the desktop Build session
   reports EDU-1 done and is archived. Est. 5M.
3. Mechanics: owner answers Q3-Q9 one at a time, then MECHANICS.md rules, reviewed by the free reviewer. Est. 3M.
4. Art QA: round-3 critique report, round 4 only if the free critic scores roads below "consistent". Est. 2M.
Characters, Textures, Mechanics Research and Code Reuse stay asleep until one of these steps needs them.

## Continuity when limits reset
Munder Difflin runs only while the laptop is awake: the hourly check resumes the queue at the first hour after a
reset. Work while the laptop is closed needs a cloud routine on the GitHub repo (owner decision on ASK ME).
