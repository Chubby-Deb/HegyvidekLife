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

## Part B: contract for Build's code (written once a spec and API exist)
1. A ride goes from one stop to another on the same line in either direction; the rider ends at the destination stop, outdoors on the sidewalk, never inside a building or off the walkable points.
2. Only stops are travel points: no ride starts or ends elsewhere.
3. Time passes by the game clock during a ride (no free teleport); the household member's needs keep running; neighbours keep their schedule.
4. No fare, ride time or timetable number is hard-coded unless a card gives it; Mechanics' rule decides (default none).
5. Save and load in mid-ride restores the rider; the ride is reproducible from the seed.
6. The household can ride; neighbours are not directable (HL rule), so no command to ride is offered for them.
7. Hover and menu text for a stop: Hungarian, no unrecorded claims; nothing is called a route number or schedule that the data does not hold.
8. No money below zero if a fare exists (same floor as `Economy.TrySpend`).

Open: spec from Mechanics (what a ride is for: objectives, USER-006). Not testable until then.
