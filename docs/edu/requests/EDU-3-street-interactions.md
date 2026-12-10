# EDU-3 (street interactions, ecology first): request to the build session

**State:** READY FOR TEST DESIGN AND BUILD (2026-11-26), DRAFT rules (logic review after 2026-11-27 00:00 UTC; changes from it
will be listed in §9). Owner choices O1-O3 (`docs/edu/GAME_SPINE.md`) are **switches** in the data, not blockers.
**O1 decided (owner, 2026-12-08): A, split roles** (only the Green Office partner opens grant calls and invites to schemes).
**Owner request:** USER-004 ("other than NPCs there is no real interaction").
**Implementation owner:** HL · Build. Only the build session touches `Assets/`.
**Rules:** `docs/edu/MECHANICS.md` NS-1…NS-3 (number vs state), EV-1…EV-3 (evidence level), GAME_SPINE §3, §7a.
**Evidence:** INSECT-002, INSECT-003, INSECT-004, INSECT-015, HOME-008 (mowing); HOME-017, HOME-021, WATER-014, SSP-011
(rainwater); FAUNA-006, FAUNA-015, FAUNA-004, HOME-002 (boar); FLORA-021 (garden recognition).
**Data:** `team/mechanics-street/street_interactions.json` (owned by HL · Mechanics; this request defines its format).
Written by HL · Mechanics, 2026-11-26.

## 1. What the student sees

Three things on the couple's plot (the strip of garden and yard of Böszörményi út 16) and on 2-4 neighbour plots become
clickable: **the grass strip, the yard surface and roof gutter, and the things that draw boar** (fallen fruit, green waste,
pet bowl). Clicking one with a household member selected opens the usual radial menu with the actions in §2. What the action
does is shown by the world changing (grass height, flowers and insects, water on the paving, a barrel filling, boar tracks), not
by text. No action is labelled good or bad, no "recommended" tag, no green tick (CHARTER 1.3).

## 1a. Where the actions live (decision, 2026-12-10, after Reality's plot check)

Reality found (`team/reality/street_plots_world.json`) that none of the four houses has a front garden: they stand at the
pavement with shops; in front there are only public street-tree pits and, at No. 16, a hedge bed of at most 26.3 m² (estimate);
back yards are not recorded; a fenced community garden of 2,502 m² (OSM way 1279706622, mapped) lies behind No. 18.
Decision, so nothing is placed on open pavement and nothing is invented as fact:

| Action group | Where | Area Build uses | Evidence status shown on hover |
|---|---|---|---|
| Mowing (2.1), boar attractants (2.3), Kertemben recognition (3) | **the community garden behind No. 18**: one parcel per household (4) + a shared meadow | OSM polygon; parcels 4 × 120 m² along the fence, the rest shared meadow (game layout) | "közösségi kert (OSM)"; parcel split = game layout |
| Rain barrel and roof water (2.2) | **No. 16's back yard**, under one downpipe | roof share 40 m² of the 372 m² roof (game); barrel 300 L (HOME-021) | roof share "becslés" (estimate) |
| Yard surface and unsealing (2.2) | **No. 16's back yard** (exists behind the building; size and surface not recorded) | 60 m² asphalt at start (game placeholder) | "az udvar mérete és burkolata nincs feljegyezve" |
| Looking, leaf collection (later), tree-pit enlarging (Green Office, later) | **street-tree pits and the hedge bed in front of No. 16** | world.json tree positions; hedge-bed polygon 26.3 m² | pits: public land (FŐKERT); hedge bed: estimate |

Why this is fun and honest: the community garden is a real, mapped place where the four households meet, so the
neighbour conflicts of EDU-2 (vegetables vs fallen fruit, tidy vs flowering strip) play out side by side; the back yard keeps the
household's own water puzzle; the front stays public, which is where the Green Office partner acts. Whether a community-garden
parcel qualifies for "Kertemben a természet" is not stated by FLORA-021; the game treats the parcel as the household's garden
(game convention, shown on the voucher letter as "a közösségi kert parcellája"). The 40 m² roof share makes one 10 mm storm
give 400 L, so the 300 L barrel overflows by 100 L unless it was emptied: the puzzle of §2.2.
Data: `locations` block in `team/mechanics-street/street_interactions.json`.

## 2. The three interactions

### 2.1 Mowing the grass strip
- **Actions:** "Lenyírom az egészet" (mow all), "Mozaikosan nyírom" (mow about 30 %, leave the rest), "Most nem nyírom" (leave it).
  Mow all and mosaic take 1 game hour; leaving it takes none.
- **State:** `flowering` and `visitors`, each `kevés / néhány / sok` (few / some / many) (NS-2). Target by regime: mow all → kevés;
  mosaic → néhány; mowed 1-2 times a year or less → sok. Direction only: less mowing gives more flowering plants and flower visitors
  (INSECT-002, L1; HOME-008 and INSECT-015, L2; INSECT-004, L5). The mosaic regime is District XII's own practice (INSECT-003, L1).
- **Puzzle rules:** the state moves at most one step per played day towards the target (NS-2 convention). Mowing everything drops it
  to `kevés` at once (cutting removes flowers immediately; this is the physical act, not an effect size). Visitors are shown only
  on days whose season has flowering for that strip (season data from Reality's ecology pack; until it exists: spring days and
  the July summer day yes, autumn no; HOME-008/INSECT-015 report the August difference fading in drought). The regime carries over to the next episode.
- **Street trees in flower (ecology pack, decided 2026-11-26):** every species whose `pollinators.cards` is non-empty in
  `team/reality/ecology_pack_v1.json` shows `visitors` = `néhány` while flowering, **including fehér akác** (the pack's "many" is
  changed to "some": SPC-009 ranks honey production, not visitors per tree, so no card supports ranking one species above
  another; NS-2, EV-3). Species with `null` show no visitor state. Tree visitor states are fixed (no player action changes them).
- **Visible:** grass height (3 steps), flower heads (3 densities), insect particles near flowers (3 densities); hover on the strip
  shows the state words and card ids.

### 2.2 Rainwater: barrel and yard surface
- **Actions:** "Esővizes hordót teszek az ereszcsatorna alá" (put a 300 L rain barrel under the gutter; HOME-021) for a price
  (§4); "Felbontom a burkolatot" (unseal the paved part of the yard: change surface type) for a price and 3 game hours.
- **Numbers (NS-1):** runoff share by surface: asphalt/concrete 0.85 (HOME-017 range 0.80-0.90), paving stones on sand 0.7,
  stabilised gravel 0.3, grass-grid pavers 0.1 (WATER-014), unpaved/grass 0.10-0.15 (HOME-017, use 0.125). The unsealing action
  offers gravel and grass-grid only.
- **The storm:** on the summer heatwave day of each episode, one storm of 10 mm falls at 17:00. Both are game choices for pacing,
  labelled so in the data: 10 mm is the threshold of the heavy-rain days counted in SSP-011, and no card links heavy rain to
  heatwave days. Runoff from the yard = 10 mm × yard area (m², from the
  world data) × runoff share, in litres. Roof water goes to the barrel first (roof area under that gutter × 10 mm, capped at 300 L),
  the rest to the drain.
- **Visible:** water sheet on paving and a flow arrow to the street drain during the storm; barrel fill level; after the storm a
  small readout on hover: "A csatornába folyt: N liter · Hordóban: M liter" with card ids. No claim about flooding or damage (no card).
- **Puzzle rules:** the barrel is full after one storm unless the water is used: a "Meglocsolom a kertet a hordóból" (water the
  garden from the barrel) action empties it (1 game hour). Using it has no ecological effect in this request (no card yet); it only
  frees capacity for the next storm and counts for the garden recognition (§3).

### 2.3 Boar attractants
- **Actions:** "Összeszedem a lehullott gyümölcsöt" (collect fallen fruit), "Elviszem a zöldhulladékot" (remove green waste),
  "Beviszem a tálat" (take the pet bowl in), 0.5-1 game hour each; with O1 = A, the Green Office partner can also open the
  fence-grant call (§3).
- **Attractant list:** only items named by FAUNA-006 (green waste, pet food left outside, fallen fruit, vegetable patches, garden
  ponds, pools, flower beds, irrigated lawns, abandoned plots). This request uses three: fallen fruit, green waste, pet food.
  Fruit and green waste reappear each spring and autumn day; the pet bowl belongs to the `fruit_tree` neighbour (EDU-2) and reappears each spring and autumn day until that
  neighbour keeps collecting (EDU-2 §3).
- **State:** boar visits per plot `kevés / néhány / sok` (NS-2). Each night after a spring or autumn day, a visit chance per plot
  rises with each attractant on that plot and its two neighbours and falls behind a fence (FAUNA-006, L1). Base chance and step
  are game balance in the data file (`visitChanceBase`, `visitChancePerAttractant`, `fenceFactor`), not evidence values. The
  present shows the real removal total ("206-207 vaddisznót fogtak be 2025 novembere óta", FAUNA-010) on hover of a trap sign only.
- **Visible:** next morning, rooted turf patches and a bent fence section on visited plots (the two most reported damage types,
  FAUNA-015, L2). No boar population number anywhere (NS-2).
- **Not allowed:** a "feed the boar" action does not exist (feeding wild animals is banned in District XII, HOME-002).

## 3. Rewards that come from the world (FLORA-021, FAUNA-004)

- **"Kertemben a természet" recognition:** offered once per episode on the autumn day for a plot of at least 50 m² of natural
  soil. The scheme judges seven criteria including plant and animal diversity and keeping rainwater on site (FLORA-021); the
  game checks the three it models: `flowering` ≥ néhány, `visitors` ≥ néhány, and rainwater kept on site in that episode (barrel used
  or yard runoff share ≤ 0.3). 1 criterion → none, 2 → 25,000 Ft, 3 → 50,000 Ft voucher; the 100,000 Ft tier is not given because
  the game does not model the other criteria (FLORA-021 amounts; the mapping is a game convention).
- **Fence grant:** up to 500,000 Ft per property from a 23 M Ft envelope (FAUNA-004; V1 [01:43:59]). Switch O1: A = the Green Office
  partner opens the call on a spring day, after which household and neighbours can apply; B = any household member applies. A
  fenced plot uses `fenceFactor`.
- Neither is announced as a goal. The voucher arrives as a letter in the home mailbox on the autumn evening (O3 = A); with O3 = B
  it also appears in an objectives list.

## 4. Prices and time (game balance, GAME_SPINE §7a; values in the data file)

Barrel 15,000 Ft; unsealing per 10 m²: gravel 25,000 Ft, grass-grid 40,000 Ft; all other actions free. Times as in §2. Prices are
not evidence values and show no card id. Money never goes below 0.

## 5. Data format: `team/mechanics-street/street_interactions.json`

One object per interaction: `id`, `targetKind` (grass_strip | yard_surface | gutter | attractant), `actions[]` (`id`,
`label_hu`, `hours`, `priceFt`, `requiresRole` for switch O1), `state` (name, values, target per regime), `numbers[]` (name, value,
range, unit, `cardId`, `level`), `cards[]`, `balance{}` (game values with `"source": "game balance"`), `switches{O1,O2,O3}`.
Every number that can reach the screen carries `cardId` and `level` (NS-3, EV-1); balance values carry none and never reach the
screen except prices.

## 6. Implementation notes
- Reuse the smart-object system (`SmartObjectRegistry`, `InteractionMenu`, `InteractionLibrary`): each target is a smart object
  advertising the actions; actions consume game hours through the existing action queue.
- Plot ownership and areas come from the world data; if a plot has no area, it logs once and uses no runoff readout.
- States save and load with the game and carry over between episodes.
- Hover on a target reuses the EDU-1 card (state words + card ids).
- Code reuse: ask the Code-reuse scout before building (`team/code-reuse/SHELF.md`); no new library expected.

## 7. Acceptance tests

EditMode:
1. **Data check:** every `numbers[]` entry has a `cardId` that exists in `research/cards/` or `team/reality/species/` and a level;
   runoff shares are inside their card ranges (0.80-0.90, 0.7, 0.3, 0.1, 0.10-0.15).
2. **Mowing state:** from `kevés`, leaving the strip for 2 days reaches `sok` in exactly 2 steps; mow all from `sok` gives `kevés`
   the same day; mosaic converges to `néhány`; autumn days show no visitors.
3. **Runoff:** a 50 m² asphalt yard gives 425 L; after grass-grid unsealing 50 L; a 20 m² roof fills the barrel to 200 L; a 40 m²
   roof caps at 300 L with 100 L to the drain.
4. **Boar chance:** with all attractants removed on a plot and its neighbours, the chance equals `visitChanceBase`; each attractant
   adds `visitChancePerAttractant`; a fence multiplies by `fenceFactor`; no code path outputs a population number.
5. **Recognition:** 0-1 criteria → no voucher; 2 → 25,000 Ft; 3 → 50,000 Ft; never 100,000 Ft; plot < 50 m² → never.
6. **Forbidden words:** EDU-1 test 4 runs over all `label_hu` strings and hover strings.
7. **Money floor:** a purchase with insufficient money is refused; money never < 0.
8. **No feeding:** no action id or label offers to feed animals.

PlayMode:
9. Mow all, then leave the strip two days: grass and flower visuals change by step; hover shows the state and card ids.
10. Heatwave day 17:00 storm on the paved yard: water sheet and flow to the drain; barrel fills; hover readout litres match test 3.
11. Leave fallen fruit on the neighbour's plot: over several nights the couple's plot shows rooting more often than with the fruit
    collected (seeded run, compare counts).
12. Screenshots of the three targets before/after into `docs/edu/visual/round-<n>/`.

## 8. Not in this request
Trees (needs gap G1: shade by tree age), tree of heaven (needs owner answer Q9), leaf miner (next request).

## 9. Logic review
Free reviewer Nemotron 3 Ultra (`--role reviewer`), 2026-12-08, with EDU-2: PASS WITH FIXES. Applied here: storm timing and
size labelled as game choices (P3); visitor season placeholder limited to spring + July (P3); pet bowl owner defined (P3).
Build note: EDU-3 phases A/B were built before these fixes; only the pet-bowl owner changes behaviour (data: `petBowlOwner`).
Second pass 2026-12-10 (Nemotron 3 Ultra), §1a locations + EDU-4 + TREE-1/2: PASS WITH FIXES; the one fix was in TREE-1
(full-shade threshold labelled a game convention); §1a and EDU-4 needed no change.
