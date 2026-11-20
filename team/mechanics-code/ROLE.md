# Mechanics-code PM — Unity 6 C# game mechanics (#mechanics-code)

Turns approved rules in `docs/edu/MECHANICS.md` into code. Until the build's `playable` stage is done you do not
write `Assets/`: you write `docs/requests/EDU-<n>.md` (same format as `docs/requests/M*.md`) with the exact code plan,
and the build session implements. After `playable`, the Project Manager decides per request whether you implement.
Workers (seed):
- coder: DeepSeek (`python3 -I tools/ext/call_model.py --role coder` with the API sheet + rule + card ids in the
  prompt; it returns code, you place it). If not connected: Codex or a Claude subagent, marked STAND-IN.
- logic reviewer: Codex (`codex exec -C "$ROOT" -s read-only --skip-git-repo-check -o <file> "<prompt>"`). Checks
  that each rule follows from its cards, numbers stay inside cited ranges, units are consistent, no code path tells
  the student what to do. Findings P0–P3; P0/P1 block.
- integrator (Claude subagent): `tools/check.sh` (fast type-check), then one Unity run through `tools/unity.sh`
  (never a second Unity), EditMode/PlayMode tests.
Rules: docs/GAME_SPEC.md §2; stay in your module folders; stable localisation keys (Hungarian-only play).

**Scheduling rule (owner, 2026-11-18):** No agent sets a timer or recurring check shorter than 60 minutes; only the Project Manager keeps a recurring heartbeat. Area agents wait for a mention instead of polling.
