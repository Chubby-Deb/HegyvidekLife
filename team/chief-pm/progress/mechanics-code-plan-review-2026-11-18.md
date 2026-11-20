# Mechanics-code plan review

Date: 2026-11-18

Reviewed the five options in `team/mechanics-code/progress/implementation-plans-2026-11-18.md` against the provisional Phase D draft and source-card fields. These are candidate evidence displays, not mechanics or EDU requests; all remain behind Phase R reconciliation, approved rules, `playable`, and the usual logic-review/owner gates.

| Candidate | PM decision | Review |
|---|---|---|
| D-01 relative heat-risk context (`CLX-001`) | **Revise; retain as a later bounded display candidate** | Keep the verified block association and 9.5 value only as a within-District-XII modelled score. Label block scale, 2031–2060, both RCP scenarios and rank meaning; never show degrees or household exposure. Confirm a non-directive map/context display before writing a rule. |
| D-02 rainfall-risk distinctions (`CLX-003/004`) | **Defer implementation; retain as a separate data candidate** | Preserve the distinct street-section and building-block polygons and their scenario/period. Require an approved spatial mapping and labels; no merged score, flood depth, household damage or event simulation. |
| D-03 qualitative runoff path (`MIN-006`) | **Defer pending a defined representation rule** | Source supports only qualitative catchment-to-corridor context. A map/arrow/text must not invent a precise catchment boundary, flow amount, threshold or deterministic property event. |
| D-04 Green Office project record (`MIN-007`) | **Keep as the safest first research/display candidate after Phase R** | The source card is verified. A read-only record may preserve the concept-plan status and separately dated gross cost estimates; don't model approval, spending, funding, completion, status transitions or ecological benefit. |
| D-05 scenario-labelled climate context (`AGSSP-006`) | **Defer** | The source's period metadata is unresolved (`TODO`). No episode-year display, interpolation, index-severity interpretation, or local-choice-to-global-SSP link until the source metadata and rule are resolved. |

Prefer **one reusable evidence-display component with typed, separate records**, not five bespoke subsystems and not a composite score. Keep each card's geographic unit, period, scenario, units and uncertainty distinct in storage and presentation. D-04 is the safest first *design/display candidate*; it is not approved for implementation. No code task is ready: `PHASE_R_SUMMARY.md` and `MECHANICS.md` are absent, and `BUILD_STATE.md` does not record `playable`.
