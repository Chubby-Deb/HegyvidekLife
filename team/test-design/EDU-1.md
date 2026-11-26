# Test design: EDU-1 gaps (species hover)

Request: docs/edu/requests/EDU-1-species-hover.md. Existing: SpeciesEdu1Tests T01–T06 (EditMode) and SpeciesHoverTests T06b–T11 (PlayMode). I did not touch those or any EDU-1 code. Only gaps are added.

## What the 11 existing tests already prove (not repeated)
Data load/match (94 trees), no species on `unknown` rows, ≤ 60 words and card ids, forbidden words, linked ids, journal once per species and 1 s, the pointer cards for tree 40/45/42/No. 28/yard tree, save-quit-load, screenshots.

## Gap tests (all from rules in the request text)
EditMode `Requests/EDU-1/SpeciesHoverGapTests.cs` (21 tests):
| Rule (section) | Test |
|---|---|
| §3.2 an assignment stores source_url, source_date, spot/verified | SP2_EveryAssignedTreeNamesItsSource |
| §3.2 / input rule: `low` never places a species | SP2_NoLowConfidenceRowPlacesASpecies |
| §3.2 photos before May 2022 never place a species | SP2_NoSourceOlderThanMay2022PlacesASpecies |
| §4.2 id = scientific name, lower case, `_` | SP2_EverySpeciesId…, Id_EveryEntryId… |
| §3.2 stand-in caveat stays in the data | SP2_TheModelTreesAreMarkedAsStandIns… |
| §4.2 "a card must not name a species the source did not name": genus = one word, species = two, cultivar ≥ 3 | Rank_GenusEntries… |
| §4.2 unique ids, Hungarian name present | Id_NoTwoEntriesShareAnId… |
| §6 id without entry → not-recorded card; today only genus ids (tilia) | Id_EveryAssignedTreeSpecies… |
| §3.3 not-recorded card: sources present, no counts, planting only "tervezték/jelentették be" | NotRecorded_* (2) |
| §1 no colour that means good/bad, no ✓ ✗ ⚠ ★ ! | Card_UsesOnlyAGreyForTheSourceLine… |
| §1 source line lists card ids, absent when none; no empty picture frame | Card_SourceLine…, Card_WithoutAnImage… |
| §6 unknown id → no card, no exception; missing files / no catalogue → no crash | Card_UnknownIds…, MissingDataFiles…, ServiceWithoutACatalogue… |
| §5 journal order and first-seen address; round-trip; damaged save; not-recorded never enters; no count/total/score field in the saved shapes | Journal_* (4) |

PlayMode `Requests/EDU-1/SpeciesHoverCoverageTests.cs` (3 tests, category Species):
| §2 table over all 2,635 world trees: only the street trees get a card, never a backdrop tree; species cards = assigned trees with an entry, all others the not-recorded card | Table_OnlyTheStreetTrees… |
| §1 pointer off the crown clears the card at once; the same tree gives the same card object | Pointer_OffTheCrown… |
| §5 a new game starts with an empty journal | NewGame_StartsWithAnEmptyJournal |

## Not tested (and why)
- "No extra raycasts" (§6): needs a profiler, not a test.
- Card look, picture, journal layout: Art QA (CHARTER visual check; T11 screenshots exist).
- Whether the Hungarian wording is right: Reality & species.
- Likely to fail today: `SP2_*` only if the data are wrong. `Id_EveryAssignedTreeSpecies…` documents that `tilia` has no entry (allowed, genus id).

## Run
`-testFilter HL.Tests.EditMode.Requests.Edu1` and `-testPlatform PlayMode -testCategory Species` (this also reruns T07–T11).

## Results (Build fills in)
| Test | Result |
|---|---|
| Card_SourceLineListsTheCardIds_AndIsAbsentWithoutAnyCard | PASS |
| Card_UnknownIdsGiveNoCard_NotAnExceptionAndNotAGuess | PASS |
| Card_UsesOnlyAGreyForTheSourceLine_NoGoodOrBadColours | PASS |
| Card_WithoutAnImageHasNoPictureAndNoEmptyFrame | PASS |
| Id_EveryAssignedTreeSpeciesEitherHasAnEntryOrIsReportedAsMissing | PASS |
| Id_EveryEntryIdIsTheScientificNameInTheHouseFormat | PASS |
| Id_NoTwoEntriesShareAnId_AndEveryEntryHasAHungarianName | PASS |
| Journal_ContractsCarryNoCountTotalOrScore | PASS |
| Journal_KeepsTheOrderFound_AndTheFirstSeenAddress | PASS |
| Journal_NotRecordedCardNeverEntersTheJournal | PASS |
| Journal_SaveAndRestoreRoundTripKeepsOrderAndAddress_AndDropsDuplicatesAndBlanks | PASS |
| MissingDataFiles_ReturnNullInsteadOfThrowing | PASS |
| NotRecorded_EverySentenceHasASourceAndNoTreeCountsAreGiven | PASS |
| NotRecorded_PlantingsAreWordedAsPlannedOrAnnouncedNeverAsDone | PASS |
| Rank_GenusEntriesNameOnlyAGenusAndSpeciesEntriesNameASpecies | PASS |
| ServiceWithoutACatalogueGivesNoCardAndKeepsTheHoverOff | PASS |
| SP2_EveryAssignedTreeNamesItsSource | PASS |
| SP2_EverySpeciesIdOfTheTreesIsTheScientificNameInTheHouseFormat | PASS |
| SP2_NoLowConfidenceRowPlacesASpecies | PASS |
| SP2_NoSourceOlderThanMay2022PlacesASpecies | PASS |
| SP2_TheModelTreesAreMarkedAsStandInsInTheData | PASS |
| NewGame_StartsWithAnEmptyJournal | PASS |
| Pointer_OffTheCrownClearsTheHover_AndCardsAreStableObjects | PASS |
| Table_OnlyTheStreetTreesGetACard_AndEveryUnassignedOneGetsTheNotRecordedCard | PASS |
| T06b_JournalUi_HasNoCountAndNoTotal | PASS |
| T07_VerifiedTree_ShowsSpeciesCardAndHidesWhenPointerLeaves | PASS |
| T08_StreetTreeNearNo28_ShowsNotRecordedCard | PASS |
| T09_YardTree_ShowsNoSpeciesCard | PASS |
| T10_SaveQuitLoad_KeepsJournal | PASS |
| T11_Screenshots_CardAndJournal | PASS |

_Run: 2026-11-26, hive Build (build-mwxhrczj), commit after 1fb37bf. EditMode gaps 21/21; PlayMode 9/9 (Requests.Edu1 3 + SpeciesHoverTests T06b–T11 6). Run by -testFilter (not -testCategory Species)._
