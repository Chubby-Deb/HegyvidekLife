# EDU-2: neighbours worth talking to (USER-003) — test design

Spec: `docs/edu/requests/EDU-2-npc-interactions.md` §7. Data: `team/mechanics-npc/neighbour_situations.json`.
Tests: `Assets/Scripts/Tests/EditMode/Requests/EDU-2/NeighbourSituationsDataTests.cs`, category `Edu2`.
Rule from god: rules, not numbers. Relationship deltas, moodlet sizes and accept chances are game balance: only signs and bounds are asserted. O1/O3 are data switches.

## Part A: written now (13 EditMode tests on the data)
| Spec test | Test | Asserts |
|---|---|---|
| 1 (data) | FiveSituations..., TraitRequirements... | the 5 seed ids; heat_night needs HeatSensitive, tidy_strip needs Neat, none else |
| 2, 6 (data) | EverySituation_CanBeAskedAndRemembered | each has ask, help_done and remember lines |
| 4 (data) | InviteLines_ExistExactlyWhereASchemeIsLinked, AcceptChance_StaysBetweenTheClamps... | invite lines iff a scheme (fence_grant/kertemben); clamp 0.05-0.95 for every relationship 0-100 and every trait bonus; relWeight > 0, GreenThumb +, Neat:kertemben − |
| 5 (data) | EveryWish_PointsTo..., Conflicts_ArePairedBothWays | wishes name an existing EDU-3 action or the invite_in social, with a "Végre!" line; tidy_strip has a "Bosszant" line; boar_garden ↔ fruit_tree both ways |
| 7 words | Lines_ContainNoInstruction...AndNoNumber | `SpeciesImporter.ForbiddenIn` over every line; no digits in a neighbour's mouth (NS-3) |
| 8 traceability | Traceability_... | cards and hoverReadout cards exist; the readout card is also on the situation |
| balance | Balance_IsLabelledGameBalance... | Help > Ask > 0, "Segítettünk"/"Végre!" positive, "Bosszant" negative |
| switches | OwnerSwitches..., TheTwoDataFiles_AgreeOnTheSwitches | O1/O3 ∈ {A,B} and equal to EDU-3's |

## Part B: needs Build's code (written when the API names exist)
- **1 assignment**: fixed seed → exactly 5 neighbours with a situation, each once, trait requirements met (trait added if nobody has it); names/gender per USER-008.
- **2 Ask**: first Ask shows an `ask` line and adds a journal note; second Ask same day not offered; relationship +`askRelationship` once (read from data).
- **3 Help**: Help on boar_garden queues the collect_fruit action on the next plot with two actors; afterwards 0 fruit attractants there; relationship + `helpRelationship`; moodlet "Segítettünk egymásnak" for both.
- **4 Invite**: O1 = A only the Green Office partner sees it, B either (switch flipped in a test copy); accepted invite keeps the linked action on that plot across save → next episode → load; refusal leaves relationship unchanged and allows asking next day.
- **5 Conflict**: mow all next to tidy_strip → "Végre!"; unmown → "Bosszant"; strip flower state follows EDU-3 regardless.
- **6 Remember**: Help in episode N → first meeting in N+1 shows a `remember` line; accepted scheme state carried over.
- **7 no score**: journal "Szomszédok" lists only said lines with dates; no count, tick or total (O3 = A); O3 = B adds an objectives list.
- **Missing/broken data file**: one warning, neighbours behave as today, no crash.
- **PlayMode 9-11**: Ask all 5 → 5 journal notes in their words; boar visits on the two plots over 3 seeded nights with vs without Help (EDU-3 test 11); episode switch greeting. 12 screenshots: Art QA.
