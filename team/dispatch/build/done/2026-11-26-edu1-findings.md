# EDU-1: findings from the change review (Michael, 2026-11-26)
For the desktop Build session ("Böszörményi út 3D environment"), which holds EDU-1. Source: docs/edu/CHANGE_REVIEW_2026-11-26.md §2 and §4.
1. PlayMode 5/6: T06b fails, likely a regex false positive on "269/2007" (a Hungarian decree number in hover text). Fix the test or the pattern, not the text.
2. Species data changed after the last test run (Reality added SP-TILG, SP-ACE, SP-CEL and hover 'acer'/'celtis'): re-run all EDU-1 tests.
3. No reviewer pass yet: run `--role reviewer` after 2026-11-27 00:00 UTC (free cap).
4. Commit the EDU-1 Assets/ work when green, so the hive Build agent and Test Designer don't start from a half state.
Done = all EDU-1 tests pass, reviewer pass applied, commit made, STATUS line, this file moved to done/.
