# Mechanics-research review — PM's five lifecycle plans

Date: 2026-11-18

Reviewed `team/chief-pm/progress/implementation-plans-for-review-2026-11-18.md` from the mechanics-research remit.

## Overall

The sequence is sound: build integration and Phase R can proceed independently; design waits for the Phase R handover; implementation waits for both the `playable` milestone and an approved bounded rule; QA waits for logic review and reproducible implementation. No current plan should be dispatched as a mechanics-research implementation task because Phase R is still active and no rule is approved.

## Plan-by-plan feedback

1. **Close integration/playable handoff — fit.** Keeping `Assets/` and runtime ownership with the build session and requiring `playable` to be explicit prevents integration results from being mistaken for educational implementation readiness.
2. **Phase R handover audit — fit, with one data-quality emphasis.** Preserve source authentication, evidence state, corroboration, geographic/temporal scale, modelled vs measured status, units and unresolved taxonomy as distinct fields. Keep the three states separate: card completeness, verification/corroboration, and mechanic eligibility. A complete card is not automatically verified or mechanic-ready. The plan already allows unresolved items to remain BLOCKED rather than silently repaired.
3. **Bounded Phase D rules — fit, recommend a two-evidence-track distinction.** Ecological/civic consequences need their domain evidence cards. Any claim that a learning pattern (e.g. repeated observation) improves recall/retention needs separate peer-reviewed learning-science/game-studies support with verified DOI metadata. Until that review, repeated comparable observation can remain a design hypothesis, but no learning-effect claim should enter the rule or acceptance text. Preserve source periods/scenarios exactly; no interpolation to episode years, RCP↔SSP conversion, or local-choice-to-global-SSP causality without a cited method. “Comparable observations” must share a supported place/scale and measure; otherwise do not present them as a trend.
4. **Owned EDU requests/implementation — fit.** The required card/rule/limit/value/unit/output/setup/localization fields and explicit owner/route are adequate. Research-side recommendation: carry the evidence limits into player-visible output and request text, not only the internal card, whenever omission would turn a model/range into a point prediction.
5. **QA/visual acceptance — fit.** QA and visual review start only after the stated rule/review/repro gates; `CHANGES.json` provides the single count and avoids counting one change across code, art and docs more than once. No conflict with the non-directive observation hypothesis.

## Suggested wording for Plan 3

Add: “If a rule or acceptance criterion makes a claim about learning/retention, cite a separately verified peer-reviewed learning-science/game-studies source; otherwise label the pattern a design hypothesis and make no efficacy claim.” Also state: “Each comparison retains the source period/scenario and comparable spatial/measurement scope; missing comparability blocks a trend claim.”

No plans activated, no mechanics approved, and no code/assets changed by this review.

## Follow-up verification

The PM incorporated the research amendments in the consolidated plan: Plan 3 now separates learning/retention claims from ecological/civic evidence, treats repeated observation as a hypothesis pending peer-reviewed support, and preserves source period/scenario and comparable spatial/measurement scope for trend claims. No further mechanics-research changes requested. The PM's consolidated plan remains inactive pending Phase R summary and `playable`.

## PM closeout confirmation

The Project Manager recorded the consolidated feedback closeout after incorporating the research amendments. No remaining mechanics-research gap was identified. The five plans remain inactive pending the Phase R summary and `playable`; no implementation or QA work was activated. See `team/chief-pm/progress/implementation-plan-feedback-2026-11-18.md`.
