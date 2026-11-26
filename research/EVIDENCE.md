# EVIDENCE.md: what the verified evidence says (Phase R synthesis)

Stage: synthesis (Phase R, evidence only: no game design, no code). Written by Claude (Anthropic) in a run on 2026-11-24.
Source access date for all cited sources: 2026-11-17 (spot-checks on 2026-11-18, as recorded in the cards).

**Inputs.** All verified card files in `research/cards/` (`local_climaax.json`, `local_minerva.json`, the eight topic files
`heat_canopy.json` … `household_actions.json`, and the seven `audit_*.json` files). Excluded: `*.draft.json`, `*.work.json`
(intermediate copies of the same topic files) and `dropped/`. Also: `research/local_data/README.md`, the three verified
session notes and the policy-notes audit in `research/assemblies/`, `research/audit/ANTIGRAVITY_AUDIT.md`, and
`docs/edu/state/*.json`. `research/perplexity/grounding.json` does not exist (that stage is BLOCKED, see §0).

**How to read this file.**
- Evidence levels: **L1** = District XII (CLIMAAX map 2402, Minerva, district documents), **L2** = Budapest, **L3** = Central
  Hungary, **L4** = Hungary, **L5** = Central Europe (here also wider Europe and global, where a card says so).
- Every statement points to card ids. A statement is only as strong as its cards: hedges such as "up to", "about",
  "modelled", "one study", "design capacity" are copied from the cards. Where this file compares two cards, the comparison
  is ours, not a source's.
- "Gap" means: nothing verified at L1 or L2 for this point. "Conflict" means: two verified cards (or a card and a source
  document) disagree, or measure the same thing in incompatible ways.
- Assembly notes are machine-caption readings (YouTube auto-captions), not official minutes. Names, numbers and quotes
  must be checked against the video or the jegyzőkönyv before real-name use (binding rule, CHARTER §1 6a).

---

## 0. Status of the Phase R stages

| Stage | Status | Notes |
|---|---|---|
| local_data | done | 26 cards (CLX-001…012, MIN-001…014); MIN-008, MIN-013 are `verified: false` (MIN-014 verified 2026-11-26) |
| literature | done | 195 cards in 8 topic files, all `verified: true`; 2 cards dropped |
| audit_antigravity | done | 98 verified audit cards; the Antigravity literature draft is not usable as a source (13% of 1,191 claims verified) |
| assemblies | done | 3 verified session notes; policy-notes draft audit: 79 verified, 84 wrong, 31 unverifiable of 194 claims |
| perplexity_grounding | **BLOCKED** | no Keychain item `hegyvidek-perplexity`; no independent grounding pass was run |
| synthesis | this file | see `docs/edu/state/synthesis.json` |

Consequence of the BLOCKED stage: no second, independent model has grounded these cards. All checks so far were done by
Claude against the sources themselves.

---

## 1. Summary: cards per topic and evidence level

Counts include the 98 audit cards, assigned to topics by their content. The three `verified: false` cards are counted
but must not be used until fixed.

| Topic | L1 | L2 | L3 | L4 | L5 | Total | of which audit cards | not verified |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Local data (CLIMAAX, Minerva, district facts) | 48 | 0 | 0 | 0 | 0 | 48 | 22 | 3 |
| Heat and tree canopy | 10 | 14 | 0 | 3 | 4 | 31 | 12 | 0 |
| Flora (native vs invasive) | 21 | 3 | 3 | 18 | 1 | 46 | 17 | 0 |
| Insects and pollinators | 9 | 4 | 1 | 7 | 9 | 30 | 7 | 0 |
| Large animals (and other vertebrates) | 24 | 6 | 0 | 3 | 7 | 40 | 15 | 0 |
| Soil and water | 32 | 9 | 1 | 3 | 1 | 46 | 22 | 0 |
| SSP climate | 8 | 11 | 0 | 3 | 7 | 29 | 3 | 0 |
| Governance | 7 | 7 | 0 | 2 | 6 | 22 | 0 | 0 |
| Household actions | 6 | 8 | 0 | 6 | 7 | 27 | 0 | 0 |
| **All** | **165** | **62** | **5** | **45** | **42** | **319** | **98** | **3** |

Plus 3 verified assembly notes (2 at L1: District XII council 2026-09-24 and 2026-10-22; 1 at L2: Budapest General
Assembly 2026-10-30), summarised in §9 and §11.

Notes on the counts:
- Several audit cards repeat each other (AGSSP-001…005 = AGM1-001…005/013; AGSSP-006 = AGM1-014; AGSSP-013/014 =
  AGM4-002…004; AGSSP-016 = AGM5-004; AGSSP-019 = AGM5-010/011 = AGM6-005; AGSSP-022/023 = AGM5-012…014 = AGM6-002;
  AGSSP-024 = AGM6-003; AGSSP-009 = AGM2-008; AGM1-021 = AGM6-001; AGM3-001/002 ≈ AGM6-007), and some literature cards
  repeat each other (HOME-008 ≈ INSECT-015; HOME-009/010 ≈ INSECT-013/012; HOME-021 = WATER-009; HOME-022 ≈ WATER-010).
  The count of independent findings is therefore lower than 319.
- Heat and canopy has no L1 card in the literature file; all 10 L1 heat cards are audit cards from the HungaroMet SURFEX
  sensitivity runs and station data (AGM1-021, AGM5-012…015, AGM6-001/002, AGSSP-021…023).
- Across all topics, Central Hungary (L3) is almost empty (5 cards).

---

## 2. Local data (District XII, Böszörményi út)

**What is known (L1).**
- CLIMAAX map 2402 (Horizon Europe CLIMAAX, MARCAdapt) scores 1,827 blocks and street sections on a 1-10 scale that is a
  **rank inside District XII**, not a temperature, rainfall or depth (CLX-001, AGM1-013, AGSSP-005).
- Heat: the block containing Böszörményi út 16-16/a scores 9.5 for modelled heatwave risk, 2031-2060, under RCP4.5 and
  RCP8.5; only 6.0% of units score 9.5 or more (CLX-001). Every unit along the street is in class 9-10 for heat hazard
  (CLX-002). Street sections are in the top tenth for sealed land cover and summer land-surface temperature (CLX-012). The
  block is in the top tenth for building age and scores 8 for residents with mobility impairment, 7 for residents 65+
  (CLX-011). MARCAdapt finds heat risk highest in the eastern, denser part of the district (CLX-010).
- Heavy rain and flooding: the street section next to no. 16 scores 10 for heavy-rain risk (RCP4.5, 2041-2070), the house
  block 5 (CLX-003). The sewer-model flood-point indicator puts both adjacent street sections in the top tenth (CLX-004).
  The LIFE in RUNOFF plan says the street lies at the bottom of a sub-catchment from Svábhegy, and water runs down the
  carriageway and can pour onto roadside plots (MIN-006). Measure A6 on Böszörményi út is costed at about 2 billion HUF
  gross for construction (2024 estimate), status "concept plan" in 2026 Q1 (MIN-007).
- Drought (urban green space): street sections score 9 (historical) and 10 under SSP3-7.0 and SSP5-8.5 far future (CLX-005).
- Municipal ratings (expert judgement, not model output): severity of heat, heavy rain and urban drought 2 of 4 now, 3 of 4
  in future; priority "Very high" for rain and drought, "High" for heat (CLX-008, CLX-009).
- Street and trees: the street parcel is about 19,415 m² (MIN-002, computed area). No decree-protected tree point lies
  inside the parcel, but this layer is not a tree inventory (MIN-003). Zoning shows a "structurally important tree row to
  keep" (MIN-004); the environmental programme lists Böszörményi út (some sections) among townscape-protection tree rows
  (MIN-010). District street-tree species in general: ash, Japanese pagoda tree, maple, black locust, hackberry, lime
  (MIN-012, not specific to this street). The street is listed for daytime noise above the limit (2017 map, no dB value)
  (MIN-009). The district heat-island core (3-6 °C above the surrounding average in summer; air or surface not clear) lies
  around Széll Kálmán tér – Alkotás utca, in the dense area that includes Böszörményi út (MIN-011).
- District facts: 26.67 km², 55,395 residents at end 2022 (peak 83,382 in 1980), 2,077 people per km², 30.9% aged 65+
  (AGM1-001…005).

**Range of values.** CLIMAAX scores 1-10 (ranks); heavy-rain hazard and drought hazard are **one value for the whole
district** (CLX-006). Heat-island core 3-6 °C (MIN-011).

**Gaps at L1-L2.**
- No absolute local values in CLIMAAX: no heat days, tropical nights, temperatures, rainfall, flood depths or soil moisture
  for the street (README "What was NOT available").
- No street-tree count or species list for Böszörményi út. The "88 to 109 trees" figure from a web summary was not found in
  its cited article and must not be used (README).
- Unpublished Minerva layers (climate-risk 2026-08-03, LIDAR tree cadastre 2023-03, sewer and green-space data) were not
  opened; route: Hegyvidéki Zöld Iroda or the user.
- Periods for drought layers and for all exposure/vulnerability layers are "TODO" in the metadata (CLX-005, SSP-008).
- Tree works on the street: the February 2022 felling (about 30 "acacia") is **unverified** (MIN-013: `verified: false`).
  The November 2022 announcement of 31 and 13 silver limes for Böszörményi út and Kútvölgyi út (split not stated) is
  verified as an announcement (MIN-014, verified 2026-11-26), not as a completed planting.

**Conflicts.**
- Heat hazard raw values are **lower under RCP8.5 than RCP4.5** in 1,821 of 1,827 units, which conflicts with the D2 report
  text (CLX-002; also AGSSP-008: mean 20.7 vs 13.1). Do not tell players RCP8.5 is cooler (README).
- 3-hour rain change: RCP4.5 34.1 vs RCP8.5 17.4 (2041-2070); authors call this non-linear, not an error (CLX-007). The
  XLSX means (31.89 / 20.40) differ from the map raw values (22.06 / 15.86), not resolved (README, CLX-007).
- D2 Fig. 9 caption gives 2031-2060 for heavy rain, elsewhere 2041-2070 (README).
- MIN-008 was corrected: the Böszörményi út – Nagyenyed utca junction is listed as flooding **expected from the sewer
  simulation** (PDF p.59), not as flooding known from district experience (p.47). The card stays `verified: false` until
  re-written.

---

## 3. Heat and tree canopy

**What is known.**
- District XII (L1, all from HungaroMet runs or stations via audit cards): even during heatwaves János-hegy is 3-5 °C cooler
  than Széna tér, the station nearest the dense streets (AGM1-021 = AGM6-001). In one SURFEX model run for April-October
  2045, raising natural surface in District XII's suburban grid cells from 40% to 70% (all trees) lowered area-mean daily
  minimum temperature by 0.3-1.2 °C (mostly under 0.6 °C) and tropical nights by 3.9; cutting it to 10% raised them by
  0.6-1.2 °C and 6.8-7.9 nights. HungaroMet concluded that losing green space had about twice the effect of adding it
  (AGM5-012…015, AGM6-002, AGSSP-021…023). This is a model sensitivity test, not a planting outcome (AGSSP-022).
- Budapest (L2): the air heat island in inner Ferencváros peaked at 2.5-3.5 °C between midnight and 3 a.m. in short
  campaigns in July 2016 (HEAT-001). The SURFEX model gives a mean summer night-time heat island of 2.1 °C (1971-2000),
  projected to shrink slightly under RCP8.5 because the countryside warms faster, not because the city cools (HEAT-002).
  Surface heat island (MODIS): monthly means about -2 to +5 °C (HEAT-004); in the 2022 drought it became undetectable as
  city and countryside both exceeded 40 °C afternoon surface temperature (HEAT-005). The 2021 Budapest strategy draft says
  surface temperature of dense areas can be up to 7 °C above the green belt (HEAT-018). Raising roof and road albedo in a
  SURFEX test lowered 2 m maximum air temperature by at most 0.16 °C city-wide but cut summer surface maximum by more than
  10 °C (AGM6-003, AGSSP-024).
- Heat and health (L2): deaths of people 65+ were 21.1% higher on heat-wave days (1992-2003, EuroHEAT) (HEAT-008); above
  about 24 °C daily mean, risk of death for ages 75+ rose about 7-10% per extra 1 °C (1993-2001) (HEAT-009); the July 2007
  heat wave: 1,158 excess deaths in Hungary, 267 in Budapest, district excess -2.9% to 148.6% (conference slides, not
  peer-reviewed) (HEAT-010). A model of summer 2015 attributes about 378 Budapest deaths (8.8% of summer deaths) to the
  heat island (HEAT-011).
- Official heat alert (L4): level I at a forecast daily mean of 25 °C for one day, level II at 25 °C for 3+ days, level III
  at 27 °C for 3+ days (HEAT-017, secondary government document).
- Single trees (L4, Szeged): under one large Japanese pagoda tree, air temperature was only 0.5 °C lower than in the sun, but
  mean radiant temperature about 20-22 °C lower and the felt-heat index PET 9.3 °C lower (HEAT-007). Share of sunlight
  through the crown (late September): 0.04 hackberry, 0.08 small-leaved lime, 0.13 Japanese pagoda tree, 0.21 horse
  chestnut; one horse chestnut went from 0.03 in July to 0.47 in late October (HEAT-006).
- Canopy at city scale (L5): +1% tree cover went with about 0.006 °C lower daytime air temperature but about 0.075 °C lower
  surface temperature (392 European urban areas) (HEAT-012). Tree-covered places were 8-12 K cooler at the surface than
  continuous built-up areas in hot extremes (HEAT-013). A JRC model: vegetation cools cities by 1.07 °C on average (up to
  2.9 °C), and at least 16% tree cover is needed for a 1 °C drop (HEAT-015). A Budapest ENVI-met model: trees on 40% of open
  space cooled near-ground air by over 3.5 °C by day in an open block, but slightly warmed median canopy air (0.1-0.2 °C) in
  blocks already shaded by buildings (HEAT-020).
- Tree performance: silver lime had the highest net photosynthesis of three Budapest roadside species in 2021 (HEAT-014);
  small-leaved lime was among the most drought-sensitive in stem growth, black locust among the most resistant (HEAT-019,
  growth only, cities confounded).

**Range of values.** Air heat island 2-3.5 °C at night (HEAT-001, HEAT-002); surface differences up to 5 °C monthly mean
(HEAT-004), up to 7 °C (HEAT-018), 8-12 K under trees vs built-up in extremes (HEAT-013). Felt heat under one tree -9.3 °C
PET (HEAT-007). City-scale air cooling per unit of canopy is small (0.006 °C per 1%) (HEAT-012).

**Gaps at L1-L2.**
- No measured air or surface temperature for Böszörményi út itself (MIN-011, README).
- No measured shade or PET value for any District XII street tree; species shade values are from Szeged (L4).
- No District XII heat-mortality figure; Budapest district excess in 2007 is from slides (HEAT-010).
- CLIMAAX canopy and shade layers are ranks only, and their direction is not stated for every layer (README).

**Conflicts.**
- **Size of the tree effect depends on what is measured**: air temperature (-0.5 °C under one tree, HEAT-007; 0.006 °C per 1%
  canopy, HEAT-012), surface temperature (8-12 K, HEAT-013), felt heat (-9.3 °C PET, HEAT-007), modelled city mean
  (1.07 °C, HEAT-015; 0.4 °C for 30% cover, HEAT-011). These are different quantities; they cannot be swapped.
- **Trees can slightly warm canopy air** in already shaded blocks (HEAT-020), while lowering night values.
- **Baselines differ a lot**: SURFEX gives Budapest about 33 heatwave days and 33 tropical nights a year in 1971-2000
  (HEAT-003, model reported to overestimate), while KLIMADAT gives District XII 8 heatwave days (1991-2020) and 1.5
  tropical nights (1971-2000), and Budapest 6.7 tropical nights (1991-2020) (SSP-004, SSP-005). Area (city grid vs hilly
  district), period and bias correction differ.
- HEAT-007 has an internal inconsistency (mean radiant temperature -22.1 °C in the abstract, -20.1 °C in the results); HEAT-012
  has one for night-time values.
- The existing GAME_SPEC heatwave day (minimum 21 °C at 05:00, maximum 35 °C at 15:00) has a minimum above 20 °C, so by
  the card definition every night is a tropical night (SSP-004); its daily mean (our arithmetic, assuming a smooth curve) is
  around 27 °C, i.e. at least level-I alert weather and near the level-III threshold if it lasts 3 days (HEAT-017). In
  District XII such nights are rare today (about 3 a year in 1991-2020, SSP-004). This is a fact about the spec, not a
  judgement on it.

---

## 4. Flora (native vs invasive plants)

**What is known.**
- District XII forests (L1): 1,160 ha, dominated by sessile oak, with beech, hornbeam, Turkey oak and common ash frequent
  (FLORA-001). The climate strategy says only about 25% of forest is good quality, nearly 50% has incomplete canopy closure
  and about 30% is over-mature (FLORA-002). Ördögorom: more than 600 species (not stated to be plants only), 44 protected
  (FLORA-003). After the Second World War the old oak and beech woods of Kis-Sváb-hegy were felled and manna ash grew in
  their place (AGM2-006). Rare plants persist only on shrinking rock-grassland patches (AGM2-003, AGM2-004). Denevér út
  grassland patch: 0.8686 ha, capital-protected (AGM2-001).
- Invasion inside the district (L1): the climate strategy names tree of heaven, knotweed and goldenrod as threats from
  infested neighbouring land, and calls tree of heaven a serious problem in joined-up garden areas (FLORA-004, qualitative).
  Warden cover grades in 2021 (estimates, not plots): Ördög-orom 10-25% black locust and Austrian pine (FLORA-011);
  Kis-Sváb-hegy 25-50% planted Austrian pine, 5-10% tree of heaven and box elder (FLORA-012); Denevér utca 10-25% common
  lilac and Russian olive (FLORA-013), with lilac pushed back only locally and temporarily and re-infestation "very high".
  The commonest aliens on Kis-Sváb-hegy include common lilac, Austrian pine, golden rain, tree of heaven, box elder and
  Canada goldenrod, most woody ones probably from the 1978 park-forest planting (AGM2-005).
- Gardens and green space (L1): green spaces outside forest have a high share of mostly non-native evergreens; residential
  gardens are monotonous, mainly lawn and evergreens (FLORA-005, qualitative). District pollinator plant list 2020 marks
  native species and recommends native herbs and shrubs, but also lilac and butterfly bush without a native mark
  (FLORA-015, FLORA-016). Waterworks sites: mowing cut from 5 to 2 a year, almost 2.5 ha more near-natural grassland, no
  species counts (FLORA-017). 800 m² of bee pastures sown in 2020 (FLORA-018). "Kertemben a természet" recognises
  near-natural gardens of at least 50 m² with vouchers of 100,000 / 50,000 / 25,000 Ft (FLORA-021). Survey of 1,282
  self-selected residents: 67% have a garden or plot, 55% a balcony (FLORA-019).
- Budapest (L2): tree of heaven present in 42% of 1,613 surveyed street sections and squares, in all 23 districts including
  XII (FLORA-028). More than 1,400 native plant species occur in Budapest, 197 protected (FLORA-014).
- Central Hungary and Hungary (L3-L4): in Southern Börzsöny, tree of heaven was found most often in neglected public green
  (38%), neglected gardens (21%) and along railways (18%) (FLORA-007). Black locust covered 24.2% of Hungary's forest area in
  2014 (FLORA-010), and managers of 144 protected areas named it the most harmful species in most of them (FLORA-023).
  Dense tree-of-heaven stands can displace other plants by shade and allelopathy (FLORA-029). Garden centres held 67 alien
  species, 7 new to Hungary (FLORA-022). Only 59% of responding local governments recognised tree of heaven (FLORA-008).
  Law: land users must stop common ragweed from forming flower buds; inspection within 5 days of a report (FLORA-024). EU
  list: 114 species, 49 plants, 5 marked widespread in Hungary (tree of heaven, common milkweed, Himalayan balsam,
  Japanese and Bohemian knotweed); black locust, goldenrods and ragweed are not on it (FLORA-009, FLORA-025). Invasive fines
  10,000-20,000,000 Ft by category (FLORA-026; whether a garden owner can be fined just for having a species was not
  established). Cutting or girdling tree of heaven makes it sprout; injecting 15% herbicide into cuts killed 86% in one trial
  (AGM6-006). Drought indices for forest zones: FAI class bounds beech < 4.75, hornbeam-oak 4.75-6.00, sessile/Turkey oak
  6.00-7.25, forest-steppe > 7.25 (AGM2-007, AGM2-008); beech's modelled dry limit at Ellenberg EQ about 28.9 (AGM2-009);
  beech mass mortality in Zala after the 2000-2004 droughts followed canopy-opening cuts (AGM2-010).
- Central Europe (L5): black locust threatens dry grasslands; review recommends tolerance in some places and strict
  eradication at valuable sites (FLORA-027).
- Project context: LIFE4OakForests restores about 1,555 ha of oak forest in Hungary (AGM3-001/002, AGM6-007); its news post
  reports 12 ha of invasive control by the Duna-Ipoly NP Directorate (FLORA-006).

**Range of values.** Infestation grades 1-4 (0-5% to 25-50% cover) on District XII reserves (FLORA-011…013); 42% of
Budapest street units with tree of heaven (FLORA-028); black locust 24.2% of national forest (FLORA-010).

**Gaps at L1-L2.**
- No measured species counts or cover for private gardens or street verges in District XII; no data on how fast tree of
  heaven spreads in the district (FLORA-007 gives no rate either).
- No District XII data on which garden plants escape; butterfly bush has no Budapest invasion data in these sources
  (FLORA-016).
- No local measurement of the effect of evergreen vs native planting on anything (FLORA-005 is qualitative).
- No L1 or L2 forest-dieback or drought-mortality data (beech data are from Zala, AGM2-010).

**Conflicts.**
- Black locust is both the largest forestry species group in Hungary (FLORA-010) and the most harmful species named by
  protected-area managers (FLORA-023); the review recommends tolerance in some places, eradication in others (FLORA-027).
- The district's pollinator list recommends common lilac, while lilac covers 10-25% of the protected Denevér utca grassland
  (FLORA-016; the juxtaposition is ours, not stated by any source). Lilac is not on the EU list (FLORA-025).
- The LIFE4OakForests post says invaded areas hold only 40-50 insect or plant species vs up to 500-600 per hectare in native
  forest, without a source (FLORA-006); the measured study (FLORA-029) gives no comparable number.
- Mowing at the Waterworks sites: 5 → 2 a year (FLORA-017) vs 5 → 2-3 in the district brochure.
- Hungarian name for tree of heaven: "mirigyes bálványfa" in the national EU-list table, "bálványfa" in district and city
  documents (FLORA-025).

---

## 5. Insects and pollinators

**What is known.**
- District XII (L1): in 2025, 101 bee, 14 hoverfly and 18 butterfly species were recorded on 11 sown bee pastures, mostly
  generalists (INSECT-001, not peer-reviewed). Vegetation height and flower and pollinator amount and species number were
  significantly higher on bee pastures than on mown controls in almost every case except April (INSECT-002, no effect sizes
  published). Mosaic mowing: about 30% of a site cut in early June, another 20-30% in July, at about 10 cm (INSECT-003).
  In 2022, the annually re-sown pastures were scarcely visited in spring and early summer, but in July-August all measured
  variables were significantly higher than on controls except green cover and flower abundance in August (INSECT-016;
  controls were not watered or weeded). Normafa's old forests host more than 400 beetle species, 6 Natura 2000 species, all
  dead-wood beetles (INSECT-008, method not given); their larvae need 3 years (Morimus) to 4-5 years (stag beetle) in old or
  dead wood (INSECT-009). The Damon blue's only Hungarian site is Harang-völgy; 15-45 individuals in the 2000s, only a few by
  about 2016, with badly timed mowing among the threats (INSECT-010). The district subsidises 50% of trunk injection
  (45,000 HUF per tree) against horse-chestnut leaf miner and lace bugs; the municipality states protection of 3 years
  (horse chestnut) / 2 years (plane, oak) with at least 90% efficacy in year 1 (INSECT-006, municipal claim). District XII
  was a BeePathNet (URBACT) partner 2018-2021 (AGM3-003).
- Budapest (L2): Wildflower Budapest sites mown 1-2 times a year had taller vegetation, and pollinators tended to be higher
  in spring and early summer; by August only height still differed; effects "relatively minor" in the 2022 drought
  (INSECT-015). In year one of the programme, plant species on pastures at least doubled, in some cases quadrupled
  (INSECT-018, municipal text). First Hungarian brown marmorated stink bug: Buda Arboretum, 2013 (AGM3-004).
- Hungary (L4): of 5,917 pollinators counted in Budapest and Veszprém (2022), 64.0% were solitary bees, 7.6% honey bees
  (INSECT-017). Horse-chestnut leaf miner: 3 generations in 1995 in Keszthely (INSECT-019); about 59% of pupae overwintered
  (INSECT-021); more adults per 100 g of litter under street-row trees (24) than in stands (9) in Sopron (INSECT-022). Box
  tree moth first recorded 2011 in Sopron (INSECT-007, AGSSP-011); oak lace bug first found 2013 (AGSSP-012).
- Central Hungary (L3): in the Vácrátót botanical garden wild bees did not prefer plants by origin; honey bees preferred
  North American plants (INSECT-024).
- Central Europe (L5): across 28 European urban datasets, pollinator-friendly management had positive pooled effects on
  abundance and richness and never a negative pooled effect (INSECT-004); bumblebees and butterflies gained most, honey bees
  showed no significant effect (INSECT-005; estimates are odds ratios on rescaled data, not "x times more"). Twice-a-year
  mowing in Tübingen held all 6 endangered bee species found (INSECT-011, n = 5 pairs). Dresden partially mown meadows:
  13.6-24.8 insect species per visit vs 0-3 on lawns; arthropod biomass 1.26-4.51 g vs 0.01-0.33 g per 100 sweeps
  (INSECT-012, INSECT-013). Vienna green roofs: 6-65 wild bee species per roof (INSECT-014). Carpathian Basin surveys:
  hoverflies, butterflies and bumblebees declined strongly, more than 90% in certain butterflies, while most stinging wasps
  and bees increased; authors call the crisis "present but moderate" (INSECT-023). Stink bug development in Croatia used a
  12.2 °C threshold; two generations a year (AGM3-005, AGSSP-010).

**Range of values.** Species counts on District XII pastures: 133 in one season (INSECT-001). Effect of less mowing:
direction positive (INSECT-002, INSECT-004, INSECT-015), size small in a drought year (INSECT-015) and large in Dresden
(INSECT-012/013).

**Gaps at L1-L2.**
- No published effect sizes for District XII (INSECT-002 says "significant" without numbers); no per-site counts.
- No L1-L2 data on private gardens, balconies or street trees as insect habitat.
- No L1-L2 data on temperature-driven pest changes (generations per year) for Budapest; pest life-history data are from
  Keszthely and Sopron in the 1990s (INSECT-019, -021, -022).
- No District XII count of dead-wood beetles with a stated method (INSECT-008).

**Conflicts.**
- Bee-pasture results differ by year and method: scarcely visited in spring 2022 when re-sown each spring (INSECT-016) vs
  higher in almost every case except April in 2025 under mosaic mowing and native perennial seed (INSECT-001, INSECT-002).
- Control mowing frequency: 8-10 a year in the city's text (INSECT-018) vs 3-4 in the peer-reviewed study (INSECT-015).
- Native vs non-native plants: wild bees showed no preference in Vácrátót (INSECT-024), while native wild perennials got 67%
  of native insect visits in Darmstadt (HOME-019); the 2022 study's authors recommend native, mostly perennial seed
  (INSECT-016).
- First Hungarian box tree moth record: 2011 (INSECT-007) vs 2010 in a trap leaflet (not verified).

---

## 6. Large animals (and other vertebrates)

**What is known.**
- Wild boar, District XII (L1): 120 boar removed from the built-up area between late October/early November 2025 and end of
  March 2026 with 7, later 9, cage traps; 16 were adult sows (FAUNA-001, FAUNA-002). Trend: 48 (Dec 2025) → 83 (mid-Feb
  2026) → 106 (3 March 2026) → 120 (end March) → about 206-207 by the 22 October 2026 session (FAUNA-010, AGM4-005,
  AGM4-006; captions can garble numbers). Pilisi Parkerdő removed 143 boar in the outer forest area in 12 months
  (FAUNA-003). Animals cannot be released because of African swine fever rules (FAUNA-001). After 2019 rules stopped
  trapping and release, the municipality says 5-6 years without culling let the built-up population grow to "several
  hundred" (FAUNA-008, political framing noted). Estimates of 300-500 boar have no stated method (FAUNA-005, AGM4-007).
  Groups of 25-30 are reported; the national density target is 0.5 per km² (FAUNA-007). Two GPS-collared sows used home
  ranges of 37.2 ha and 9.2 ha (90% kernel) and spent 85% and 93% of fixes in inhabited areas, 98-100% in summer
  (FAUNA-013, FAUNA-014, AGM4-001…004; two animals only). Rooting was found at 42% of points at János-hegy/Normafa, 7.5% at
  Széchenyi-hegy, none in Farkasréti Cemetery (Jan-May 2018) (FAUNA-016). The municipality lists green waste, pet food,
  fallen fruit, vegetable beds, ponds, pools and irrigated lawns, abandoned plots and poor fences as attractants (FAUNA-006,
  municipal reasoning). Budget 2026: 23 M Ft fence grant, 4 M count, 4 M deterrents, 9 M camera traps, 5 M equipment
  (FAUNA-004); the October 2026 agenda proposed up to 50%, max 500,000 Ft per property for fences (FAUNA-009). Feeding wild
  animals is banned, fine up to 200,000 HUF (HOME-002). Neighbouring municipalities reported almost no culls in 2025
  (FAUNA-011, survey not exhaustive).
- Buda and Budapest (L2): of 47 resident reports, fence damage 49%, rooting 45%, vegetable-garden damage 21%; boar found
  most often in forest (35.7%) and abandoned fenced gardens (28.6%), least in well-kept gardens (3.6%) (FAUNA-015,
  secondary). Buda boar stomachs were dominated by plants (acorns 22% and 55.5% in two periods, maize 19.5% and 31%), with
  household waste rare (FAUNA-017). Buda boar are more inbred than surrounding groups (FAUNA-022). Stone martens in
  Budapest eat mostly fruit (37.3%) (FAUNA-018). 247 hedgehogs in one central park carried a mean 26.5 ticks each
  (FAUNA-021).
- Other vertebrates (L1): Béka-tó near Normafa holds smooth newt and agile frog (AGM4-012); several springs have dried up
  (AGM4-011, AGSSP-015). Pannon lizard: strictly protected, EU Annex IV only (AGM4-013); threatened by black locust, tree
  of heaven and lilac (AGM4-014).
- Hungary and Central Europe (L4-L5): urban martens use 11 up to 100-150 ha (FAUNA-019); urban fox density 2-37 per km²
  (FAUNA-020, mainly outside Hungary); Polish urban sows had 4.3 piglets vs 3.8 in forest (FAUNA-024, secondary); Berlin
  urban boar mainly eat natural food (FAUNA-025); roe deer in Kraków occur less where night lighting is stronger (FAUNA-023).
  Boar population growth is most sensitive to adult survival in poor years and juvenile survival in good years; frequent
  beech mast years and mild winters raise growth (AGM4-008…010).

**Range of values.** Removals 120 in half a year to about 207 in about a year (FAUNA-001, FAUNA-010); estimates 300-500
(no method); home ranges 9.2-37.2 ha (n = 2); piglets 3.8-4.3 per sow (measured, Poland) vs 6-8 per sow per year
(municipal rule of thumb).

**Gaps at L1-L2.**
- **No boar count with a method.** The drone count was announced for November 2026 (assembly notes, §11); no result yet.
- No measured effect of fences, grants or bin rules on boar visits.
- No District XII data on foxes, martens, deer or hedgehogs.
- No local link between drought, acorn crop and boar incursions beyond residents' accounts (FAUNA-012, 2017).

**Conflicts.**
- Piglets: municipality 6-8 per removed sow per year (FAUNA-002) vs a wildlife-park manager's 4-6 per litter (FAUNA-012) vs
  measured 3.8-4.3 (FAUNA-024).
- The 300-500 estimate refers to District XII in one source and to the Buda Hills in and just outside the city in another
  (FAUNA-005, AGM4-007); the district paper later called "at least 300 in the built-up area" poorly founded.
- Food: the municipality stresses garden attractants (FAUNA-006); stomach studies find mostly natural food and little waste
  (FAUNA-017, FAUNA-025).
- Last year of trapping before the stop: 2019 rules (FAUNA-008) vs 2018 per a councillor interview.

---

## 7. Soil and water

**What is known.**
- District XII (L1): about 83% of the 148.5 km sewer network is combined and only 3% separate rainwater, against 46% and 13%
  for Budapest (WATER-006, AGM5-004, AGSSP-016). The calibrated SWMM model (about 5,000 manholes, 3,100 inlets) shows the
  August 2024 storms (10-25 mm in 90-120 minutes, roughly 2-4-year events) exceeded the network (WATER-005, AGM5-005); in
  heavy rain manhole covers can lift (AGM5-017). Typically 70-90% of rainwater goes straight into sewers (AGM5-008).
  Infiltration of rainwater is banned in general (groundwater, landslide-prone areas) (WATER-007). Building rules: at least
  30% of new paving permeable, green roof on new flat roofs above 40 m², and in some zones 1 m³ closed tank per 50 m²
  (thresholds 20-500 m² by zone plan) (WATER-008, HOME-023). Built LIFE Városi Eső measures (design capacities, not
  measured): Pagony utca rain garden about 65 m³ (WATER-001); about 500 m² green roofs holding about 16 m³ (WATER-002);
  cisterns 30 m³ Diana utca and 20 m³ Öröm utca (WATER-003, AGM5-010/011). Grey buffers: about 2,000 m³ (Normafa kapuja)
  and 4,000 m³ (Új Eötvös út) (WATER-004). 217 rain barrels of 300 L sold in 2023 (WATER-009). About 6,000 m³ of hydrant
  water watered small beds and 144 young trees in 2023 (WATER-010); young trees now need watering to age 5, not 3
  (AGM5-009). Planned Margaréta tanks: 2 × 10 m³; full tanks water 25 street trees (80 L each) or 100 m² of beds (WATER-011,
  AGSSP-020). 26 resident flooding reports 2010-2015, of about 960 in Budapest (WATER-012). Streams: Nagy-Ördög-árok 42.17
  km² catchment, 1% outflow 25.63 m³/s (AGSSP-018, AGM5-001…003). 15 springs and ponds listed in 2018, 6 dried up (AGSSP-015).
- Budapest (L2): soil sealing 44% of the city area, practically unchanged 2006-2018 (WATER-021). Generic water balance: about
  10% runoff on natural ground vs 55% in dense city areas, deep infiltration 25% vs 5% (WATER-013, textbook figure).
  Runoff coefficients: 0.7 paving stones, 0.1 grass grid, 0.03-0.1 green space (WATER-014); 0.8-0.9 asphalt/concrete, 0.1-0.15
  unpaved (HOME-017). Design rain intensities should be multiplied by 1.2-1.8 for 2030-2070; about half of models give a
  10-30% rise in short-rain intensity (WATER-015). New permeable paving infiltrates 10³-10⁴ mm/h but loses about half each
  year (WATER-020). Green roofs: typical yearly retention 50% (8-10 cm) to 90% (> 50 cm) (WATER-024, design figures).
  Growing-season dry spells: about 53 days (10-year) to about 72 days (100-year) in 1900-2000 (WATER-022). Budapest tap
  water used for watering rose 37% on average 2018-2022 (WATER-010, HOME-022). Projections for stormwater used 15
  EURO-CORDEX runs under RCP4.5 (AGM1-020, AGM5-007).
- Central Hungary and Hungary (L3-L4): Nagykovácsi: thunderstorms up to 80-100 mm cited; 46% of surveyed households
  collected rain (late 2000s data) (WATER-017). Up to 20 mm/h can be held by green infrastructure, 20-40 mm/h also needs
  storage, 40+ mm/h needs grey infrastructure (WATER-018, secondary). Green roofs cut yearly runoff 22-70% (WATER-019,
  secondary). Hungary lost 22 rainy days a year since 1901; the longest dry spell "seems" to have lengthened 4 days up to
  about 2000 (WATER-023).
- Central Europe (L5): two 1 m² green-roof test beds near Prague: single-storm runoff coefficients 0.04-1.00, estimated
  maximum retention about 5.35-7.7 mm (WATER-016).

**Range of values.** Storage units from 0.3 m³ (barrel) to 4,000 m³ (buffer tank) (WATER-009, WATER-004); runoff
coefficients 0.03-0.9 (WATER-014, HOME-017); green-roof yearly retention 22-90% (WATER-019, WATER-024).

**Gaps at L1-L2.**
- **No measured performance of any District XII rain garden, green roof or cistern**; all are design capacities
  (WATER-001…003).
- No soil-moisture or groundwater data for District XII; no local drought impact on trees beyond the watering-age change
  (AGM5-009).
- Flood-model map values in the LIFE plan were not extracted (README).
- No Böszörményi út drainage-capacity figure; only the rank (CLX-004) and the catchment text (MIN-006).

**Conflicts.**
- Infiltration is banned in general (WATER-007), yet the Pagony utca rain garden infiltrates and an older rule requires
  infiltration on karst (WATER-007 notes).
- Green-roof storage: the LIFE design figure implies about 32 L/m² (16 m³ on 500 m², our arithmetic) (WATER-002), while the
  measured Prague test beds give an estimated maximum of about 5.35-7.7 mm, i.e. 5-8 L/m² (WATER-016). Different systems,
  but an order-of-magnitude difference.
- Margaréta tanks: 25 trees × 80 L = 2 m³, far below the 20 m³ capacity; the source does not say how many waterings a full
  tank covers (WATER-011).
- Cistern duty: 1 m³ per 500, 50 or 20 m² depending on the zone plan (WATER-008).
- Flood reports fell to 5 in 2018-2023 (WATER-012), which reflects reporting, not necessarily fewer floods.

---

## 8. SSP climate (episodes 2040, 2060, 2080)

**Key facts before the table.**
- **No SSP-labelled projection exists below L5 for temperature or rain.** HungaroMet's projections (KLIMADAT, SURFEX) use
  RCP4.5 and RCP8.5 only; no SSP-based HungaroMet projection was found (SSP-016). KLIMADAT District XII values pool four runs
  (ALADIN-Climate and REMO, each under RCP4.5 and RCP8.5) into one min/median/max, so they **cannot be mapped to SSP1-2.6,
  SSP2-4.5 or SSP5-8.5** (SSP-001…006). The low end is not necessarily the low-emission run: REMO warms much less than ALADIN
  (SSP-026).
- The only SSP-labelled local value is the CLIMAAX drought index (WASP, one value for the whole district, periods not stated;
  no SSP2-4.5 layer) (SSP-008, AGSSP-006).
- SSP-labelled temperature and rain values exist only for the IPCC AR6 region "Western and Central Europe" (WCE, land only,
  France to western Russia; 32-34 CMIP6 models, raw, no bias correction) (SSP-019…024), and globally (SSP-025).
- Scenarios barely differ by 2031-2050 and diverge strongly by 2071-2090 (WCE annual: 1.2 / 1.4 / 1.8 °C vs 1.4 / 2.2 / 4.5 °C)
  (SSP-021 notes).
- Observed District XII hot days for 1996-2025 (21.9 a year) are already above the pooled model median for 2001-2030 (15.6)
  and close to the median for 2026-2055 (22.8) (SSP-007).
- In the ALADIN-driven SURFEX runs, RCP4.5 shows **larger** heat-index changes than RCP8.5 for 2031-2060 (SSP-009, also
  CLX-002, AGSSP-008); for 3-hour rain, RCP4.5 also shows the larger rise (CLX-007).

**Period windows.** Game episode → windows in the cards: 2040 → WCE 2031-2050, KLIMADAT 2026-2055 (centred 2040.5), IPCC
global 2021-2040; 2060 → WCE 2051-2070, KLIMADAT 2046-2075, IPCC 2041-2060; 2080 → WCE 2071-2090, KLIMADAT 2066-2095, IPCC
2081-2100 (window centred about 2090, not 2080).

**Table.** Cell = median [range]. WCE ranges are 10th-90th percentile across models; KLIMADAT ranges are min-max across 4
runs; IPCC ranges are "very likely". "GAP" = no verified value for this cell. Changes are against the baseline given in the
row label.

| Variable (unit, baseline) | Level | Scenario | 2040 | 2060 | 2080 | Cards |
|---|---|---|---|---|---|---|
| Annual mean temperature change (°C vs 1995-2014), WCE | L5 | SSP1-2.6 | 1.18 [0.74-1.79] | 1.41 [0.84-2.24] | 1.35 [0.99-2.34] | SSP-019 |
| | L5 | SSP2-4.5 | 1.35 [1.00-2.04] | 1.81 [1.45-2.90] | 2.18 [1.75-3.43] | SSP-020 |
| | L5 | SSP5-8.5 | 1.75 [1.18-2.45] | 3.04 [2.13-3.75] | 4.46 [3.16-5.77] | SSP-021 |
| Annual mean temperature, District XII (°C; 1991-2020 = 10.30) | L1 | **RCP4.5+8.5 pooled, not SSP** | 10.98 [10.61-11.33] | 11.68 [10.47-12.51] | 12.32 [10.85-13.37] | SSP-001 |
| | | SSP1-2.6 / SSP2-4.5 / SSP5-8.5 | GAP | GAP | GAP | – |
| Summer (JJA) temperature change (°C vs 1995-2014), WCE | L5 | SSP1-2.6 | 1.4 [0.85-1.92] | 1.7 [0.92-2.63] | 1.65 [1.01-2.98] | SSP-022 |
| | L5 | SSP2-4.5 | 1.5 [0.90-2.15] | 2.0 [1.33-3.18] | 2.57 [1.77-4.11] | SSP-022 |
| | L5 | SSP5-8.5 | 2.0 [1.20-2.86] | 3.3 [2.39-4.67] | 5.07 [3.31-7.00] | SSP-022 |
| Summer temperature change, Hungary (°C, 2020-2045 vs 1985-2010), one WRF run | L4 | SSP5-8.5 | +0.7 (single run, no range) | GAP | GAP | SSP-018 |
| Summer (JJA) mean temperature, District XII (°C; 1991-2020 = 20.32) | L1 | **pooled, not SSP** | 20.75 [20.31-21.17] | 21.46 [20.15-22.14] | 21.92 [20.59-23.24] | SSP-002 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Hot days, Tmax ≥ 30 °C, District XII (days/yr; 1991-2020 = 19.3; observed 1996-2025 = 21.9) | L1 | **pooled, not SSP** | 22.76 [16.81-26.71] | 26.86 [16.44-34.12] | 31.57 [19.95-40.89] | SSP-003, SSP-007 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Hot days, Hungary (extra days/yr vs 1971-2000 = 17.2) | L4 | **RCP pooled** | +2 to +8 (2021-2050) | GAP | +6 to +27 (2071-2100) | SSP-017 |
| Tropical nights, Tmin > 20 °C, District XII (nights/yr; 1991-2020 = 3.4) | L1 | **pooled, not SSP** | 10.38 [7.89-12.22] | 14.77 [7.45-21.61] | 18.67 [10.37-35.93] | SSP-004 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Tropical nights, Budapest (extra nights/yr, 2031-2060 vs 1971-2000; spatial range) | L2 | **RCP4.5+8.5, not split** | +12 to +26 (2031-2060) | GAP | GAP | SSP-010 |
| Heatwave days, daily mean ≥ 25 °C, District XII (days/yr; 1991-2020 = 8.0) | L1 | **pooled, not SSP** | 14.48 [10.74-17.21] | 19.34 [10.03-25.06] | 23.32 [13.00-34.55] | SSP-005 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Heat-alert days (daily mean ≥ 25 °C), Budapest (extra days/yr, 2031-2060 vs 1971-2000; spatial range) | L2 | RCP4.5 | +12 to +24 | GAP | GAP | SSP-009, AGM1-019 |
| | L2 | RCP8.5 | +7 to +14 | GAP | GAP | SSP-009, AGM1-019 |
| Frost days, Tmin < 0 °C, District XII (days/yr; 1991-2020 = 90.3) | L1 | **pooled, not SSP** | 74.34 [64.06-85.54] | 63.91 [46.20-86.29] | 52.27 [39.09-84.51] | SSP-006 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Summer (JJA) rain change (% vs 1995-2014), WCE | L5 | SSP1-2.6 | -2.7 [-9.5 to +3.9] | median within -2 to -4; exact value and range GAP | -2.5 [-11.4 to +4.7] | SSP-023 |
| | L5 | SSP2-4.5 | median within -4 to -7; exact value and range GAP | -6.3 [-15.4 to +0.4] | -6.5 [-14.9 to +1.5] | SSP-023 |
| | L5 | SSP5-8.5 | about -5; range GAP | -10.9 [-20.1 to -1.1] | -19.4 [-33.4 to -7.6] | SSP-023 |
| Summer (JJA) rain, Budapest (mm/month; 1991-2020 = 62.4) | L2 | **pooled, not SSP** | 57.12 [44.29-65.35] | 56.83 [53.49-67.91] | 57.18 [49.80-68.04] | SSP-013 |
| | | SSP1-2.6 / 2-4.5 / 5-8.5 | GAP | GAP | GAP | – |
| Winter (DJF) precipitation change (% vs 1995-2014), WCE | L5 | SSP1-2.6 | 4.7; range GAP | median within 5-7; exact value and range GAP | 7.0 [-1.3 to +15.5] | SSP-024 |
| | L5 | SSP2-4.5 | 5.2; range GAP | median within 5-8; exact value and range GAP | 7.9 [2.2-16.9] | SSP-024 |
| | L5 | SSP5-8.5 | 5.3; range GAP | about 10; range GAP | 13.9 [7.0-29.2] | SSP-024 |
| Winter precipitation change, Hungary (%, 2020-2045 vs 1985-2010), one WRF run | L4 | SSP5-8.5 | +12 (single run) | GAP | GAP | SSP-018 |
| Winter (DJF) precipitation, Budapest (mm/month; 1991-2020 = 36) | L2 | **pooled, not SSP** | about 38-39 (exact value GAP) | 38.38 [37.19-39.46] | about 38-39 (exact value GAP) | SSP-014 |
| Drought hazard WASP index, District XII (0-1; historical = 0.663) | L1 | SSP1-2.6 | 0.628 (period not stated) | ← same single layer | ← same single layer | SSP-008, AGSSP-006 |
| | L1 | SSP2-4.5 | GAP (no layer) | GAP | GAP | SSP-008 |
| | L1 | SSP5-8.5 | 0.707 ("near future", period not stated) | GAP | 0.788 ("far future", period not stated) | SSP-008, AGSSP-006 |
| Global warming (°C vs 1850-1900), IPCC windows 2021-2040 / 2041-2060 / 2081-2100 | global | SSP1-2.6 | 1.5 [1.2-1.8] | 1.7 [1.3-2.2] | 1.8 [1.3-2.4] (2081-2100) | SSP-025 |
| | global | SSP2-4.5 | 1.5 [1.2-1.8] | 2.0 [1.6-2.5] | 2.7 [2.1-3.5] (2081-2100) | SSP-025 |
| | global | SSP5-8.5 | 1.6 [1.3-1.9] | 2.4 [1.9-3.0] | 4.4 [3.3-5.7] (2081-2100) | SSP-025 |

Other climate cards with scenario or period that do not fit the grid: days with > 10 mm rain in Budapest, +2-3 (RCP4.5) and
+2-4 (RCP8.5) on a baseline of 16, 2031-2060 (SSP-011); longest dry spell in Budapest about 32 days, change unclear by
2031-2060 (SSP-012); 3-hour rain change +34.1 (RCP4.5) vs +17.4 (RCP8.5), unit likely %, 2041-2070, one model chain (CLX-007);
design rain multiplier 1.2-1.8 for 2030-2070, medium-emission scenario (WATER-015); Budapest heatwave days +14 / +40 and
tropical nights +17 / +47 by 2021-2050 / 2071-2100 under RCP8.5 in SURFEX on high model baselines (HEAT-003); Budapest
homogenised warming 1.77 °C over 1901-2025 (SSP-016); 1991-2020 normals at Pestszentlőrinc: July 22.5 °C, 586 mm a year
(SSP-015).

**Gaps.**
- Every District XII (L1) and Budapest (L2) cell for an SSP is a gap: local data exist only as RCP-pooled ranges.
- WCE values (L5) are regional means over a very large area, raw GCMs. The card authors expect Budapest summers to warm
  somewhat more than the WCE mean; this is their expectation, not a source statement (SSP-019 notes).
- Several WCE cells have the median only through the claim's rounded span, with no range (summer rain 2040/2060, winter
  rain 2040/2060).
- No SSP2-4.5 drought layer; WASP periods unknown.
- No IPCC global window centred on 2080.

**Conflicts.**
- RCP4.5 > RCP8.5 for several Budapest heat and rain indicators in single model chains (SSP-009, CLX-002, CLX-007) vs the
  multi-model WCE ordering SSP1-2.6 < SSP2-4.5 < SSP5-8.5 (SSP-019…022).
- Observed District XII hot days already above the 2001-2030 model median (SSP-007); REMO underestimates hot days (SSP-026).
- Dry spells: Budapest change unclear to 2031-2060 (SSP-012), while WCE summer rain falls clearly only under SSP5-8.5 after
  2050 (SSP-023).
- WASP drought hazard under SSP1-2.6 (0.628) is slightly **below** historical (0.663) (SSP-008).

---

## 9. Governance (district, city, Covenant of Mayors, assemblies)

**What is known.**
- District XII (L1): the climate strategy targets a 40% cut of energy-related emissions by 2030 vs 2015 (305,621 → 183,345 t
  CO2/yr) and a target value of 0 for 2050, while the vision text says the district "approaches" carbon neutrality
  (GOV-001). No monitoring report on district progress was found (GOV-001). Buildings caused nearly 83% of 2015 emissions
  (GOV-002). The 2018 SECAP draft expected the municipality to pay only about 3% of mitigation costs (about 83 M HUF a year)
  and about 50% of adaptation costs (about 31 M HUF a year), and warned that reporting "will run into difficulties" without
  continuous monitoring and a dedicated officer (GOV-003…005; consultation draft). In a self-selected 2021 survey of 1,017
  residents, 60% planned no building-energy investment (GOV-006). The district pays a state "solidarity contribution" of
  about 2.10 bn HUF (2025) and 2.39 bn HUF (2026) (GOV-007). MARCAdapt pilot: 1 Oct 2024 – 31 Jul 2026, €163,500, 100% EU
  funded (AGM1-010/011). The Interreg #mountgreenfra project (Nov 2024 – Apr 2027) is led by Hegyvidék (AGM5-016).
- Budapest (L2): city emissions fell 8.7% 2015-2023, short of the 20% that would be on schedule for its 40%-by-2030 target
  (GOV-019); the target was raised from 15% (2018) to at least 40% (2021 SECAP) (GOV-021). The city says it directly
  influences only 5% of city CO2 and indirectly 27% (GOV-020). Participatory budget: 1 bn HUF a year, voters 13,000 →
  25,000 (GOV-016); of 80 winning ideas from five cycles, 36 completed, 42 under way, 2 not implementable, with completion
  falling with age of the cycle (GOV-017); 40 of 64 winners were classed by the city as climate-related, 12 completed by
  early 2025 (GOV-022). Budapest's solidarity contribution: about 89.1 bn HUF (2025) and 97.7 bn HUF (2026) (GOV-008).
- Hungary (L4): 346 Covenant signatories; only 19% reported a climate risk assessment and 17% adaptation actions (GOV-012).
  Grants for writing city climate strategies were very low (one case 3-3.2 M HUF), leading to template-like strategies
  (GOV-015, interviews).
- Europe (L5): only about 33% (light) and 24% (complete) of due Covenant monitoring reports were submitted (GOV-009); the JRC
  forecasts a 48.5% cut by 2030 against a targeted 57% (GOV-010); 12% of reported adaptation actions are completed, 38% not
  started (GOV-011); cancelled or not-started adaptation actions outnumbered started ones in a cleaned subset, and social
  inequity was the most negative predictor of progress (GOV-013); cities reporting by 2019 cut emissions 24%, with
  Central-Eastern Europe less effective than the North (GOV-014). Across 29 democracies, "soft" climate measures rose before
  elections while "hard" measures stayed stable (GOV-018, national level).
- Assemblies (L1 and L2; machine captions): see §11. In short: the District XII sessions of 2026-09-24 and 2026-10-22
  contain wild-boar decisions with money and dates, a Böszörményi út timetable that keeps moving, and no climate, drought,
  rainwater or Green Office budget item; the Budapest session of 2026-10-30 never mentions District XII, the Green Office or
  Böszörményi út.

**Range of values.** Targets 15-57% cuts by 2030 (GOV-021, GOV-010); achieved 8.7% (Budapest, GOV-019) to 24% (European
sample, GOV-014); implementation shares 12-45% (GOV-011, GOV-017).

**Gaps at L1-L2.**
- No District XII monitoring of the 2030 target; no measured district emissions after 2015.
- **No Green Office budget, staffing or work plan** in any verified source; in the assemblies the Green Office is mentioned
  only in passing (§11).
- No official minutes (jegyzőkönyv) or vote lists checked for any assembly session.
- The content of the Budapest heat package (item 7), the priority-green-space decree amendment (item 4) and the Youth Climate
  Protection Fund (item 8) is not known; they were adopted without debate on substance (SDxODelnBdU notes).

**Conflicts.**
- District 2050 target value 0 vs "approaches carbon neutrality" in the same strategy (GOV-001).
- The 42% in the district strategy is given twice with two meanings (service buildings' share; electricity's share) (GOV-002).
- Participatory-budget status differs between the monitoring report (early 2025) and the live tracker (GOV-017 vs GOV-022);
  the tracker is newer.

---

## 10. Household actions

**What is known.**
- District XII (L1): no district heating, so home heating is almost entirely gas; homes caused 120,565 t CO2 in 2015, 61%
  from gas (HOME-025). 396 cars per 1,000 residents (2020); private cars emitted 48,028 t CO2 vs 3,554 t for public
  transport inside the district in 2015 (HOME-024). Almost one third of household waste is "potentially compostable"
  (HOME-001, municipal statement). Feeding wild animals is banned, fine up to 200,000 HUF (HOME-002). Rain barrels: 217 sold
  in 2023, no measured effect (HOME-021). Cistern duty 1 m³ per 20-50 m² of new paved surface; modular green roofs about
  58,000 HUF/m² (HOME-023).
- Budapest (L2): homes caused 39.1% of city CO2 in 2023 (HOME-003); transport 1.69 Mt, only 1% below 2015 (HOME-004). Trip
  length share 2024 (preliminary): public transport 32%, walking 6%, cycling 5%, vs 43%, 12%, 2% in 2017 (HOME-005). BKV
  claims about 148 g CO2 saved per passenger-km when switching from car (HOME-016, no method). Rooftop rain in an east-Pest
  model: 190-300 m³ a year, 10 m³ tank, payback about 10 years for an apartment-building example (HOME-018, model, not
  District XII). Runoff 80-90% from asphalt vs 10-15% from unpaved ground (HOME-017). Watering water use +37% 2018-2022; 375
  private pools in District XII (HOME-022). Less mowing: see HOME-008 (= INSECT-015).
- Hungary (L4): households threw away 59.9 kg food per person per year (2022), 40.2% avoidable (HOME-006), 62 kg in 2023
  (HOME-007). MNB model for a 1945-1980 family house: cumulative bill savings 8% (loft) → 19% (walls) → 52% (windows) → 83%
  (boiler, radiators) → 90% (rooftop solar), cumulative cost 0.6 → 11.3 M HUF (HOME-011); such houses use roughly four times
  the energy of AA-CC homes (HOME-012). New windows cut calculated cooling demand by 55% in one 1980s house; adding external
  roller shutters brought calculated cooling demand to zero (HOME-015, calculation, not a comfort promise). 54% of the top
  earnings tenth lived with air conditioning vs 20% of the bottom tenth (HOME-014).
- Central Europe (L5): air-conditioner outdoor units on walls raised modelled Berlin air temperature by up to 0.5 K by day
  and 0.6 K at night, with every building assumed to have AC (HOME-013); +2 K setpoint cut AC energy about 16% (HOME-026).
  Heat pumps in existing German homes: seasonal performance 3.1 (air) and 4.1 (ground) (HOME-020); 19-47% (air) and 39-57%
  (ground) lower calculated CO2 than gas boilers on the 2018 German mix (HOME-027). Native wild perennials got 67% of native
  insect visits in Darmstadt (HOME-019). Partial mowing: HOME-009/010 (= INSECT-012/013).

**Range of values.** Energy-bill savings 8-90% by renovation step (HOME-011, model); food waste 59.9-62 kg/person/yr
(HOME-006, HOME-007); AC access 20-54% by earnings tenth (HOME-014).

**Gaps at L1-L2.**
- No District XII data on household AC, insulation level, heat pumps, solar panels after 2021 (GOV-006 survey: 1,003 of
  1,017 had no solar panels, self-selected sample), or composting rates.
- No measured household water saving from barrels or tanks anywhere in District XII.
- No Hungarian heat-pump field data; no Hungarian electricity-mix CO2 figure in the cards (HOME-027 uses the German mix).

**Conflicts.**
- Cars per 1,000 residents: 396 vs a mention of 460 in the same paragraph (HOME-024).
- No direct conflict between cards. Two related findings point in different directions and have different strength:
  shutters plus new windows bring calculated cooling demand to zero in one Hungarian house (HOME-015, calculation), while
  air conditioners add outdoor heat in a Berlin model that assumes AC in every building (HOME-013). There is no Budapest
  value for either effect.

---

## 11. Assemblies: what matters for the Green Office role

Sources: V1 = District XII council, 2026-10-22 (OMtquTsbzFg, L1); V2 = District XII council, 2026-09-24 (wjGsVPMLGg4, L1);
V3 = Budapest General Assembly, 2026-10-30 (SDxODelnBdU, L2). All from machine captions; quotes in the notes are exact caption
text, timestamps as [hh:mm:ss]. Classification rule used in the notes (CHARTER §1 6a): **SUBSTANTIVE** = at least one of
budget amount, deadline, or responsible body/person is stated; **PERFORMATIVE** = none is. Tone is not used. Before any of
this is shown with a real name, check it against the video or the jegyzőkönyv.

**What the sessions say about the Green Office itself.** Very little. Its budget, staff and work plan never come up (V1
"Not found"; V2 §2.1). Its head is not named and does not speak in V1 or V2. V3 never mentions it.
- V2 [03:49:08]: the chief financial adviser (speaker by context) reports that "the head of the Green Office" told them some
  planned items "will certainly not be carried out this year"; the lines were used to cover a reallocation. A councillor
  restates this as planning maintenance "knowing it will not happen anyway" [03:49:47]; the adviser says she twists his
  words [03:51:03].
- V2 [05:26:54]: Élő Norbert says the February promise of itemised accounts for the Green Office's small items has not been
  kept (reported promise; PERFORMATIVE, borderline).
- V2 [03:52:53]: the January-July 2026 budget-execution report was **not adopted** (read as 9 yes / 8 no / 1 abstain).
- V1 [01:43:47]: the deputy office head presenting the boar-fence grant says it follows existing grants of "our office"
  (yard greening, raised beds); V1 [06:19:37] Fekete Orsi refers to "the deputy head of the Green Office" having spoken on
  the grant call. This suggests, but does not prove, that the presenter is from the Green Office.
- V1 [06:32:00]: the chair says the Green Office ordered the seating on Városháza tér from Faber Kft, "I think" in August.

**Substantive commitments that touch the Green Office's field** (B = budget, D = deadline, R = responsible body):

| Commitment | Session, time | B / D / R | Status |
|---|---|---|---|
| Boar-fence grant: max 500,000 Ft per property, 23 M Ft envelope | V1 [01:43:59] | B, R (office, unnamed) | adopted 16-0 |
| Council guarantees the fence-grant line in next year's budget | V1 [01:46:01] | D (next year), R (council) | adopted 16-0 [02:03:03] |
| Grant call on the website, earliest early November | V1 [01:59:15] | D (hedged) | stated; speaker inferred |
| Drone wildlife count from mid-November, at the latest end of November | V1 [02:01:56]; V1 [06:19:37] | D | stated; no result in the cards |
| Council starts wildlife fences on its own plots in the delimited area | V1 [01:51:21] | R (council) | adopted 16-0 [02:03:36] |
| Mayor to bring a budget amendment for that fencing by the next meeting | V1 [01:51:32] | D, R | **rejected** 8/8 [02:04:03] |
| Will propose again 51 M Ft for fencing playgrounds and parks | V1 [01:58:17] (Fonti Krisztina) | B only | a pledge to propose |
| Böszörményi út: mayor reports at every session | V2 [00:39:39], [00:58:26] | D, R (mayor) | adopted unanimously |
| Böszörményi út: project must finish by 2029; accounts by 31 Jan 2029 | V2 [01:00:46], [01:07:13] | D | hedged ("jelen tudásunk szerint") |
| Böszörményi út: design procurement, 80 M Ft | V2 [06:40:07], [06:59:09] | B, R | procurement plan adopted 11/4/3 |
| Böszörményi út: procurement "next week", about 4 months, 2 months design, construction plans hoped for by September 2027 | V1 [04:10:47]-[04:11:38] | D (hedged) | stated, no budget named |
| Böszörményi út investments 2027-29 report | V1 [05:56:52] | D | **rejected** 6/1/5 |
| 100 M Ft from the remainder to János-hegyi út | V2 [04:58:21] (Fekete Orsolya) | B | **rejected** |
| Keep the 300 M Ft front-garden line and open it to façades | V2 [05:39:24] (Pásztor Tibor) | B only | idea, not filed |
| Police overtime for extra patrols, 3 M Ft | V2 [00:32:42] | B, R | in the budget |

**Performative statements in the same field** (no budget, deadline or body):

| Statement | Session, time |
|---|---|
| Larger green areas that can survive today's weather | V2 [01:01:55] (mayor) |
| Larger rain-holding buffer areas for trees | V2 [01:15:22] (chief architect) |
| Front gardens and condominium rainwater into public space (not part of the grant) | V2 [01:15:48] |
| Shade for the Déli pályaudvar section from own investment | V2 [01:16:55] |
| Ask for a deviation from the concept, e.g. 3 more trees | V2 [01:42:38] |
| Wish that the playground appropriation is spent | V2 [03:51:32] (chief adviser, by context) |
| Hope that destruction at Normafa ends | V1 [06:18:35] (Fekete Orsi) |
| Park or trees on the Jagelló site as one option | V1 [05:04:26] (Élő Norbert) |
| Green zones must not be built on | V3 [02:42:56] (Lord Mayor) |
| Gradually restore funds, incl. green-space upkeep | V3 [03:13:47] (Lord Mayor) |
| Examine shading at the 14 busiest transport hubs | V3 [07:21:05] (motion adopted as item 34; as spoken, no B/D/R) |

Pattern visible in the tables (a count, not a judgement): in the Green Office's field, the statements with money and dates
are about wild boar and the Böszörményi út procurement; the statements about green space, trees, shade and rainwater are
all PERFORMATIVE. In V1, climate strategy, drought and rainwater got 0 keyword hits, and urban heat came up only in
passing, never as a policy topic. In V3, green space appears only in two PERFORMATIVE statements, and heat in two PERFORMATIVE statements.

**What the Antigravity policy notes got wrong** (`ANTIGRAVITY_POLICY_NOTES_AUDIT.md`: 194 claims, 79 verified, 84 wrong,
31 unverifiable):
1. All 20 long "verbatim quotes" are paraphrases or inventions; none can be used as written.
2. All three session years are wrong (2025 instead of 2026), and the two District XII video titles are invented.
3. Misattributions: the "puffersor" outburst (an unidentified councillor, not Fonti Krisztina); "6,000 utilities" (Vissi
   Piroska's hypothetical "for example", not Fekete Orsolya's count); the Városmajor Főkert planting (Dr. Novák István, not
   the mayor); the Cséri-telep garden-wells speech (unidentified, not Szaniszló Sándor); the climate-emergency remark at
   [03:49] (Gulyás, not Szepesfalvy).
4. The "puffersor" story is turned around: the adviser used the word for line 425 (renovation of other municipal property),
   not for a Green Office park/playground line. The audit gives 5-6 M Ft for the Városmajor utca 33 overspend and transfer
   (the draft said 6-25 M Ft).
5. Agenda item numbers are mostly wrong (e.g. Böszörményi út was V2 item 24).
6. Section 5 "game-ready" mechanics contain wrong facts: 207 boars "since November" (206 since last November per the deputy;
   207 in "about a year" per Fekete), a "700-signatory petition" (about 700 Facebook survey respondents), "thermal" drone
   count (not stated), a shading re-weighting of the condominium grant (Vadász named energy efficiency and accessibility),
   the 40% parking-surplus diversion (it was the Lord Mayor's proposed minimum for district roads, not adopted), and the
   "50% tree die-off" with causes (reported second-hand as "probably"; the causes are the speaker's own).
7. What holds: 206/207 boars, nine traps, 500,000 Ft cap, 23 M Ft envelope, Fonti's 3 × 51 M Ft earlier proposals, the
   9/8/1 vote, the 32 bn Ft housing fund, and several figures quoted by speakers without sources (41.6 °C, 78 °C asphalt,
   ">1,700" heat deaths in 2024).
None of the six Antigravity design mechanics is adopted.

---

## 12. Cards missing Hungarian names, and name issues

Play is Hungarian-only (CHARTER §1 6a). These 12 cards have an empty `names.hu`:

| Card | What lacks a Hungarian name |
|---|---|
| SSP-019, SSP-020, SSP-021, SSP-022, SSP-023, SSP-024 | IPCC AR6 region "Western and Central Europe" (WCE); no Hungarian-source name found; "Nyugat- és Közép-Európa" was the card author's own translation |
| SSP-025 | global IPCC assessment (no place or species name needed, but no Hungarian label) |
| HEAT-013 | 293 European cities; "urban trees", "continuous urban fabric" |
| HEAT-015 | 601 European Functional Urban Areas |
| GOV-013 | "Global Covenant of Mayors" |
| GOV-018 | 29 democracies (no names at all) |
| AGM2-007 | Forestry Aridity Index (FAI); the Hungarian term ("erdészeti aszályossági index") is not on the card |

Other name issues to settle before shipping:
- Tree of heaven: "mirigyes bálványfa" (national EU-list table) vs "bálványfa" (district and city documents) (FLORA-025).
- Silver lime: "ezüst hárs" (HEAT-014) vs "ezüsthárs" (MIN-014; Catalogue of Life Hungarian name, checked via GBIF 2026-11-26; Hungarian article not found).
- Japanese pagoda tree: "japánakác" (district strategy, MIN-012) vs "közönséges pagodafa" (HEAT-006/007 list both).
- "acacia" in MIN-013 may be "akác" or "japánakác"; not verified.
- Knotweeds: "japán keserűfű" (FLORA-004) vs "japán óriáskeserűfű" (FLORA-009, FLORA-025); the national table misspells
  "cseh órisákeserűfű".
- Scientific names added by the card author (not from the source) on MIN-012 and FLORA-001 need a Hungarian dendrology check.
- Several English or scientific names were added by Claude where the source gave only Hungarian (e.g. INSECT-010 sainfoin,
  FLORA-015); the Hungarian names are from the source and are the ones to use.

---

## 13. Cross-topic summary of gaps (levels 1-2)

1. **SSP split at local level**: no L1 or L2 value is labelled by SSP; only RCP-pooled ranges (§8).
2. **Absolute street values**: no measured air temperature, shade, flood depth, tree count or species list for Böszörményi út
   (§2, §3).
3. **Measured effects of local measures**: rain gardens, green roofs, cisterns, barrels, fences and bee pastures have design
   capacities or "significant" labels, not measured effect sizes at L1 (§5, §6, §7).
4. **Wild-boar numbers**: no count with a method (§6).
5. **Green Office**: no budget, staffing or work plan in any source (§9, §11).
6. **Households**: no District XII data on AC, insulation, heat pumps, composting, or water saving (§10).
7. **Unopened local data**: Minerva climate-risk layers (2026-08-03), LIDAR tree cadastre (2023-03), sewer and green-space
   layers; the MARCAdapt M6 deliverable; LIFE flood-model maps (README).
8. **Independent grounding**: the Perplexity stage is BLOCKED (§0).

---

## 14. Fit with what the game already has (GAME_SPEC), facts only

- Heat comfort in sun vs shade: the felt-heat difference under one tree is large (-9.3 °C PET) while the air difference is
  small (-0.5 °C) (HEAT-007). The spec's shade rule acts on felt heat, which is the quantity with the larger measured effect.
- The spec's single July heatwave day (21-35 °C) has every night above 20 °C (see §3 conflicts); District XII had about 3 such
  nights a year in 1991-2020 and a pooled median of 10-19 per year in the future windows (SSP-004).
- Household money (2,500,000 Ft start, 18,000 Ft a day) has no evidence card; the cards give real prices for some actions
  (fence grant cap 500,000 Ft, FAUNA-009; trunk injection 45,000 HUF per tree, INSECT-006; green roof about 58,000 HUF/m²,
  HOME-023; renovation steps 0.6-11.3 M HUF, HOME-011; garden vouchers 25,000-100,000 Ft, FLORA-021).
- The street runs ~961 m from Apor Vilmos tér (high) to Nagyenyed utca (low), which matches the catchment description:
  water runs down the carriageway towards the low end (MIN-006), and the Nagyenyed utca junction is a simulated flooding
  point (MIN-008 corrected wording; card still unverified).
