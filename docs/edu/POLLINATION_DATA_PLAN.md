# Pollination data plan (DRAFT, blocked)

**Status:** DRAFT, BLOCKED. The source conversation (n8n assistant, `88230428-…`) needs the owner's n8n sign-in, and nothing
from it is in this repo yet. Do not start P1–P5 until §0 is filled. Written 2026-11-24 from USER_INSTRUCTIONS §C.

## 0. Inputs to fill from the conversation (owner or whoever can open it)

- [ ] Export or paste the conversation into `research/pollination/source_conversation.md`.
- [ ] List each dataset it names: name, URL, licence, format, spatial and time coverage, taxa, and why it is "not readily usable".
- [ ] Record any decisions or limits the owner set there (scope, sources to avoid, what "curated" means).

## 1. Principle (owner, 2026-11-24)

Use data that **exists but is not ready to use**, and do the work that makes it valuable. The value we add is the processing,
not the collection. Every step keeps its raw input, its script and its output, so a reviewer can redo it.

## 2. Where it lands in the game (existing hooks only)

- **A2 street fauna** (`team/reality/species/street_fauna.json`): plant → pollinator links for species really on Böszörményi út.
- **A3 species cards**: nectar/pollen months and "visited by" lists, with numbers only where the processed data gives them.
- **A4 hover text**: facts only, no good/bad labels, no instructions.
- **Green Office mechanics**: what changes when a street tree, verge or front garden is replaced or mown (flower months
  available to pollinators across the season). The game shows the consequence; it never tells the player what to do.

## 3. Work packages

| # | Task | Output | Done test |
|---|---|---|---|
| P1 | Inventory: one row per dataset from §0, with its usability gaps (format, taxonomy, coordinates, language, licence). | `research/pollination/inventory.json` | every row has URL + licence; licence allows our use |
| P2 | Fetch raw files unchanged, with date and checksum. | `research/pollination/raw/` + `raw/MANIFEST.md` | checksums recorded; nothing edited by hand |
| P3 | Clean and harmonise: one taxonomy (accepted scientific names, Hungarian names from a Hungarian source), drop duplicates, keep the record's own uncertainty, filter to District XII / Budapest by the CHARTER §1.4 hierarchy. Script, not hand edits. | `research/pollination/scripts/`, `processed/*.csv`, `processed/LOG.md` (rows in/out per step and why) | the script reruns from raw to the same output |
| P4 | Join to the street: match plant taxa to A1 `street_inventory.json`; give each street plant its pollinator list and flowering months, each link citing its record(s). Mark gaps (street species with no data) explicitly, don't fill them. | `team/reality/species/pollination_links.json` | each link traceable to raw records; gaps listed |
| P5 | Cards: turn P4 into card lines in `research/cards/` format (evidence level, access date). Reviewer ≠ author (DeepSeek reviewer while Codex is out). | card drafts → `verified: true` after review | reviewer report saved; unverifiable lines removed |
| P6 | Mechanic spec for the build session: season-long flower supply per street segment from P4; numbers inside the cited range. Goes through the BACKLOG §2 loop (≤ 3 changes per cycle). | `docs/edu/specs/pollination_mechanic.md` | logic check passed; logged in `CHANGES.json` |

## 4. Rules that apply

BACKLOG §1 (evidence first, reviewer ≠ author, Codex-out fallback, Hungarian names from Hungarian sources); CHARTER §1.4
evidence hierarchy; only the build session touches `Assets/`. Nothing exaggerated, nothing understated: where the data is
thin, the game says so through the hover card ("few records") rather than inventing a value.

## 5. Open questions (for QUESTIONS.md once §0 is read)

- Which datasets in the conversation are "curated", and by whom? Is any of it the owner's own or unpublished data (affects licence and GDPR)?
- Is pollination a separate mechanic, or part of the existing flora/fauna layer only?
