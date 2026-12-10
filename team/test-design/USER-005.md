# USER-005: trams to travel around (REFINEMENT_LOOP, after 002-004)

Owner: "trams to travel around (Böszörményi út tram line; stops as travel points)". No spec, request file or code yet (checked 2026-12-10: only the `TramStop` POI kind, the `tramStops` and `shelters` in `Assets/World/world.json`). So only data and contract tests now; no number (fare, ride time, frequency) is asserted because no card gives one (OI-06, EV-2).

## Part A: data (written, 5 EditMode tests, category `User005`, `Requests/USER-005/TramStopDataTests.cs`)
| Test | Fact |
|---|---|
| ThereAreTramStops... | at least 2 stops, each inside [0, street length], side east or west (world.json has 6) |
| StopsOnTheSameSide_AreApart | two stops on one side are 50 m or more apart (tolerance, not a game fact) |
| EveryStop_HasAnOppositeStop | a stop on the other side within 100 m, so a ride can go back (tolerance) |
| EveryStop_HasAShelter | stops = shelters (6 = 6) |
| Shelters_Face... | unit tangent, perpendicular side normal |

## Update 2026-12-10: Mechanics' spec EDU-5 is in (494ab45)
Spec `docs/edu/requests/EDU-5-trams.md` §6 (10 EditMode + 2 PlayMode), data `team/mechanics-trams/trams.json`, rules TRAM-1..4. Part A grew by `Requests/USER-005/TramsDataTests.cs` (8 EditMode, category `User005`): switches T1/T2 (T1 = A: no line name, no stop names); the pairs cover exactly the 6 stops of world.json as 3 ordered pairs, one stop each side; fare 0, wait 5 and 2 min per pair as the request states, provenance note present; the commute is the green_office partner's, through the middle pair, leaves before and matches the couple.json office block; the 4 trips with their exact cards, 3 h, János-hegy as the range 3-5; all cards exist (also WATER-007 and the hover cards HOME-016/005); the WATER-007 pairing; no route claim, no digit in stop labels, forbidden words.
The old Part B below is replaced by §6 as follows (code-bound, wait for Build's tram API):
| EDU-5 §6 | Test |
|---|---|
| 1 ends on a stop | ride from each stop to each other pair: arrives at a stop of the destination pair, on a walkable sidewalk point, outdoors |
| 2 only stops | the API refuses a ride from or to a non-stop position |
| 3 clock | clock advance = waitMin + minPerPairPassed x pairs passed, read from trams.json (not hard-coded); needs decay as when standing |
| 4 no fare | household money equal before and after a ride and a trip |
| 5 no numbers | T1 = A (lineName null): no digit beside "villamos", no hh:mm timetable on stop hover or menu; forbidden words pass |
| 6 neighbours | no ride or trip option for a neighbour |
| 7 trip journal | the place is in "Látott helyek" with every card id of trams.json; no street value differs from a run without the trip (same seed); WATER-007 beside WATER-001 |
| 8 commute | spring day: at the middle stop by 09:00, off the map 09:00-13:00, back on the sidewalk there at 13:00; summer day: no commute |
| 9 save/load | mid-ride and mid-trip: rider state and remaining time restored, same seed same result |
| 10 T2 = B | no trip offered; rides and commute still work |
| 11, 12 PlayMode | ride to the far pair and off on the sidewalk; a trip takes 3 h and returns the partner (screenshots: Art QA) |
Extra from the spec: missing or broken trams.json gives the fallbacks (wait 5, 2 per pair, fare 0, trips off) and one warning; the pair label is not a doubled "Villamosmegálló" (reviewer P3).

## Part B (first draft, 2026-12-10 morning; superseded by the table above)
1. A ride goes from one stop to another on the same line in either direction; the rider ends at the destination stop, outdoors on the sidewalk, never inside a building or off the walkable points.
2. Only stops are travel points: no ride starts or ends elsewhere.
3. Time passes by the game clock during a ride (no free teleport); the household member's needs keep running; neighbours keep their schedule.
4. No fare, ride time or timetable number is hard-coded unless a card gives it; Mechanics' rule decides (default none).
5. Save and load in mid-ride restores the rider; the ride is reproducible from the seed.
6. The household can ride; neighbours are not directable (HL rule), so no command to ride is offered for them.
7. Hover and menu text for a stop: Hungarian, no unrecorded claims; nothing is called a route number or schedule that the data does not hold.
8. No money below zero if a fare exists (same floor as `Economy.TrySpend`).

Open: spec from Mechanics (what a ride is for: objectives, USER-006). Not testable until then.

## T1 flip (god, 2026-12-10 21:54)
Reality carded the line (research/cards/local_trams.json, BKK-001..003). `TramsDataTests` now has both branches: T1 = A as before; T1 = B: pair labels contain Kiss János altábornagy utca, Királyhágó tér, Kék Golyó utca in that order (BKK-001), lineName contains 59 (BKK-002), the data cites both card ids and both exist. The stop-label no-digit check applies to T1 = A only. EDU-5 §6 test 5 (no digit beside "villamos", no hh:mm timetable) also applies to T1 = A only; with T1 = B a timetable still needs a card (BKK-003 gives departures per hour; if Mechanics uses it, the code-bound test checks the shown number equals the card's). Waiting for Mechanics' commit to confirm the real field names.
