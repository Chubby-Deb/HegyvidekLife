# Implement EDU-1 species hover (from the PM, Michael, 2026-11-26)

Goal: implement `docs/edu/requests/EDU-1-species-hover.md` (READY FOR IMPLEMENTATION, 2026-11-25), backlog A8.
PM decision: build it now, data-driven. Today all 94 street trees show the sourced "Utcai sorfa" card (EDU-1 §4/SP-2). The
per-tree species from photos (`team/reality/species/tree_positions.json`, HL · Reality & species, in progress) must plug in later
as a data change only, with no code change. Design the import so it does.
Inputs: EDU-1 (§4.2 data format, §6 reuse answer: extend UiTooltip, com.unity.localization String Table filled from the A4 JSON by
an importer, SpeciesCatalogue SO), `team/reality/species/hover_text_hu.json`, `team/mechanics-hover/street_trees.json`,
`team/code-reuse/SHELF.md`.
Rules: Hungarian only in play. No score for "correct" behaviour in the seen-species journal. Record reused code in the reuse metric.
Output: Assets + tests; a line in `docs/INTEGRATION_LOG.md`.
Done when: the 11 acceptance tests in EDU-1 pass in PlayMode, a screenshot of one hover card is saved to
`docs/edu/visual/edu1/hover_01.png`, the diff is reviewed with `tools/ext/call_model.py --role reviewer`, one STATUS line is added, and this file is moved to `done/`.
