# EDU-4: the playable couple (USER-009 spine rules) — test design

Spec: `docs/edu/requests/EDU-4-playable-couple.md` (§8: 7 EditMode + 3 PlayMode). Data: `team/mechanics-couple/couple.json`. Existing tests stay: `Requests/USER-009` (6 EditMode + 3 PlayMode: two playable residents, woman/man by name and model, shared family name, shared purse). Rule from god: balance numbers (office hours, evening talk value) are not asserted by value; only what the request or GAME_SPEC states.

## Part A: written now (13 EditMode, `Requests/EDU-4/CoupleDataTests.cs`, category `Edu4`)
| Check | Asserts |
|---|---|
| partners | exactly 2; the woman has role green_office, the man home; shared family name; adults of similar age (tolerance) |
| switches | O1 = A and equal in the NPC and street data; O3 equal in both; O2 equals episodes.json; C1, O2, O3 are A or B |
| role actions | three disjoint lists; green_office = open_fence_call, invite_scheme, council_session; home = work_from_home; he has no Green Office action |
| existing things | every listed EDU-3 action id exists in street_interactions.json; all 10 household actions plus ask and help are open to both; schemes and the council event exist |
| office block | hers; spring and autumn only; from < to; before the evening talk; label "A Zöld Irodában"; has a source note (PROV-1) |
| work from home | his; 6,000 Ft per 2 h (GAME_SPEC 5.5, GAME_SPINE 7a); label "Otthonról dolgozom" |
| evening talk | label "Megbeszéljük a napot", moodlet "Megbeszéltük", positive value and duration, from 17-23 h, source note |
| start | relationship 60-100 (partners); budget rule names BUD-1 and "never the household purse"; the envelope exists in episodes.json |
| words | every label and moodlet passes the forbidden-word test |

## Part B: needs Build's code (written once Build names the API; the 7 + 3 of EDU-4 §8)
EditMode:
1. **Roles**: with couple.json, exactly one partner is green_office and a woman; the other home and a man.
2. **Gating**: `open_fence_call` and Invite offered only to the green_office partner; household actions to both; a gated action is hidden, not greyed out.
3. **Office block**: spring day 10:00: she cannot start a street action; 13:00: she can; summer day: no block; his actions never blocked.
4. **Purses**: a Green Office action leaves household money unchanged; a barrel purchase reduces household money only; the BUD-1 envelope is never in his panel; household money never below 0.
5. **Evening talk**: offered only from 19:00 with both at home, 0.5 h; each line has an event with a card id or no line shown; forbidden words pass; both get the moodlet.
6. **Remember actor**: after he helps a neighbour, the neighbour's memory stores him as actor (EDU-2 Remember).
7. **Switch C1**: A keeps ages and both roles in every episode; B adds 20 years per episode and removes Green Office actions from 2060.
8. Missing or broken couple.json: one warning, today's household, no crash.
PlayMode: 8 new game: couple at the home door, Tab switches, the unselected one acts autonomously. 9 spring day: she leaves 09:00, returns 13:00; he works from home and earns 6,000 Ft. 10 screenshots (Art QA).
Note: the EDU-2 `HelpPlan`/Invite gate currently use "first household resident = Green Office" (NeighbourService.AddOptions); EDU-4 must replace that with the role from couple.json, and my EDU-2 tests that rely on O1 = A will then need the role API.
