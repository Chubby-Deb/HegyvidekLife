# Mechanics-code strategy alignment — iteration 1/5

Date: 2026-11-18

## Proposal to Project Manager

Set the mechanics-code area goal as: translate only approved rules in `docs/edu/MECHANICS.md` into small, reviewable Unity changes after the build reaches `playable`. During Phase R and before `playable`, prepare precise `docs/requests/EDU-<n>.md` plans only; do not edit `Assets/` or invent mechanics to fill evidence gaps.

For each rule, preserve a traceable chain from evidence-card ID to rule and units/ranges to code fields and observable player-facing consequences. Keep simulation and UI separate enough that Codex can verify the rule's numeric logic and that no text instructs or moralises at the student. Send any missing cards, ambiguous ranges, or unavailable test/model routes back as explicit blockers rather than estimating.

## Reasoning and constraints checked

- `team/mechanics-code/ROLE.md` assigns code from approved rules and forbids `Assets/` edits before `playable`.
- `team/README.md` and `docs/edu/CHARTER.md` require the evidence → rule → code → review → test chain and prohibit unsupported mechanics.
- `docs/edu/MECHANICS.md` is not present yet, consistent with Phase R still being active on the status board. Therefore this is process/strategy alignment, not a proposed game mechanic.
- Await PM response before recording this as an agreed area goal. This is iteration 1 of 5.
