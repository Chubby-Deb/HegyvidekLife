# EDU-3: street interactions (USER-004) — test design

Spec: `docs/edu/requests/EDU-3-street-interactions.md` §7. Data: `team/mechanics-street/street_interactions.json`.
Tests: `Assets/Scripts/Tests/EditMode/Requests/EDU-3/StreetInteractionsDataTests.cs`, category `Edu3` (shared reader `EduDataKit.cs`).
Rule from god: test the rules, not the numbers. Prices, storm size and boar chances are game balance: only relations are asserted. O1/O3 are data switches.

## Part A: written now (13 EditMode tests on the data)
| Spec test | Test | Asserts |
|---|---|---|
| 1 data check | Numbers_EachHas..., RunoffShares_..., EveryCardListed... | every number has an existing card, a level 1-5 and its value inside the card range; runoff 0.80-0.90 / 0.7 / 0.3 / 0.1 / 0.10-0.15; barrel 300 L (HOME-021) |
| 3 runoff | RunoffExamples_OfTheSpec | 50 m² asphalt = 425 L, grass-grid 50 L, 20 m² roof 200 L, 40 m² roof caps at 300 L with 100 L to drain (the spec's arithmetic on the data's numbers) |
| 2 mowing (data) | Mowing_HasThreeOrderedStates... | kevés < néhány < sok, targets mow_all/mosaic/none, one step per day, no autumn visitors |
| 4 boar (data) | BoarBalance_..., BoarPopulation_... | labelled game balance; base is a probability, each attractant raises, fence lowers (0<f<1); only 3 attractants; no population field, only FAUNA-010 on the trap sign |
| 5 recognition | Recognition_PaysOnly... | 25,000 for 2 and 50,000 for 3 criteria (FLORA-021), no 1/4 tier, no 100,000, plot ≥ 50 m² |
| 6 words | Labels_ContainNoInstruction... | `SpeciesImporter.ForbiddenIn` over every label_hu |
| 7 money (data) | PricesAndHours_AreNeverNegative | prices ≥ 0, barrel costs, watering free, grass-grid dearer than gravel |
| 8 no feeding | NoActionOffersToFeedAnAnimal | no action id/label with feed/etet/eleség (HOME-002) |
| switches | OwnerSwitches_..., FenceCall_IsRoleRestricted... | O1/O3 ∈ {A,B}; the fence call's role limit is tied to O1 |

## Part B: needs Build's code (written when the API names exist; one item)
- **2 mowing state**: from kevés, 2 days unmown → sok in exactly 2 steps; mow all from sok → kevés the same day; mosaic converges to néhány; autumn: no visitors; regime carries to the next episode.
- **3 runoff in the game**: the same four examples through Build's function (areas from world data; plot without area: one log, no readout).
- **4 boar chance**: no attractants → `visitChanceBase`; each attractant adds `visitChancePerAttractant` (own plot + two neighbours); fence multiplies by `fenceFactor`; no code path outputs a population number. Compared with the data values, never with literals.
- **5 recognition in play**: 0-1 criteria none; 2 → 25,000; 3 → 50,000; never 100,000; plot < 50 m² never.
- **7 money floor**: a purchase with insufficient money is refused, money never < 0.
- **Trees in flower (decided 2026-11-26)**: every species whose `pollinators.cards` is non-empty in `ecology_pack_v1.json` shows `néhány` while flowering, including fehér akác; null species show no visitor state. NOTE: the pack still says robinia = "many". The pack or the layer must follow the decision; ECO-1 Part B item 3 now expects `some` for all.
- **PlayMode 9-11**: mow all then two days (visuals change by step, hover shows state and card ids); storm at 17:00 on the heatwave day (litres on hover = the examples); seeded boar nights, rooting more often with fruit left than collected (counts compared, no fixed number). 12 screenshots: Art QA.
- O1 = A: only the Green Office partner sees "open fence call"; O1 = B: any member. O3 = A: the voucher is a letter only; B: also an objectives entry. Both asserted with the switch set in a test copy of the data.
