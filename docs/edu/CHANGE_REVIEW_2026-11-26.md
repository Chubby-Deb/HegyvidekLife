# Change review, 2026-11-26 (change manager, pass 1)

Owner request: USER_INSTRUCTIONS.md §A step 833 (change manager reviews whether changes were implemented correctly; critical
rounds with the PM; rerun after every 12 changes). This is **one** review pass by a Claude temp (worker-change-manager), not
the author of any change reviewed. Read-only: nothing outside this file was changed. Checked against files on disk in
`/Users/csabadebreceni/Unity Projects/HegyvidekLife` (working tree, including uncommitted files) at about 16:00 UTC, not
against reports.

Chain checked per change (CHARTER §2): **card → logic → rule → code → test → visual**. ✓ done and on disk · ◐ partly / pending
· ✗ missing · — not applicable to this change.

## 1. Summary

- 13 recent changes (2026-11-25 … 26). **No buzzword changes found**: a word scan of MECHANICS.md, EDU-1, hover texts, plans,
  spec and `Assets/Scripts/Game` found no sustainability buzzwords, and every rule and hover sentence cites a card id.
- **One evidence-first breach (P1):** the shipped Hungarian hover text cites card **MIN-014, which is `verified: false`**
  (`team/reality/species/hover_text_hu.json` lines 62 and 368; card in `research/cards/local_minerva.json`). SP-2 in
  MECHANICS.md cites it too. The card's own note says the Hungarian name and the per-street split were not checked.
- **EDU-1 code is not done:** PlayMode 5/6 (T06b fails), no rerun, no independent review of the code diff, all of it
  uncommitted, and the species data changed 3 hours after the last test run.
- **The change counter is not working:** `docs/edu/CHANGES.json` still shows 0 changes and an empty list. The "every 5
  additions → pictures" rule and the "every 12 changes → change manager" rule both depend on it, so neither can fire on its
  own.
- The owner asked for **6 critical rounds with the PM**; none has happened yet (this file is round 0 input).

## 2. Per-change verdicts

| # | Change (author, date) | Card | Logic | Rule | Code | Test | Visual | Verdict |
|---|---|---|---|---|---|---|---|---|
| 1 | A3 species cards v1, SPC-001…005 (Reality, 11-25) | ✓ | ✓ reviewer 20 OK / 2 FIX applied | — | — | — | — | **PASS** |
| 2 | A4 hover texts hu/en (Reality, 11-25) | ◐ 17 of 18 cited cards verified; **MIN-014 unverified** | ✓ reviewer 23 OK / 4 FIX | ✓ SP-1 | — | ✓ EditMode T03/T04 | ✓ `docs/edu/visual/edu1/` | **FIX** (P1, MIN-014) |
| 3 | Tree positions 3/94 (Reality, 11-26) | ✓ KartaView photos, medium | ◐ author self-check only (critic judged unreliable, rightly) | — | — | — | — | **PASS WITH GAP**: no independent check of the 3 IDs |
| 4 | street_trees.json from tree_positions (Mechanics, 11-26) | ✓ | ✓ genus stays genus (T42 `tilia`, T45 `fraxinus`) | ✓ SP-2 | — | ✓ EditMode T01/T02 (on the 12:51 data) | — | **PASS** |
| 5 | MECHANICS SP-1…3 (Mechanics, 11-25/26) | ◐ SP-2 cites unverified MIN-014 | ✓ reviewer PASS WITH FIXES | ✓ | — | — | — | **FIX** (same P1) |
| 6 | EDU-1 request (Mechanics, 11-25/26) | ✓ (line 12 discloses MIN-013/014 unverified) | ✓ | ✓ | — | 11 tests specified | — | **PASS** |
| 7 | EDU-1 code: Species service, catalogue, tooltip, journal, save (Build, 11-26, uncommitted) | ✓ | ✗ **no reviewer pass on the code diff** found (dispatch requires one) | ✓ | ✓ scoped to EDU-1 (15 files, +121/−12, plus `com.unity.localization` 1.5.14) | ◐ EditMode 131/131 (`Logs/editmode_edu1.xml`); **PlayMode 5/6**: T06b fails (`Logs/playmode_edu1.xml`, 11:55 UTC) | ◐ 3 screenshots, no critic verdict | **NOT DONE** |
| 8 | HL-TREES genus entries SP-TILG/ACE/CEL + SPC-006 (Reality, 11-26) | ✓ SPC-006 verified | ◐ **independent review PENDING** (HTTP 429 until 11-27 00:00 UTC); author self-check only | — | — | ✗ not in any test run (files changed 15:52 UTC, tests ran 11:54–11:55 UTC) | — | **PENDING**: do not ship before review + rerun |
| 9 | CLIM-1…5 climate path (Mechanics, 11-26, DRAFT) | ✓ SSP-001…007, 019…022, 026 all verified | ◐ review pending (429). My arithmetic check: annual 2040/2060/2080 = 10.30 + WCE median, all 9 cells match the cards | ◐ DRAFT, correctly marked "not for implementation" | — | — | — | **PASS for a draft**; owner decision CLIM-O1 needed (9 of 18 cells above the District XII range, disclosed) |
| 10 | NS-1…3 numbers vs states (Mechanics, 11-26, DRAFT) | ✓ HEAT-006/007, HOME-017, WATER-001/002/003/009/014, AGM5-014, INSECT-002/004, FAUNA-006/015 all verified; values match the cards | ◐ review pending (429) | ◐ DRAFT | — | — | — | **PASS for a draft**; NS-1 uses L4 Szeged while Q4 is unanswered (disclosed) |
| 11 | Roads round 3 world changes (Build, 11-25) | — (OSM tags + road spec, not ecology) | ✓ | ✓ road-spec | ✓ re-export, BuildAll | ✓ `Logs/roadshots_r3.xml` | ✓ `critique_round3.md` + human-eye check, pictures sent to owner | **PASS**; 2 items partly fixed, round 4 waits on PM |
| 12 | USER-001 camera home-only zoom (Build, 11-25) | — | ✓ | ✓ request file | ✓ GodCamera fix | ✓ built-player smoke 8/8 (`docs/state/playable.json`) | ✓ | **PASS**; Test Designer's new PlayMode file `Tests/PlayMode/Requests/USER-001/` has no run result yet |
| 13 | Code-reuse licence verdicts in SHELF.md (Code Reuse, 11-26) | — | ◐ Addressables/Behavior licence files not read | — | `Assets/AddressableAssetsData/` exists untracked in the tree | — | — | **PASS WITH GAP**: read the Addressables licence before it is committed |

## 3. Gaps, with evidence

1. **MIN-014 unverified but shipped (P1).** `hover_text_hu.json` sentence "2022 novemberében ezüsthársak ültetését jelentették
   be a Böszörményi útra." cites only MIN-014 (`verified: false`; note: "Hungarian name 'ezüsthárs' and Tilia tomentosa not
   checked against the Hungarian article"; split of 31/13 between two streets "not stated"). CHARTER §2: a mechanic or text
   with no verified card is not built. Verify the card (Hungarian article) or drop the sentence and the SP-2 mention.
2. **EDU-1 PlayMode T06b fails.** Failure text: "journal shows a count/total", on the robinia entry. The test's regex
   `\d+\s*/\s*\d+` matches the decree number **"269/2007"** in the card text, so this is very likely a false positive in the
   test, not a count in the UI. It still blocks "done": fix the regex (or show the decree differently), rerun.
3. **EDU-1 tested on old data.** `street_species_cards.json` and both hover files were rewritten at 15:52 UTC (HL-TREES);
   the last EditMode/PlayMode run was 11:54–11:55 UTC. T42 now resolves to the new `tilia` genus entry, which no test has
   seen.
4. **No independent code review of EDU-1.** The dispatch (`team/dispatch/build/2026-11-26-edu1-species-hover.md` line 13)
   requires a `call_model.py --role reviewer` pass on the diff; none is on disk. The dispatch is still open (not in `done/`).
5. **Reviews blocked by the free cap.** HL-TREES, CLIM and NS all wait for the OpenRouter reset at 2026-11-27 00:00 UTC.
   They are correctly marked PENDING/DRAFT; nothing reached code.
6. **Counter not maintained.** `CHANGES.json` = 0 / []. At least 8 significant additions above (2, 4, 5, 7, 8, 9, 10, 11)
   were never logged, so the 5-addition picture rule and the 12-change review rule cannot trigger.
7. **Minor (P3):** the robinia hover card includes a national fact ("2014-ben Magyarország erdőterületének 24,2%-át
   borította", FLORA card) that is true and sourced but says nothing about the street; keep only if the PM sees it serving
   learning goal 2 (native vs invasive).

## 4. Recommended next actions (max 5)

1. **Reality:** verify MIN-014 against the Hungarian Hegyvidék article (name, species, 31 vs 13 per street) or remove the
   MIN-014 sentence from `hover_text_hu/en.json` and SP-2. Blocks EDU-1 sign-off.
2. **Build + Test Designer:** fix T06b (the "269/2007" false positive), rerun EditMode + PlayMode EDU-1 on the current
   HL-TREES data (incl. T42 `tilia`), run the free reviewer on the code diff, then commit and move the dispatch to `done/`.
3. **After 2026-11-27 00:00 UTC, one batch:** run the pending free reviews in order HL-TREES → CLIM → NS; nothing from them
   goes to Build before PASS.
4. **PM (god):** make `CHANGES.json` the single counter: one entry per change with chain fields (card ids, review file,
   test log, screenshot) and backfill the 13 above. Trigger the next change review at 12 new entries.
5. **PM with the owner:** decide CLIM-O1 (keep WCE value marked "above District XII range", cap, or use the local range),
   and hold the owner's 6 critical PM rounds on this file (gaps 1–4 first).

## 5. Method and limits

- Card ids were resolved from `research/cards/*.json` (draft/work files excluded) and `street_species_cards.json`: 335 ids;
  every id cited in MECHANICS.md and the hover texts exists; only MIN-014 is unverified.
- Test results were read from the JUnit XML in `Logs/`; I did not run Unity (not allowed for temps).
- I did not judge the screenshots in `docs/edu/visual/edu1/` visually; the visual verdict belongs to Art QA.
- Not reviewed: the uncommitted prefab/scene/material changes (`WorldRoot.prefab`, `Main.unity`, `HL_HeatOverlay.mat`),
  which belong to Build's working tree.
