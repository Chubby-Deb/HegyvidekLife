# Test design: USER-008 (gender follows the name)
Owner (2026-11-26 play-test 2): a resident with a female Hungarian name appears as a female character, a male name as male.
Source of truth: gender of the given name (test copy of the generator's Hungarian name pools in `NamesGenderTestKit`; a name not in the list fails "no known gender", never guessed) vs gender in the model look name (`CharacterLibrary.LookOf`, e.g. humanFemaleA).
EditMode `Requests/USER-008/GenderFollowsNameTests.cs` (5): every generated given name has a known gender (60 seeds); every model look has a readable gender; **every named resident's model matches the name's gender across 60 seeds (expected RED until Build maps names to models)**; library has both genders; same seed gives the same models.
Visual-only (Art QA): that the female/male models actually look so.
Note: when Characters adds new models (USER-007) their look names must contain Female/Male or `EveryModelHasAGender` fails.
Run: `-testFilter HL.Tests.EditMode.Requests.User008`. Results (Build): | Test | Result |
