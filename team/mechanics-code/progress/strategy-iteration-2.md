# Mechanics-code strategy alignment — iteration 2/5

Date: 2026-11-18

## PM direction accepted

The Project Manager confirmed that mechanics-code must not invent mechanics or change `Assets/`. Before the build reaches `playable`, prepare a precise EDU request only when an approved, evidence-cited rule exists. Implementation follows `playable` and a per-request PM decision. Missing evidence stays a blocker rather than an estimate.

## Current readiness

`docs/edu/MECHANICS.md` is absent while Phase R remains active, so there are no approved mechanic rules to translate and no EDU implementation request to draft now. Existing M-series requests concern the current build and do not authorize educational mechanics.

## Iteration 3 proposal for PM

For an eventual rule-to-code handoff, require each approved rule to identify: evidence-card IDs; supported consequence and limits; parameter values with units/ranges; the player-visible output; and any localization key or text. Then the request can map those items to code fields and a reproducible test/review setup. Please confirm whether that is the right minimum contract, or identify a different first gate to settle in iteration 3.
