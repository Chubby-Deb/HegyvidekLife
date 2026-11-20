# EDU-001: relative district heat-risk display (PROVISIONAL)

**State:** PROVISIONAL — NOT READY FOR IMPLEMENTATION
**Implementation owner:** Unassigned; PM assignment follows approval gates
**Rule:** `team/mechanics-research/PHASE_D_RULES_DRAFT.md` § PROVISIONAL rule D-01
**Evidence cards:** `CLX-001`
**Codex logic review:** BLOCKED — no review has been recorded

## Purpose and supported behavior

Candidate display of relative heat-risk differences across urban blocks in District XII. The block containing Böszörményi út 16–16/a has a CLIMAAX score of **9.5 on the within-District-XII 1–10 decile-rank scale** for **2031–2060**, under **both RCP4.5 and RCP8.5**. A 10 denotes the highest tenth within the district. This is not temperature, household exposure, or a health outcome.

## Exact implementation plan

- Module/folder: UNASSIGNED; determine only after the rule is approved and the build owner accepts the request.
- Types/components/services: UNASSIGNED.
- Inputs/state transitions: UNASSIGNED. The candidate behavior is a descriptive block-level relative-risk display; no resident-level or household state change is supported by this evidence.
- Parameter: source score **9.5**, unit **within-District-XII decile-rank score on a 1–10 scale**, source period **2031–2060**, scenarios **RCP4.5 and RCP8.5**. Do not convert it into degrees, exposure, or an individual effect.
- Boundaries: retain spatial, temporal, scenario, and ranking labels. Do not imply a forecast for a particular day or an individual resident.

## Player-visible result

UNSPECIFIED pending approved display design. Any eventual output must describe the block-level relative score and its scale/period/scenario, and must not tell the student what to do.

## Reproducible setup

BLOCKED pending an approved rule, implementation design, and build-session setup.

## Acceptance checks

- BLOCKED pending the approval and logic-review gates below.
- Preserve `CLX-001` scale, period, scenario, and geographic limits in any eventual display.
- Do not create household, resident, temperature, or health effects from this score.
- Do not run implementation checks until this request is approved and assigned.

## Open dependencies / blockers

- `docs/edu/PHASE_R_SUMMARY.md` is absent; reconcile the provisional rule when available.
- `docs/edu/MECHANICS.md` is absent; no approved rule exists for code handoff.
- Team mechanics approval and Codex logic review are not recorded.
- Player-visible result, module mapping, and reproducible setup remain undefined.
- OpenRouter coder route is BLOCKED; any later route substitution must be explicitly labelled.
