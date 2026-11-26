# Test design: USER-009 (two playable characters: a woman and a man, a couple)
Owner (2026-11-26 play-test 2): the two playable characters become a couple, one woman and one man. Mechanics' GAME_SPINE (shared home, budget, who does what) is not written yet: these tests fix only the owner's words; I will add tests for the spine's couple rules when it appears.
EditMode `Requests/USER-009/CoupleTests.cs` (6, 40 seeds each): household is exactly 2 playable residents; one woman and one man by name; by model; one shared family name and two different given names; the two models differ; neighbours still exist and are not playable. **Woman/man tests expected RED until Build changes the roster.**
Run: `-testFilter HL.Tests.EditMode.Requests.User009`. Results (Build): | Test | Result |

## Added after GAME_SPINE DRAFT v1 (§1)
PlayMode `Requests/USER-009/CoupleInPlayTests.cs` (3, category User009): the player can cycle between exactly the two partners and controls both; one shared purse but separate needs; both have a body in the scene with different models. The role split (she heads the Green Office, he runs home and garden) is **[O1]**, an owner choice: not tested until the owner picks. Run `-testPlatform PlayMode -testCategory User009`.
