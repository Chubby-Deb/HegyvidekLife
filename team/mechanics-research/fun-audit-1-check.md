# C2 logic check — proposal 2 (orientation marker)

- Date: 2026-11-18
- Harness/model: Codex; GPT-6 (effort not exposed)
- Scope: one proposal only, finding 2 in `team/mechanics-research/fun-audit-1.md`.
- Inputs: `docs/GAME_SPEC.md` (selected home); verified `research/cards/local_minerva.json` cards MIN-002 and MIN-005; C1 screenshots/index and audit.

## Proposal under review
Test a visible, non-directive address marker at the selected entrance and adjust overview framing/fog so the street remains visible; tie the marker to documented location data and add no invented landmarks or building claims.

## Check
- The selected home is explicitly specified as Böszörményi út 16–16/a in `docs/GAME_SPEC.md` (OSM id 250516315, `house_selected`). This supports which entrance/address the marker could identify.
- MIN-002 verifies the Böszörményi út parcel boundary/area and MIN-005 verifies the townscape character designation at 16a-b. Neither card establishes that the marker improves orientation, the entrance's exact screen position, or an overview camera/fog setting. The screenshots establish a visual legibility issue as an observation, not a causal/effect claim.
- A marker that displays only the already specified address, attached to the existing `house_selected` object/verified entrance, is a bounded UI/orientation change and makes no new ecological or political claim. The cards listed in C1 should not be cited as evidence that this design improves learning or fun.
- “Adjust overview framing/fog” needs a separate acceptance check against the actual street geometry/screenshots; fog itself is not evidence-backed by those cards. Do not use the proposal to change mapped building/site details.

## Result
**LOGICALLY COMPATIBLE, LIMITED SUPPORT.** No conflict with the listed cards or Charter is apparent if the address comes from `GAME_SPEC.md` and the marker attaches to the existing selected-house entrance. Treat the marker/framing as a usability hypothesis requiring a before/after screenshot check, not as an evidence-backed educational mechanic. The listed cards provide location/townscape context only. No gameplay rule or implementation approval is granted.

## Next
Continue C2 with one proposal per review call. Keep any proposed implementation gated by the current build owner and phase rules.
