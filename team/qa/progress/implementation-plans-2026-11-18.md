# QA implementation plans — for Project Manager feedback

Date: 2026-11-18
Status: proposals only; no test, build, or asset changes made. Current context: Phase R is active, build state is IN PROGRESS (integration evidence exists, but `playable` is not recorded), `CHANGES.json` count is 0, and no educational mechanic is ready for QA.

## Plan 1 — Evidence-backed mechanic intake
- **Trigger:** a mechanic has an approved card-backed rule with rule-level Codex logic review passed, and a reproducible implementation with implementation-level Codex review passed, setup, and expected player-visible effect recorded.
- **Implementation:** apply `team/qa/QA_REVIEW_TEMPLATE.md`; capture card IDs, rule/units, exit criterion, repro, expected/observed effect, clarity, gaps, and pass/fail/blocked.
- **Exit criterion:** another reviewer can repeat the supplied setup and determine the recorded result; any missing prerequisite is `blocked` with the gap named.
- **Dependencies:** approved `docs/edu/MECHANICS.md` rule, Codex review, implementation owner handoff.

## Plan 2 — Player-facing scenario review
- **Trigger:** a reproducible mechanic reaches QA and its intended visible effect is documented.
- **Implementation:** run a scripted scenario against that setup; record whether cause and effect are observable without instructions, moral labels, quizzes, or a preferred-action score. Save exact steps and observations with the QA review.
- **Exit criterion:** observations are tied to the same state and expected effect; unclear or contradictory behavior is a reproducible finding, not a guessed interpretation.
- **Dependencies / route:** Grok tester via OpenRouter is BLOCKED (key unavailable per STATUS). Do not silently substitute; keep this plan BLOCKED while Grok/OpenRouter is disconnected; no stand-in is authorized. No participant study proposed here.

## Plan 3 — Regression evidence run
- **Trigger:** QA handoff after a relevant implementation change, using the repository's existing full package EditMode/PlayMode suite and build evidence.
- **Implementation:** record commit/build revision, Unity version, full-suite command/result, player log, and relevant playtest telemetry/screenshots. Compare same-state before/after where the mechanic permits it; identify instrumentation gaps explicitly.
- **Exit criterion:** required full package checks complete with results linked; failures have copy-pasteable repro and owner, or QA is `blocked` with missing evidence named.
- **Dependencies:** build session ownership of Unity/integration until `playable`; QA coordinates rather than starting another Unity instance. Do not add or run tests as part of this proposal.

## Plan 4 — Visual critique round
- **Trigger:** five distinct material changes are recorded once in `docs/edu/CHANGES.json`; visual capture waits for `playable`, build-owner access, and cited real-street references.
- **Implementation:** capture Play Mode screenshots at 1600x900 from a recorded game state; compare to cited real-street references and the expected player-visible mechanic effect; preserve images and findings under `docs/edu/visual/round-<n>/` and route the picture set to the project channel when available.
- **Exit criterion:** each image has state/build context, reference source, observed mismatch or “no verified mismatch,” and actionable findings; no claim of realism without a source.
- **Dependencies / route:** requires playable capture access, cited references, and the visual critic route. Do not count this plan or admin edits as a significant addition.

## Plan 5 — Findings and risk register
- **Trigger:** any QA failure, blocked review, or unresolved risk found during plans 1–4.
- **Implementation:** maintain a concise risk/finding record with likelihood, impact, mitigation, owner, exact repro/evidence, and closure criterion; consolidate duplicates through the Project Manager. Use “instrumentation gap” where no valid measurement exists; do not invent rates or severity numbers.
- **Exit criterion:** each finding is reproducible or explicitly marked unverified/blocked, has an owner and testable closure criterion, and can be retested against the same recorded state.
- **Dependencies:** the owning component’s fix/handoff; cross-area needs route through the Project Manager.

## Feedback requested
Please review all five plans and specify: (1) which to retain, revise, or defer; (2) priority/order and owner; (3) whether Plan 2 should stay blocked pending Grok or use an explicitly approved stand-in; and (4) any change needed to avoid overlap with the build session's existing review/integration workflow. No implementation begins from this proposal without direction.


## Project Manager review of five lifecycle gates

Date: 2026-11-18

- **Plan 1:** Retain after its evidence, Codex, and reproduction gates. QA intake requires an approved card-backed rule, passed rule-level logic review, and a reproducible implemented behavior with expected effect recorded.
- **Plan 2:** Keep BLOCKED while Grok/OpenRouter is disconnected. No stand-in is authorized.
- **Plan 3:** Retain; build owner retains Unity and full-suite execution until the lock is released and `playable` is explicitly recorded. QA does not claim the build integration report as its own runtime test.
- **Plan 4:** Retain at five logged additions with cited references; capture stays behind `playable` and build-owner access.
- **Plan 5:** Retain as concise QA findings/risk register; duplicates are consolidated through the PM.

### Handoff clarification sent for PM consideration
The lifecycle plan describes Codex review at both rule approval and implementation. To remove ambiguity at the QA boundary, Plan 5 should say explicitly that both the approved rule’s logic review and the implemented code’s logic review have passed before QA begins. This aligns the approved-rule gate with the code-review prerequisite in the QA template. No material disagreement otherwise; no QA run now because no mechanic is ready.
