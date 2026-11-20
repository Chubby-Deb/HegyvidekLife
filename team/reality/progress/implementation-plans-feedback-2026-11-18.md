# Reality implementation plan proposals — feedback requested

Scope: five bounded plans for the reality component. These are proposals for PM review, not dispatched work. Phase R is still owned by the Claude Code session until `docs/edu/PHASE_R_SUMMARY.md` exists; no card is certified by this planning note.

## Plan 1 — Phase R handover audit
- **Start when:** Phase R summary exists and the PM confirms handover.
- **Inputs:** `docs/edu/PHASE_R_SUMMARY.md`, `research/cards/*.json`, `research/EVIDENCE.md`, local source records.
- **Work:** Compare the summary's card inventory and stated limitations to files on disk; list missing fields, duplicates, contradictions, and unresolved claims without silently rewriting claims.
- **Output:** `team/reality/progress/phase-r-handover-audit.md` plus an issue list for PM.
- **Done when:** Every discrepancy is linked to a card/source and disposition (correct, retain with limit, or block); no claim is promoted solely because the summary lists it.
- **Dependency/blocker:** Wait for summary; OpenRouter Perplexity remains BLOCKED per `STATUS.md`.

## Plan 2 — Local ecological card verification
- **Start when:** PM selects a bounded ecological topic and Plan 1 establishes current card state.
- **Inputs:** District XII CLIMAAX/Minerva material first; existing local cards/data; Charter §1.4.
- **Work:** Validate each claim's geographic scale, measured/modelled status, period/scenario, value/range/unit, place, source locator/date, and Hungarian/scientific/English names. Search outward only for documented local gaps.
- **Output:** Card-level evidence notes and proposed corrections/additions for PM review; do not auto-change disputed claims.
- **Done when:** Each reviewed card has source/card completeness, verification/corroboration status, and mechanic eligibility represented separately, with uncertainty preserved.
- **Dependency/blocker:** External grounding remains BLOCKED until OpenRouter is available; a source with unresolved authentication cannot support mechanics.

## Plan 3 — Civic assembly record audit
- **Start when:** PM identifies the assembly topic/decision needed by design.
- **Inputs:** Read-only transcripts for the two district assemblies; source videos; relevant official budget, deadline, and responsible-body records.
- **Work:** Verify each candidate real-person quote verbatim in Hungarian against transcript and video timestamp. Record motions/votes and follow-through separately; infer no motive. Use performative/substantive distinctions only from documented budget, deadline, and responsibility.
- **Output:** Timestamped evidence entries under `research/assemblies/` and card/source links for PM.
- **Done when:** Every included quote is checked against source video and transcript; unverified or ambiguous attributions are excluded or marked BLOCKED; no unsupported ecological consequence is attached.
- **Dependency/blocker:** Transcript/video mismatch or missing administrative record returns to PM as a gap.

## Plan 4 — Grounding and disagreement resolution
- **Start when:** Perplexity route is confirmed connected and a reviewed card batch is selected.
- **Inputs:** Cards with source locators, claim scope, and literature/database verification notes.
- **Work:** Run independent grounding per card; capture agree/disagree/unclear and source citations. Route disagreements back for review; never auto-edit cards based on model output.
- **Output:** Grounding result attached to each card or in a linked batch log; explicit single-source status where independent grounding is unavailable or insufficient.
- **Done when:** Each card is either supported by two independent verification routes or explicitly single-source, and every disagreement is resolved or remains blocked from mechanics.
- **Dependency/blocker:** Currently BLOCKED by missing OpenRouter key in Keychain; do not substitute another model silently.

## Plan 5 — Mechanics evidence handoff and upkeep
- **Start when:** PM requests a Phase D handoff for a specific proposed mechanic.
- **Inputs:** Approved candidate card(s), verified consequence, limits, and civic source records where relevant.
- **Work:** Produce a short handoff containing card ID, supported consequence, scope/uncertainty, corroboration state, mechanic eligibility, and BLOCKED reason. Recheck the chain when sources change; communicate “no supported consequence” as a valid result.
- **Output:** Handoff to PM for `docs/edu/MECHANICS.md` consideration; after Phase R, maintain the evidence registry and answer “is this real?” queries.
- **Done when:** Consequence follows from authenticated evidence within its limits; PM receives explicit eligibility state; no narrative instruction or moral label is proposed.
- **Dependency/blocker:** This plan does not itself authorize a mechanic, edit build Assets, or replace Codex logic review.

## Feedback requested
Please review the order, boundaries, and exit criteria. In particular, confirm whether the civic audit should be a separate plan from ecological card verification, and whether Plan 2 should begin only after the Phase R audit or can run on a PM-selected card batch in parallel after handover.

## PM direction and review of shared lifecycle plans

PM direction for these Reality plans: keep civic assembly audit distinct from ecological card verification because source authentication and consequence limits differ. Plan 2 may start on a PM-selected card batch once the Phase R summary exists and the handover audit establishes card state; it need not wait for every discrepancy to close, but selected claims retain unresolved limits/BLOCKED status. PM asked Reality to review `team/chief-pm/progress/implementation-plans-for-review-2026-11-18.md`.

Review: the five lifecycle gates fit the approved chain and boundaries. I recommend three small clarifications before treating them as the operating checklist:

1. **Plan 2 readiness fields:** explicitly keep source/card completeness, source authentication, corroboration (including verified single-source), and mechanic eligibility separate. A verified single-source claim can support design only when the source is authenticated and the consequence follows; unresolved authentication marked BLOCKED cannot support a mechanic.
2. **Plan 3 civic evidence:** keep assembly quote/vote evidence as a separate evidence pack from ecological cards. For real-person quotes, require checked verbatim Hungarian text, video ID and timestamp; connect budget/deadline/responsibility records to the decision before any institutional consequence. Do not infer an ecological effect from the civic record.
3. **Plan 4 request traceability:** carry the final evidence/readiness state and the specific card/source limits into each EDU request, not only card IDs and supported consequence, so implementation cannot lose the distinction between authenticated single-source and BLOCKED claims.

No phase order or ownership change recommended. PM-selected ecological batch can proceed after the summary and audit establish its state, while unresolved unrelated discrepancies remain open. Review is advisory; no plan dispatched or card certified.

## Consolidated-plan verification

Checked the updated PM plan after the feedback pass. It now includes the Reality amendments: distinct completeness/authentication/corroboration/eligibility fields, authenticated single-source eligibility and BLOCKED handling, separate civic evidence with quote/video and responsibility records, and request-level evidence states and limits. It also reflects the approved selected-batch sequencing after summary + handover audit. The consolidated plan says it is not activated; Phase R summary and `playable` remain outstanding, with no cards certified or work dispatched by this review.
