# Antigravity draft audit: closing report

Stage: audit_antigravity. Written 2026-11-18 by Claude (Anthropic). Source access date: 2026-11-17.

Drafts audited (read-only, Antigravity folder):
- `DISTRICT_XII_ECOLOGICAL_LITERATURE_REVIEW.md` (modules M1-M6, lines 9-716)
- `district_xii_ssp_parameters.json` (every numeric leaf)

Inputs: `research/audit/antigravity_review_M1.json` ... `_M6.json`, `research/audit/antigravity_ssp_parameters.json`, `research/cards/audit_*.json`.

Verdict rules used by the module audits: VERIFIED = the value is stated in a fetched source. WRONG = the source states a different value, range or meaning. UNVERIFIABLE = no source found. The SSP audit also counted a point value as WRONG when the source gives only a range.

## 1. Totals per module

| Module | Draft lines | Items | Verified | Wrong | Unverifiable | Audit cards |
|---|---|---:|---:|---:|---:|---:|
| M1 Climate baseline (CLIMAAX, Minerva) | 9-171 | 88 | 23 | 31 | 34 | 21 |
| M2 Plants, native vs invasive | 172-315 | 63 | 14 | 9 | 40 | 10 |
| M3 Insects | 316-428 | 55 | 5 | 14 | 36 | 5 |
| M4 Large mammals, vertebrates | 429-510 | 60 | 11 | 8 | 41 | 14 |
| M5 Water and microclimate | 511-603 (+681-716) | 62 | 25 | 19 | 18 | 17 |
| M6 Simulation parameters, bibliography | 604-716 | 72 | 18 | 19 | 35 | 7 |
| **Prose review subtotal** | | **400** | **96** | **100** | **204** | **74** |
| SSP parameter JSON (all numeric leaves) | | 791 | 63 | 39 | 689 | 24 |
| **All** | | **1191** | **159** | **139** | **893** | **98** |

Checks done for this report:
- Verdict counts recomputed from the `items` arrays match the `totals` block in every file.
- All 98 cards in `research/cards/audit_*.json` (7 files) have `verified: true`, a source URL, and no duplicate IDs.
- SSP unverifiable leaves by draft module: M1 183, M2 155, M3 128, M5 93, M4 91, M6 39.

## 2. The 15 most consequential WRONG items

"Consequential" here means: the error would teach players something false about District XII, or would drive a game number. Line numbers refer to the draft `.md`.

| # | Draft says (line) | Correct value | Source |
|---|---|---|---|
| 1 | Sas-hegy is a District XII nature reserve with Natura 2000 code HUDI20045 (51, 197, 477) | HUDI20045 is "Szigethalmi homokbuckák". Sas-hegy lies in District XI (on the XI/XII border). | Natura 2000 data form HUDI20045; MME 2018 trails book |
| 2 | Kis-Sváb-hegy reserve is 12.1 ha (53, 176) | 6.7 ha (list value 6.69 ha), protected by the capital in 1991 | MTVSZ booklet "Kis-Sváb-hegy" |
| 3 | Bachmann et al. 2026, "MARCAdapt", ERC, DOI 10.1088/2515-7620/ae9d06 (61, 685) | That DOI is a different paper: Bachmann, Mechler, Higuera Roa et al. 2026, "A harmonised and inclusive climate risk assessment framework...", Environ. Res. Commun. 8:085038. Not about Hegyvidék specifically. | Crossref |
| 4 | Map 2402 has drought/heatwave/heavy-rain "vulnerability" and "exposure" vector layers, and 54 layers (60, 95-98) | Those layers do not exist on the CLIMAAX server. The map has 52 data layers; separate layers exist for e.g. people aged 65+, under 15, building age. 1,827 blocks is correct. | CLIMAAX GeoServer WFS |
| 5 | Heatwave hazard RCP4.5 2031-2060: value 9.354 ± 0.677 (86) | 5.500 ± 2.873 (1-10 scale) | CLIMAAX WFS, all 1,827 blocks |
| 6 | WASP drought index given per time period for each SSP, e.g. SSP3-7.0 0.712 / 0.747 / 0.772 (165-168) | One layer per scenario, no periods: historical 0.663; SSP1-2.6 0.628; SSP3-7.0 0.747 ("near future"); SSP5-8.5 0.707 and 0.788 (far future). 0.610 and 0.750 do not exist. | CLIMAAX WFS |
| 7 | SURFEX 1 km: +25 to +36 tropical nights (134) | +12 to +26 tropical nights | HungaroMet C1 report (Megyeri-Korotaj, Allaga-Zsebeházi, Szépszó 2023) |
| 8 | Hot days +85% (2035-2050) and +110% (2050-2075) under SSP2-4.5 (138); SSP1-2.6 precipitation changes (149) | Days at or above 35 °C: +10-100% in May-September months, RCP4.5, about 2030-2050. DC3.2 has RCP4.5 only, no SSP1-2.6 run. | Trinity Enviro DC3.2 climate projections, March 2023 |
| 9 | Rare mowing gives wild bees +47.5%, plants +32.5%, soil moisture +18.5%, surface -4.5 °C; drought cut flowers/nectar by 45-70% (356, 668) | No such figures. The study found "positive, but ... relatively minor" effects of rare mowing and flower sowing in the 2022 drought year; soil moisture and temperature were not measured. Authors and title in the draft are also wrong: Süle, Kovács-Hostyánszki, Sárospataki, Kelemen, Halassy, Horváth, Demeter, Báldi, Szigeti (2023), "First steps of pollinator-promoting interventions in Eastern European urban areas...". The 1-2 mowings/yr regime is the city-wide Wildflower Budapest programme, not a District XII rule. | Süle et al. 2023, Urban Ecosystems, doi 10.1007/s11252-023-01420-1 |
| 10 | Ellenberg quotient > 32 triggers acute beech dieback; EQ 28-30 is where beech loses dominance (218) | Dieback and pest attacks followed recurrent summer droughts of 3-4 consecutive years above mean EQ 40-42. EQ 28.9 is the modelled dry limit of beech distribution in Hungary. | Mátyás et al. 2010, ASLH 6:91-110; Czúcz et al. 2011, Ann. For. Sci. 68:99-108 |
| 11 | "Exact Führer (2011)" species critical FAI values 5.35 / 6.30 / 7.45 / 8.10 / 9.80; forest-steppe capped at 8.50; an FAI ≥ 8.50 semi-desert class (214-215, 634) | Führer 2011 gives only climate-zone class bounds: beech < 4.75, hornbeam-oak 4.75-6.00, sessile/Turkey oak 6.00-7.25, forest-steppe > 7.25 (open-ended). No species thresholds, no 8.50 class. | Führer et al. 2011, Időjárás 115(3):205-216 |
| 12 | Oak lace bug cuts acorn crop 25-45%, pushing wild boar into gardens; infests 95-100% of District XII oak stands (384, 388) | "so far no significant direct link" between oak lace bug and acorn crop. Discoloration can reach 100% of the foliage of infested trees by late July or August, stated in general, not for District XII. | Paulin et al. 2020, Folia Oecologica 47(2) |
| 13 | Brown marmorated stink bug: indoor overwintering survival > 85%; outdoor 38% rising to 62/78% (377) | Indoor overwintering survival was low: 9.4% (heated) and 7.8% (unheated) in one Croatian study. No source for 38/62/78%. | Pajač Beus et al. 2026, Biology 15(16):1397 |
| 14 | District XII removed 170-180+ wild boars in initial campaigns (443) | 106 caught in total as of 3 March 2026 (trapping restarted autumn 2025) | Telex, 2026-03-03 |
| 15 | C1 SURFEX runs: 70% tree canopy gives Tmin -0.75 to -1.4 °C, tropical nights -3.9 to -8.0 d/yr; cool roofs give Tmax -0.35 to -0.5 °C, tropical nights -1.5 to -3.0 d (569-572, 670-672) | The "NATURE" run is 70% natural surface, not 70% tree cover: Tmin -0.3 to -1.2 °C area mean (about 1.4 °C at one grid point), tropical nights -3.9 d, for April-October 2045 only, not per year. Albedo 0.65 run: Tmin and tropical nights "barely visible change"; 2 m Tmax at most 0.16 °C area-wide (0.2-0.3 °C at some grid points); surface temperature more than 10 °C lower in summer. The draft mixes area means with grid-point maxima. | HungaroMet C1 report, 2023-2024 |

Other recurring errors not in the table: wrong citation details (Csókás et al. 2020 is Biologia Futura 71:39-51, not 307-317; Vetter et al. 2015 is PLOS ONE 10(7):e0132178, not Global Change Biology; Mátyás et al. is 2010 only), wrong report dates and authors for C1, C3.1 (BME, August 2022) and DC3.2 (May 2022 / March 2023), Pannon lizard listed as Annex II (it is Annex IV only), and over-precise rounding of m01 sewer figures (20 km / 14%, 4 km / 3%).

## 3. Verdict: how far the draft can be trusted

The draft cannot be used as a source for the game.

- Only 159 of 1,191 checked claims (13%) could be confirmed. Of the 298 claims that could be checked against a source either way, 139 (47%) were wrong. In the prose review alone, wrong items (100) outnumber verified ones (96).
- 75% of all claims (893) have no source we could find. In the SSP parameter file, 87% of numeric values (689 of 791) are unverifiable; these numbers look precise but are, as far as we can tell, made up or extrapolated.
- The errors follow a pattern, so they are not random slips: (a) ranges turned into exact point values; (b) single scenario values stretched into invented time series; (c) general Budapest, Hungarian or foreign findings presented as District XII measurements; (d) map layers, classes and thresholds that do not exist in the cited source; (e) real DOIs attached to the wrong titles or authors. The draft's own claim that "every multiplier is directly traced to Tier 1-4 empirical measurements" (line 664) is false.
- What is reliable: the draft's choice of sources is often good (CLIMAAX map 2402, LIFE Városi Eső m01 action plan, HungaroMet C1, Trinity DC3.2, Führer 2011, Paulin 2020/2021, Csókás 2020). It works as a reading list, not as a set of facts.

Rule for later stages: use only the 98 verified audit cards in `research/cards/audit_*.json` (and other verified cards). Do not copy any number from the Antigravity draft unless it has a card. Treat every UNVERIFIABLE item as absent.

## 4. Notes on the audit files

- `antigravity_review_M1.json` has no `cards_written` total, but `research/cards/audit_M1.json` holds 21 verified cards.
- In a few WRONG items the `correct_value` field reads "title as above" or "correct title as given" (M3 line 350, M6 lines 708 and 712) while the `evidence` field gives the real title. The evidence field is the one to use; it is reflected in item 9 above.
