# Phase R run log

## Run 1 — launched 2026-11-17 14:25 CET
- Session: "Hegyvidék Life: educational PM" side session (started by local_be7fe849…)
- Workflow task id: w5dbbfm5s
- Run id: wf_49fd8b0b-9c5
- Script: /Users/csabadebreceni/.claude/projects/-Users-csabadebreceni-Cool-Commons---DUT-PhD-Project-Proposal/5c8d79d1-3965-4347-991c-c1b858708568/workflows/scripts/hl-edu-phase-r-wf_49fd8b0b-9c5.js
- Args: {"done": [], "date": "2026-11-17"}
- Concurrency: in-script limiter, max 4 agents at once. Effort: medium; high for verifiers and synthesis; low for closers/perplexity.

## How to relaunch (only when no run is alive)
1. List finished stages: `ls docs/edu/state/` — a stage is finished when its JSON has "status": "done" (or "BLOCKED" for perplexity_grounding).
2. Same session, script unchanged: Workflow({scriptPath: <script above>, resumeFromRunId: "wf_49fd8b0b-9c5"}).
3. Otherwise: Workflow({scriptPath: <script above>, args: {"done": [<finished stages>], "date": "2026-11-17"}}).
   Within a stage, agents skip work already on disk (files ending in `<!-- COMPLETE -->`, progress files in docs/edu/progress/).

Stages: assemblies, local_data, literature, audit_antigravity, perplexity_grounding, synthesis.

## Deviations from the brief
- Assemblies: each transcript (375–570k chars) is too large for one agent context, so each video is split into
  4–6 line-range chunk note-takers, then one merge agent and one adversarial verifier per video.
- Perplexity: call_model.py currently prints {"status":"BLOCKED"} with exit 0 (no Keychain item hegyvidek-perplexity);
  the stage treats either exit 2 or status BLOCKED as blocked.

## Run 1b — resumed 2026-11-17 ~14:35 CET (same run id wf_49fd8b0b-9c5, new task id w3o2j53dd)
Stopped and resumed to apply the binding user answers in CHARTER §1 item 6a:
- assemblies merge/verify/policy-audit prompts: real names + exact verbatim Hungarian quotes with video id and timestamp;
  no paraphrase attributed to a named person; substantive/performative only by budget/deadline/responsible body.
- card format: new `names` field {hu, scientific, en} (Hungarian species and place names from Hungarian sources).
- SSP topic: exactly SSP1-2.6, SSP2-4.5, SSP5-8.5 for periods centred on 2040, 2060, 2080, median + range + baseline.
- synthesis: scenario x period table; flags cards missing Hungarian names.
Chunk note-taker prompts were left unchanged (they already require verbatim quotes), so partial chunk work on disk is reused.
Relaunch from now on: same script path, resumeFromRunId "wf_49fd8b0b-9c5" (same session) or args.done as above.

## Run 1c — resumed 2026-11-18 (same run id wf_49fd8b0b-9c5, new task id w81gxsc9v)
Task w3o2j53dd stopped when the previous Claude Code process exited on 2026-11-17. At that point 6 chunk files were on disk and no stage was done.
Relaunched with the same script, resumeFromRunId "wf_49fd8b0b-9c5", args {"done": [], "date": "2026-11-17"}; chunk agents reuse the notes on disk.
Hand-over: when Phase R finishes, the PM writes docs/edu/PHASE_R_SUMMARY.md and stops. From Phase D the Buzz ("Bee") chief PM takes over (user request 2026-11-18).

## Run 1d — resumed 2026-11-18 morning (same run id wf_49fd8b0b-9c5, new task id wob072hnq)
The Mac shut down at 01:50 and restarted at 06:56, which killed task w81gxsc9v. On disk at relaunch: all 16 assembly chunk notes
complete; local_data CLIMAAX + Minerva notes and cards; audit M1, M2 done. No state file yet.
Relaunched with the same script, resumeFromRunId "wf_49fd8b0b-9c5", args {"done": [], "date": "2026-11-17"}. Agents skip finished work on disk.
On finish: write docs/edu/PHASE_R_SUMMARY.md and post a 5-line summary to Buzz #reality (channel 386a212e-5e3a-4dcf-b7fb-0a337d7daeaa).

## Run 1e — resumed 2026-11-18 18:27 CET (same run id, task w42d809lt)
Task w6bvnuvr6 stopped when the owner's Claude usage limit hit (reset by 18:27). Done stages: local_data, audit_antigravity.
On disk: 1 of 3 assembly verifications (OMtquTsbzFg), heat_canopy final cards, 7 other topic drafts.
Args {"done": ["local_data", "audit_antigravity"], "date": "2026-11-17"}.

## Run 1f — resumed 2026-11-24 13:40 CET (same run id, synthesis only)
Run 1e finished all stages except synthesis, which failed on the owner's weekly Claude limit (reset Nov 21 15:00).
Done: assemblies, local_data, literature, audit_antigravity; perplexity_grounding BLOCKED (no key).
Args {"done": ["assemblies","local_data","literature","audit_antigravity","perplexity_grounding"], "date": "2026-11-17"}.
- 2026-11-24: Phase R finished; PHASE_R_SUMMARY.md written; posted to #reality. Edu PM workflow stopped.
