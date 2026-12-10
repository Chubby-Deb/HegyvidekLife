# EDU-4 (the playable couple): request to the build session

**State:** READY FOR TEST DESIGN AND BUILD (2026-12-10). O1 decided (split roles, owner 2026-12-08); O2 decided (prologue + 3 episodes, owner 2026-12-10).
O3 (objectives) and C1 (does the couple age, §5) are **switches**, not blockers.
**Owner request:** USER-009 ("the two playable characters become a couple: one woman and one man").
**Implementation owner:** HL · Build. Only the build session touches `Assets/`.
**Rules and specs:** `docs/edu/GAME_SPINE.md` §1, §2, §7a; `docs/edu/MECHANICS.md` GO-1…5, BUD-1; EDU-2, EDU-3;
`team/mechanics-episodes/episodes.json`. Existing tests: `team/test-design/USER-009.md` (Test Designer).
**Data:** `team/mechanics-couple/couple.json` (owned by HL · Mechanics; format in §6).
Written by HL · Mechanics, 2026-12-10.

## 1. What the student sees

Two people live in the ground-floor flat at Böszörményi út 16-16/a: a woman and a man with one shared family name and different
Hungarian given names (USER-008: model follows the name). The player switches between them (Tab, or click on either). Whoever is not
selected carries on by themselves (existing autonomy). They share the flat and one purse, but each has their own needs, traits,
action queue and contacts. **She heads the District XII Green Office; he runs the home, their community-garden parcel and the
contact with the neighbours** (O1 = A).

## 2. Her day: the Green Office partner

- **Office block:** on spring and autumn days she is at the Green Office from 09:00 to 13:00 (game convention). During the block
  she is not on the street; the panel shows "A Zöld Irodában" and the clock runs. The afternoon is hers.
- **Only she can:** open the fence-grant call (EDU-3 §3, FAUNA-004); invite a neighbour to a scheme (EDU-2 §2); attend the council
  session on the spring day (GO rules: real politicians appear only as verbatim quotes, GO-2; adopted substantive commitments
  schedule changes, GO-3; delivery is drawn by GO-4); later, propose a street tree or a tree-pit enlarging (TREE-1/2, next request).
- **Her budget is not the household's:** Green Office actions spend from the yearly Green Office envelope (BUD-1, about 76 M Ft,
  labelled "részleges, nyilvános forrásokból"), never from the household purse. The envelope is shown only in her panel.

## 3. His day: home, garden, neighbours

- **Work from home:** "Otthonról dolgozom" pays 6,000 Ft per 2-hour session (GAME_SPEC 5.5, GAME_SPINE §7a), indoors.
- **Street and garden:** all EDU-3 household actions (mowing on their parcel, barrel, unsealing the back yard, collecting fruit and
  green waste) and EDU-2 Ask / Help.
- She can do EDU-3 household actions and EDU-2 Ask / Help too, outside her office block; he cannot do the Green Office actions.

## 4. Things they share

- **One purse:** start 25,000 Ft (USER-002), 18,000 Ft household income at 18:00, proposed 12,000 Ft daily costs (GAME_SPINE §7a),
  never below 0. Both spend from it.
- **One home** (existing home and build mode) and **one relationship**: they start as partners (relationship 80, Close friend).
- **Evening talk:** a new couple social "Megbeszéljük a napot" (talk over the day), from 19:00 when both are home, 0.5 h. Each says
  one line about one thing they saw that day, picked from the day's events (a boar visit on the parcel, the storm's runoff
  readout, a delivered or missing council change, a neighbour's wish). Lines are observations with the event's card id on hover;
  no advice, no judgement (EDU-1 forbidden-word test). Moodlet "Megbeszéltük" +6 (4 h) for both.
- **Who the neighbours talk to:** neighbours remember which partner helped them (EDU-2 Remember stores the actor).

## 5. Across episodes (switches)

- **O2:** the days played per episode come from `episodes.json` (A = one-day present prologue; B = three days in every episode).
- **O3:** A = no objectives list (wishes only in the journal); B = an objectives list with done marks.
- **C1, does the couple age? DECIDED: A** (decided by team under owner rule 2026-12-10, basis: suggested answer): A = the couple does not age; the street and the neighbours
  do (+20 years per episode); B = they age with the street (aged about 35 in 2026, 89 in 2080), and she hands over the Green Office
  in 2060, after which both play as residents. **Default for the build: A** (simplest, keeps both roles in every episode).

## 6. Data format: `team/mechanics-couple/couple.json`

`partners[]`: `role` (green_office | home), `gender`, `givenNamePool` (from the residents data, gender by USER-008),
`traitsFixed[]`, `ageStart`; `familyNameShared: true`; `officeBlock {days: [spring, autumn], from: 9, to: 13, label_hu}`;
`roleActions {green_office: [...], home: [...], both: [...]}`; `startRelationship: 80`; `eveningTalk {fromHour: 19, hours: 0.5,
moodlet, value, durationH}`; `switches {O1: "A" (decided), O2, O3, C1}`; `balance {...}` with `"source": "game balance"`.

## 7. Implementation notes
- The household roster already has two directable residents; replace the random pair with the couple from `couple.json`.
  Keep neighbours as they are (not directable).
- Role gating reuses the action menu: an action with `requiresRole` is hidden for the other partner, not greyed out.
- The office block is a scheduled action that takes her off the map (to the town hall door) and back; the player can still
  select her and see "A Zöld Irodában".
- Missing or broken `couple.json`: one warning, fall back to today's household. No crash.
- Code reuse: ask the Code-reuse scout first; no library expected.

## 8. Acceptance tests (the Test Designer's 6 + 3 existing tests stay; these add the spine's rules)

EditMode:
1. **Roles:** with `couple.json`, exactly one partner has role green_office and is the woman; the other is the man with role home.
2. **Gating:** `open_fence_call` and Invite are offered only to the green_office partner; household actions to both.
3. **Office block:** on a spring day at 10:00 the green_office partner cannot start a street action; at 13:00 she can.
4. **Purses:** a Green Office action does not change household money; a barrel purchase reduces household money only; the BUD-1
   envelope never shows in his panel.
5. **Evening talk:** offered only from 19:00 with both at home; each line has an event with a card id or no line is shown; forbidden-
   word test passes.
6. **Remember actor:** after he helps a neighbour, that neighbour's memory stores him as the actor.
7. **Switch C1:** A keeps both partners' ages; B adds 20 years per episode and removes Green Office actions from 2060.

PlayMode:
8. New game: the couple appears at the home door; Tab switches between them; the unselected partner acts autonomously.
9. Spring day: she leaves for the office at 09:00 and returns at 13:00; he can work from home and earns 6,000 Ft.
10. Screenshots of both partners, her panel with the envelope, and the evening talk into `docs/edu/visual/round-<n>/`.

## 9. Logic review
See §9 of EDU-3 for the pass that covers EDU-4 (2026-12-10).
