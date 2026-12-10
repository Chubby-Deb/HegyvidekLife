# EDU-5 (trams): request to the build session

**Update 2026-12-10:** T1 = B. Real stop names and lines from BKK-001…003 (`research/cards/local_trams.json`); waits now follow
BKK-003 (see `trams.json` `ride.waitMinByHour`). Where this file says "5 game minutes" or "no line number", `trams.json` and
TRAM-1/2 now win. Test 5 becomes: line and stop names shown match BKK-001/002 exactly.

**State:** READY FOR TEST DESIGN AND BUILD (2026-12-10), with switches T1 (real stop and line names, waits for a Reality card)
and T2 (field trips on or off). Neither blocks the build.
**Owner request:** USER-005 ("trams to travel around (Böszörményi út tram line; stops as travel points)").
**Implementation owner:** HL · Build. Only the build session touches `Assets/`.
**Rules:** `docs/edu/MECHANICS.md` TRAM-1…4. **Data:** `team/mechanics-trams/trams.json` (owned by HL · Mechanics).
**Existing tests:** `team/test-design/USER-005.md` (Test Designer: 5 data tests on the 6 stops, Part B contract). §6 below turns
Part B into concrete tests.
Written by HL · Mechanics, 2026-12-10.

## 1. What is real and what is not (PROV-1)

- **In the data:** `Assets/World/world.json` `street.tramStops` holds 6 stops in 3 opposite pairs along the 961 m street
  (s ≈ 190 W / 219 E, 559 E / 631 W, 874 W / 909 E), each with a shelter. The home (No. 16, s ≈ 571) is next to the middle pair.
- **Not carded:** the line numbers, the stop names, the timetable, ride times and fares. A Wikimedia photo title in
  `team/reality/species/street_inventory.json` names "Straßenbahn 59" and a "Kiss János altábornagy utca–Városháza" stop, but
  a photo title is not an evidence card. So the game shows **no line number, stop name, timetable or fare** until Reality cards
  them (switch T1). Until then a stop is labelled "Villamosmegálló" and pairs are labelled by the nearest house numbers.
- **Carded and used:** HOME-016 (L2, BKV 2024: about 148 g CO2 less per passenger-km than by car), HOME-005 (L2, Budapest 2024:
  32 % of trip length by public transport), and the field-trip places in §3 (WATER-001, WATER-003, FLORA-018, INSECT-001,
  AGM6-001).

## 2. Rides along the street

- Either partner can walk to any stop and choose "Villamosra szállok" (board the tram), then pick one of the other two pairs.
- Wait: 5 game minutes at the stop (the clock runs; the rider stands in the shelter). Ride: 2 game minutes per stop pair passed.
  The rider gets off at the stop on the same side of the street as the direction of travel and stands on the sidewalk (nearest
  `sidewalkPoints` entry). Both values are game conventions (TRAM-2).
- No fare. Money never changes because of a ride.
- During wait and ride the rider is selectable, shows "Villamoson" and their needs keep running. Neighbours keep their schedule.
  Neighbours are not directable, so no ride command is offered for them; neighbours may still spawn at and leave from stops
  (existing GAME_SPEC behaviour).
- Hover on a stop shows HOME-016 and HOME-005 as two observation lines with the card id, nothing else (no "better choice" words).

## 3. What travel unlocks

**3.1 Her commute (always on).** The green_office partner's office block (EDU-4 §2, 09:00–13:00 on spring and autumn days) now
starts and ends at the middle stop: she walks to it at 08:50, boards, leaves the map, and comes back off the tram at 13:00.
The council session (GO-3) is reached the same way. No new rule; this only gives EDU-4 §7's "off the map" a visible path.

**3.2 Field trips (switch T2, default on).** From any stop, either partner can take a trip to one of four real District XII
places. The trip takes them off the map for 3 game hours (45 min there, 1 h 30 min at the place, 45 min back; game convention,
TRAM-3). There is no fare and no money cost. On return the place enters the journal ("Látott helyek") with the observation
lines below, each with its card id on hover. Nothing else changes: a trip unlocks no action and changes no street value.

| Place (label) | Observation lines (from the card, Hungarian in the build) | Card |
|---|---|---|
| Pagony utcai kutyafuttató, esőkert | The rain garden and swale take about 65 m³ of rainwater from the road and slope; about 4,000 new plants. | WATER-001 |
| Diana utca – Gyöngyvirág út, ciszterna | An underground cistern of 30 m³ (and 20 m³ of storage in Öröm utca) for watering street plants. | WATER-003 |
| Istenhegyi úti rézsű, kísérleti városi rét | An urban meadow since 2018, hand-mown twice a year at about 10 cm; District XII sowed 800 m² of bee pasture in 2020. In 2025 researchers counted 101 bee, 14 hoverfly and 18 butterfly species on the district's bee pastures. | FLORA-018, INSECT-001 |
| János-hegy | HungaroMet stations show János-hegy 3–5 °C cooler than Széna tér, even in heatwaves. Shown as the range, never as a single number. | AGM6-001 |

- The trip text never says how the place is reached (no line or route claim); it says only "Kirándulás: <place>".
- In future episodes the same lines show with the card's year in brackets ("2025-ös adat"); no future state of the place is
  invented.
- WATER-001 shows rain soaking into the ground; WATER-007 says infiltration is banned in general in District XII. The journal
  shows both lines side by side when both are known, with no comment (the student draws the conclusion).

## 4. Episodes and switches

- The stops and rides exist in every episode (game convention: no card on the future network; the street's tram tracks stay).
- **T1 (stop and line names):** A = generic labels (default, now); B = real names once Reality cards the BKK stop list for
  Böszörményi út. Build reads `trams.json` `labels`; switching to B is a data change only.
- **T2 (field trips):** A = on (default); B = off (only street rides and her commute).

## 5. Data format: `team/mechanics-trams/trams.json`

`switches {T1, T2}`; `ride {waitMin: 5, minPerPairPassed: 2, fareFt: 0, provenance}`; `labels {stopPairs: [{s: [..], label_hu}],
lineName: null}`; `commute {stopPair: "middle", leaveAt: "08:50", returnAt: "13:00"}`; `trips [{id, label_hu, cards: [..],
lines_hu: [..], offMapHours: 3, provenance}]`; `hover {stopCards: ["HOME-016", "HOME-005"]}`. Missing or broken file: one
warning, rides fall back to the values above, trips are off. No crash.

## 6. Acceptance tests (adds to the Test Designer's 5 data tests and makes Part B concrete)

EditMode:
1. **Ends on a stop:** a ride from any stop to each of the other two pairs ends at a stop of the destination pair, on a
   walkable sidewalk point, outdoors.
2. **Only stops:** no ride can start or end at a position that is not a stop (API refuses).
3. **Clock:** a ride from the south pair to the north pair advances the game clock by wait + 2 × pairs passed minutes from
   `trams.json`; needs decay during the ride as they would standing.
4. **No fare:** household money before and after a ride and a trip is equal.
5. **No numbers without data:** with `labels.lineName` null, no stop hover or menu text contains a digit next to "villamos" or a
   time like "hh:mm" as a timetable; the forbidden-word test (EDU-1) passes on all tram and trip text.
6. **Neighbours:** no ride or trip command is offered for a neighbour.
7. **Trip journal:** after a trip, the journal holds that place with every card id listed in `trams.json`; no street value
   (runoff, visitors, temperature, money) differs from a run without the trip, same seed.
8. **Commute:** on a spring day the green_office partner is at the middle stop by 09:00, off the map 09:00–13:00, back on the
   sidewalk at the middle stop at 13:00.
9. **Save/load:** saving mid-ride and mid-trip and loading restores the rider's state and remaining time; same seed, same result.
10. **Switch T2 = B:** no trip is offered; rides and commute still work.

PlayMode:
11. A partner walks to the nearest stop, rides to the far pair and gets off on the sidewalk; screenshot into
    `docs/edu/visual/round-<n>/`.
12. A field trip: the partner leaves, the clock runs 3 h, the partner returns; journal screenshot with the place and card ids.

## 7. Implementation notes
- Reuse the existing `TramStop` POI kind and shelters; a ride can be a scheduled action that hides the rider (as the office block
  does) and places them at the destination stop when it ends. No tram vehicle is required for the first version.
- Code reuse: check `team/code-reuse/SHELF.md` first; no library expected.

## 8. Logic review
Nemotron free reviewer, 2026-12-10: PASS. P3: avoid a doubled "Villamosmegálló" label when the pair label is built; the fallback
values for a missing `trams.json` are the ones in §2 and §3 (wait 5, 2 per pair, fare 0, trips off).

## 9. Open (not blocking)
- T1: Reality card for line numbers and stop names along Böszörményi út (BKK). Asked via god.
- Where the Green Office is (no card gives its address); only matters if the commute should show a destination name.
- A green-roofed shelter exists in District XII (WATER-002: a bus shelter); a "green roof on the tram shelter" Green Office
  measure could follow in a later request.
