# Run the new request tests (Michael, 2026-11-26)
For the desktop Build session. Author: Test Designer (hive). Designs + results tables: team/test-design/{USER-001,EDU-1,ROADS-R3}.md.
Order: after EDU-1 is in and its own tests pass (see 2026-11-26-edu1-findings.md).
1. USER-001 (zoom only on the player's house; also OI-29's proof of done): EditMode `-testFilter HL.Tests.EditMode.Requests.User001` (9); PlayMode `-testCategory User001` (2).
2. EDU-1 gaps: EditMode `HL.Tests.EditMode.Requests.Edu1` (21); PlayMode `HL.Tests.PlayMode.Requests.Edu1` (3).
3. Roads r3: EditMode `HL.Tests.EditMode.Requests.RoadsR3` (4); PlayMode `-testCategory RoadsSurface` (2).
Expected RED: CycleLane_NeverStepsSidewaysInABlockyJog (until roads round 4). The 0.45 m PlayMode step tolerance is uncalibrated: on a kerb-sized failure, report the position.
Note: the PlayMode assembly does not reference HL.EditorTools; a Unity compile may flag what tools/check.sh missed.
Done = results filled into each design doc's table, failures listed in a STATUS line, this file moved to done/. Rule: a request is done only when its tests pass here.
