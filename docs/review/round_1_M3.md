# Review round 1 - M3 Residents

## 1. [medium] Neighbours keep picking unreachable targets (repeated no_path) - FIXED (code; not yet run in Unity)

Root causes addressed:
- The routine chose pavement points and seats with no reachability test at all (TryStroll / TryUse).
- `BeginUse` reserved the slot nearest to the resident even when that slot's approach point was cut off, although another
  free slot of the same bench/shelter was reachable.
- After sitting, the resident stood up onto the slot's *approach point*, not where its walk had really ended. When that point
  lies off the NavMesh or on a small NavMesh island (behind a shelter wall, inside a bench footprint), `EnableNavAt` snapped
  the agent onto the island, and every later walk failed with no_path (the pattern of neighbours 3 and 14: several `Sit`
  completions, then a run of no_path).

Changes (all in `Assets/Scripts/Game/Residents/`):
- New `NavReach` (static): `TrySnap`, `IsReachable(from, to, partialTolerance, areaMask)` with the same snapping and
  partial-path rule as the agent's walk, cached by quantised (from, to, tolerance) for 20 real seconds; cleared on GameStarted.
  `ResidentsRoot.ConnectedToStreet` now uses it.
- `ResidentAgent`: `CanReach(target)`, `CanReachObject(so)`; `BeginUse` reserves the nearest *reachable* free slot (via
  `ReserveSlot(id, thatSlot.ApproachPosition)`, contract unchanged) and fails no_path at once when none is; the stand-up point
  is the recorded end of the walk (`slotStandPoint`); short no_path memory (`IsRecentlyUnreachable(objectId)` /
  `(position)`, 60 game minutes, 8 entries) filled in `Fail`; after 3 consecutive no_path failures (or when the routine finds
  nothing reachable) `LeaveIslandIfStranded()` checks whether the neighbour can walk to the street point and, if not, moves it
  to the nearest street-connected pavement point (Info log).
- `NeighbourRoutine.TryStroll` / `TryUse` skip recently unreachable targets and check `CanReach` / `CanReachObject` (at most
  6 path queries per pick); `HeadHome` checks the home door is reachable (after an island rescue if needed) and otherwise
  slips the neighbour away in place instead of queueing doomed GoHome walks (HomePosition zero was already handled that way;
  the household `svc.Home == null` NoPath branch does not concern neighbours).
- Core autonomy already keeps its own failure memory (`Resident.RecentFails`, 30 min, no_path/stuck/occupied) for
  Autonomy-sourced UseObject/Social, so no Core change is needed; the reachable-slot choice in `BeginUse` also covers
  autonomy "Sit" actions.
- Telemetry (NoPath target in each failure entry) and the integration-pass "NoPathFailures > 2 per resident" check belong to
  M9 (Game/Boot, Tests/PlayMode): requested in `docs/requests/M3.md`.
- No test added: M3 owns no test folder (EditMode/Core is M1, PlayMode is M9) and the logic needs a baked NavMesh.
- `tools/check.sh` (Contracts, Core, Game/Residents, Editor/Residents): OK.

## 2. [low, optional] Mood ring clipped by the tram shelter roof - FIXED (code; not yet run in Unity)

`MoodRing` images now use a shared copy of the default canvas material with `unity_GUIZTestMode = Always`, so roofs and beams
no longer cut the ring or feeling icon. Side effect: a ring of a resident standing behind a building also shows through it
(hidden/away residents are unaffected, since the ring is hidden with them). Not checked in Play mode.
