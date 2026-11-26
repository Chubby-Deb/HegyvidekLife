# Review round 1 — M1 fixes

1. [medium] Autonomy re-picks an unreachable target / failure warning spam — FIXED.
   Core/Resident.cs: runtime-only failure memory (`RecentFails`, `RecentlyFailed`, `RememberFailure`), filled in `EndCurrent` for
   Autonomy-sourced actions failing with no_path / stuck / occupied / target_busy (object id or chat target), capped at
   `Balance.FailMemoryCapacity` (6), and sets `IdleTimer` to at least `Balance.FailRetryIdleMinutes`. Core/Autonomy.cs: `Choose` skips
   remembered objects, `ScoreChat` returns 0 for remembered residents (the critical-need pre-empt also goes through `Choose`, so it falls
   through to the next best or gives up). Core/Simulation.cs `NotifyFailed`: same resident + label + reason within
   `Balance.FailNoticeThrottleMinutes` (10) is not posted again. Balance: FailMemoryMinutes 30, FailRetryIdleMinutes 2. Not saved (clock-based,
   deterministic). Test: AutonomyTests.FailedTargetIsAvoidedForAWhileAndTheWarningIsNotRepeated.
2. [medium] Topic choice used the previous turn's listener — FIXED. `ChooseTopic(speaker, listenerId, c)` now reads the relationship with
   the current listener. Test: ConversationTests.TopicChoiceUsesTheCurrentListenersRelationship (gossip at 80 vs 0, compliments at -50 vs 20).
3. [low, optional] Walking resident's seat counted twice — FIXED. `BuildClaims` skips a Moving item whose resident already holds a slot on the
   target (`SlotOf >= 0`); a Moving item without a reservation still counts. Test: AutonomyTests.WalkingResidentWithAReservedSeatDoesNotHideTheOtherSeat.
4. [low, optional] Guests sleeping/showering in the flat — FIXED without a contract change: `InteractionLibrary.GuestAllowed` (Core-side
   set: Relax, WatchTv, Snack, ColdDrink, EatMeal, UseToilet, WashHands, Read, WaterPlant); `Autonomy.Choose` skips other flat interactions
   for non-household residents. Player orders are unaffected. Test: AutonomyTests.NeighbourGuestDoesNotSleepInTheHouseholdBed.

tools/check.sh --tests Contracts Core Tests/EditMode/Core: OK. Unity EditMode tests not run in this pass (no Unity launch allowed).
