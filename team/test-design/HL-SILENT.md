# Test design: HL-SILENT (owner rule: automated runs are silent)
Rule (2026-11-26): batchmode runs mute audio (Build's [SetUpFixture]); owner-visible play uses the visible Builds/HegyvidekLife.app; long runs are announced by god first.
Test: PlayMode `BatchmodeSilentTests.UnderBatchmode_AudioIsMutedWhileTheGameRuns` (category Silent): in -batchmode, with a game running, AudioListener.volume is 0 or paused, before and after 10 game minutes. Skipped (Ignore) when not batchmode. Needs Build's mute fixture first, otherwise it is honestly red.
Conventions from now on: new PlayMode tests assume the mute fixture; tests that take longer than ~3 min wall time carry `[Category("LongRun")]`; category names are letters and digits only.
