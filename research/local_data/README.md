# Local data for the Böszörményi út area: what exists and what does not

Stage: local_data (Phase R, evidence only). Access date for all sources: 2026-11-17. Spot-check re-run: 2026-11-18.
Evidence level of everything in this folder: **1 (District XII)**, except where a row says otherwise.

Files in this folder:
- `climaax_2402.md` / `climaax_2402.json`: all 53 layers of CLIMAAX catalogue map 2402, with values for the house block and the street.
- `minerva.md` / `minerva.json` / `minerva_layer_hits.json`: District XII Minerva public map and the district documents that mention the street.
- Evidence cards: `../cards/local_climaax.json` (CLX-001 to CLX-012), `../cards/local_minerva.json` (MIN-001 to MIN-014).

## How to read the CLIMAAX numbers (important)

- Every CLIMAAX value is a score on the "CLIMAAX 1-10 scale". In the data, the 1827 units split into ten near-equal groups, so a score is a **rank inside District XII** (10 = top tenth of the district). It is not a temperature, a rainfall amount or a flood depth, and it cannot be compared with other cities.
- Units are urban blocks and street sections. The game house (Böszörményi út 16-16/a) lies inside block **polygon_757** (about 34,000 m²). The value covers the whole block, not the house alone. The road next to the house is street sections **polygon_1705** and **polygon_1707**.
- "Along street" = the 28 units within 20 m of the Böszörményi út centreline (range, median in brackets).
- For heavy rain and drought, the hazard is **one number for the whole district** (coarse climate models). Differences between places in those risk maps come only from exposure and vulnerability scores.
- Data note for anyone re-reading the WFS: GeoServer feature id `…vector.N` is `polygon_(N-1)`. Match on the `polygon_id` attribute.

## Table: layers and values for the Böszörményi út area

Source codes: **C** = CLIMAAX map 2402, MARCAdapt (Hegyvidék Municipality), Horizon Europe CLIMAAX, https://climaax.kajoservices.com/catalogue/#/map/2402 (WFS `https://climaax.kajoservices.com/geoserver/ows`). **D2** = MARCAdapt Deliverable Phase 2, Zenodo 10.5281/zenodo.18303828. **D3** = MARCAdapt Deliverable Phase 3, Zenodo 10.5281/zenodo.21722710. **XLSX** = Rainfall_hazard.xlsx in D2's Technical documentation.zip. **M** = Minerva public map, https://minerva.bp12ker.hu/minerva/bp12ker/internet.php. **LIFE** = district rainwater action plan (LIFE in RUNOFF, LIFE20 CCA/HU/001774), https://hegyvidek.hu/m01-life-varosi-eso-260424. **KP** = district environmental programme 2025-2029, https://hegyvidek.hu/7nr-kornyezetvedelmi. **KS** = district climate strategy (2022), https://hegyvidek.hu/1nr-klimastrategia.

"✔" in the last column = value re-opened and reproduced in the 2026-11-18 spot-check.

### Heat

| Hazard | Variable | Unit | Scenario | Period | Value / range | Source | Check |
|---|---|---|---|---|---|---|---|
| Heatwave | Risk (hazard combined with exposure x vulnerability) | 1-10 district rank | RCP4.5 | 2031-2060 | House block **9.5**; street 1705 = 8, 1707 = 8; along street 6.5-10 (8.5); district median 5.5. Only 6.0% of units score 9.5 or more | C, CLX-001 | ✔ |
| Heatwave | Risk | 1-10 rank | RCP8.5 | 2031-2060 | House block 9.5; streets 8 / 8.5; along street 6.5-10 (8.5) | C | – |
| Heatwave | Hazard: heat alert days (tier 1, tier 2) and tropical nights, SURFEX/TEB 1 x 1 km | 1-10 rank (raw unit not stated) | RCP4.5 | 2031-2060 | House block 10 (raw 22.40); street 1705 = 10, 1707 = 9; along street 9-10; district raw median 21.12 | C, CLX-002 | ✔ |
| Heatwave | Hazard (same) | 1-10 rank (raw unit not stated) | RCP8.5 | 2031-2060 | House block 10 (raw 14.41); along street 9-10. Raw RCP8.5 is lower than RCP4.5 in 1821 of 1827 units; this conflicts with D2 p.21 text. Do not tell players RCP8.5 is cooler | C | – |
| Heatwave | Exposure x vulnerability composite | 1-10 rank | none | not stated ("TODO") | House block 9; streets 6 / 7; along street 3-10 (7) | C | – |
| Heat (indicator) | Summer land surface temperature (Landsat, last 10 years) | 1-10 rank | observed | "last 10 years" | House block 9; streets 9 / 10; along street 7-10 (9) | C, CLX-012 | – |
| Heat (indicator) | Tree canopy area / canopy ratio | 1-10 rank (direction per layer not stated) | observed | not stated | Canopy area: house block 2, streets 6 / 6. Canopy ratio: house block 6, streets 7 / 8 | C | – |
| Heat (indicator) | Shaded share at 12:00 on 1 July 2024 (1 m LiDAR) | 1-10 rank | observed | 2024-07-01 | House block 4; streets 5 / 3; district median 6 | C | – |
| Heat (indicator) | Census: residents 65+, residents with mobility impairment, building age | 1-10 rank | observed (census) | not stated | House block: 65+ = 7, mobility impairment = 8, building age = 10 (oldest tenth) | C, CLX-011 | – |
| Heat (indicator) | Air conditioning in dwellings | 1-10 rank | observed (census) | not stated | House block 6; street sections no data | C | – |
| Heat island | Heat-island core: area 3-6 °C above the surrounding average in summer (air or surface not clear in text) | °C | observed (map source Pongrácz 2021) | summer | Core around Széll Kálmán tér – Alkotás utca; PDF p.56 lists the dense area between Városmajor u. – Magyar Jakobinusok tere – **Böszörményi út** – Jagelló út – Győri út – Alkotás u. **No value for the street itself** | KP p.16, p.56, MIN-011 | ✔ |
| Heatwave | Municipal key-risk rating: severity now / future, urgency, capacity, priority | 1-4 scale, qualitative | future = RCP4.5/8.5 | now; 2031-2060 | Severity 2 → 3; urgency 3; capacity 3; priority "High" | D3 p.8, CLX-008/009 | ✔ |
| Heatwave | Spatial pattern statement | text | RCP4.5/8.5 | 2031-2060 | Risk "highest in the Eastern areas" with denser building (Böszörményi út is in the east) | D2 p.24, CLX-010 | ✔ |

### Heavy rain and flooding

| Hazard | Variable | Unit | Scenario | Period | Value / range | Source | Check |
|---|---|---|---|---|---|---|---|
| Heavy rain | Risk (hazard x exposure-vulnerability) | 1-10 rank | RCP4.5 | 2041-2070 | Street 1705 = **10** (raw 61.3), 1707 = 9; house block 5 (raw 30.65); along street 4-10 (8); district median 5 | C, CLX-003 | ✔ |
| Heavy rain | Risk | 1-10 rank | RCP8.5 | 2041-2070 | Streets 8 / 7; house block 4 (raw 23.45); along street 3-8 (6) | C | – |
| Heavy rain | Hazard: projected change in 3-h and 24-h max precipitation (mean), EC-Earth/RACMO22E 12 km | 1-10 rank, one value for whole district | RCP4.5 / RCP8.5 | 2041-2070 | 6.13 (raw 22.06) / 4.69 (raw 15.86), same in all 1827 units | C, CLX-006 | ✔ (RCP4.5) |
| Heavy rain | Change in 3-h / 24-h max precipitation, one district point | unit not stated in column names (probably %) | RCP4.5 / RCP8.5 | 2041-2070 (24-h RCP4.5 column labelled 2041-2060) | 3-h: 34.10 / 17.39; 24-h: 29.68 / 23.40; means 31.89 / 20.40. These means differ from the map raw values (22.06 / 15.86); not resolved. Authors call the higher RCP4.5 value non-linear, not an error (D2 p.28) | XLSX, D2 p.28, CLX-007 | ✔ |
| Flooding (indicator) | Flood points: sewer surcharge points from the SWMM model within 10 m | 1-10 rank | modelled | not stated | Streets 1705 / 1707 = **10**; house block 5; along street 2-10 (9) | C, CLX-004 | ✔ |
| Flooding (indicator) | Sewer vulnerability (section age, diameter, slope) | 1-10 rank | observed | not stated | Street 1705 = 9, 1707 = 5; house block 4 | C | – |
| Flooding (indicator) | Land cover (sealed vs permeable) | 1-10 rank | observed | not stated | Streets 10 / 10; house block 5 | C, CLX-012 | – |
| Flooding | Places where flooding is **expected from the sewer simulation** of the 2024-08-15 and 2024-08-18 storms | list | simulated storm events | August 2024 | "Böszörményi út – Nagyenyed utca kereszteződés" (PDF p.59); p.60: flooding at main collectors incl. "Nagyenyed utca-Böszörményi út" | LIFE p.59-60, MIN-008 (corrected) | ✔ (wording corrected) |
| Flooding | Catchment position (text) | text | – | – | Street sits at the bottom of a sub-catchment starting on Svábhegy; in heavy rain water runs down the carriageway and can pour onto roadside plots via driveways; runoff adds to floods at Déli pályaudvar – Alkotás utca | LIFE p.84, MIN-006 | ✔ |
| Flooding (measure) | Measure A6 "Csapadékvízmegtartás a Böszörményi úton", cost estimates | HUF gross | – | estimates 2024 / 2025; status 2026 Q1 concept plan | Design c. 20-25 million HUF (2025 estimate); construction c. **2 billion HUF** (2024 estimate) | LIFE p.85, MIN-007 | ✔ |
| Heavy rain | Municipal key-risk rating | 1-4 scale, qualitative | future = RCP4.5/8.5 | now; 2041-2070 | Severity 2 → 3; urgency 4; capacity 3; priority "Very high" | D3 p.8 | ✔ |

### Drought (urban green space)

| Hazard | Variable | Unit | Scenario | Period | Value / range | Source | Check |
|---|---|---|---|---|---|---|---|
| Relative drought | Risk (hazard x exposure-vulnerability) | 1-10 rank | Historical | not stated ("TODO") | Streets 1705 / 1707 = **9** (raw 69.7); house block 7 (raw 55.76); along street 7-9 (9); district median 4 | C, CLX-005 | ✔ |
| Relative drought | Risk | 1-10 rank | SSP1-2.6 / SSP3-7.0 / SSP5-8.5 / SSP5-8.5 "far future" | not stated (D2 calls SSP3-7.0 and SSP5-8.5 "near future") | House block 7 / 8 / 7 / 8; streets 8 / 10 / 9 / 10 | C | – |
| Relative drought | Hazard: WASP index, CMIP6 5-model mean | 1-10 rank, one value for whole district | Historical / SSP1-2.6 / SSP3-7.0 / SSP5-8.5 / SSP5-8.5 far | not stated | 6.97 (raw 0.663) / 6.65 / 7.72 / 7.36 / 8.09, same in all units | C, CLX-006 | ✔ (historical) |
| Drought (indicator) | WASP-NDVI combined index (NDVI change, August 2022-24 vs 2014-24) | 1-10 rank | observed | 2022-2024 | House block 5; street 1705 = 6, 1707 = 3; along street 1-8 (4) | C | – |
| Drought (indicator) | Tree density (higher = more drought-vulnerable, D2 p.30) | 1-10 rank | observed | not stated | House block 7; streets 7 / 8 | C | – |
| Drought | Municipal key-risk rating | 1-4 scale, qualitative | – | now; future | Severity 2 → 3; urgency 4; capacity 2; priority "Very high" | D3 p.8 | ✔ |

### Trees, street and planning context (no climate scenario)

| Topic | Variable | Unit | Value | Source | Check |
|---|---|---|---|---|---|
| Street parcel | Böszörményi út = parcel hrsz 7902/1 | m² | About 19,415 m² (computed from the polygon; a parcel area, not a measured road surface) | M (base map 2026-07-01), MIN-002 | ✔ |
| Protected trees | Points "Megtartandó fasor, fa" under tree decree 7/2026 | count | 2,727 points district-wide; **0** inside parcel 7902/1 (points have no species or size). Not a tree inventory: absence does not mean no street trees | M, MIN-003 | ✔ |
| Zoning | Road category | class | KÖu-4 "településszerkezeti jelentőségű gyűjtőút"; drawn with "szerkezeti jelentőségű megtartandó fasor" lines (drawing pieces, not tree counts) | M (KÉSZ 36/2021, 18/2021), MIN-004 | – |
| Townscape | Character class of parcel at no. 16a-b | class | "Nagyvárosias karakter"; district part Németvölgy (label match by position only) | M (TKR 25/2021), MIN-005 | – |
| Tree rows | Townscape-protection tree rows | text | Böszörményi út listed, "egyes szakaszai" (some sections) | KP p.31, MIN-010 | ✔ |
| Street trees | Typical street-tree species in the district (not this street) | list | kőrisek, japánakác, juhar, akác, ostorfa, hársak | KS p.28, MIN-012 | ✔ |
| Noise | Daytime noise above limit (2017 strategic noise map) | text, no dB given | Böszörményi út listed | KP p.18, MIN-009 | ✔ |
| Tree works (news) | Planned felling / planting | count | Feb 2022: "about thirty acacia trees will be cut down" (future tense). Nov 2022: "31 and 13 silver lindens on Böszörményi road and Kútvölgyi road" (split not stated). Both cards remain verified=false | hegyvidek.hu English news, MIN-013/014 | quote ✔, card unverified |

## What was NOT available

- **No absolute local values in CLIMAAX.** No heatwave days, tropical nights, temperatures, rainfall amounts, flood depths or soil moisture for the street. Only district ranks. The unit of the raw heat-hazard value is not stated.
- **No local resolution for rain and drought hazard.** One value for the whole district.
- **No time period** filled in for drought layers and for all exposure/vulnerability layers (metadata "TODO").
- **No street-tree count or species list for Böszörményi út** in the public Minerva map or on hegyvidek.hu. The "88 to 109 trees" figure from a web-search summary was not found in the cited article (economx, 2026-08-26) and must not be used.
- **No public heat, flood, drainage/sewer, noise, nature-protection or green-space-class layer** in the Minerva public map (596 layers checked).
- **Held on the Minerva server but not published, and not opened:** climate-risk layers dated 2026-08-03 (heat, heavy rain, drought), a LIDAR tree cadastre (2023-03), an older tree cadastre, green-space and sewer data. Route: ask the Hegyvidéki Zöld Iroda, or ask the user.
- **Not extracted:** values from the LIFE plan's flood-model maps (figures only); the S73 concept plan for measure A6; the MARCAdapt M6 deliverable (Zenodo 15602317).
- **Not found online:** the district pages "hohullamok-hegyvideken", "heves-esozesek", "aszaly-hegyvideken-251103-1" (HTTP 404); Hungarian originals of the two English tree news items.
- **Unresolved conflicts:** (1) heat hazard raw RCP8.5 below RCP4.5 in 1821 of 1827 units vs D2 text; (2) XLSX rain means 31.89 / 20.40 vs map raw 22.06 / 15.86; (3) D2 Fig. 9 caption "2031-2060" vs 2041-2070 elsewhere for heavy rain.

## Spot-check log (2026-11-18)

| Source | Values re-opened | Result |
|---|---|---|
| CLIMAAX WFS (map 2402) | Heat risk RCP4.5, heat hazard RCP4.5, rain risk RCP4.5, flood points, drought risk historical, rain hazard RCP4.5, WASP historical; house point-in-polygon | All reproduced (CLX-001 to 006) |
| Zenodo D2 / D3 / XLSX | D2 p.24 and p.28 quotes; D3 p.8 severity sentence and Figure 1 table; XLSX four change values; output-summary "single data point" quote | All reproduced (CLX-006 to 010) |
| Minerva map agent | 596 layers / 42 groups; 2,727 tree points; parcel 7902/1 area 19,415 m² and 0 points inside | All reproduced (MIN-001 to 003) |
| hegyvidek.hu PDFs | LIFE p.84, p.85 cost; LIFE junction item; KP p.16, p.18, p.31, p.56; KS p.28 | All reproduced except **MIN-008**: the junction item is on p.59 in the list of flooding expected from the simulation, not "district experience" on p.47. Set verified=false; minerva.md corrected |
| hegyvidek.hu English news | MIN-013 and MIN-014 quotes | Quotes reproduced; MIN-013 stays verified=false (claim uses past tense where the source uses future tense); MIN-014 verified 2026-11-26 (claim narrowed to the announcement, split not stated) |

Not spot-checked this round: CLX-011, CLX-012, MIN-004, MIN-005 (still verified=true from the first pass).
