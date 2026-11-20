# Mechanics-code review of PM's five phase-gated plans

Date: 2026-11-18

Reviewed `team/chief-pm/progress/implementation-plans-for-review-2026-11-18.md` against the mechanics-code role, approved five-iteration strategy, and current build/evidence gates.

## Recommendation

The overall sequence is sound: integration remains with the build session; Phase R handover is audited before Phase D rules are approved; code work waits for both approved rules and `playable`; QA/visual work follows a reproducible, reviewed implementation.

## Requested clarification

- **Plan 1:** Replace “no downstream educational request is sent before the milestone” with a distinction between preparing/reviewing an EDU request and assigning implementation. The mechanics-code role explicitly allows an exact `docs/requests/EDU-<n>.md` code plan before `playable`, once an approved cited rule exists. It must not be assigned for implementation until `playable` and explicit ownership.
- **Plan 4:** State the same timing explicitly: an EDU request may be drafted after the approved-rule and logic-review gates even if `playable` is pending; actual implementation starts only after `playable`, with per-request owner and coder-route confirmation. OpenRouter is currently BLOCKED; this blocks assigning mechanics-code unless an explicitly allowed stand-in is named.
- **Review gates:** Distinguish the pre-request Codex review that validates the rule-to-evidence logic from the post-implementation review of code. Plan 4's exit should name both, so a code review cannot be mistaken for permission to write an unsupported rule, and a rule review cannot stand in for code review.

## Other plan checks

- Plan 2's handover audit is a useful prerequisite; it correctly says it cannot itself certify mechanic eligibility.
- Plan 3's narrow-batch approval is appropriate. Keep the provisional rule D-04 status/cost display separate from causal ecological mechanics, as the plan says.
- Plan 5's QA trigger and five-addition visual cadence fit the approved gate. Preserve the build session's exclusive Unity/Assets ownership until it releases that work.

No implementation request or code was created as part of this review. Current dependencies remain the approved rule/card/review inputs and the build's recorded `playable` milestone.

## Follow-up verification

The PM revised the consolidated plan. Plans 1 and 4 now distinguish pre-playable EDU request drafting from post-playable implementation, and require explicit owner/route confirmation before implementation. Plan 5 separately requires the pre-request rule logic review and post-implementation code review before QA. These address the mechanics-code feedback. No further mechanics-code amendment is needed; the plans remain inactive pending Phase R and `playable` gates.
