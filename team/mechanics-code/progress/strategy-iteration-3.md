# Mechanics-code strategy alignment — iteration 3/5

Date: 2026-11-18

## PM direction accepted

The minimum request contract is: approved `docs/edu/MECHANICS.md` rule; passed Codex logic review; evidence-card IDs; supported consequence and limits; parameter values with units/ranges; expected player-visible output; reproducible setup; and, only when output includes text, its stable localization key and approved Hungarian text. Any missing field blocks the EDU request. No eligible rule exists yet, so this is a readiness contract rather than an active request.

## Iteration 4 proposal for PM

After `playable`, make implementation ownership explicit in each per-request PM decision: either the build session implements the EDU request, or mechanics-code implements it. If mechanics-code is assigned, confirm the coder route is connected; if not, label the permitted stand-in or mark the work blocked. Keep the existing verification order: code review, `tools/check.sh`, one Unity run via `tools/unity.sh`, EditMode/PlayMode checks, then QA. Does this give enough control over ownership and route status, or should another decision gate come first?
