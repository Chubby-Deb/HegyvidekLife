# Mechanics-code — five gated implementation plans for PM feedback

Date: 2026-11-18

These are component-level planning options based on the provisional candidate rules in `team/mechanics-research/PHASE_D_RULES_DRAFT.md`, not approved mechanics or EDU requests. Phase R has no summary, `docs/edu/MECHANICS.md` is absent, and `BUILD_STATE.md` remains IN PROGRESS. No `Assets/` edits or claims of implementation readiness. Any plan needs Phase R reconciliation, approved rule/card scope, passed Codex logic review, and an explicit implementation owner before becoming an EDU request.

## Plan 1 — Relative heat-risk context (candidate D-01 / CLX-001)

- **Proposed component:** descriptive location/context display for the cited block-level decile rank and source period/scenario.
- **Code boundary:** store and render the value and metadata as a relative district rank only; no per-resident exposure, temperature, health, or shade consequence.
- **Gate:** PM/research must approve the exact presentation and the existing world/location data must support reliable block association. If these cannot be established, defer.
- **Verification:** assert the value remains 9.5 on the documented within-district rank scale and labels state block scale, 2031–2060, RCP4.5/RCP8.5; visual check that it cannot be read as degrees or an individual effect.

## Plan 2 — Rainfall-risk distinction (candidate D-02 / CLX-003, CLX-004)

- **Proposed component:** separate display of the street-section and building-block decile ranks with scenario/period metadata.
- **Code boundary:** do not simulate flood depth, damage probability, or household flooding from these scores.
- **Gate:** confirm polygon-to-world mapping and approved non-directive wording; otherwise keep as a research display candidate only.
- **Verification:** values remain attached to their distinct spatial units and RCP/period; test that no combined or interpolated score appears.

## Plan 3 — Qualitative runoff-path context (candidate D-03 / MIN-006)

- **Proposed component:** descriptive, qualitative indicator of the documented upstream catchment-to-street relationship.
- **Code boundary:** no rainfall threshold, flow volume, flood frequency, or guaranteed property event.
- **Gate:** this requires a rule that defines a defensible player-visible representation without inventing a dynamic; absent that rule, do not implement.
- **Verification:** the display conveys only the cited downhill pathway and runoff possibility, with no numeric output or deterministic event.

## Plan 4 — Green Office project record (candidate D-04 / MIN-007)

- **Proposed component:** read-only project record distinguishing concept-plan status, estimated design/construction costs, and reported status.
- **Code boundary:** never treat estimate as approved budget, committed expenditure, funding, completion, or measured ecological effect. Any change of status needs its own cited source.
- **Gate:** source dates, gross/net basis, status vocabulary, and evidence-backed status transitions must be approved before defining data/state fields.
- **Verification:** fixed source values retain their estimate year and status; transitions cannot occur autonomously or from player choice absent a rule.

## Plan 5 — Scenario-labelled climate context (candidate D-05 / AGSSP-006)

- **Proposed component:** a data-driven, source-labelled panel for the five-CMIP6-model mean values, retaining index name, scenario, source scale, model count, and uncertainty.
- **Code boundary:** no conversion to water availability, severity, household choices, global SSP selection, or interpolated episode-year values.
- **Gate:** BLOCKED for player-facing use until the source's unspecified periods (`TODO`) are resolved and an approved rule determines whether the values may be displayed. If not resolved, exclude from implementation.
- **Verification:** values and labels match the cited card exactly; no display implies a 0–1 severity scale or episode-year projection.

## Feedback requested from Project Manager

Please mark each plan **keep / revise / defer**, identify the safest first candidate after Phase R, and say whether these should remain separate candidate modules or be consolidated into one evidence-display component. No plan is ready to become an EDU request yet.
