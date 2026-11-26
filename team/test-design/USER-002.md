# Test design: USER-002 (starting money = 1 % of the current value)
Owner (2026-11-26 play-test): "Starting money = 1% of the current value." Previous value 2,500,000 Ft (GAME_SPEC budget line) → 25,000 Ft. Evidence cards: none (a balance value from the owner).
EditMode `Requests/USER-002/StartingMoneyTests.cs` (5): constant = previous/100 = 25,000; NewGame gives it; a new purse has it; a second NewGame resets to it; it buys something (> 0) but not the old budget.
Note for Build: ClockEconomyDecorTests asserts `2500000` in 4 places (lines 20, 153, 171, 184): change to `GameConstants.StartMoney`. Note for Mechanics: daily income is 18,000 Ft and work-from-home pays 6,000 (GAME_SPEC), against 25,000 start: the balance of costs vs income needs a look.
Run: `-testFilter HL.Tests.EditMode.Requests.User002`. Results (Build): | Test | Result |
