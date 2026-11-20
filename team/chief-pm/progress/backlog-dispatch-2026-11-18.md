# Backlog mirror and dispatch — 2026-11-18

Source of truth: `docs/edu/BACKLOG.md` (owner directive, 2026-11-18). Gemini availability checked with `/Applications/Gemini.app/Contents/Helpers/agy models`; `gemini-4-hydrogen-xhigh` is listed. No Claude or GPT-OSS model was selected.

## Dispatched now
- **A1 Street species inventory** → Reality PM. Required route: `agy -p --model gemini-4-hydrogen-xhigh`; output `team/reality/species/street_inventory.json`. One sourced row per species, Hungarian and scientific names, street location, count/present, source URL and confidence. A2 follows A1.
- **B2 Facade/ground reference check** → Textures PM. Required route: `agy -p --model gemini-4-hydrogen-xhigh`; output `team/art-textures/facade-check.md`. Every mismatch must have a photo URL/licence; unknowns stay unknown. No Assets edits. B1 road spec is already delivered by Textures PM using Codex.
- **C1 Fun audit** → Mechanics-research PM. Required route: `agy -p --model gemini-4-hydrogen-xhigh`; output `team/mechanics-research/fun-audit-1.md`. Inputs: GAME_SPEC, saved before screenshots, playtest log, and applicable final evidence cards. At most 10 findings; proposals must cite compatible cards or be withheld/dropped. C2 follows, Codex one proposal per call.

Buzz dispatch messages are in #reality, #art-textures and #mechanics-research (18 Nov 2026, 12:44 UTC). Reviewer is separate from author for A3, C2 and D2.

## Ordered queue mirror
| Item | Owner / harness | Output | State / gate |
|---|---|---|---|
| A1 | Reality / Gemini Hydrogen XHigh | `team/reality/species/street_inventory.json` | Dispatched |
| A2 | Reality / Gemini Hydrogen XHigh | `team/reality/species/street_fauna.json` | After A1; every plant-fauna link needs Budapest/HU evidence |
| A3 | Reality / Gemini Hydrogen XHigh draft; Codex reviewer | `team/reality/species/street_species_cards.json` | After A1+A2; one species per Codex verification call; verify DOI/claim, remove unverifiable lines |
| A4 | Reality / Gemini 3.8 Flash draft; Codex reviewer | `team/reality/species/hover_text_hu.json` and `_en` | After A3; sentence traceable to a card |
| A5 | Textures / Gemini image (Nano Banana Pro) | `team/art-textures/species_art/<scientific_name>.png`, `prompts.md` | After A1; pilot 3 first, then batches ≤4; reference check required |
| A6 | Characters / Gemini Hydrogen XHigh | `team/art-characters/species_assets.md` | After A1; CC0 model/texture URL and licence evidence per species |
| A7 | Edu PM / Claude; Codex reviewer | `docs/edu/requests/EDU-1-species-hover.md` | Claude-gated; after A3 |
| A8 | Build session / Claude | Unity Assets + tests | Claude-gated; after A7 and `playable` |
| B1 | Textures PM / Codex | `team/art-textures/road-spec.md` | Complete; delivered with OSM inventory, 3 Commons references and evidence gaps |
| B2 | Textures PM / Gemini Hydrogen XHigh | `team/art-textures/facade-check.md` | Dispatched |
| B3 | Visual critic / Gemini Hydrogen XHigh | `docs/edu/visual/round-1/critique.md` | After post-fix build screenshots |
| B4 | Build session / Claude | Assets | Claude-gated; remains in progress per existing owner queue |
| C1 | Mechanics-research / Gemini Hydrogen XHigh | `team/mechanics-research/fun-audit-1.md` | Dispatched |
| C2 | PM / Codex, one proposal per call | `team/mechanics-research/fun-audit-1-check.md` | After C1 |
| C3 | Edu PM (or Buzz PM if Claude unavailable) / Claude-gated | `docs/edu/requests/` | After C2; choose at most 3, realism first |
| D1 | Edu PM workflow / Claude | `docs/edu/PHASE_R_SUMMARY.md` | Existing workflow is running; no new Claude work started |
| D2 | PM / Codex, one final topic JSON per call | `team/reality/recheck/<topic>.md` | Run for each finished `research/cards/<topic>.json`; exclude `.draft.json` and `.work.json`; report disagreements only |
| D3 | Reality / Gemini 3.8 Flash | `team/reality/hu_names.json` | After D1 |

## Continuous-improvement loop
Build session saves a fixed screenshot set and playtest log → Gemini realism and fun critiques plus Codex logic checks → PM selects at most 3 evidence-compatible changes per cycle → build session implements → repeat the same screenshots/playtest for comparison. Every fifth significant addition triggers a visual round. `docs/edu/CHANGES.json` remains the counter/source of record.

No A5 generation began before A1, and no A3/hover claim is eligible for the game before verified evidence. No art or Assets were created or changed in this dispatch.
