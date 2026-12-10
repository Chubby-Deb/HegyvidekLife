# Open questions for the user (answer inline under each question)

## Phase R → D questions (2026-11-17)

Written by Claude (PM role) from `research/EVIDENCE.md`. These are about how the game's systems should use the evidence,
not about looks or admin. Each question has the PM's suggestion; write your own answer on the "Answer:" line.

### Q1. How should a scenario choice turn into climate numbers for 2040, 2060 and 2080?



Why it matters: District XII and Budapest projections exist only as RCP4.5 and RCP8.5 runs pooled into one range, so they
cannot be split into SSP1-2.6, SSP2-4.5 and SSP5-8.5 (SSP-001…006, SSP-016); only the Western/Central Europe averages are
split by SSP (SSP-019…024).

Suggested answer: For temperatures, add the SSP-specific Western/Central Europe change (SSP-019…022) to District XII's
1991-2020 baseline (SSP-001, SSP-002), and check that the result stays inside the District XII pooled range for that period.
For day counts (hot days, tropical nights, heatwave days, frost days), use the District XII pooled range (SSP-003…006) and
place SSP1-2.6 / SSP2-4.5 / SSP5-8.5 at the low / middle / high part of it, recorded in the data as "position chosen by the
game, ordering from L5 (SSP-019…022)", because no source gives the local split.

Answer: Use the suggested answer (owner, 2026-11-26, via the Munder Difflin ASK ME card).

Follow-up CLIM-O1 (owner, 2026-11-26 15:56Z, via the Munder Difflin ASK ME card): "Local range for temperatures too": temperatures, like day counts, come from the District XII four-run range (MECHANICS.md CLIM-1), because baseline + Western/Central Europe change gave values above the highest District XII run in 9 of 18 cells.

### Q2. Should the player's choices change the climate itself, or only what the climate does to their street?

Why it matters: the three scenarios barely differ in 2040 (1.2 / 1.4 / 1.8 °C) and only separate strongly by 2080
(1.4 / 2.2 / 4.5 °C) (SSP-019…021), while one household or one district cannot change regional climate by itself; the
evidence for local effects is much stronger (shade under a tree: HEAT-007; green share and tropical nights: AGM5-012…015).

Suggested answer: Keep the charter rule (choices shift the path among the three SSPs), but let the path change only between
episodes, from the player's cumulative choices, and make the 2040 episode show almost no climate difference between paths
(as the data say). Within each episode, the player's choices act on local quantities only: shade, felt heat, runoff,
flowers and insects, boar visits.

Answer: Use the suggested answer (owner, 2026-11-26, via the Munder Difflin ASK ME card).

### Q3. Which quantities should the game simulate with numbers, and which only as states?

Why it matters: some effects have bounded, local values (felt heat under a crown: HEAT-007; crown light transmission by
species: HEAT-006; runoff coefficients: WATER-014, HOME-017; storage volumes: WATER-001…003, WATER-009; tropical-night change
from green share: AGM5-014), while others have no local number at all (street air temperature, boar population, insect counts
per garden: EVIDENCE §2, §5, §6).

Suggested answer: Simulate with numbers only the first group, within the card ranges. Show the second group as coarse states
(for example "few / some / many" boar visits or flower visitors) whose direction of change follows the cards
(INSECT-002, INSECT-004, FAUNA-006, FAUNA-015), with no invented numbers on screen.

Answer: Use the suggested answer (owner, 2026-11-26, via the Munder Difflin ASK ME card).

### Q4. When there is no District XII or Budapest value, may a mechanic use a Hungarian or European value?

Why it matters: many effects exist only at L4-L5, for example tree shade by species (Szeged, HEAT-006/007), partial-mowing
insect gains (Dresden, INSECT-012/013), heat-pump performance (Germany, HOME-020), and all SSP-split climate values
(SSP-019…024).

Suggested answer: Yes, use the first level that has data (CHARTER §1 item 4) and store the level and card id with every
parameter. Do not scale a foreign value to Budapest unless a card gives the scaling. If a value exists only as a direction
(no size), the mechanic changes direction only.

Answer: Use the suggested answer (owner, 2026-11-26, via the Munder Difflin ASK ME card).

### Q5. What should a substantive vs a performative commitment do in the Green Office simulation?

Why it matters: in the two District XII sessions, the commitments with money, dates or a named body are about wild boar and
the Böszörményi út procurement, while every statement about green space, trees, shade and rainwater is performative
(EVIDENCE §11); delivery of commitments is also low and falls with time (36 of 80 Budapest participatory-budget winners
completed, GOV-017; 12% of reported adaptation actions completed, GOV-011; Böszörményi út timetable slipping, V1 [05:45:10]).

Suggested answer: A performative statement changes nothing in the world (it can still appear as a verbatim quote). A
substantive one creates a scheduled change with its stated budget and date, and a chance of delay or non-delivery taken from
GOV-017 and GOV-011. The player learns the difference by watching which announcements later show up on the street.

Answer: Use the suggested answer; performative statements are shown as verbatim quotes (owner, 2026-11-26, via the Munder Difflin ASK ME card).

### Q6. How big is the Green Office's budget in the game, given that no source states it?

Why it matters: the Green Office's budget, staff and work plan never appear in the sessions or documents (EVIDENCE §9, §11);
the only card-backed amounts are single lines, e.g. 23 M Ft fence grant (FAUNA-004, V1 [01:43:59]), 300 M Ft front-garden
line (V2 [05:39:24]), 80 M Ft Böszörményi út design (V2 [06:40:07]), about 31 M HUF a year municipal share of adaptation
(GOV-004, 2018 draft).

Suggested answer: Build the Green Office budget only from these card-backed lines and label the total as "partial, from
public sources". In parallel, ask the Hegyvidéki Zöld Iroda (or you) for the real yearly budget and the unpublished Minerva
layers; replace the partial total when a real figure arrives.

Sharpened suggestion (HL · Mechanics, 2026-11-26, from GAME_SPINE §1, §7): one yearly Green Office envelope, the same in
every episode, built only from card-backed lines and labelled "partial, from public sources": the 2026 wildlife lines, 45 M Ft
(fence grant 23 + count 4 + deterrents 4 + camera traps 9 + equipment 5, FAUNA-004), plus about 31 M HUF a year municipal
share of adaptation (GOV-004, 2018 draft): about 76 M Ft a year. No inflation or growth in the futures (no card; EV-2). Lines
that were only ideas or rejected (300 M Ft front gardens, 100 M Ft János-hegyi út; EVIDENCE §11) are not in it. Money being
short is part of the puzzle (spine §7). Pick: "use the sharpened suggestion" or write your own.

Answer: Use the sharpened suggestion (owner, 2026-12-08, via the Munder Difflin ASK ME card).

### Q7. Should wild boar be a population with a number, or a stream of visits and removals?

Why it matters: there is no boar count with a method (FAUNA-005, AGM4-007), the removal counts are real (120 in half a year,
about 206-207 by October 2026: FAUNA-001, FAUNA-010), and the breeding figures conflict (municipal 6-8 piglets per sow per
year in FAUNA-002 vs measured 3.8-4.3 in FAUNA-024).

Suggested answer: Model visits and damage to gardens as events driven by the listed attractants and fence state (FAUNA-006,
FAUNA-015), and removals as the real trap totals per period, with no on-screen population number. Where breeding is needed,
use the measured 3.8-4.3 piglets per sow (FAUNA-024), not the municipal rule of thumb.

Sharpened suggestion (HL · Mechanics, 2026-11-26, from GAME_SPINE §3 and rule NS-2): boar visits are events on the spring
and autumn days, more likely with each attractant on or next to the plot and less likely behind a fence (FAUNA-006, FAUNA-015),
shown as a state (few / some / many visits), never as a population. The present shows the real removal total, about 206-207
since November 2025 (FAUNA-010); the futures show no removal number, since no card projects one. No breeding rate is used at all,
so the FAUNA-002 vs FAUNA-024 conflict does not arise. Pick: "use the sharpened suggestion" or write your own.

Answer: Use the sharpened suggestion, with clear notes on which literature was used and how, and what was invented and how; the same for all ecological data that has to be invented (owner, 2026-12-10, via the Munder Difflin ASK ME card).

### Q8. Should the present-day episode be calibrated to District XII's real yearly heat counts?

Why it matters: the current GAME_SPEC day (21-35 °C) makes every night a tropical night, while District XII had about 3
tropical nights and 19-22 hot days a year recently (SSP-003, SSP-004, SSP-007), and the observed hot days already run ahead of
the model median (SSP-007).

Suggested answer: Yes. Keep the 21-35 °C day as one heatwave day, but draw each episode's days so that yearly counts of hot
days, tropical nights and heatwave days match the observed present (SSP-003…005, SSP-007) and, in later episodes, the values
chosen under Q1. The present must never be hotter than an episode in the future path.

Sharpened suggestion (HL · Mechanics, 2026-11-26, from GAME_SPINE §2): only one summer day is played per episode, so it is
always a heatwave day (the 21-35 °C curve), in the present and in every future. Calibration then lives in the year readout, not in
the played day: the episode summary shows the year's hot days, tropical nights and heatwave days from CLIM-2 (present: 19 / 3 / 8,
SSP-003…005; observed hot days 21.9, SSP-007). The day curve itself is not shifted for the future, because no card gives a
heatwave-day curve per period (EV-2). Pick: "use the sharpened suggestion", or "shift the future heatwave day by the CLIM-1 summer
change" (more felt difference, but a step no card gives).

Answer: sharpened suggestion (the played summer day is always a heatwave day; calibration lives in the year readout), decided by team under owner rule 2026-12-10, basis: suggested answer.

### Q9. How should invasive plants spread when no local spread rate exists?

Why it matters: District XII has cover grades for tree of heaven, lilac, black locust and others on its reserves
(FLORA-011…013) and Budapest presence data (FLORA-028), but no source gives a spread rate (FLORA-007); cutting tree of heaven
makes it resprout, while injection killed 86% in one trial (AGM6-006).

Suggested answer: Use the warden grades (1 = 0-5% … 6 = 75-100% cover) as the state, let a grade change only between
episodes, raise it on neglected plots and lower it only with a removal method that has a card (injection; cutting alone
causes resprouting), and claim no yearly rate.

Sharpened suggestion (HL · Mechanics, 2026-11-26, from GAME_SPINE §3): tree of heaven grows on one neglected plot next to the
couple's home. Its warden grade (1-6, FLORA-011…013) rises one step per 20-year gap if nobody treats it (a game convention: no card
gives a rate), stays the same if it is only cut (it resprouts, AGM6-006), and falls only after injection (AGM6-006: 86% killed in
one trial). The player sees the grade as more or fewer shoots, never as a number. Pick: "use the sharpened suggestion" or write your own.

Answer: sharpened suggestion (warden grade +1 per 20-year gap untreated, unchanged if only cut, down only after injection), decided by team under owner rule 2026-12-10, basis: suggested answer. Rules: MECHANICS INV-1..3.
