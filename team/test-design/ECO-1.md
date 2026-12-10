# ECO-1: ecology layer v1 (REFINEMENT_LOOP, Build item 2)

Owner: "ecological details are not added yet." Source of truth: `team/reality/ecology_pack_v1.json` (Reality, commit f9b8ec7).
Rules: MECHANICS NS-1..NS-3, EV-1..EV-3. Tests: `Assets/Scripts/Tests/EditMode/Requests/ECO-1/EcologyPackTests.cs`, category `Eco1`.

## Part A: the data (written now, 11 EditMode tests, runnable without Build's layer)
| Test | Fact asserted |
|---|---|
| Pack_Loads... | version `ecology_pack_v1`, 10 species, unique ids |
| EverySpeciesId_HasAHoverCard... | each id is in hover_text_hu and hover_text_en. **Expected RED for `rosa`**: no hover entry exists. Reality adds one or drops rosa from the pack. |
| EveryCardIdInThePack_Exists... | every SPC/HEAT/FAUNA/INSECT... id resolves in research/cards or street_species_cards new_cards |
| OnlyTwoFieldsAreNumbers | the only `*_value` keys are `transmissivity_value` (exactly HEAT-006, L4, range 0.04-0.21) and `pet_reduction_value` (exactly HEAT-007, -9.3). NS-3. |
| ShadeValues_AreExactlyTheRecordedOnes | tilia 0.08, japánakác 0.13, vadgesztenye 0.21, celtis 0.04; no other species has a shade number |
| Pollinator_IsAStateWord | none/few/some/many, never a number; a state has cards, groups and a "game convention"/SPC basis; null has a "not recorded" note |
| MissingFloweringMonths... / FloweringMonths_AreExactly... | only robinia (5,6), tilia (6,7), japánakác (7,8), fraxinus (4), aesculus (4,5), acer (4,5), tilia_tomentosa (6,7) and celtis (4,5) have months (SPC-018/019, 35ab153) (Reality 68f7d6a, SPC-016/017; was robinia and japánakác 7,8,9); null months carry "not recorded" |
| Birds_AreNotRecordedAnywhere | no bird state anywhere until Reality adds cards (then this test and the layer test change together) |
| Boar_HasADefaultState... | state in the 4 words, cards FAUNA-014/001, attractants listed, rule "one step" |

The "exactly the recorded ones" tests are deliberate tripwires: a new number or month must be a conscious edit with its card.

## Part B: the layer (Build's code; tests written once Build names the API)
Build has no ecology type yet, so a test cannot compile against it. I write these once the API name is known. The contract they will assert:
1. **Data-driven**: the layer reads the pack (or Build's import of it); changing a state in the data changes what is shown, with no code change. Test: load a modified copy, expect the changed text.
2. **Nulls stay hidden**: for a species with null flowering months / null pollinators / null shade / null birds the hover card has NO line for it (no "unknown", no number, no 0). Checked for every null in the pack.
3. **Season-aware**: flowering shown only in its months (robinia May-June, tilia Jun-Jul, japánakác Jul-Aug, fraxinus Apr, aesculus, acer and celtis Apr-May, silver lime Jun-Jul); pollinator state shown only while flowering, `some` for every species with pollinator cards incl. fehér akác (EDU-3 decision 2026-11-26; the pack still says many); outside the months the line is absent. Boundary months (3/4, 4/5, 5/6, 6/7, 7/8, 8/9) tested on the game clock.
4. **Shade numbers**: shown only for the four species with HEAT-006 values, with card id and level; felt heat (-9.3) only for japánakác with HEAT-007. No other number appears on any ecology card.
5. **Boar**: default state `some`; one player action changes it at most one step; never a number.
6. **Hover card**: pointer on a street tree of a species shows the ecology lines under the species text; pointer off clears it (same service pattern as EDU-1 `SetHoveredCrown`).
7. **No unrecorded claims in play**: across all street trees, every card line traces to a pack field.

## For Build and Reality
- `rosa` hover entry: added by Reality in fa62ceb (resolved); its empty-cards-plus-sources pattern is accepted by SpeciesEdu1Tests T03 since 2026-12-08.
- Tolerances: none; all values are exact from the cards.
- The pack's review is still pending (free reviewer after 2026-11-27 00:00 UTC); if values change, the tripwire tests change with them.
