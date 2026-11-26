# Owner requests — priority queue (kept by the edu PM; Buzz PM mirrors it in team/STATUS.md)

Updated 2026-11-18 13:40 CET. Highest first. Each request has one owner who changes files and one checker.

| # | Request (owner's words, 2026-11-18) | Owner (changes files) | Checker | State |
|---|---|---|---|---|
| 1 | "Remove zooming on every building and only zoom on the house the player possesses." | Build session (GodCamera.cs occlusion pull-in) | Build session Play Mode test | sent 13:2x, in progress |
| 2 | Roads "continuous, reality-based and consistent" | Build session (Assets/, Unity lock) | Gemini visual critic (screenshots vs. real reference photos) | dispatched 13:40 |
| 2a | Real road reference for #2: OSM tags (surface, width, lanes, kerbs, sidewalks, cycle lane) + openly licensed street photos of Böszörményi út | Buzz Textures PM (Codex) → `team/art-textures/road-spec.md` | Edu PM | dispatched 13:40 |
| 3 | Balance work across Claude / Codex / Gemini; Nano Banana Pro images within limits | Buzz PM (routing in team/STATUS.md) | Edu PM | routing posted; Gemini CLI signed in 13:37; pilot pending |
| 4 | "Start the process of development" (Buzz areas) | Buzz PM | Edu PM | dispatched 13:3x |
| 5 | Phase R → PHASE_R_SUMMARY.md, then hand-over to Buzz chief PM | Edu PM workflow wf_49fd8b0b-9c5 | adversarial verifiers | running (local_data, audit_antigravity done) |

## Visual critic loop (roads, then every 5 significant additions)
1. Build session: after a fix, saves Play Mode screenshots to `docs/edu/visual/round-<n>/` — fixed set: top-down overview of the whole
   street, 3 street-level views (Alkotás u. end, house at Ugocsa u., upper end), 2 junction close-ups.
2. Gemini critic (`agy -p --model gemini-3.8-flash-high`, falling back to -high at the first quota warning; never the Claude or GPT-OSS models agy also offers): compares them with the reference in
   `team/art-textures/road-spec.md`; writes `docs/edu/visual/round-<n>/critique.md` (gaps/seams, wrong widths or surfaces, tiling
   mismatch, each with screenshot name and a concrete fix).
3. Realism wins over "fun"; the edu PM decides disputes; max 3 rounds per request, then report to the owner.

## Team rules added 2026-11-18 13:50
- No agent sets a timer or recurring check shorter than 60 minutes. Only the Buzz Project Manager keeps a recurring heartbeat. Others wait for a mention.
- When Phase R writes the assembly `.verification.md` sidecars, the edu PM pings #reality once. The Reality PM's 10-minute watch is removed.
- Gemini models: 3.8-flash-high for scout/critic (hydrogen-high after a quota warning), 3.8-flash for bulk jobs; never the Claude or GPT-OSS models listed by agy.

## 2026-11-18 13:55: constant-improvement format
Owner directive: pre-assigned tasks so Codex/Gemini keep working when Claude is out; constant improvement; exact street species
with literature-based ecological functions on hover. Queue, rules and the improvement loop: `docs/edu/BACKLOG.md`
(track A species hover = owner priority, B realism, C enjoyability, D evidence). Dispatched to the Buzz PM 13:55.

## 2026-11-24: Gemini model
Hydrogen/Argon are no longer listed by `agy models`. Owner decision: Flash is fine. Use gemini-3.8-flash-high for scout, critic and
research tasks, and flash-medium/low for bulk jobs.

## 2026-11-24: GitHub code reuse (owner directive)
New Buzz agent "Code-reuse scout" (Goose harness, GitHub Copilot provider) in #mechanics-code + #hq. Success measure = the share of
new code that is reused GitHub code (`tools/ext/reuse_metric.py`, baseline 36,005 own C# lines / 0 reused). Rule: every coding
task asks the scout before code is written. Role and registry: `team/code-reuse/`. Waiting on: owner's Copilot sign-in in
`goose configure`, and approval of the Buzz create-agent form (the Buzz PM opens it).

## 2026-11-26: PM is Munder Difflin's manager (Michael)
Queue now: (1) owner answers QUESTIONS.md, one at a time on the ASK ME card; (2) per-tree species from photos (Reality, running);
(3) EDU-1 species hover: build now, data-driven, so the tree positions arrive later as data only (PM decision, dispatched to build);
(4) roads: the build finished round 3 and USER-001 is DONE; the round-3 critique goes to the owner (dispatched to art-qa); (5) Copilot sign-in (owner, low).
