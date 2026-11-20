# A1 street species inventory — 2026-11-18

Harness/model: `/Applications/Gemini.app/Contents/Helpers/agy`, `gemini-4-hydrogen-xhigh` (model availability confirmed by `agy models`).

Read `team/reality/ROLE.md`, team instructions, Charter, `team/STATUS.md`, A1 in `docs/edu/BACKLOG.md`, and MIN-012/013/014 in `research/cards/local_minerva.json`. MIN-012 identifies strategy-level typical tree genera/species and does not establish Böszörményi út presence. MIN-013 is still unverified as a completed event: the cited English page says planned future work. MIN-014 still has no clear per-street split; neither planned planting nor the species name establishes current presence.

Harness attempts:
- Initial requested argument order (`agy -p --model ...`) was rejected by the CLI because `-p` consumed `--model` as the prompt.
- Corrected argument order was rejected in headless mode because an agent tool required command permission and could not prompt.
- Retried with `--dangerously-skip-permissions` and the required Hydrogen XHigh model. The process remained silent for several minutes, produced no inventory file or completion result, and was interrupted. No `team/reality/species/street_inventory.json` exists.

State: **BLOCKED**. A1 is incomplete; no alternative harness/model was used. Need a successful Gemini CLI tool route or a working prompt-mode run before producing the required artifact. No edits to `research/` or `Assets/`.
