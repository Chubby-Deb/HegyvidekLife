# Phase D system-level rules — provisional draft

**Status: PROVISIONAL pending `docs/edu/PHASE_R_SUMMARY.md`.** These are evidence-bounded candidate relationships for review, not approved mechanics, calibrated parameters, or player instructions. Keep observed/projected outputs descriptive and non-moralising. Do not infer individual household effects or species responses from district/grid/block evidence.

## PROVISIONAL rule D-01 — Heat exposure is spatially uneven at district scale

The district map may represent relative heat-risk differences across its urban blocks. The block containing Böszörményi út 16–16/a has a CLIMAAX score of **9.5 on the within-District-XII 1–10 decile-rank scale** for **2031–2060**, under **both RCP4.5 and RCP8.5**. This is a block-level relative rank (10 = highest tenth), not a temperature or a household-level exposure value. Do not translate it into degrees, health outcomes, or an individual resident effect. [Card: `CLX-001`]

## PROVISIONAL rule D-02 — Rainfall risk scores do not equal flood depth

The CLIMAAX heavy-rainfall map assigns the street-section polygon beside Böszörményi út 16 score **10/10** under **RCP4.5, 2041–2070**, while that building's block scores **5/10**; under RCP8.5 the street-section score is **8/10**. Scores are within-district decile ranks. The hazard input is a single district value from a **12 km EURO-CORDEX** model; local score differences reflect exposure/vulnerability indicators, including sealed cover and modeled SWMM flood points. This map is not a flood-depth model and cannot substantiate a depth, water-damage probability, or a household-specific flood consequence. [Cards: `CLX-003`, `CLX-004`]

## PROVISIONAL rule D-03 — The street sits in a documented downhill runoff pathway

The District XII action plan describes Böszörményi út as lying at the bottom of a sub-catchment that starts on Svábhegy; in heavy rain, water flows down the carriageway and can spill onto roadside plots. This supports a qualitative connection between upstream rainfall/runoff and the street corridor, not a rainfall threshold, a quantified flow, or a guaranteed flood at a specific property. [Card: `MIN-006`]

## PROVISIONAL rule D-04 — Institutional proposals have distinct documented status and cost

Where an institutional action is represented, distinguish a **concept plan** from a completed measure. The action plan records the Böszörményi út rainwater measure A6 at approximately **2 billion HUF gross** for construction (2024 estimate) and **concept plan** status in 2026 Q1; detailed design is estimated at approximately **20–25 million HUF gross** (2025 estimate). Do not treat those estimates as an approved budget, expenditure, completion, guaranteed funding, or measured runoff reduction. The proposed design mentions permeable paving between tree pits, sidewalk water routed to green strips, and underground storage of roof water; road runoff is not retained because of the parking lane. [Card: `MIN-007`]

## PROVISIONAL rule D-05 — District climate projections remain scenario-labelled and model-bounded

Any future climate display must retain its source scenario, period, spatial scale, and model uncertainty. For example, CLIMAAX's district drought hazard values are uniform across blocks and derived as a **five-CMIP6-model mean**: WASP **0.663 historical**, **0.628 SSP1-2.6**, **0.747 SSP3-7.0**, **0.707 SSP5-8.5**, and **0.788 SSP5-8.5 far future**. The WASP index is not a 0–1 severity scale, and metadata periods are unspecified (“TODO”); the report calls SSP3-7.0/SSP5-8.5 near future. Do not interpolate unsupplied years, convert these values into local water availability, or map SSP labels onto household choices. [Card: `AGSSP-006`]

## PROVISIONAL rule D-06 — Grid-scale greenery sensitivity is not a local planting forecast

One HungaroMet **SURFEX 1 km** sensitivity test for District XII suburban cells over **April–October 2045** changed natural surface from **40% to 70% (all trees)** and reported an area-average reduction of **3.9 tropical-night days**; the grid-point maximum was **8 days**. It is a model sensitivity test under RCP4.5/RCP8.5, not an observed outcome or prediction for an individual tree, street, or home. Natural surface includes bare soil; the source warns that SURFEX simplifies real processes and green areas cool only if watered. Do not assign tree species, household shade, or a per-plant cooling value from it. [Card: `AGSSP-022`]

## PROVISIONAL rule D-07 — Preserve survey and model boundaries for wildlife

If the game represents animal movement, the only cited local telemetry here concerns two GPS-collared wild-boar sows tracked in Budapest, mainly District XII: one sow's 90% kernel home range was **37.20 ha** overall and **29.22 ha** in summer, and the second sow's was **9.2 ha**. These are individual-animal estimates over study periods, not a species-wide range, population density, or movement parameter for the playable street. No household encounter probability follows. [Cards: `AGM4-001`, `AGM4-002`]

## Boundaries and review gate

- No rule here tells the student what action to take or assigns moral value to an outcome.
- The cited evidence does not establish household heat dose, health effects, water consumption, species-specific street responses, or per-resident/per-tree parameters; none are defined here.
- These candidate rules remain **PROVISIONAL** until checked against `docs/edu/PHASE_R_SUMMARY.md`, then require the team's approved mechanics and logic-review gates before any code handoff.
