# EDU-2 (neighbours worth talking to): request to the build session

**State:** READY FOR TEST DESIGN AND BUILD (2026-11-26), DRAFT rules (logic review after 2026-11-27 00:00 UTC; changes from it
will be listed in §9). Owner choices O1-O3 (`docs/edu/GAME_SPINE.md`) are **switches**, not blockers.
**O1 decided (owner, 2026-12-08): A, split roles** (only the Green Office partner opens grant calls and invites to schemes).
**Owner request:** USER-003 (NPC interactions are "very poor").
**Implementation owner:** HL · Build. Only the build session touches `Assets/`.
**Rules:** GAME_SPINE §4; `docs/edu/MECHANICS.md` NS-2/NS-3, EV-1; CHARTER 1.3 and 6a; depends on EDU-3 for the shared actions.
**Evidence:** SSP-004 (tropical nights), HEAT-007 (shade), FAUNA-006, FAUNA-015 (boar), INSECT-002, INSECT-003 (mowing),
HOME-017 (runoff), FLORA-021 (garden recognition), FAUNA-004 (fence grant).
**Data:** `team/mechanics-npc/neighbour_situations.json` (owned by HL · Mechanics; format in §5, seed of 5 situations included).
Written by HL · Mechanics, 2026-11-26.

## 1. What the student sees

Today neighbours trade topic bubbles. After EDU-2, 5 of the 10-14 neighbours each live with **a situation** (something about the
street that affects them) and **a wish**. The player finds out only by talking to them. Wishes can pull against each other: the
gardener wants the fallen fruit gone, the neighbour with the fruit tree does not care; the tidy neighbour wants the strip mown
short, which empties it of flowers. Helping one neighbour can disappoint another. Nothing tells the player whom to help.

## 2. Four new actions on a neighbour (added to the existing click menu)

| Action (label_hu) | Who can do it | Time | What happens |
|---|---|---|---|
| **Megkérdezem, hogy van** (Ask) | either partner | 0.5 h | The neighbour tells their situation in 1-2 bubbles + a note in the journal's "Szomszédok" page. Once per day. Relationship +3. |
| **Segítek neki** (Help) | either partner | the EDU-3 action's hours | The partner and the neighbour do the wished EDU-3 action on the neighbour's plot together (e.g. collect fruit, mow in a mosaic). The plot's state changes as in EDU-3. Relationship +10, moodlet "Segítettünk egymásnak" +8 (6 h) for both. |
| **Meghívom a programba** (Invite to a scheme) | switch O1: A = Green Office partner only; B = either | 1 h | Invite to a real District XII scheme: fence grant (FAUNA-004) or "Kertemben a természet" (FLORA-021). Accept chance from relationship and traits (§4). If accepted, the neighbour keeps doing the linked EDU-3 action on their own plot for the rest of the episode and the next. |
| (existing socials) | | | Chat, joke, invite in etc. stay as they are. |

**Remember:** every Ask, Help, Invite and its answer is stored per neighbour. In the next episode (20 years later) the neighbour
greets the couple with one bubble that refers to the most recent stored event ("Emlékszel, amikor együtt szedtük a gyümölcsöt?"),
and accepted schemes have left their trace on that plot (state carried over). Ageing: the neighbour's model and name stay; age is
shown on hover as +20 years per episode. Who moves away is not modelled (no card).

## 3. Situations (seed, in the data file)

| id | Situation (for the student) | Wish | Pulls against | Cards |
|---|---|---|---|---|
| `heat_night` | Older, trait Heat-sensitive: "Alig alszom, éjjel sem hűl le." Hover on their window shows the expected tropical nights per year for the episode's 30-year period ("Évente várható trópusi éjszakák: N", CLIM-2), a fixed climate value, not a weather roll. | a cool place: Invite in (existing social) on the heatwave day; later, shade (trees, next request) | none | SSP-004, HEAT-007 |
| `boar_garden` | Has a vegetable patch: "Megint feltúrták a vaddisznók a veteményest." | fewer boar visits: Help collect fruit on the next plot, or the fence grant | `fruit_tree` | FAUNA-006, FAUNA-015, FAUNA-004 |
| `fruit_tree` | Has a plum tree; fallen fruit lies under it: "Majd összeszedem egyszer." | none (indifferent). No scheme: after one Help and relationship ≥ 40 (Friend) they keep collecting the fruit themselves (game convention). Owns the pet bowl of EDU-3 §2.3. | `boar_garden` | FAUNA-006 |
| `tidy_strip` | Trait Neat: "Bezzeg régen rendes rövid volt itt a fű." | the strip mown short (EDU-3 mow all) | flowers on the strip (EDU-3 2.1) | INSECT-002, INSECT-003 |
| `paved_yard` | Paved yard: storm water runs to the pavement in the storm (EDU-3 2.2). "Minden zápornál folyik ki a víz az utcára." | a barrel or unsealing; Invite to "Kertemben a természet" | none | HOME-017, FLORA-021 |

Fictional residents say these lines; no line states an ecological fact or number without the card id on the hover (NS-3). Real
politicians never appear in EDU-2 (CHARTER 6a). Hungarian lines are drafts for a native check by Reality & species.

## 4. Rules (game conventions, values in the data file)

- **Assignment:** at new game, the 5 situations go to 5 neighbours with a seeded draw, respecting trait requirements (`heat_night`
  needs Heat-sensitive, `tidy_strip` needs Neat; add the trait if no neighbour has it). Names and gender follow USER-008.
- **Accept chance** for Invite: `base + relWeight × relationship/100 + traitBonus`, clamped 0.05-0.95 (game balance; e.g. Neat
  −0.2 for "Kertemben a természet", Green-thumb +0.2). Refusal: one bubble, relationship unchanged, can ask again next day.
- **Wish fulfilled:** when the world state matches the wish (e.g. no attractant on the plot next to `boar_garden` for a day), the
  neighbour gets moodlet "Végre!" +10 (until the state changes) and relationship +5 once per episode.
- **Wish broken:** when the player does the opposite on a plot they can see (e.g. leaves the strip unmown next to `tidy_strip`), that
  neighbour gets moodlet "Bosszant" −6 (while the state lasts). This is a reaction of a fictional person, not an ecological claim.
- **Journal "Szomszédok" page:** lists only what neighbours said, in their words, with the date. No checklist, no ticks, no count of
  helped neighbours (O3 = A). Switch O3 = B: wishes also appear in an objectives list with a done mark.

## 5. Data format: `team/mechanics-npc/neighbour_situations.json`

`situations[]`: `id`, `requiresTrait`, `lines_hu{ask[], help_done[], invite_yes[], invite_no[], remember[], wish_met[],
wish_broken[]}`, `wish{interactionId (from EDU-3), targetPlot: self|next|street, condition}`, `conflictsWith[]`, `scheme`
(fence_grant | kertemben | null), `cards[]`, `hoverReadout` (optional: a CLIM/NS quantity and its card id). `balance{}`:
relationship deltas, moodlet values and durations, accept-chance terms, each with `"source": "game balance"`. `switches{O1,O3}`.
Seed file with the 5 situations of §3 is part of this request.

## 6. Implementation notes
- Extend `InteractionMenu`/`InteractionLibrary` with the three actions; reuse `RelationshipService`, `MoodletCatalog`,
  `ConversationEngine` bubbles for the lines (Hungarian, CHARTER). Help queues the EDU-3 action with the neighbour as a second actor.
- Memory: a small per-neighbour list (episode, day, action, result) saved with the game; only the last event is used for greetings.
- Missing or broken data file: one warning, neighbours behave as today. No crash.
- Code reuse: ask the Code-reuse scout first (dialogue libraries were judged not needed on 2026-11-25; confirm).

## 7. Acceptance tests

EditMode:
1. **Assignment:** with a fixed seed, exactly 5 neighbours get a situation, each situation once, trait requirements met.
2. **Ask:** first Ask shows an `ask` line and adds a journal note; a second Ask the same day is not offered; relationship +3 once.
3. **Help:** Help on `boar_garden` queues the EDU-3 fruit-collection action on the next plot with two actors; afterwards that
   plot has 0 fruit attractants and relationship is +10.
4. **Invite:** accept chance stays in 0.05-0.95; with O1 = A only the Green Office partner sees the action; an accepted invite keeps
   the linked action active on that plot into the next episode (save → next episode → load).
5. **Conflict:** mowing all next to `tidy_strip` gives its owner "Végre!"; leaving it unmown gives "Bosszant"; the flower state of
   the strip follows EDU-3 regardless.
6. **Remember:** after a Help in episode N, the first meeting in episode N+1 shows a `remember` line.
7. **No instruction, no score:** EDU-1 forbidden-word test over all `lines_hu`; the journal UI has no count, tick or total (O3 = A).
8. **Traceability:** every situation with a `hoverReadout` names an existing card id.

PlayMode:
9. New game: Ask all 5 situation neighbours; journal shows 5 notes in their words.
10. Help `boar_garden`, then compare boar visits on the two plots over 3 seeded nights with and without the help (EDU-3 test 11).
11. Episode switch: greeting bubble refers to the earlier help; the invited neighbour's plot keeps its state.
12. Screenshots of an Ask bubble, the Invite menu and the journal page into `docs/edu/visual/round-<n>/`.

## 8. Open dependencies
- O1 (who can invite), O3 (journal vs objectives list): switches in the data.
- Hungarian line check: Reality & species (or Art & visual QA's Hungarian reviewer).
- Shade wish for `heat_night` waits for the tree request (gap G1).

## 9. Logic review
Free reviewer Nemotron 3 Ultra (`--role reviewer`), 2026-12-08, EDU-2 and EDU-3 together: PASS WITH FIXES, 6 findings (P2-P3).
Applied: `fruit_tree` has no scheme, keeps collecting after Help + Friend (P2); `heat_night` hover shows the episode's fixed
CLIM-2 value, not a yearly roll (P2); pet bowl owned by `fruit_tree` (P3). Checked, no change: trait accept terms already sit in
`balance{}` with `"source": "game balance"` (P3).
