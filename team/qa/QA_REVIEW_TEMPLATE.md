# Mechanic QA review

Use when a mechanic reaches the QA stage. This review supplements Phase R evidence completion and Codex logic review.

## Handoff gate
Start QA only when all are true:
- The rule is backed by evidence cards.
- Codex logic review has passed.
- The implementation can be reproduced with its setup recorded.
- The expected player-visible effect is recorded.

If any item is missing, stop and record `blocked` with the specific gap. After QA records pass/fail/blocked, request visual critique when five significant additions have been recorded in `docs/edu/CHANGES.json`. Count each distinct material change to player-visible content, behavior, or an evidence-linked mechanic once. Exclude admin documentation and formatting-only edits; do not count one change again across code, art, and documentation.

- Mechanic / build revision:
- Handoff gate: evidence-backed rule (yes/no); Codex logic review passed (yes/no); reproducible setup recorded (yes/no); expected effect recorded (yes/no):
- Review date / reviewer:
- Evidence card IDs:
- Rule under test (include units):
- Testable exit criterion:
- Reproduction setup and copy-pasteable steps:
- Expected player-visible effect:
- Observed player-visible effect:
- Evidence/rule consistency checked? (yes/no; note issue):
- Student-facing clarity: can the cause and effect be noticed without instructions or moral labels? (observations):
- Gaps: evidence / instrumentation / setup / other (write `none` only when checked):
- Result: pass / fail / blocked (reason):
- Reproducible bug report or follow-up owner:
