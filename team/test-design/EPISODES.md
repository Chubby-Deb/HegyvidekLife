# EPISODES: episodes.json and BUD-1 (god request 2026-12-10)

Source: `team/mechanics-episodes/episodes.json` (Mechanics; GAME_SPINE 2, CLIM-1..5, BUD-1 in `docs/edu/MECHANICS.md`).
Tests: `Assets/Scripts/Tests/EditMode/Requests/EPISODES/EpisodesDataTests.cs`, category `Episodes`.

## Part A: the data (written now, 18 EditMode tests, no Build code needed)
| Area | Fact asserted |
|---|---|
| Episodes | ids present, e2040, e2060, e2080; years 2026/2040/2060/2080; gap 20 years |
| Prologue (O2 = A) | one summer heatwave day, no events (no storm); variant B = spring, summer, autumn |
| Future episodes | 3 days each, spring, summer, autumn in order |
| Days | every month/day is a real date, month matches season, start hour 0-23 (all variants) |
| Events | only the 5 known names; storm_17h only summer; voucher_letter and delivery_check only autumn; council_session only spring; each future episode has exactly one storm, one voucher, one delivery |
| Heatwave curve (Q8 = A) | flag on every summer day and only there; curve 21 C at 5:00, 35 C at 15:00 |
| Switches | O2 and Q8 present, value A or B, help text for both |
| Q8 = B shifts | all 3 paths x 3 years present; non-decreasing with year and with path |
| Climate | every SSP card id exists; 6 indicators for 3 paths in each future episode; hot/tropical/heatwave/means rise with path, frost days fall |
| BUD-1 | label exactly `részleges, nyilvános forrásokból`; two lines FAUNA-004 45 M and GOV-004 31 M (L1), total 76 M = sum of lines; same every episode; figures, cards and label equal the BUD-1 paragraph; the 23+4+4+9+5 sub-lines sum to 45; no 300 M or 100 M line |

Tolerances: none. Climate numbers are only checked for ordering and card existence, not value (cards own the values).

## Part B: reader (Build's code; written once Build names the API)
1. Build reads the file at start; O2 = A gives day 1 = prologue summer, then spring/summer/autumn per episode (Build's current stub); O2 = B gives four 3-day episodes.
2. Day to season, date and events come from the data; storm at 17:00 only when the day lists `storm_17h`; voucher decided only on a `voucher_letter` day.
3. Q8 = A: every summer day uses the 21-35 C curve whatever the year; Q8 = B: curve shifted by `q8B_shiftC` for the episode's path. Path fixed within an episode, default SSP2-4.5.
4. Money carries over between episodes; the 20-year gap adds nothing.
5. Budget screen shows 76 M Ft with the label and its two lines (cards shown); no inflation in later episodes.
6. Missing or broken file: safe default (current stub), no crash.
Not testable until Build exposes: the reader type, the switch store, the budget view.
