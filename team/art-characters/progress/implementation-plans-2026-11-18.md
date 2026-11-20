# Character art — five implementation plans for PM feedback

These are proposed gated plans, not dispatched work. The build is still IN PROGRESS and has not recorded `playable`; Antigravity/Gemini remains BLOCKED by sign-in. No assets are being acquired, generated, or added to `Assets/` in this pass.

## Plan 1 — Verify the intake baseline
- **Purpose:** establish what character assets and asset records already exist before proposing additions.
- **Work:** inventory existing resident/character assets and their animation capabilities; inspect `docs/ASSETS.md` and current build ownership/state.
- **Output:** a short inventory with source/licence status marked known or unknown; no provenance inferred from filenames.
- **Gate:** read-only until the build session releases relevant ownership; do not duplicate an existing usable asset.

## Plan 2 — Scout licensed animated candidates
- **Purpose:** identify possible reusable household characters, prioritizing downloadable animated packs.
- **Work:** when the Gemini/Antigravity route is connected, scout CC0 or clearly licensed sources; return URL, exact licence evidence, animation format, and candidate preview references. Do not silently substitute a different model.
- **Output:** candidate list only; no download until all later gates pass.
- **Gate:** currently BLOCKED by Antigravity sign-in; no account creation or purchase.

## Plan 3 — Apply readability and customization screening
- **Purpose:** select candidates that can support a compact, player-designed household in solo play.
- **Work:** compare silhouette clarity and animation readability first; compare customization breadth second. Avoid scoring based on demographic stereotypes.
- **Output:** a small ranked shortlist with observable reasons and limitations.
- **Gate:** this screen cannot establish District XII representativeness or licence suitability.

## Plan 4 — Apply content-fit and rights gates
- **Purpose:** prevent unsupported local wardrobe claims and unclear asset use.
- **Work:** check age-appropriate everyday portrayal against sourced, non-identifying local references; if relevant local references are unavailable, record that no District XII wardrobe claim can be made. Separately verify source and licence terms before acquisition.
- **Output:** content-fit decision and separate source/licence record suitable for `docs/ASSETS.md` and a licence file beside the asset.
- **Gate:** reject unclear rights; do not use identifiable residents as templates; no political likenesses or era-specific rosters.

## Plan 5 — Integrate one approved asset set
- **Purpose:** add only assets that pass the previous gates and fit the household cast.
- **Work:** after `playable` and an explicit owner assignment, add approved animated files, adjacent licence records, and manifest rows; verify animation/import behavior with the build owner. Generated still imagery is secondary, only after Antigravity connects, with each generation recorded in `docs/edu/IMAGE_LEDGER.json`.
- **Output:** one reviewable asset change with provenance and a reproducible visual/import check.
- **Gate:** no `Assets/` edits before build ownership releases; generated images do not replace rigged animation; stop on first quota/limit notice.

## PM feedback requested
Please review the five gates and outputs. In particular, confirm whether Plan 1 should remain a read-only inventory while build integration owns `Assets/`, and whether Plan 5 should wait until `playable` even if the existing build's asset stage finishes earlier.

## Review of PM lifecycle plans

Reviewed `team/chief-pm/progress/implementation-plans-for-review-2026-11-18.md` from the character-art area.

- The phase order and ownership gates fit: Plan 1 stays with the build session; no area PM runs Unity or edits `Assets/`; educational asset integration waits for `playable` plus explicit ownership.
- **Sequencing amendment:** Plan 4 should explicitly include a character-asset gate if an EDU request changes character assets: repeat the approved readability → customization → sourced-reference content-fit → source/licence sequence before the request is approved. Plan 5 should include visual/import acceptance for any character change (readable household distinction and the required animation/import behavior), with source/licence and manifest records attached.
- **Avoid duplicate scouting:** `docs/state/assets.json` records that the ASSETS stage is done and already includes Kenney Animated Characters (resident bodies/skins) and Quaternius UAL animations; `docs/ASSETS.md` records their source, CC0 licence and import/clip details. So Plan 2 should first inspect the completed asset inventory and Plan 3 should evaluate that existing set. Run a new scout only if a documented requirement remains unmet; Antigravity is currently BLOCKED.
- No sequencing blocker found. This feedback does not activate the character-area plans or authorize asset changes.

## PM incorporation confirmed

The revised cross-project plan now includes inventory-first character sequencing, evaluates existing Kenney/Quaternius assets before scouting, and carries the character readability/customization/reference/rights sequence plus animation/import and manifest acceptance into Plans 4–5. This closes the character-art review. No work was activated; the build retains `Assets/` ownership until `playable`.
