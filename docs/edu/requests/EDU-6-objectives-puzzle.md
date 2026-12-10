# EDU-6 (objectives and work as a puzzle): request to the build session

**State:** READY FOR TEST DESIGN AND BUILD (2026-12-10). Owner choice O3 (where objectives come from, GAME_SPINE §7) is a
**switch**, default A, until the owner answers. Nothing here blocks on it.
**Owner request:** USER-006 ("objectives in the game, and work as a puzzle so that it is not that easy").
**Implementation owner:** HL · Build. Only the build session touches `Assets/`.
**Rules:** `docs/edu/MECHANICS.md` OBJ-1…4. **Data:** `team/mechanics-objectives/objectives.json` (owned by HL · Mechanics).
**Builds on:** GAME_SPINE §7 and §7a, EDU-2 (wishes), EDU-3 (actions, rewards), EDU-4 (roles), EDU-5 (trips), GO and BUD rules.
Written by HL · Mechanics, 2026-12-10.

## 1. Where objectives come from (switch O3)

- **O3 = A (default, CHARTER 1.3: the game never tells the student what to do):** there is no goal list. Things worth pursuing
  are found in the world and gathered in the journal (§2). The player decides which to follow.
- **O3 = B:** the same journal entries also appear on a "Célok" page with a done mark when the world state meets them. The list is
  unordered, has no score, no colours and no "recommended" entry, and every entry stays optional.
- Neither variant adds game-set goals such as "cool the tram stop" (that would need an owner override of CHARTER 1.3).

## 2. The journal: what the couple knows

One journal, five pages. An entry appears only after the couple met its source; it never appears in advance.

| Page | An entry appears when | What the entry shows | Source |
|---|---|---|---|
| Szomszédok (neighbours) | a partner talked to the neighbour (EDU-2 Ask) | the neighbour's own words and the date (as EDU-2 §4) | EDU-2 |
| Lehetőségek (schemes) | "Kertemben a természet": after her first office block, or after the `paved_yard` neighbour's line. Fence grant: after the first boar visit on any parcel, or after the `boar_garden` neighbour's line | the scheme's conditions as the card states them (FLORA-021: at least 50 m², natural soil, seven criteria, vouchers 25,000 / 50,000 / 100,000 Ft; FAUNA-004: 23 M Ft fence grant envelope; up to 500,000 Ft per property per EDU-3 §3), the card id, and the current state of the quantities the game models, in words (flowering "néhány", barrel "van / nincs") | FLORA-021, FAUNA-004, EDU-3 §3 |
| Testület (council) | she attended the council session (spring day) | the agenda items as GO rules give them, and later whether each was delivered (GO-4 draw) | GO-1…5 |
| Látott helyek (places) | a field trip returned (EDU-5 §3.2) | the place's card lines | EDU-5 |
| Fajok (species) | a species was seen (SP-3) | the seen-species journal | SP-3 |

No entry ranks, scores or colours anything. The current state shown on a scheme entry is a fact about the world ("virágzás:
néhány"), never "kész" or "hiányzik" in O3 = A.

## 3. Why it is not easy: the limits

The puzzle is that the things in the journal compete for the same hours and forints. No single rule makes it hard; the limits
together do.

1. **Hours.** Each played day starts at 08:00 (episodes.json `startHour`), and the needs (GAME_SPEC 5.2) force meals and sleep.
   Every action costs hours (EDU-3: mowing 1 h, barrel 0.5 h, unsealing 3 h, collecting fruit 1 h; EDU-2 Invite 1 h; EDU-5 trip
   3 h; evening talk 0.5 h). Her office block takes 09:00–13:00 on spring and autumn days (EDU-4).
2. **Work competes with the street (new, OBJ-2).** He can work from home at most **2 sessions a day** (2 h each, 6,000 Ft each,
   GAME_SPEC 5.5); needs keep decaying as today. So extra money is at most 12,000 Ft a day and
   costs 4 of the day's hours.
3. **Money.** Start 25,000 Ft; net +6,000 Ft a day (18,000 income − 12,000 costs, GAME_SPINE §7a); no debt. Priced items: barrel
   15,000 Ft; unsealing 25,000 (gravel) or 40,000 (grass grid) Ft per 10 m² of the 60 m² back yard (EDU-3). Unsealing the whole
   yard in gravel costs 150,000 Ft, more than the household can have in one three-day episode even with both work sessions every
   day (25,000 start + 3 × (6,000 + 12,000) = 79,000 Ft).
4. **Pulls between people.** `boar_garden` wants no fallen fruit next door, `fruit_tree` lets it lie; `tidy_strip` wants the strip
   mown short, which keeps flowering and visitors at "kevés" there (EDU-2 §3). Helping one neighbour can annoy another.
5. **Seasons and delays.** Flowering and visitors move one state per day (EDU-3); visitors show only on spring and summer days;
   attractants come back on spring and autumn days; the council meets on the spring day; "Kertemben" is judged on the autumn day;
   a planted tree's shade comes one or two episodes later (TREE-1/2).
6. **Chance.** Council delivery is drawn (GO-4), boar visits are drawn (BOAR-1), and an Invite can be refused (EDU-2 §4).

## 4. Worked example (for testers: tight but possible)

A three-day episode, 25,000 Ft at the start, aiming at the 50,000 Ft "Kertemben" voucher (all three modelled criteria):
- Spring: he mows their parcel in a mosaic (1 h) and buys the barrel (15,000 Ft, 0.5 h); 10,000 + 6,000 = 16,000 Ft at night.
- Summer: no mowing (flowering steps to "sok"); the storm fills the barrel; he works twice (+12,000) → 34,000 Ft.
- Autumn: he waters from the barrel (1 h); the parcel shows flowering ≥ néhány, visitors ≥ néhány (from the summer day; the
  autumn day shows no visitors, so the game keeps the last shown state for judging, OBJ-3), rain kept on site → 50,000 Ft voucher.
- What it cost: the hours that could have gone to helping `boar_garden`, a trip, or inviting `paved_yard` to the scheme.

## 5. Data format: `team/mechanics-objectives/objectives.json`

`switches {O3}`; `pages[] {id, label_hu, appearsWhen, source}`; `work {maxSessionsPerDay: 2, hoursPerSession: 2, payFt: 6000,
provenance}`; `judging {kertembenVisitorsState: "last shown", provenance}`. Missing or broken: one warning, O3 = A, no cap on
work (today's behaviour). No crash.

## 6. Acceptance tests

EditMode:
1. **O3 = A:** no UI element lists goals, counts done items or shows a done mark; journal pages exist as in §2.
2. **Appears only after the source:** a new game's journal holds no scheme, wish, council or place entry; each appears after its
   trigger in §2 and not before.
3. **No labels:** journal and objective text pass the forbidden-word test (EDU-1); no entry has a colour or order other than the
   date it appeared.
4. **Work cap:** a third work-from-home session on the same day is not offered; the next day it is offered again.
5. **Money limit:** with the default data, the sum of priced items (barrel + unsealing the whole yard) exceeds start money plus
   net income plus the work cap over one three-day episode.
6. **Worked example:** the plan in §4 replayed with a fixed seed ends with the 50,000 Ft voucher; without the barrel it ends with
   25,000 Ft.
7. **O3 = B:** the "Célok" page lists exactly the journal's wish and scheme entries; a done mark appears when the world state
   meets the entry and disappears if it stops meeting it (wishes), or stays once paid (schemes).
8. **Judging:** on the autumn day the visitors criterion uses the last shown visitors state of the episode.

PlayMode:
9. Screenshot of the journal with at least one entry on each page into `docs/edu/visual/round-<n>/`.

## 7. Implementation notes
- The journal already has the Szomszédok (EDU-2) and species (SP-3) pages; add Lehetőségek, Testület, Látott helyek and (O3 = B)
  Célok in the same panel.
- Code reuse: check `team/code-reuse/SHELF.md` first; no library expected.

## 8. Logic review
Nemotron free reviewer, 2026-12-10: PASS (arithmetic of §4 and OBJ-4 checked). P3: §3.3 now counts start money too (fixed).

## 9. Open (not blocking)
- O3: owner answer pending (proposed to god earlier, GAME_SPINE §7).
- Whether a community-garden parcel is eligible for "Kertemben a természet" is not stated by FLORA-021 (game convention, EDU-3 §1a).
