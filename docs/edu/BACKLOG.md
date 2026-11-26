# Pre-assigned backlog and constant-improvement loop (binding from 2026-11-18)

Owner's words (2026-11-18): "Give out tasks in advance so that when we run out of usage in Claude, the other agents can keep
on working. From now on, we employ a constant improvement format. We strive to perfect the game, improve enjoyability and
include exact species with biological-ecological functions that are present on the street and viewable when you hover over
them entirely based on the literature."

Kept by the edu PM. The Buzz Project Manager mirrors it in `team/STATUS.md`, hands out tasks in order, and records who did each
one (harness + model). Live priorities stay in `docs/edu/PRIORITIES.md`; this file is the queue behind them.

## 1. Rules

- **Every task names its harness, inputs, one output file and a done test.** An agent takes the next open task for its harness
  without waiting. Codex tasks stay bounded: one file in, one file out.
- **Claude-out fallback.** If Claude reports a usage limit, its open tasks wait, and Codex and Gemini go on with their own
  columns. Nothing in the Codex/Gemini columns needs Claude first, except the gates marked "after #n".
- **Reviewer ≠ author.** (From 2026-11-24, Codex out until mid-December: DeepSeek V4 Pro via `call_model.py --role reviewer` takes every "Codex" review task.) Codex reviews Gemini's and Claude's work; Gemini reviews Codex's work; Claude reviews only when both
  are out (say so in the thread).
- **Evidence first.** No species, number or ecological effect enters the game without a verified card
  (`research/cards/*.json`, `verified: true`). Hungarian-only in play: every species has its Hungarian name from a Hungarian
  source.
- **Quota.** No timers under 60 min; only the Buzz PM has a heartbeat. Gemini: `gemini-3.8-flash-high` for scout/critic,
  `-high` after a quota warning, `gemini-3.8-flash-*` for bulk jobs; never the Claude/GPT-OSS models in `agy`. Images in
  batches of at most 4.
- **How Gemini tasks run.** The Buzz area agent that owns the task calls `/Applications/Gemini.app/Contents/Helpers/agy -p "<task prompt>" --model <model>` with the task row as the prompt, saves the output file and posts one line in its channel. Gemini does the work; the Codex agent only dispatches and saves.
- **Unity.** Only the build session (Claude) touches `Assets/` and the Unity lock. Others write specs, data and assets into
  `team/<area>/` or `docs/edu/`, and the build session integrates them.

## 2. Constant-improvement loop (one cycle ≈ one change set)

1. **Observe:** the build session saves a fixed screenshot set and a short playtest log to `docs/edu/visual/round-<n>/`.
2. **Critique, in parallel:**
   - Gemini visual critic: realism against references (roads, facades, species look).
   - Gemini fun critic: enjoyability for 14–18-year-olds (clarity of cause and effect, pacing, things to discover). Each
     suggestion must name the evidence card it is consistent with, or it is dropped.
   - Codex logic check: does each mechanic follow from its card, with numbers inside the cited range and consistent units?
3. **Decide:** the edu PM (or the Buzz PM when the edu PM is out) keeps at most 3 changes per cycle. Realism wins over fun when
   they conflict. Logged in `docs/edu/CHANGES.json`; every 5 significant additions → visual round for the owner.
4. **Build:** the build session implements; Codex reviews the diff.
5. **Verify:** the same screenshots/playtest again; compare; close or carry over.

## 3. Queue (in order; "after #n" = gate)

### Track A: street species with hover cards (owner priority)

| # | Task | Harness | Output | Done when |
|---|---|---|---|---|
| A1 | **Street species inventory.** Every plant species really present on Böszörményi út (street trees, shrubs, verges, front gardens visible from the street) from: FŐKERT/Budapest tree cadastre (fakataszter) if public, OSM `natural=tree` + `species`/`genus` tags, the district climate strategy (card MIN-012: ash, Japanese pagoda tree, maple, black locust, hackberry, lime), FŐKERT works (MIN-013/014, unverified: re-check), openly licensed street photos. One row per species: Hungarian name, scientific name, where on the street, count or "present", source URL, confidence. | Gemini 3.8-flash-high | `team/reality/species/street_inventory.json` | each row has a source; nothing added from general knowledge |
| A2 | **Fauna linked to those plants on this street.** Insects, birds and mammals documented in Budapest for each A1 species (pollinators visiting, leaf miners/pests e.g. Cameraria ohridella on horse chestnut, birds nesting/feeding), plus large animals near the street (wild boar etc.; see `research/cards/large_animals*`). | Gemini 3.8-flash-high | `team/reality/species/street_fauna.json` | after A1; each link cites a Budapest/HU source |
| A3 | **Species cards.** For each A1/A2 species: Hungarian name (from a Hungarian source), scientific name, status (native / non-native / invasive with the EU 1143/2014 or Hungarian list reference), and 2–4 ecological functions with numbers where the literature gives them (shade and cooling, rain interception, nectar/pollen months, host for which insects, food for which birds, allergen), each with DOI/URL, evidence level and access date, in the card format of `research/cards/`. | Gemini 3.8-flash-high drafts; Codex verifies each DOI/claim (one species per call) | `team/reality/species/street_species_cards.json` (merged into `research/cards/` by the edu PM after Phase R) | after A1–A2; Codex check passed per card; unverifiable lines removed |
| A4 | **Hover-card text in Hungarian** (with English copy): ≤ 60 words per species, no instructions, no "good/bad" labels, only facts from A3 with card ids. | Gemini 3.8-flash drafts; Codex checks wording against the cards | `team/reality/species/hover_text_hu.json` (+ `_en`) | after A3; every sentence traceable to a card |
| A5 | **Species illustrations** for the hover card (Nano Banana Pro): botanically correct leaf/flower/bark or animal, consistent style; pilot 3 first, then batches of 4. | Gemini (image) | `team/art-textures/species_art/<scientific_name>.png` + `prompts.md` | each image checked against a reference photo by the Gemini critic |
| A6 | **3D look per species**: CC0 tree/plant/animal models or textures that match each species (bark, leaf shape, crown form, flowering colour), licence + URL in `docs/ASSETS.md` draft. | Gemini 3.8-flash-high | `team/art-characters/species_assets.md` | after A1 |
| A7 | **Mechanic request EDU-1 "species hover"**: mouse-over a tree/plant/animal shows its Hungarian card (A4 + A5); species assigned to the real tree positions in `world.json trees[]` by A1; optional "seen species" journal (discovery, no score for "correct" behaviour). | Claude (edu PM) writes; Codex logic review | `docs/edu/requests/EDU-1-species-hover.md` | after A3; Codex review passed |
| A8 | Implement EDU-1 in Unity. | Claude (build session) | Assets + tests | after A7 and `playable` |

### Track B: realism of the street (owner priorities 1–2)

| # | Task | Harness | Output | Done when |
|---|---|---|---|---|
| B1 | Road reference spec (OSM tags + licensed photos). | Codex (Textures PM) | `team/art-textures/road-spec.md` | in progress |
| B2 | Facade and ground reference: per building on the street, colour/material/storeys vs. openly licensed photos; list mismatches with the current model. | Gemini 3.8-flash-high | `team/art-textures/facade-check.md` | each mismatch has a photo URL |
| B3 | Visual critic round for roads (screenshots from the build session). | Gemini 3.8-flash-high | `docs/edu/visual/round-1/critique.md` | after build screenshots |
| B4 | Camera zoom only on the owner's house; roads fix. | Claude (build session) | Assets | in progress |

### Track C: enjoyability

| # | Task | Harness | Output | Done when |
|---|---|---|---|---|
| C1 | **Fun audit of the current build** from GAME_SPEC + screenshots + playtest log: where does a 14–18-year-old get bored or lost in 90 min; what can they discover; which causes and effects stay invisible. Max 10 findings, each with a concrete proposal and the evidence card it must respect. | Gemini 3.8-flash-high | `team/mechanics-research/fun-audit-1.md` | proposals that break a card are marked and dropped |
| C2 | **Logic check of C1 proposals** against cards and GAME_SPEC (one proposal per call). | Codex | `team/mechanics-research/fun-audit-1-check.md` | after C1 |
| C3 | Pick ≤ 3 changes (realism first) → EDU requests. | Claude (edu PM); Buzz PM if Claude is out | `docs/edu/requests/` | after C2 |

### Track D: evidence base (Phase R and after)

| # | Task | Harness | Output | Done when |
|---|---|---|---|---|
| D1 | Finish Phase R (workflow wf_49fd8b0b-9c5) → `docs/edu/PHASE_R_SUMMARY.md`. | Claude (edu PM) | research/, docs/edu/ | running |
| D2 | **Independent re-check of Phase R cards**, one topic file per call: DOI resolves, value in source, claim strength. Report disagreements only. | Codex | `team/reality/recheck/<topic>.md` | after each `research/cards/<topic>.json` exists (not drafts) |
| D3 | Hungarian names for every card species and place (Hungarian sources). | Gemini 3.8-flash | `team/reality/hu_names.json` | after D1 |
