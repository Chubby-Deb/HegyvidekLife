# PM implementation plan set — reviewed and consolidated

Date: 2026-11-18

These five cross-project plans define sequencing and gates; they are not dispatched tasks or approvals to change code/assets. They follow the Charter's evidence → rule → code → test → visual chain. Build integration and Phase R can progress in parallel. Phase D requires a Phase R handover; implementation requires an approved rule and explicit `playable` milestone.

## Plan 1 — Close integration and establish the playable handoff

- **Start/owner:** Current build session owns integration and all Unity/Assets work.
- **Inputs:** `BUILD_STATE.md`, integration evidence, `docs/GAME_SPEC.md` acceptance criteria.
- **Work/output:** Build session verifies integration, produces launch instructions, and records `playable` against its criteria plus remaining limits. Area PMs may do read-only inventory/review work; they do not edit `Assets/` or take the Unity lock.
- **Exit:** `playable` is explicitly recorded. A green integration report or completed asset stage alone does not release ownership.
- **Pre-playable preparation:** Once a bounded rule has explicit PM approval and passed the pre-request Codex logic review (rule-to-evidence, units, scope and consequence), an exact EDU request may be drafted for review. It cannot be implemented or sent as an implementation task before `playable`.
- **Blockers/boundary:** PM and area agents do not run Unity or edit `Assets/`/`BUILD_STATE.md`; do not start educational implementation before the milestone.

## Plan 2 — Audit the Phase R handover

- **Start/owner:** After `docs/edu/PHASE_R_SUMMARY.md` exists; Phase R remains with its Claude Code owner until then. PM coordinates a read-only audit with Reality.
- **Inputs:** Phase R summary, `research/cards/`, `research/EVIDENCE.md`, local-data state and source records.
- **Work/output:** Reconcile the inventory and record distinct fields for card/source completeness, source authentication, independent corroboration (including authenticated single-source), and mechanic eligibility. Preserve geographic scale, measured/modelled state, units, period/scenario, taxonomy and uncertainty. Record discrepancies and dispositions; do not silently rewrite or certify cards.
- **Exit:** Every handoff claim has those separate explicit states and attached limits. Unresolved authentication is BLOCKED and cannot support a mechanic. An authenticated single-source claim may support design only if its consequence follows within the stated limits.
- **Follow-on:** After the summary and this audit establish the card state, a PM-selected ecological batch may proceed without waiting for unrelated discrepancies; selected claims retain any unresolved limits/BLOCKED status.
- **Boundary:** The audit does not itself authenticate unverified sources or make a claim mechanic-eligible.

## Plan 3 — Select and approve bounded Phase D rules

- **Start/owner:** After Plan 2 establishes handover state; PM selects one narrow topic batch with Reality and Mechanics-research. Civic assembly evidence remains a separate evidence pack from ecological cards.
- **Inputs:** Authenticated/reconciled cards, `docs/edu/CHARTER.md`, approved scope and current provisional drafts. Institutional claims also need checked verbatim Hungarian quote, video ID/timestamp, vote/motion record, and linked responsible-body, budget/deadline and reported-status evidence.
- **Work/output:** Draft rules with card IDs, consequence, values/units/ranges, scale, source period/scenario, uncertainty and exclusions. Keep local decisions separate from external SSP climate envelopes; do not interpolate across periods or claim trend unless spatial and measurement scopes are comparable. Keep learning/retention effects distinct from ecological/civic evidence: repeated observation remains a design hypothesis until peer-reviewed learning-science/game-studies review supports a learning claim.
- **Review order:** Codex first reviews rule-to-evidence logic; PM then explicitly approves the bounded rule. This is a pre-request logic review, not a code review.
- **Exit:** Each candidate passes both gates or has a recorded BLOCKED reason; no uncited or inferred mechanic reaches `MECHANICS.md`.
- **Blockers/boundary:** No unsupported species/population, household heat, runoff/flood, climate interpolation, choice-to-global-SSP effect, institutional delivery or ecological effect.

## Plan 4 — Turn approved rules into owned EDU requests and implementation

- **Request drafting:** After Plan 3's approved-rule and pre-request Codex logic gates, an exact `docs/requests/EDU-<n>.md` may be drafted before `playable` for review. Carry the rule/card IDs, completeness/authentication/corroboration/eligibility states, supported consequence, source limits and uncertainty, parameters with units/ranges, expected visible effect, reproducible setup, and approved Hungarian text/localization when needed. Missing fields or BLOCKED evidence stay explicit.
- **Implementation start/owner:** Only after `playable`, a PM decision names the build session or mechanics-code as owner, and the coder route is confirmed before assigning mechanics-code. A disconnected route blocks the request unless PM explicitly records an allowed stand-in. No silent substitution.
- **Asset-bearing requests:** Character changes repeat readability → customization → sourced-reference content fit → separate source/licence verification. Inspect existing inventory first (including `docs/state/assets.json` and `docs/ASSETS.md`); scout only for a documented gap and an available route. Texture changes record changed files, material/channel mapping, source URL/licence evidence for new content, and a cited local Böszörményi reference with comparison view/location and checkable criterion. Without the local reference, fidelity is BLOCKED and generic candidates remain unselected; legacy unknown provenance stays unknown.
- **Implementation/review:** Implement only the scoped request. Codex performs a separate post-implementation code review; a passed pre-request rule logic review does not imply code review passed.
- **Boundary:** Before `playable`, no educational code or `Assets/` edits. Until the milestone, the build session retains `Assets/` ownership.

## Plan 5 — Run QA and visual acceptance on recorded changes

- **Start/owner:** QA begins only after the card-backed rule passed pre-request Codex logic review, the implementation passed post-implementation Codex code review, and a reproducible setup and expected player-visible effect are recorded. The build session owns Unity/runtime integration while the lock is held.
- **Inputs/output:** QA template, request/rule/card references, evidence/readiness states and limits, repro setup, expected and observed effects, findings and pass/fail/BLOCKED result. Consolidate duplicate findings through PM.
- **Visual acceptance:** Count each distinct material player-visible change once in `docs/edu/CHANGES.json`; request critique at five recorded additions. For texture fidelity, pair the build screenshot with the cited local reference, comparison view/location and checkable criterion. For character changes, check readable household distinction and animation/import behavior, with licence and manifest records attached. Visual review does not replace licence verification. Preserve clarity, non-directive presentation and evidence limits.
- **Exit:** QA result and confirmed findings are recorded; fixes return through the assigned implementation owner. No runtime QA takes the Unity lock from the build owner.
- **Current state:** No mechanic is ready for QA; no QA run is authorized by this plan review.

## Consolidated area feedback and decision

All six area PMs reviewed the five gates; the sequence and ownership boundaries fit. Incorporated clarifications cover: separate evidence readiness states and authenticated single-source handling; separate civic evidence with quote/video and responsibility records; limits on trend and learning claims; pre-request rule logic vs post-implementation code review; current character inventory before scouting; texture provenance/reference comparison; and QA's distinct review gates and evidence packet.

This document remains a plan, not an activation. Phase R summary and `playable` are outstanding; no mechanic was approved, no EDU request was created, and no code or Assets were changed by this review.
