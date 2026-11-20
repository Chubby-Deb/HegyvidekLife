# CLIMAAX catalogue map 2402 – Böszörményi út area (Budapest XII, Hegyvidék)

Access date for all sources: 2026-11-17 (work done 2026-11-17/18). Phase R (evidence only). Machine-readable version: `climaax_2402.json` in this folder (all 53 layers, metadata and values).

## 1. Source and how it was read

- **Map:** "MARCAdapt Hegyvidek - Budapest District XII", CLIMAAX Data repository (GeoNode), map id 2402, owner account "MARCAdapt" (Hegyvidék Municipality), created 2026-09-25. URL: https://climaax.kajoservices.com/catalogue/#/map/2402
- **Map abstract (verbatim):** "Climate risk assessment of Budapest District XII (Hegyvidek) within the CLIMAAX project MARCAdapt. Hazards, exposure x vulnerability composites, individual indicators and risk maps on 1827 census-derived building blocks, all expressed on the CLIMAAX 1-10 scale."
- **Programme:** Horizon Europe CLIMAAX (grant agreement 101093864), MARCAdapt = FSTP sub-grant pilot of Hegyvidék Municipality.
- **Licence:** the GeoNode records say `license: not_specified`. The same project data on Zenodo (record 18303828) is CC-BY-4.0.
- **No blocks:** no sign-in or JavaScript needed. Method:
  1. Map layer list from `https://climaax.kajoservices.com/api/v2/maps/2402?include[]=data`
  2. Metadata for each layer from `https://climaax.kajoservices.com/api/v2/datasets/<pk>`
  3. Each layer downloaded in full as GeoJSON from the public GeoServer WFS (`https://climaax.kajoservices.com/geoserver/ows`, 1827 polygons per layer)
  4. Legend from WMS GetLegendGraphic
  5. Cross-check with WMS GetFeatureInfo at the house. It returned polygon_757 (value 9.5) and polygon_1707 (value 8) for heat risk RCP4.5, the same as the WFS download.
- **Location:**
  - Game house: Böszörményi út 16-16/a, OSM way 250516315, centroid 47.49488 N, 19.01945 E. The house falls inside **polygon_757**, an urban block of about 34,000 m². The value is for the whole block, not for the house alone.
  - The two **street-section polygons** of Böszörményi út next to the house are polygon_1705 and polygon_1707, both about 12 m away. The CRA used both urban blocks and street sections as units (D2 p.18).
  - "Along the street" means the 28 polygons within 20 m of the OSM centreline of Böszörményi út (47.4907–47.4982 N, 19.0158–19.0215 E, about 1.4 km). This set includes blocks on both sides and 7 street-section polygons (1521, 1523, 1527, 1560, 1705, 1707, 1716).

## 2. Legend and scale (READ)

- Every layer uses an attribute `value` on the "CLIMAAX 1-10 scale (1 = low, 10 = high)". Composite, hazard and risk layers also have `value_raw` ("the unrescaled quantity"). For all of them, `value_class` runs 1–11.
- The legend has 11 equal-width classes of 0.9: 1.0–1.9, 1.9–2.8, 2.8–3.7, 3.7–4.6, 4.6–5.5, 5.5–6.4, 6.4–7.3, 7.3–8.2, 8.2–9.1, 9.1–10.0, and 10.0–10.9 "(highest)". Grey means no data. value 10 is drawn as class 11.
- Colours: the risk layers run green (#0B7D42) to red (#BB1526). The hazard and exposure layers run light yellow to dark red or brown.
- **Observed in the data:** in every layer that varies in space, the 1827 polygons split into ten near-equal groups of about 183. The 1-10 values are therefore **ranks within District XII (deciles), not absolute levels**. A 10 means "in the top tenth of the district", not "dangerous" in an absolute sense.
- The census indicators (aged 65+, under 15, mobility impairment) put 950 polygons at 1, and air conditioning has 950 no-data polygons. These are units with no residents, such as street sections and forest.

## 3. Layers in the map (53 data layers + 5 base maps)

These fields hold for every layer below, so the tables do not repeat them:

- **Provider:** MARCAdapt (Hegyvidék Municipality)
- **Spatial unit:** 1827 urban-block and street-section polygons
- **Licence:** not stated on GeoNode
- **Service:** WMS/WFS `https://climaax.kajoservices.com/geoserver/ows`, layer `geonode:<name>`

"Time period" quotes the metadata field "Temporal extent". **"TODO"** means the field was left unfilled in the metadata.

### 3a. Heatwaves (hazard type: heat). GCM/RCM field: "Not applicable (HungaroMet SURFEX land surface model)"

| Layer title | GeoServer name (hegyvidek_heatwaves_…_vector) | CRA category | Variable | Scenario | Period | Input data / resolution |
|---|---|---|---|---|---|---|
| Hazard - RCP4.5 (2031-2060) | hazard_hwdi_tr_rcp45_2031_2060 | Hazard (MH0501) | Combined heat alert days tier 1 (HWDI1), tier 2 (HWDI2) and tropical nights (TR); weights 0.7/1/1 | RCP4.5 | 2031-2060 | HungaroMet SURFEX/TEB, 1 x 1 km (via LIFE in RUNOFF) |
| Hazard - RCP8.5 (2031-2060) | hazard_hwdi_tr_rcp85_2031_2060 | Hazard | same | RCP8.5 | 2031-2060 | same |
| Risk - RCP4.5 (2031-2060) *(shown by default)* | risk_composite_rcp45_2031_2060 | Risk | Hazard combined with exposure x vulnerability | RCP4.5 | 2031-2060 | – |
| Risk - RCP8.5 (2031-2060) | risk_composite_rcp85_2031_2060 | Risk | same | RCP8.5 | 2031-2060 | – |
| Exposure x vulnerability (composite) | exposure_vulnerability_blocks | Exposure | Weighted composite of all heat indicators below | n/a | TODO | – |
| Tree canopy area | exposure_canopy_area | Exposure | Ground area under tree crowns | n/a | TODO | Envirosense Ltd., 5 cm orthophoto + LiDAR |
| Tree canopy ratio | exposure_canopy_ratio | Exposure | Canopy cover density | n/a | TODO | same |
| GPS mobility traffic | exposure_gps_traffic | Exposure | Mean GPS devices, summers 2022-2024 | n/a | TODO | GeoX Ltd., 50 x 50 m |
| Land cover | exposure_land_cover | Exposure | Land cover score | n/a | TODO | Envirosense, 5 cm |
| Land surface temperature (summer mean) | exposure_lst_mean | Exposure | Mean and median summer LST, last 10 years | n/a | TODO | Landsat (USGS) |
| Shaded share at noon | exposure_shade_1200 | Exposure | Share shaded at 12:00, 1 July 2024 | n/a | TODO | Envirosense, 1 m LiDAR |
| Telco activity change during heatwaves | exposure_telco_hw_pctdiff | Exposure | % change in network traffic, heatwave days vs reference days | n/a | TODO | telecom company, 50 x 50 m |
| Telco activity during heatwaves | exposure_telco_hw | Exposure | Network traffic, 10 heatwave days 2022-2024 | n/a | TODO | same |
| Population aged 65+ | vulnerability_aged_65_plus | Vulnerability | Residents 65+ | n/a | TODO | KSH census |
| Population aged under 15 | vulnerability_aged_under_15 | Vulnerability | Residents <15 | n/a | TODO | KSH |
| Air conditioning in dwellings | vulnerability_air_conditioning | Vulnerability | Air conditioning present | n/a | TODO | KSH |
| Building age | vulnerability_building_age | Vulnerability | Time of construction (older = more vulnerable) | n/a | TODO | KSH |
| Bus stop quality | vulnerability_bus_stop_quality | Vulnerability | Stop equipment (seating, shade) within 50 m | n/a | TODO | BKK + municipality |
| Residents with mobility impairment | vulnerability_mobility_impair | Vulnerability | Residents with mobility impairment | n/a | TODO | KSH |
| Public service density | vulnerability_poi_density | Vulnerability | Services within 100 m | n/a | TODO | municipal website, Google Maps |
| Public transport accessibility | vulnerability_transit_access | Vulnerability | Walk access to stops | n/a | TODO | BKK |

### 3b. Heavy rainfall (hazard type: flood – pluvial / heavy rainfall). GCM: ICHEC-EC-EARTH, RCM: KNMI-RACMO22E

| Layer title | GeoServer name (hegyvidek_heavy_rain_…_vector) | CRA category | Variable | Scenario | Period | Input / resolution |
|---|---|---|---|---|---|---|
| Hazard - RCP4.5 (2041-2070) | hazard_rain_int_rcp45_2041_2070 | Hazard (MH0402) | Projected change in 3-h and 24-h max precipitation (mean of the two) | RCP4.5 | 2041-2070 | EURO-CORDEX 12 km. **One value for the whole district** |
| Hazard - RCP8.5 (2041-2070) | hazard_rain_int_rcp85_2041_2070 | Hazard | same | RCP8.5 | 2041-2070 | same |
| Risk - RCP4.5 (2041-2070) *(shown by default)* | risk_composite_rcp45_2041_2070 | Risk | Hazard x exposure-vulnerability | RCP4.5 | 2041-2070 | – |
| Risk - RCP8.5 (2041-2070) | risk_composite_rcp85_2041_2070 | Risk | same | RCP8.5 | 2041-2070 | – |
| Exposure x vulnerability (composite) | exposure_vulnerability_blocks | Exposure | Weighted composite | n/a | TODO | – |
| GPS mobility traffic | exposure_gps_traffic | Exposure | as above | n/a | TODO | GeoX |
| Land cover | exposure_land_cover | Exposure | Sealed vs permeable surfaces | n/a | TODO | Envirosense |
| Telco activity change during heavy rainfall | exposure_telco_rain_pctdiff | Exposure | % change in traffic on rain days | n/a | TODO | telecom |
| Telco activity during heavy rainfall | exposure_telco_rain | Exposure | Traffic on selected rain days 2022-2024 | n/a | TODO | telecom |
| Building age | vulnerability_building_age | Vulnerability | as above | n/a | TODO | KSH |
| Bus stop quality | vulnerability_bus_stop_quality | Vulnerability | as above | n/a | TODO | BKK |
| Flood points | vulnerability_flood_points | Vulnerability | SWMM sewer surcharge flood points within 10 m | n/a | TODO | LIFE in RUNOFF / BME |
| Public service density | vulnerability_poi_density | Vulnerability | as above | n/a | TODO | – |
| Sewer vulnerability | vulnerability_sewer_vuln | Vulnerability | Sewer section age, diameter, slope (median) | n/a | TODO | LIFE in RUNOFF / BME |
| Public transport accessibility | vulnerability_transit_access | Vulnerability | as above | n/a | TODO | BKK |

### 3c. Relative drought (hazard type: drought; focus on urban green space). GCM: "CMIP6 multi-model (WASP index)"

| Layer title | GeoServer name (hegyvidek_droughts_…_vector) | CRA category | Variable | Scenario | Period | Input / resolution |
|---|---|---|---|---|---|---|
| Hazard - historical | hazard_wasp_hist | Hazard (MH0401) | WASP index | Historical | TODO | CMIP6 5-model mean (GFDL-ESM4, IPSL-CM6A-LR, MPI-ESM1-2-HR, MRI-ESM2-0, UKESM1-0-LL). **One value for the whole district** |
| Hazard - SSP1-2.6 | hazard_wasp_ssp126 | Hazard | WASP | SSP1-2.6 | TODO | same |
| Hazard - SSP3-7.0 | hazard_wasp_ssp370 | Hazard | WASP | SSP3-7.0 | TODO | same |
| Hazard - SSP5-8.5 | hazard_wasp_ssp585 | Hazard | WASP | SSP5-8.5 | TODO | same |
| Hazard - SSP5-8.5 (far future) | hazard_wasp_ssp585_ff | Hazard | WASP | SSP5-8.5 | TODO ("far future" in title only) | same |
| WASP-NDVI combined index | hazard_wasp_ndvi | Hazard | NDVI change in August 2022/23/24 vs 2014-2024, weighted by station WASP | n/a | TODO (input 2022-2024) | 2 HungaroMet stations + NDVI |
| Risk - historical *(shown by default)* | risk_composite_hist | Risk | Hazard x exposure-vulnerability | Historical | TODO | – |
| Risk - SSP1-2.6 | risk_composite_ssp126 | Risk | same | SSP1-2.6 | TODO | – |
| Risk - SSP3-7.0 | risk_composite_ssp370 | Risk | same | SSP3-7.0 | TODO | – |
| Risk - SSP5-8.5 | risk_composite_ssp585 | Risk | same | SSP5-8.5 | TODO | – |
| Risk - SSP5-8.5 (far future) | risk_composite_ssp585_ff | Risk | same | SSP5-8.5 | TODO | – |
| Exposure x vulnerability (composite) | exposure_vulnerability_blocks | Exposure | Composite of land cover, tree density, LST, traffic, WASP-NDVI | n/a | TODO | – |
| GPS mobility traffic | exposure_gps_traffic | Exposure | as above | n/a | TODO | GeoX |
| Land cover | exposure_land_cover | Exposure | as above | n/a | TODO | Envirosense |
| Land surface temperature (summer mean) | exposure_lst_mean | Exposure | as above | n/a | TODO | Landsat |
| Telco activity (reference period) | exposure_telco_ref | Exposure | Traffic, reference period | n/a | TODO | telecom |
| Tree density | exposure_tree_density | Exposure | Tree density (higher = more drought-vulnerable, D2 p.30) | n/a | TODO | Envirosense |

**Base maps:** OpenStreetMap (on), OpenTopoMap, Sentinel-2 cloudless (s2maps.eu, GeoSolutions WMS), empty, ellipsoid terrain.

## 4. Values for the Böszörményi út area (READ from the WFS data)

Columns:
- **House block** = polygon_757
- **Street 1705 / 1707** = the street-section polygons next to the house
- **Along street** = range over the 28 polygons within 20 m of the street (median in brackets)
- **District median** = median over all 1827 polygons

All values are 1-10 decile scores unless marked "raw".

### Risk (the layers shown by default are marked *)

| Layer | House block | Street 1705 | Street 1707 | Along street | District median |
|---|---|---|---|---|---|
| Heat risk RCP4.5 2031-2060 * | **9.5** (class 10) | 8 | 8 | 6.5–10 (8.5) | 5.5 |
| Heat risk RCP8.5 2031-2060 | **9.5** | 8 | 8.5 | 6.5–10 (8.5) | 5.5 |
| Heavy-rain risk RCP4.5 2041-2070 * | 5 (raw 30.65) | **10** (raw 61.3) | 9 | 4–10 (8) | 5 |
| Heavy-rain risk RCP8.5 2041-2070 | 4 (raw 23.45) | 8 | 7 | 3–8 (6) | 4 |
| Drought risk historical * | 7 (raw 55.76) | 9 | 9 | 7–9 (9) | 4 |
| Drought risk SSP1-2.6 | 7 | 8 | 8 | 7–8 (8) | 4 |
| Drought risk SSP3-7.0 | 8 | 10 | 10 | 8–10 (10) | 5 |
| Drought risk SSP5-8.5 | 7 | 9 | 9 | 7–9 (9) | 5 |
| Drought risk SSP5-8.5 far future | 8 (raw 64.72) | 10 | 10 | 8–10 (10) | 5 |

Only 6.0% of the 1827 polygons have a heat-risk score of 9.5 or higher (RCP4.5), and 2.7% score above 9.5.

### Hazard

| Layer | House block | Along street | Note |
|---|---|---|---|
| Heat hazard RCP4.5 | 10 (raw 22.40) | 9–10 (raw 21.87–22.47) | District raw range 0–22.74, median 21.12 |
| Heat hazard RCP8.5 | 10 (raw 14.41) | 9–10 (raw 13.70–14.47) | District raw range 0–14.47, median 13.40 |
| Heavy-rain hazard RCP4.5 | 6.13 (raw 22.06) | same everywhere | single district value |
| Heavy-rain hazard RCP8.5 | 4.69 (raw 15.86) | same everywhere | single district value |
| Drought hazard (WASP) historical | 6.97 (raw 0.663) | same everywhere | single district value |
| Drought hazard SSP1-2.6 | 6.65 (raw 0.628) | same | |
| Drought hazard SSP3-7.0 | 7.72 (raw 0.747) | same | |
| Drought hazard SSP5-8.5 | 7.36 (raw 0.707) | same | |
| Drought hazard SSP5-8.5 far future | 8.09 (raw 0.788) | same | |
| WASP-NDVI combined index | 5 | 1–8 (4); street 1705 = 6, 1707 = 3 | |

### Exposure x vulnerability composites and single indicators

| Indicator | House block | Street 1705 / 1707 | Along street (median) | District median |
|---|---|---|---|---|
| Heat E x V composite (raw) | 9 (6.17) | 6 / 7 | 3–10 (7) | 5 |
| Heavy-rain E x V composite (raw) | 5 (5.38) | 10 / 9 | 4–10 (8) | 5 |
| Drought E x V composite (raw) | 8 (7.02) | 10 / 10 | 8–10 (10) | 5 |
| Land surface temperature | 9 | 9 / 10 | 7–10 (9) | 5 |
| Land cover | 5 | 10 / 10 | 5–10 (10) | 6 |
| Tree canopy area | 2 | 6 / 6 | 1–10 (5) | 6 |
| Tree canopy ratio | 6 | 7 / 8 | 1–10 (7) | 6 |
| Shaded share at noon | 4 | 5 / 3 | 1–8 (4) | 6 |
| Tree density (drought) | 7 | 7 / 8 | 1–10 (7) | 6 |
| GPS traffic | 8 | 10 / 10 | 7–10 (9) | 5.5 |
| Telco during heatwaves | 9 | 10 / 10 | 8–10 (10) | 5 |
| Telco change during heatwaves | 5 | 9 / 9 | 3–9 (8) | 5.5 |
| Telco during heavy rain | 9 | 10 / 10 | 8–10 (10) | 5 |
| Telco change during heavy rain | 6 | 7 / 8 | 5–10 (7) | 5.5 |
| Telco reference period | 9 | 10 / 10 | 8–10 (10) | 5 |
| Population 65+ | 7 | 1 / 1 | 1–9 (1) | 1 |
| Population under 15 | 6 | 1 / 1 | 1–8 (1) | 1 |
| Mobility impairment | 8 | 1 / 1 | 1–10 (1) | 1 |
| Air conditioning | 6 | no data | 3–6 (4) | 6 |
| Building age | 10 | 2 / 2 | 2–10 (3) | 6 |
| Bus stop quality | 3 | 1 / 3 | 1–5 (3) | 6 |
| Public service density | 10 | 10 / 10 | 9–10 (10) | 5 |
| Public transport accessibility | 2 | 1 / 1 | 1–3 (2) | 5.5 |
| Flood points (SWMM) | 5 | 10 / 10 | 2–10 (9) | 5 |
| Sewer vulnerability | 4 | 9 / 5 | 1–10 (5) | 5 |

## 5. Interpretation (MINE, not read from the map)

- The house block is in the top 6% of the district for heat risk under both scenarios. Böszörményi út as a whole is in the district's top heat-hazard tenth (hazard 9–10 everywhere along it). This fits D2 p.24, which says heat risk is highest in the denser eastern part of the district.
- For heavy rain, the street sections score higher than the house block: polygon_1705 scores 10 and the house block 5 (RCP4.5). The likely reason is that street polygons score 10 on sealed land cover and 10 on SWMM flood points. In-game this could be framed as "the road outside floods more than your courtyard block". That framing is an inference from indicator scores, not a modelled flood depth.
- The heavy-rain and drought hazard is **one number for the whole district** because the climate models are coarse (12 km EURO-CORDEX and global CMIP6). Spatial differences in those risk maps come only from the exposure x vulnerability scores. Changing scenario rescales them: drought risk raw = hazard x composite (e.g. 6.97 x 8 = 55.76), and heavy-rain risk raw = 6.13 x 5 = 30.65.
- All scores are **relative ranks within District XII**. They cannot be compared with other cities, and they do not say how hot or wet it will be.
- The census indicators score the house block high (65+ = 7, mobility impairment = 8, building age = 10, meaning older buildings). This plausibly reflects the many 1920s–1930s apartment blocks (an assumption, not checked).

## 6. Data caveats and conflicts found

1. **Heat hazard RCP8.5 < RCP4.5 almost everywhere.** In 1821 of 1827 polygons, `value_raw` for RCP8.5 is lower than for RCP4.5 (house block 14.41 vs 22.40). The other 6 are equal. D2 p.24 says this happens "in some localized instances". D2 p.21 says that under RCP8.5 "heatwave hazard levels increase in several parts of the area". The published layer does not match that text. The unit of `value_raw` is not stated, so it may be a change relative to baseline, or a weighted index. **Do not tell players that RCP8.5 is cooler.**
2. **Heavy rain RCP4.5 > RCP8.5 is acknowledged by the authors.** D2 p.27-28 states a "stronger increase under the intermediate emission pathway for short-duration extremes". The municipality uses RCP4.5 as its reference. In the Zenodo technical file Rainfall_hazard.xlsx, the 3-h change is 34.10 (RCP4.5) vs 17.39 (RCP8.5) and the 24-h change is 29.68 vs 23.40. The unit is not stated in the column names; I take it to be per cent. These means (31.89 / 20.40) differ from the GeoNode `value_raw` (22.06 / 15.86), and I could not resolve the difference. The xlsx column for 24-h RCP4.5 is labelled "2041-2060", which may be a typo.
3. **Heavy-rain period mismatch in D2.** Figure 9's caption (p.27) says "2031–2060". The table, the text and the map layers say 2041–2070.
4. **Unfilled metadata.** Drought time periods are "TODO" in all drought layers. D2 calls SSP3-7.0 and SSP5-8.5 "near future" (Fig. 10 caption, p.31). The map also has SSP1-2.6 and an SSP5-8.5 "far future" layer that D2 does not describe.
5. **Copy-paste abstracts.** The single-indicator layers carry the abstract of the composite or the risk layer (e.g. "Population aged 65+" has the heat-risk abstract). Use the titles, the GeoServer names and the Zenodo feature list for meaning.
6. **Direction of canopy and shade scores** is not stated per layer. D2 p.23 says only, in general, that "1 represents low vulnerability/exposure and 10 represents high". So canopy area 2 should mean low exposure, i.e. relatively much canopy. That reading is my inference.
7. **Block size.** polygon_757 is about 34,000 m². Values describe the whole block and should not be read as values for the house.

## 7. Pilot reports (MARCAdapt deliverables)

- **D2:** Décsi E., Laki N., Bogdány V., Janosov M., Fejes L., Teveli-Horváth D., Szőllőssy A. (2026). *Deliverable Phase 2 – Climate risk assessment, MARCAdapt*, v1.0, 19 Jan 2026. Hegyvidék Municipality / CLIMAAX. Zenodo DOI 10.5281/zenodo.18303828 (CC-BY-4.0). Also at https://gebrada.upc.es/climaax-deliverables/media/deliverables/CLIMAAX_Deliverable_2_MARCAdapt_BP12_January2026.pdf
- **D3:** Décsi E., Laki N., Krúdyné Bogdány V., Czira T., Szőllőssy A. (2026). *Deliverable Phase 3 – Climate risk management, MARCAdapt*, 31 Jul 2026. Zenodo DOI 10.5281/zenodo.21722710 (CC-BY-4.0).
- **Not checked:** the M6 deliverable (Zenodo 15602317). The district's own page "hohullamok-hegyvideken" returned HTTP 404 on 2026-11-17.

Numbers from the reports (scales 1–4, page numbers are PDF pages):

| Item | Heavy rainfall | Heatwaves | Relative drought (urban green) | Source |
|---|---|---|---|---|
| Severity, current | 2 moderate | 2 moderate | 2 moderate | D2 p.37-38; D3 p.8 |
| Severity, future | 3 substantial (2041-2070) | 3 substantial (2031-2060) | 3 substantial | D2 p.37-38; D3 p.8 |
| Urgency | 4 immediate action | 3 more action needed | 4 | D2 p.39-40; D3 p.8 |
| Resilience capacity | 3 substantial | 3 substantial | 2 medium | D2 p.41-42; D3 p.8-11 |
| Risk priority | Very high | High | Very high | D2 p.42 Table 4; D3 p.8 Fig. 1 |

Other numbers:
- 1827 urban-block and street units (map abstract)
- "About 20 hazard, exposure and vulnerability indicators" (D2 p.8)
- SURFEX hazard at 1 x 1 km (D2 p.20); EURO-CORDEX at 12 km (D2 p.25)
- Telecom and GPS data at 50 x 50 m for 2022–2024 (D2 p.20)
- Heavy-rain station analysis for 2014–2024 at János-hegy and Budapest Belterület (D2 p.33)
- Ten selected heavy-rain days in 2022–2025 (D2 p.33)
- D3 p.33: the risk maps were used to target the "Shaded Hegyvidék" street renovations planned for 2026–2029. Fig. 2 does not name streets in the text layer, so I could not check whether Böszörményi út is one of them.
- No mention of Böszörményi út, Ugocsa utca or Déli pályaudvar was found in D2 or D3 text. D3 p.12 cites a building regulation for "the areas along Alkotás Street".
