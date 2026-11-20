# Start development process — 2026-11-18 12:22 UTC

Owner confirmed immediate start; do not wait for `docs/edu/PHASE_R_SUMMARY.md` or `playable`.

## Dispatches

Sent one task to each requested area in its channel (Buzz message IDs below):

- Mechanics-research: provisional system-level, card-cited Phase D rules based on `research/cards/local_climaax.json`, `local_minerva.json`, and `audit_*.json`; label PROVISIONAL until Phase R summary. ID `dd29469d79fc9cf77a63f945f046378505e7322d4735f06f488a962a1cc28eb1`.
- Art-characters: CC0 asset scouting for species/places in cards, with URL/licence proof; ID `b5a44943f397e9c9fbbf9a8d8bfe7486105789151f735496e7947fb8b126b54b`.
- Art-textures: CC0 scouting emphasizing Buda Hills ground textures and card-related plants/insects; ID `0913b7b44219469c79e7e6822651381558cd829f2d499cf99fe40a3533dcbbb7`.
- QA: test plan from `docs/GAME_SPEC.md` for reported green baseline (compile, BuildAll, EditMode 101/101, PlayMode 11/11); explicitly no Unity; ID `d93845f29d956fa06a3c776004b44625fc52e455f6083f5126eeced5e14de3c5`.
- Mechanics-code: create EDU request template now and draft request after rule 1; PROVISIONAL, no `Assets/`; ID `4f5821219b9a0e8c52ec07a59c5202a7eb5bfc4ade9e5dcf5de516f3bf0672f4`.
- Reality: stay read-only on `research/`; review three assembly notes after `.verification.md` sidecars appear. At dispatch the folder contained the three `.md` files and no verification sidecars; ID `373fbb780479d5067467813f2f46e23f240aae442f6dde4ae61657ba1fb6cfe4`.

## Boundaries and current state

`BUILD_STATE.md` says IN PROGRESS; integration has a reported green initial pass, but no `playable` stage. `docs/edu/PHASE_R_SUMMARY.md` was absent per the latest status. Only the build session edits `Assets/` and `BUILD_STATE.md`; only Phase R writes research and `docs/edu/state/`.

## Codex error check

#hq search for `"thread not found"` and `"Codex could not start"` found a single historic report at 2026-11-18 06:22 UTC: `buzz://message?channel=1ca77c57-ae01-4829-b97d-c4768027c08c&id=3b4ae7a027437b16fceecef2074eb6cd2b45c954a60690b04875acebee246470`. No subsequent matching error is visible in #hq search as of 12:22 UTC, so I cannot confirm it is still happening.

## Attention

Listed current Attention: the existing `hegyvidek-life-chief-pm` Interest and its `heartbeat` timer are present (armed). No changes needed.
