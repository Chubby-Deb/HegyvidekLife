# Review round 1: M8 fixes

1. [medium] Moodlet value and time ran together ("+103h 36m"), "while it lasts" truncated: **fixed**.
   `Assets/Scripts/Game/UI/ResidentPanel.cs` moodlet rows: name 30..142, value right-aligned in 144..178, time left-aligned
   from 186 (72 units), so there is always an 8-unit gap between value and time. Untimed moodlets show
   `ResidentPanel.UntimedMoodletText` = "ongoing" (fits the column); the full wording stays in the moodlet tooltip.
2. [low, optional] Trait line truncated / no ellipsis glyph warning: **fixed**.
   Root cause of the truncation: traits had a fixed 206-unit slot. They now take everything the name leaves on the header
   row (name capped at 240 units and auto-sized; traits get at least 252 units) and auto-size down to 11 pt
   (`UiLabel.SetAutoSize`), so three traits fit. Root cause of the warning: LiberationSans SDF does contain U+2026, but
   TMP looks the ellipsis up at the label's weight and finds no bold face for the bold name label; `UiLabel.SetBold` now
   switches bold single-line labels to Truncate, which removes the "Ellipsis character not available" log.
3. [low, optional] Trait list truncated (duplicate of 2): **fixed** by the same change.

No contract change needed. No test added: M8 owns no test folder (Tests/PlayMode screenshot tests belong to M9); the next
screenshot run (08_hud_selected.png) is the check. `tools/check.sh --editor Contracts Core Game Editor/UI`: OK.
