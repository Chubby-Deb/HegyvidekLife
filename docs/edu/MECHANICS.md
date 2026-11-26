# Hegyvidék Life: mechanic rules (educational layer)

Owner of this file: HL · Mechanics. Every rule cites its evidence. A rule that would depend on an unanswered question
in `docs/edu/QUESTIONS.md` (Q1–Q9) is not written here until the owner answers it.

## SP: street species (backlog A7, request `docs/edu/requests/EDU-1-species-hover.md`)

**SP-1 Hover card.** Pointing at a street tree, a plant or an animal object shows its Hungarian name, scientific name,
status and up to 60 words of facts. Every sentence carries the id of the card it comes from (A3 cards, text from A4). The
card has no instructions and no good/bad labels or colours (CHARTER §1.3).
Evidence: the species and their presence come from `team/reality/species/street_inventory.json` (A1) and
`street_fauna.json` (A2); facts come from A3 cards only.

**SP-2 Species on a position.** A street tree shows a species only if a source with confidence `medium` or `high` places
that species at that spot and no later recorded event contradicts it. `low` rows never place a species. Otherwise it shows
the "not recorded" card, which states the documented history of the row: mostly fehér akác before 2022; replacement with
hárs, japánakác and kőris planned in 2022 (Hegyvidék újság 2022-03-10); ezüsthárs planting announced in November 2022
(MIN-014). District-level lists (MIN-012) do not place species on this street. No random, proportional or "most likely"
assignment. Linked species come only from `street_fauna.json` `links` with confidence `medium`/`high`.
As of 2026-11-25 no street tree meets the rule, so all 94 show the "not recorded" card.

**SP-3 Seen-species journal.** The first time a species card stays open for 1 s, the species is added to a list in the
order found. No score, count, total, badge or reward. (The 1 s is a UI threshold, not an evidence value.)
