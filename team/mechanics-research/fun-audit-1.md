# C1 Fun audit — Round 1

- Date: 2026-11-18
- Harness: Antigravity CLI (`/Applications/Gemini.app/Contents/Helpers/agy`)
- Model: `gemini-4-hydrogen-xhigh`
- Inputs: `docs/edu/BACKLOG.md` (C1), `docs/GAME_SPEC.md`, `docs/edu/visual/round-1/before/` (index and six screenshots), `Logs/playtest.json`, and final card files `research/cards/heat_canopy.json`, `local_climaax.json`, `local_minerva.json`, `audit_M1.json`–`audit_M6.json`, `audit_ssp.json`. Draft and work cards were excluded.

Each item separates logged/visible evidence from an interpretation. Proposals marked **WITHHELD** need further evidence or design approval before becoming mechanics. No player-facing instructions are proposed. Card IDs below are traceability constraints, not evidence that a proposed mechanic is already validated.

## Findings

### 1. The household can stay inside and avoid the street's heat and shade system

- **Observed:** In the 480-game-minute playtest, both household residents spent about 480 minutes indoors, kept Heat at 100, stayed in Happy/Delighted mood, and did not spend or earn money. Each did have three conversations, all with the other household member. The build spec gives the flat autonomous actions for every need and indoor Heat recovery of +1/min.
- **Hypothesis:** A student who watches autonomy may see little reason to explore the street or its shade, making the street ecology and local heat risk easy to miss.
- **Proposal:** **WITHHELD** on changing autonomy priorities or indoor heat recovery; the cards establish local heat risk but do not establish how household routines or building interiors should behave. A future proposal must preserve the distinction between district/block risk and measured indoor conditions.
- **Cards to respect:** `CLX-001`, `CLX-002`, `CLX-011`, `MIN-011`, `HEAT-001`.

### 2. The overview and repeated façades may make orientation difficult

- **Observed:** The whole-street top-down screenshot is mostly pale sky/void; the close-up shows roofs obscuring street-level areas, and the selected Ugocsa-corner home is not clearly distinguished from similar façades. The spec promises a street overview and identifies the selected home as Böszörményi út 16–16/a.
- **Hypothesis:** A first-time player may not locate the home or understand where they are along the corridor.
- **Proposal:** Test a clearly visible, non-directive address marker at the selected entrance and adjust overview framing/fog so the street remains visible. Keep the marker tied to the documented location; do not add invented landmarks or claims about the buildings.
- **Cards to respect:** `MIN-002` (street/location context), `MIN-005` (built-character context); selected address also specified in `GAME_SPEC.md`.

### 3. Navigation failures can make interaction feel broken

- **Observed:** The playtest reports 33 failed actions among neighbours, including 24 `no_path`, 6 `stuck`, and 3 `target_busy`; some short trips (28–56 m) took 54–80 game minutes. Screenshots show narrow sidewalks and street furniture along the corridor.
- **Hypothesis:** Repeated failed or very slow interactions could make a 90-minute session feel stalled and discourage exploration.
- **Proposal:** Fix/recheck sidewalk, door, bench, and café approach paths against the represented street geometry; verify that trip durations and logged action durations agree. This is a reliability change, not an alteration to real-world routes or access.
- **Cards to respect:** `MIN-002`, `MIN-004`.

### 4. Heat's cause and felt effect are difficult to read from air temperature alone

- **Observed:** Several neighbours reached Heat 0 in the playtest. The spec bases the displayed daily cycle on air temperature and applies different heat recovery in sun, shade, and indoors. Evidence distinguishes air temperature from radiant/felt heat: a Szeged tree study found only about 0.5 °C air-temperature difference but a 20.1–22.1 °C mean-radiant-temperature difference and 9.3 °C PET difference under a large tree.
- **Hypothesis:** Without readable feedback about sun exposure and shade, players may not understand why similar air temperatures feel different or why Heat changes.
- **Proposal:** Make existing sun/shade state and Heat changes legible in-world or in the HUD; do not convert the cited PET or tree transmissivity values into Böszörményi út temperatures. Any new species-specific cooling or comfort formula is **WITHHELD** pending local parameter evidence.
- **Cards to respect:** `HEAT-004`, `HEAT-005`, `HEAT-006`, `HEAT-007`, `HEAT-012`, `HEAT-013`, `HEAT-020`, `CLX-012`, `AGM6-001`, `AGM6-003`.

### 5. A repeated day curve may hide night-time and multi-day heat effects

- **Observed:** The spec uses a repeated July daily temperature curve; the supplied playtest ends at 16:00 on Day 1, so it does not demonstrate evening/night effects. Budapest evidence reports the measured/modelled urban heat island peaks at night and records tropical-night/heatwave measures.
- **Hypothesis:** If later play repeats the same day without a visible night-time consequence, students may not discover the difference between daytime sun exposure and persistent night heat.
- **Proposal:** Consider a day/night observation view or clearly surfaced night-time state that makes time and the measured category visible. **WITHHELD** on adding a specific temperature sequence, recovery penalty, or block-level forecast until those values and the chosen scenario are evidence-mapped; do not present Budapest-wide data as a Böszörményi út measurement.
- **Cards to respect:** `HEAT-001`, `HEAT-002`, `HEAT-003`, `HEAT-008`, `HEAT-017`, `CLX-002`, `CLX-007`, `AGSSP-008`.

### 6. The street's slope, runoff, and sewer/soil relationship are absent from play

- **Observed:** The spec describes a roughly 17 m elevation change along the street, but has no rain or stormwater system. District XII sources describe runoff and flood/drought risks and documented rainwater-storage pilots.
- **Hypothesis:** The player may not discover why slope, sealed surfaces, drains, and water availability matter to street greenery.
- **Proposal:** Consider a sourced visual observation of runoff and capture/storage at a documented site. **WITHHELD** on adding exact flood depths, rainfall triggers, or a causal cooling effect at this street without a directly applicable card. Exclude `MIN-008` because it is unverified; do not use unsourced `18–22 mm/10 min` trigger or imply the district pilots are on Böszörményi út.
- **Cards to respect:** `MIN-006`, `MIN-007`, `CLX-003`, `CLX-004`, `CLX-005`, `CLX-009`, `AGM5-004`, `AGM5-005`, `AGM5-008`–`AGM5-011`, `AGM5-017`, `AGM6-002`, `AGSSP-016`, `AGSSP-017`, `AGSSP-019`, `AGSSP-020`.

### 7. Identical-looking vegetation limits species discovery

- **Observed:** The street screenshots show repeated generic-looking crowns and verges. The verified Minerva material does not establish species/counts for this street; `MIN-012` is a district-level typical-species list. `MIN-013` and `MIN-014` remain unverified. The pollinator evidence describes relatively minor effects at sown sites in the 2022 drought.
- **Hypothesis:** Students may have little to identify or compare along the street if every tree and verge looks the same.
- **Proposal:** **WITHHELD** on assigning species to individual street trees until street-specific inventory evidence exists. **DROPPED**: using unverified `MIN-013`/`MIN-014` counts; placing wild-hill species on the street based on evidence for other locations; portraying sown strips as abundant pollinator habitat contrary to `AGM6-004`.
- **Cards to respect:** `MIN-003`, `MIN-004`, `MIN-012`; excluded/unverified `MIN-013`, `MIN-014`; `HEAT-006`, `HEAT-014`, `HEAT-019`, `AGM6-004`, `AGM4-001`–`AGM4-014`, `AGM2-002`–`AGM2-010`.

### 8. Social activity and repeated object use may flatten the life-sim loop

- **Observed:** Three of twelve neighbours had zero conversations in the playtest; one neighbour completed six coffees/pastries and five ice creams in eight game hours. Some characters have repeated first names. The spec describes conversation turns, topic responses, and autonomous object use.
- **Hypothesis:** Sparse social variety or repeated snack actions could make the autonomous street feel less varied; unclear outcomes could make social cause/effect hard to read.
- **Proposal:** **WITHHELD** on altering conversation frequency, utility weights, food consumption, or relationship outcomes until a mechanic/learning rationale is supplied. Audit only that names remain distinguishable in the UI and that existing action outcomes are observable, without adding explanatory player directives.
- **Cards to respect:** `AGM1-005`, `AGSSP-004`, `CLX-011`, `MIN-009`. These cards constrain the setting/population context; they do not establish new social rates or needs.

### 9. Local route identity may be hard to discover

- **Observed:** The screenshots show street and junction geometry, but the distant overview is visually unclear. The build spec includes tram stops and a long north–south slope; no tram movement appears in the supplied playtest summary.
- **Hypothesis:** Students may see the corridor as generic scenery rather than a connected, changing place.
- **Proposal:** **WITHHELD** on adding service frequency, route timing, or local climate contrasts without evidence for those exact elements. A tested visual orientation marker can identify only locations already mapped in the source data.
- **Cards to respect:** `MIN-004`, `MIN-005`, `MIN-011`, `CLX-010`, `AGM1-021`, `AGM6-001`.

### 10. Build/economy progression may not create a meaningful 90-minute arc

- **Observed:** The spec starts the household with 2,500,000 Ft and daily income; in the provided 8-hour test, household money remained unchanged. The playtest did not exercise the Build or work-from-home loop.
- **Hypothesis:** If the starter budget readily covers desired furnishings, Build mode could lose progression quickly; current telemetry cannot establish that this occurs.
- **Proposal:** **WITHHELD** on changing money, prices, or income because no named evidence card supports an economic-balance change. Keep any future indoor heat claims separate from visual décor scores; the cited building-age risk is not a measured indoor temperature.
- **Cards to respect:** `CLX-001`, `CLX-011`, `HEAT-001`, `HEAT-009`.

## Audit limits

The playtest is a two-real-minute simulation of eight game hours, not a student study or a 90-minute observation. Screenshots and telemetry identify potential friction; boredom/loss predictions above are hypotheses. District-wide, Budapest-wide, and other-city evidence must not be presented as measurements for Böszörményi út. Specific indoor heat values, street-tree identity, unverified Minerva items, exact flood thresholds/depths, and unsupported mechanics remain withheld or dropped as stated.
