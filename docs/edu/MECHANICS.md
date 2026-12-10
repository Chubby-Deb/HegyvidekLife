# Hegyvidék Life: mechanic rules (educational layer)

Owner of this file: HL · Mechanics. Every rule cites its evidence. A rule that would depend on an unanswered question
in `docs/edu/QUESTIONS.md` (Q1–Q9) is not written here until the owner answers it.

## PROV: every invented value says so (owner, 2026-12-10, with the Q7 answer; applies to all rules)

**PROV-1 Source notes.** Every rule or data value that is not taken straight from a card carries a short "Source notes" block
with two parts: **Used from the literature** (card ids, what each card says, and how the rule uses it) and **Invented here**
(each game value or convention, why it was needed, and how it was chosen). In data files the same goes into a `provenance`
field next to the value. Owner, 2026-12-10: "add a few clear notes to explain what original literature was used and how and what
was invented here and how. Save this instruction to follow with all ecological data that needs to be invented in any way."

## SP: street species (backlog A7, request `docs/edu/requests/EDU-1-species-hover.md`)

**SP-1 Hover card.** Pointing at a street tree, a plant or an animal object shows its Hungarian name, scientific name,
status and up to 60 words of facts. Every sentence carries the id of the card it comes from (A3 cards, text from A4). The
card has no instructions and no good/bad labels or colours (CHARTER §1.3).
Evidence: the species and their presence come from `team/reality/species/street_inventory.json` (A1) and
`street_fauna.json` (A2); facts come from A3 cards only.

**SP-2 Species on a position.** A street tree shows a species only if a source with confidence `medium` or `high` places
that species at that spot and no later recorded event contradicts it. `low` rows never place a species. Otherwise it shows
the "not recorded" card, which states the documented history of the row: mostly fehér akác before 2022; replacement with
hárs, japánakác and kőris planned in 2022 (Hegyvidék újság 2022-03-10); ezüsthárs planting announced in November 2022
(MIN-014). District-level lists (MIN-012) do not place species on this street. No random, proportional or "most likely"
assignment. Linked species come only from `street_fauna.json` `links` with confidence `medium`/`high`.
Because about 30 trees were felled in 2022, only photos taken after May 2022 can place a species. The model's street trees
are generated stand-ins at regular spacing, so an assignment means "the real tree seen at this spot in the photo is X",
not a surveyed individual. A card never names a rank finer than the source: a genus-level identification ("Tilia sp.")
shows a genus entry, never a species entry.
As of 2026-11-26 (`team/reality/species/tree_positions.json`, KartaView photos of 2026-05-09, all `medium`): fehér akác
at tree 40, kőris (genus) at tree 45 and hárs (genus) at tree 42. The other 91 show the "not recorded" card.

**SP-3 Seen-species journal.** The first time a species card stays open for 1 s, the species is added to a list in the
order found. No score, count, total, badge or reward. (The 1 s is a UI threshold, not an evidence value.)
Source notes (PROV-1): used from the literature: none (a UI rule). Invented here: the 1 s threshold, so a pointer passing over a
tree does not count as looking.

## CLIM: climate path across episodes (owner answers Q1 and Q2, 2026-11-26)

**Status: APPROVED after logic review (2026-12-08).** Free reviewer Nemotron 3 Ultra (`call_model.py --role reviewer`): 1 P1 (GO-4 did not use GOV-011 as Q5 asks: fixed), 1 P2 (CLIM-2 frost-day wording: fixed), 1 P3 (keep the note on the discarded CLIM-1 method: kept as audit trail).

Episodes: present, 2040, 2060, 2080 (CHARTER §1.6). The future episodes use the 30-year windows centred on them:
District XII (KLIMADAT, SSP-001…006) 2026-2055 / 2046-2075 / 2066-2095; Western and Central Europe (IPCC AR6 region WCE,
SSP-019…022) 2031-2050 / 2051-2070 / 2071-2090. Every climate parameter stores its value, unit, card id and evidence level.

**CLIM-1 Temperatures per path.** Annual and summer (June-August) mean temperature come from the District XII four-run
minimum, median and maximum of the window (annual SSP-001, summer SSP-002), placed by path the same way as CLIM-2:
SSP2-4.5 = median; SSP1-2.6 = midpoint of minimum and median; SSP5-8.5 = midpoint of median and maximum. Data label:
"position chosen by the game, ordering from L5 (SSP-019…022)". Owner decision CLIM-O1, 2026-11-26: "Local range for
temperatures too". (The first draft added the Western/Central Europe change to the District XII baseline as the Q1 answer
proposed; that gave values above the highest District XII run in 9 of 18 cells, so the owner chose the local range.)

| °C (SSP1-2.6 / SSP2-4.5 / SSP5-8.5) | 1991-2020 | 2040 | 2060 | 2080 |
|---|---|---|---|---|
| Annual mean (SSP-001) | 10.3 | 10.8 / 11.0 / 11.2 | 11.1 / 11.7 / 12.1 | 11.6 / 12.3 / 12.8 |
| District XII 4-run range | | 10.61-11.33 | 10.47-12.51 | 10.85-13.37 |
| Summer mean (SSP-002) | 20.3 | 20.5 / 20.8 / 21.0 | 20.8 / 21.5 / 21.8 | 21.3 / 21.9 / 22.6 |
| District XII 4-run range | | 20.31-21.17 | 20.15-22.14 | 20.59-23.24 |

Every value is inside the District XII range by construction, and each path warms from episode to episode. The ordering of
the paths (SSP1-2.6 < SSP2-4.5 < SSP5-8.5) comes from SSP-019…022, not from the local runs, whose minimum is not necessarily
the low-emission run (SSP-001 notes). The local runs may understate warming (SSP-026; observed warming ahead of the model
median, SSP-007, SSP-002 notes); the game does not correct for this (EV-2).

**CLIM-2 Day counts per path.** Hot days (Tmax ≥ 30 °C, SSP-003), tropical nights (Tmin > 20 °C, SSP-004), heatwave days
(daily mean ≥ 25 °C, SSP-005) and frost days (Tmin < 0 °C, SSP-006) come from the District XII four-run minimum, median and
maximum of the window. SSP2-4.5 = median; SSP1-2.6 = midpoint of minimum and median; SSP5-8.5 = midpoint of median and
maximum. For frost days, which fall with warming: SSP1-2.6 = midpoint of maximum and median; SSP2-4.5 = median;
SSP5-8.5 = midpoint of minimum and median. Data label: "position chosen by the game, ordering
from L5 (SSP-019…022)". No source gives the local split, and the four-run minimum is not necessarily the low-emission run
(SSP-001 notes).
Source notes (PROV-1) for CLIM-1 and CLIM-2: used from the literature: District XII four-run minimum, median and maximum per
30-year window (SSP-001…006, quotes); the ordering SSP1-2.6 < SSP2-4.5 < SSP5-8.5 (SSP-019…022). Invented here: placing the
low and high paths at the midpoints between minimum/maximum and median (no source gives the local split; midpoints keep the paths
inside the range and evenly ordered); rounding days to whole numbers.

| Days a year (SSP1-2.6 / SSP2-4.5 / SSP5-8.5) | 1991-2020 | 2040 | 2060 | 2080 |
|---|---|---|---|---|
| Hot days (SSP-003) | 19 | 20 / 23 / 25 | 22 / 27 / 30 | 26 / 32 / 36 |
| Tropical nights (SSP-004) | 3 | 9 / 10 / 11 | 11 / 15 / 18 | 15 / 19 / 27 |
| Heatwave days (SSP-005) | 8 | 13 / 14 / 16 | 15 / 19 / 22 | 18 / 23 / 29 |
| Frost days (SSP-006) | 90 | 80 / 74 / 69 | 75 / 64 / 55 | 68 / 52 / 46 |

Rounded to whole days. Each path rises (frost: falls) from episode to episode. Observed District XII hot days for 1996-2025
are 21.9 (SSP-007), above the SSP1-2.6 value for 2040; how the present episode is calibrated is Q8 (not answered), so no
rule here compares the present with the futures.

**CLIM-3 The path changes only between episodes.** At the start of the 2040, 2060 and 2080 episodes the path (SSP1-2.6,
SSP2-4.5 or SSP5-8.5) is set from the player's choices summed over all earlier episodes. Within an episode the CLIM-1 and
CLIM-2 values are fixed. Which choices count, and by how much, is not defined here: it needs a rule built on cards (open
point CLIM-O2). One household or one district does not change regional climate by itself (Q2); the path stands for the
direction the wider society takes, not for an effect of the player's street.

**CLIM-4 Small differences stay small.** The 2040 episode uses the CLIM-1/CLIM-2 values unchanged: the three paths differ by
at most 0.4 °C (annual) and 0.5 °C (summer) and 5 hot days. The game adds no effect, event or visual that widens the
gap between paths beyond these values. The paths separate mainly by 2080 (annual 11.6 to 12.8 °C, hot days 26 to 36).

**CLIM-5 Choices inside an episode act on local quantities only.** Within an episode the player's choices change only local
quantities: shade and felt heat (HEAT-006, HEAT-007), rain runoff and storage (WATER-014, HOME-017, WATER-001…003,
WATER-009), tropical nights through green share (AGM5-014), flowers and flower visitors (INSECT-002, INSECT-004) and boar
visits (FAUNA-006, FAUNA-015). How each is simulated follows NS-1…NS-3. No in-episode choice changes a CLIM-1 or CLIM-2 value.

Open points:
- **CLIM-O1:** resolved by the owner on 2026-11-26: local range for temperatures too (CLIM-1).
- **CLIM-O2:** the choice → path rule (CLIM-3) needs a card-based list of choices and their weights; not part of Q1-Q3.
- **CLIM-O3:** resolved with CLIM-O1: temperatures and day counts now come from the same District XII runs.

## NS: what is simulated as a number and what as a state (owner answer Q3, 2026-11-26)

**Status: APPROVED after logic review (2026-12-08)**, see the CLIM status line.

**NS-1 Numbers only where a card gives a bounded local value.** These quantities are simulated with numbers inside the card
range, each parameter storing card id and evidence level:
- felt heat under a tree crown, sun vs under one large tree: median PET (felt temperature) −9.3 °C, mean radiant
  temperature about −20 to −22 °C, air temperature only −0.5 °C (HEAT-007, L4: Szeged, one japánakác, five days May-June 2015);
- share of sunlight passing a crown, by species: medians 0.04-0.21 (HEAT-006, L4: Szeged, single adult trees);
- runoff coefficient (share of rain that runs off) by surface: asphalt/concrete 0.80-0.90, unpaved 0.10-0.15 (HOME-017,
  L2); paving stones on sand 0.7, pavers with over 15 % joints 0.6, stabilised gravel 0.3, grass-grid pavers 0.1
  (WATER-014, L2);
- storage volumes: rain barrel 300 L (WATER-009), rain garden about 65 m³ (WATER-001), extensive green roof about 16 m³ per
  500 m² (WATER-002), underground cisterns/storage 20 and 30 m³ (WATER-003), all L1, District XII;
- tropical nights from green share (district scale, April-October, HungaroMet model for 2045): green share raised 40→70 %
  with trees −3.9 nights; green share cut to 10 % without trees +6.8 to +7.9 nights (AGM5-014, L1). Only these two published
  cases are used (scenarios as described in AGM5-012/013); no in-between value is interpolated, and one garden does not move the district green share.
A value outside its card range, or scaled from another place without a card that gives the scaling, is not used.

**NS-2 States where no local number exists.** Street-level air temperature differences, the wild boar population, and insect
or flower-visitor counts per garden have no local number (EVIDENCE §2, §5, §6). They are shown as coarse states ("kevés /
néhány / sok": few / some / many) with no number on screen. The direction of a state change follows the cards only:
- more flowering plants and flower visitors where mowing is reduced or bee pasture is sown (INSECT-002, L1; INSECT-004, L5);
- boar visits rise with the listed attractants (green waste, pet food left out, fallen fruit, vegetable patches, ponds,
  pools, flower beds, irrigated lawns, abandoned plots) and fall when they are removed (FAUNA-006, L1); fence damage and
  rooting are the most reported damage types (FAUNA-015, L2).
Because no card gives an effect size, one player action moves a state by at most one step (a game convention, not an
evidence value).
Source notes (PROV-1): used from the literature: the direction of each state change (INSECT-002, INSECT-004, FAUNA-006, FAUNA-015).
Invented here: three state words (kevés / néhány / sok) and the one-step-per-action limit, because no card gives an effect size.

**NS-3 No number on screen without a card.** Every number the student sees (climate value, day count, PET, runoff share,
volume) comes from CLIM-1, CLIM-2 or NS-1 and can show its card id. NS-2 states never show a number.
NS-1's L4 Szeged values (HEAT-006, HEAT-007) are allowed by EV-1: no District XII or Budapest value exists for them.

## EV: which evidence level a parameter may use (owner answer Q4, 2026-11-26)

**Status: APPROVED after logic review (2026-12-08)**, see the CLIM status line.

**EV-1 First level that has data.** A parameter takes its value from the most local evidence level that has one, in the
CHARTER §1 item 4 order (L1 District XII → L2 Budapest → L3 Central Hungary → L4 Hungary → L5 Central Europe; the cards use the AR6 Western and Central Europe region as L5). Every parameter stores its evidence level
and card id next to its value, so the source line on screen (NS-3) can show both. Examples already in use: tree shade by
species and felt heat (HEAT-006/007, L4 Szeged), the ordering of the three SSP paths (SSP-019…022, L5, used by CLIM-1 and CLIM-2).

**EV-2 No scaling without a card.** A value from another place is used as it is. It is not scaled, adjusted or converted
to Budapest or District XII unless a card gives that scaling. CLIM-1 and CLIM-2 use the District XII values
as they are and take only the ordering of the paths from the European cards.

**EV-3 Direction-only evidence changes direction only.** Where the cards give only the direction of an effect, with no size
(for example INSECT-002 flowering plants and pollinators on bee pastures; FAUNA-006 boar attractants), the mechanic changes
the direction of a state (NS-2) and never sets a number from it.

## GO: substantive and performative commitments in the Green Office simulation (owner answer Q5, 2026-11-26)

**Status: APPROVED after logic review (2026-12-08)**, see the CLIM status line.

**GO-1 Classification.** A statement is SUBSTANTIVE if it names at least one of: a budget amount, a deadline, or a
responsible body or person; otherwise it is PERFORMATIVE (CHARTER §1 6a; the classification already applied in EVIDENCE §11).
Tone, speaker and topic are not used. A motion that was voted down (for example V1 [02:04:03], V2 [04:58:21] in EVIDENCE §11)
creates nothing, whatever it named.

**GO-2 A performative statement changes nothing in the world.** It appears only as a verbatim quote with its session and
timestamp (owner, Q5). Before a quote is shown with a real name, it is checked against the video or the minutes
(jegyzőkönyv) (EVIDENCE §11; CHARTER §1). The paraphrased "quotes" of the Antigravity policy notes are never used
(EVIDENCE §11).

**GO-3 A substantive commitment schedules a change.** An adopted substantive commitment creates one scheduled change in the
world, with only the budget, date and responsible body it stated; anything it did not state is not shown and not invented.
Example: the boar-fence grant, at most 500,000 Ft per property from a 23 M Ft envelope (V1 [01:43:59], FAUNA-004).

**GO-4 Delivery is uncertain (GOV-017 and GOV-011, as the Q5 answer asks).** Whether a scheduled change shows up on the
street is drawn from the delivery record that matches the kind of commitment (EV-1: the most local record for that kind):
- **Council and city budget commitments** (grants, procurements, budget lines; e.g. the fence grant): the Budapest
  participatory-budget tracker (GOV-017, L2). Of 80 winning ideas, completed share by cycle as counted in 2026: 2020/21 13 of 15,
  2021/22 15 of 18, 2022/23 8 of 18, 2023/24 0 of 13, 2024/25 0 of 16; 2 of 80 could not be implemented. So such a change is
  never delivered within its first two years, a little under half (8 of 18) after about three, most after four to five; about
  1 in 40 never is.
- **Measures of an adaptation or climate plan** (the district's SECAP-type actions, GOV-004): no Budapest or District XII
  record exists, so the Covenant of Mayors record applies (GOV-011, L5): at the next episode 12 % are delivered, 40 % are
  under way (shown as started, not finished) and 38 % have not started; the remaining 10 % are treated as not delivered
  (derived: the card gives only those three shares).
A stated deadline does not change these odds (no card links deadlines to delivery; Böszörményi út's timetable already slipped,
V1 [04:10:47]).
Source notes (PROV-1): used from the literature: GOV-017 completed shares by cycle age; GOV-011 shares (12 % completed, 40 %
ongoing, 38 % not started). Invented here: treating the missing 10 % of GOV-011 as not delivered; applying GOV-011 at the next
episode (the card gives no age); reading GOV-017 cycle ages as years since adoption.

**GO-5 The student is not told which is which.** No label, colour or score marks a statement as substantive or performative.
The student sees announcements and, later, what does or does not appear on the street.

Open points:
- **GO-O1:** GOV-017 measures participatory-budget winners, not Green Office commitments; it is the closest Budapest-level
  delivery record on the cards. A District XII delivery record would replace it (EV-1).
- **GO-O2:** the delivery shares by age are read from one snapshot of a live tracker (GOV-017 notes); the card date is the
  reference.

## BUD: the Green Office budget (owner answer Q6, sharpened suggestion, 2026-12-08)

**BUD-1 One partial yearly envelope.** The Green Office has one yearly budget, the same in every episode, built only from
card-backed lines and labelled "részleges, nyilvános forrásokból" (partial, from public sources):
- the 2026 wildlife lines, 45 M Ft: fence grant 23 + wildlife count 4 + deterrent devices 4 + camera traps 9 + other equipment and
  vehicles 5 (FAUNA-004, L1);
- the municipal share of adaptation measures, about 31 M HUF a year (GOV-004, L1, 2018 SECAP draft for 2018-2030).
Total about 76 M Ft a year. Lines that were only ideas or were voted down (300 M Ft front gardens, 100 M Ft János-hegyi út;
EVIDENCE §11) are not in it. No inflation or growth in the futures (no card; EV-2). The 23 M Ft fence-grant line is the envelope of
the fence grant in EDU-3 §3 (up to 500,000 Ft per property, V1 [01:43:59], EVIDENCE §11). If a real yearly budget of the Hegyvidéki Zöld Iroda becomes
available, it replaces this total.
**Status: APPROVED after logic review (2026-12-08).** Nemotron 3 Ultra: PASS WITH FIXES; one P2 (the fence-grant cross-reference lacked a source in the prompt): kept and given its source, V1 [01:43:59].
Source notes (PROV-1): used from the literature: FAUNA-004 budget lines, GOV-004 adaptation share. Invented here: keeping the
same total in every future episode (no source projects it); adding the two sources into one envelope.

## TREE: how fast a planted tree's shade arrives (gap G1, card SPC-015, 2026-12-10)

**TREE-1 Growth states by episode.** A tree planted in the present shows its crown as a state, never as a number on screen
(NS-2, NS-3): 2040 small, 2060 medium, 2080 medium-large; "large" (crown radius about 5 m) only at about 100 years, i.e. after
the game ends (SPC-015, L5: small-leaved lime in Berlin and horse chestnut in Munich, planted at 10 cm stem diameter, among the
slowest-growing urban species studied). Reality's ordering is confirmed: the card gives the ~100-year value and its measured
range; the three intermediate states are an ordering, not values (Reality's rerun of the paper's equations is noted on the card
as not evidence). Species without their own growth card use the same states (no scaling from another species, EV-2).
Shade under a crown (HEAT-006, HEAT-007) applies in full only at "medium-large" (game convention: the cards measure
shade under adult trees, not by age); at "small" and "medium" the shaded area is
drawn smaller, with no number.
**TREE-2 Paved ground slows horse chestnut.** A horse chestnut in a small paved tree pit stays one state behind TREE-1 until its
pit is enlarged (direction only; SPC-015 reports this for horse chestnut only, so other species are not slowed; EV-3).
**Status: APPROVED after logic review (2026-12-10).** Nemotron 3 Ultra: PASS WITH FIXES; one P0 (the full-shade threshold was
not labelled a game convention): fixed.
Source notes (PROV-1) for TREE-1 and TREE-2: used from the literature: SPC-015 (crown radius about 5 m at ~100 years for lime and
horse chestnut planted at 10 cm; restricted unpaved area slows horse chestnut). Invented here: the three intermediate states and
their episode years (an ordering; Reality's rerun of the paper's equations, 3.5 / 4.2 / 4.6 m, is not evidence); the full-shade
threshold at medium-large; "one state behind" as the size of the slowdown.

## BOAR: wild boar as visits, not a population (owner answer Q7, sharpened suggestion, 2026-12-10)

**BOAR-1 Visits as events, shown as states.** On the nights after spring and autumn days (season gate invented, see Source
notes), each garden parcel (the community-garden parcels are a game layout, EDU-3 §1a; FAUNA-006 speaks of District XII gardens
in general) may get a boar visit. The chance rises with each attractant on that parcel and its two neighbouring parcels (neighbour
count invented) and falls behind a fence (direction from FAUNA-006; sizes invented). The invented values and their provenance sit
next to each value in `team/mechanics-street/street_interactions.json` (`provenance`).
A visited parcel shows rooted turf and a bent fence section next morning. Visits per parcel are shown as "kevés / néhány / sok"
(few / some / many), never as a number of animals.
**BOAR-2 Removals only as the real present-day total.** The present episode shows the real removal total on a trap sign: about
206-207 boar trapped and removed since November 2025 with nine traps (FAUNA-010). The future episodes show no removal number.
**BOAR-3 No population, no breeding rate.** The game has no boar population and uses no breeding rate.

Source notes (PROV-1):
- **Used from the literature:** FAUNA-006 (L1, District XII): the municipality's list of what draws boar into gardens (green
  waste, pet food left out, fallen fruit, vegetable patches, ponds, pools, flower beds, irrigated lawns, abandoned plots); used for
  which objects count as attractants and for the direction "more attractants, more visits". FAUNA-015 (L2, Buda): of 47 resident
  reports, fence damage 49 % and rooting 45 % were the most common damage types; used for what a visit leaves behind.
  FAUNA-010 (L1): about 206-207 removed since November 2025, nine traps; shown as the real present total. FAUNA-005 and AGM4-007:
  no boar count with a method exists; the reason there is no population. FAUNA-002 (municipal 6-8 piglets per sow per year) and
  FAUNA-024 (L5, a Polish study: 3.8 forest vs 4.3 urban piglets per sow) conflict; the reason no breeding rate is used.
  HOME-002 (L1): feeding wild animals is banned in District XII; the reason there is no "feed" action.
- **Invented here:** (1) the visit chance per night: a base of 0.05, plus 0.10 per attractant on the parcel and its two
  neighbours, times 0.2 behind a fence (`team/mechanics-street/street_interactions.json`). No card gives visit rates or the effect
  size of an attractant or a fence; the values were chosen so a parcel with no attractants is rarely visited, three or more
  attractants make a visit likely within one episode, and a fence makes visits rare. Only the direction comes from FAUNA-006.
  (2) Counting the two neighbouring parcels: boar move between gardens, but no card gives a distance; two neighbours was chosen so
  one household's fallen fruit can affect the next parcel (the EDU-2 conflict). (3) The few/some/many thresholds: visits in the
  last three nights, 0 = kevés, 1 = néhány, 2-3 = sok (game convention). (4) Visits only after spring and autumn days: the game
  plays one summer day and rolls nothing after it; no card gives a seasonal pattern for District XII gardens.
**Status: APPROVED after logic review (2026-12-10).** Nemotron 3 Ultra: PASS WITH FIXES; P0-P2 asked that the parcel layout,
neighbour count and season gate be marked invented in the rule text itself (done); P3 asked for provenance next to the values in
the data file (done).

## TRAM: trams as travel points (USER-005, request `docs/edu/requests/EDU-5-trams.md`, 2026-12-10)
**TRAM-1 Only carded facts about the line.** The game uses the 6 stops in `world.json`. Switch T1 = B (2026-12-10): stop names
Kiss János altábornagy utca, Királyhágó tér, Kék Golyó utca (BKK-001) and lines 59 / 59A / 59B (BKK-002) are shown; no fare card,
so no fare. Stop hover shows only HOME-016 and HOME-005 as observations.
**TRAM-2 A ride costs time, not money.** Wait half the timetabled headway at that hour (4, 5 or 10 min, BKK-003), then 2 game
minutes per stop pair passed (BKK-003: 1-2 min); no fare. The rider's needs
keep running. Neighbours are not directable and get no ride command.
**TRAM-3 Field trips add observations, nothing else.** A trip to one of four District XII places (switch T2) takes 3 game hours
off the map and adds that place's card lines to the journal. It changes no street value and unlocks no action.
**TRAM-4 Her commute uses the middle stop.** The Green Office block (EDU-4 §2) starts and ends at the middle stop pair.

Source notes (PROV-1):
- **Used from the literature:** `world.json` stop positions (map data). HOME-016 (L2, BKV 2024, about 148 g CO2 less per
  passenger-km than by car) and HOME-005 (L2, BKK 2024, 32 % of trip length by public transport), shown on stop hover. Trip
  places and their lines: WATER-001 (Pagony utca rain garden, about 65 m³, about 4,000 plants), WATER-003 (Diana utca cistern
  30 m³, Öröm utca 20 m³), FLORA-018 and INSECT-001 (Istenhegyi út urban meadow; 800 m² of bee pasture; 101 bee, 14 hoverfly,
  18 butterfly species), AGM6-001 (János-hegy 3-5 °C cooler than Széna tér, shown as the range), WATER-007 (general infiltration
  ban, shown next to WATER-001). All L1 District XII.
- **Invented here:** (1) the peak hour bands 07-09 and 15-18 (BKK-003 names peaks without hours) and treating every played day
  as a weekday; the waits themselves are half of BKK-003's headways and 2 min per pair is the card's upper end. Lines and stop
  names: BKK-001/002 (L1, BKK GTFS). (2) No fare: no price card, and a fare would add a money choice the cards cannot ground.
  (3) 3 h per trip (45 + 90 + 45 min): no travel-time card; about a quarter of a played day. (4) Stops and rides exist in all
  episodes: no card on the future network. (5) The 08:50 walk to the stop. All values sit with a `provenance` field in
  `team/mechanics-trams/trams.json`.
**Status: APPROVED after logic review (2026-12-10).** Nemotron free: PASS; two P3 build-polish notes (no doubled "Villamosmegálló"
label; Build keeps the fallback values from EDU-5 §5).

## OBJ: objectives and work as a puzzle (USER-006, request `docs/edu/requests/EDU-6-objectives-puzzle.md`, 2026-12-10)
**OBJ-1 Objectives come from the world (switch O3, default A).** Things to pursue appear in the journal only after the couple met
their source: a neighbour's words (EDU-2), a real scheme's conditions as the card states them (FLORA-021, FAUNA-004), the
council's agenda (GO), a place seen (EDU-5), a species seen (SP-3). Nothing is ranked, scored or coloured. O3 = B adds an
unordered "Célok" page with done marks; no game-set goals in either variant (CHARTER 1.3).
**OBJ-2 Work competes with the street.** At most 2 work-from-home sessions a day (2 h, 6,000 Ft each). Money and hours are the
same budget seen twice.
**OBJ-3 Kertemben judging uses the last shown visitors state** of the episode, since visitors are not shown on the autumn day.
**OBJ-4 The puzzle must stay possible and tight.** With the default data, one three-day episode cannot pay for every priced item
(barrel + whole-yard unsealing = 165,000 Ft against at most 79,000 Ft from start money, net income and the work cap), and the
EDU-6 §4 plan reaches the 50,000 Ft voucher. A data change that breaks either is a design change and comes back to Mechanics.

Source notes (PROV-1):
- **Used from the literature:** FLORA-021 (L1: "Kertemben a természet", at least 50 m², natural soil, seven criteria, vouchers
  25,000 / 50,000 / 100,000 Ft), shown as the card states it; FAUNA-004 (L1: 23 M Ft fence grant line in the 2026 budget); the
  500,000 Ft per-property cap comes from EDU-3 §3 (council video V1 [01:43:59], not a card field). All other limits are earlier
  rules (EDU-2/3/4/5, GO, TREE, BOAR) and keep their own source notes.
- **Invented here:** (1) the cap of 2 work sessions a day: no card (social and economic game balance, not ecological data); it
  keeps work at no more than 4 h a day so money always costs street hours. (2) "last shown visitors state" for judging: needed
  because EDU-3 shows visitors only on spring and summer days. (3) When scheme entries appear (after her first office block, a
  first boar visit or a neighbour's line): a pacing choice so schemes are found, not announced. (4) The OBJ-4 check uses the
  game-balance prices of EDU-3 and GAME_SPINE §7a, which are not ecological values.
**Status: APPROVED after logic review (2026-12-10).** Nemotron free: PASS, arithmetic checked; one P3 wording fix in EDU-6 §3.3 (done).

## INV: tree of heaven (owner question Q9, decided by team under owner rule 2026-12-10, basis: suggested answer)
**INV-1 A grade, not a rate.** Tree of heaven grows on one neglected plot next to the couple's home. Its state is the warden grade
1-6 (1 = 0-5 %, 2 = 5-10 %, 3 = 10-25 %, 4 = 25-50 %, 5 = 50-75 %, 6 = 75-100 % cover; FLORA-011…013), starting at 2 in the present
(FLORA-012, Kis-Sváb-hegy). The player sees more or fewer shoots, never the number.
**INV-2 Untreated it rises one grade per 20-year gap; cutting does not lower it.** "Kivágom" (3 h, either partner) leaves the grade
unchanged, because cut trees resprout (AGM6-006). The grade changes only between episodes.
**INV-3 Only injection lowers it.** "Injektáltatom" is a Green Office action (her, paid from the BUD-1 envelope). The next episode's
cover is the current grade's upper bound × 0.14 (AGM6-006: 86 % killed), mapped back to a grade (e.g. 4 -> 7 % -> grade 2).

Source notes (PROV-1):
- **Used from the literature:** FLORA-011…013 (L1, Budapest 2021 warden survey): the grade scale and cover bands. FLORA-012:
  tree of heaven at grade 2 on Kis-Sváb-hegy, a District XII reserve; used as the start grade. FLORA-007 (L3, Southern Börzsöny):
  tree of heaven is found most often in neglected public green (38 %) and neglected gardens (21 %); used for putting it on a
  neglected plot. AGM6-006 (L4, a Hungarian national park trial): cutting or bark stripping makes it sprout vigorously; injecting
  15 % herbicide near ground level killed 86 %; used for "cut = no change" and the × 0.14 factor.
- **Invented here:** (1) +1 grade per 20-year gap untreated: no card gives a spread rate (FLORA-007, Q9); one step per gap makes
  the plot reach grade 5 by 2080 if nobody acts. (2) Using a reserve's grade for a street plot. (3) One plot. (4) 3 h for cutting.
  (5) Injection paid from the Green Office envelope, since no card gives a household price. Values with `provenance` in
  `team/mechanics-street/street_interactions.json` (`treeOfHeaven`).
**Status: APPROVED after logic review (2026-12-10).** Nemotron free: PASS (INV and the T1 = B TRAM update); P3: cutting at 0 Ft is
also a game convention (no price needed: own labour).
