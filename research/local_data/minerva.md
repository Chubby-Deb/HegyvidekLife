# District XII Minerva map: what it holds for the Böszörményi út area

Phase R (evidence only). Access date for all sources: 2026-11-17 (work done 2026-11-17/18).
Machine-readable version: `minerva.json` (same folder). Raw per-layer results: `minerva_layer_hits.json`.
Evidence cards: `../cards/local_minerva.json` (MIN-001 ... MIN-014).

## 1. How Minerva was read

- Entry page https://minerva.bp12ker.hu/minerva/bp12ker/internet.php is a frameset. It opens an Autodesk MapGuide viewer
  (`/minerva/mapviewerphp/ajaxviewer.php`, web layout `Library://XII/layout/internet.WebLayout`, map `Library://XII/map/internet.MapDefinition`).
- The page hands out an anonymous session. With that session the MapGuide map agent
  (`https://minerva.bp12ker.hu/minerva/mapagent/mapagent.fcgi`) answered GETRESOURCECONTENT, DESCRIBEFEATURESCHEMA and
  SELECTFEATURES (attribute and spatial filters). No sign-in, no cookie banner, no terms, no forms.
- Coordinates are EOV (HD72 / EPSG:23700), metres.
- No browser was needed; everything came from the map agent with curl.

## 2. Which layers the public map offers (MapDefinition, 596 layers in 42 groups)

| Group (as named in Minerva) | Layers | What it holds | Date stated in Minerva |
|---|---|---|---|
| Alaptérkép | 40 | Base map: parcels (földrészlet, hrsz), buildings by type, walls, retaining walls, steps, street names, house numbers, utility points | 2026.07.01 |
| Ortofotók | 2003, 2006, 2008, 2009, 2011, 2013, 2016/2017, 2020, 2023 | Aerial photos (raster) | year in name |
| Szintvonalak | 3 | 1 m and 5 m contour lines (no height value in the attributes; feature class names say 20110707) | 2011-07-07 (class name) |
| Budapest térkép | 3 | City base map, district borders | – |
| Kerületi Építési Szabályzatok (KÉSZ) | KVSZ 14/2005 (132), Észak-Hegyvidék 26/2020 (88), Dél-Hegyvidék 36/2021 (81), Kissvábhegy 35/2021 (65), Testnevelési Egyetem 1/2018 (39), Alkotás 18/2021 (32) | Zoning plans: building zones, road categories (KÖu, Kt-Kk ...), building lines, "megtartandó fasor" (tree rows to keep), archaeological sites, heritage surroundings, planned cycle routes | each with its own "in force" date (e.g. Dél-Hegyvidék 2025.08.06, Alkotás 2021.06.12) |
| Hatályos KÉSZ rendeletszám lekérdező | 1 | Which zoning decree applies to a parcel | data source named 202201 |
| Településképi rendelet (TKR) 25/2021 | 1A local listed buildings, 1B-1C protected areas, 2 character map (17 classes), 3 view protection | Townscape decree annexes | 2021.10.01 |
| A fás szárú növények védelméről 7/2026 (V.8.) | 1 | Point layer "Megtartandó fasor, fa" (trees / tree rows to keep), 2,727 points, no attributes (no species, size, or ID) | in force 2026.05.10 |
| Változtatási és építési tilalom | 2 | Building/change ban areas | 2019-11-07 |
| Intézmények | 24 | Schools, nurseries, doctors, pharmacies, etc. | – |
| Szelektív hulladékgyűjtés | 1 | Recycling points | – |
| Kerületrészek – tradicionális felosztás | 2 | Traditional district parts | 2017-06 (source name) |
| Választás, Ügyintézők | several | Electoral districts, case officers by area | 2014–2026 |

**Not in the public map:** no tree cadastre with species (fakataszter), no green-space class layer, no heat, flood/heavy-rain, drought,
drainage/sewer, noise or nature-protection layer. Searched by listing all 596 layers of `internet.MapDefinition`.

**Held on the server but not shown in the public map (seen in a repository listing only):** the resource listing
(ENUMERATERESOURCES on `Library://XII/`, 655 feature sources) names, among others:
- `Library://XII/Klimakockazat/20260803/` – `Hohullam_kockazat` (heat-wave risk), `Heves_csapadek_kockazat` (heavy-rain risk), `Aszaly_kockazat` (drought risk), dated 2026-08-03
- `Library://XII/fakataszter/202303 LIDAR felmeres/` – tree cadastre from a LIDAR survey, 2023-03
- `Library://XII/fakataszter_old_mysql/data/fakataszter.FeatureSource` (older tree cadastre)
- `Library://XII/Zoldfeluletek es jatszoterek/` (green spaces and playgrounds, 2016-08-24), TSZT `Zöldfelület` layers (2015–2021)
- `Library://XII/Vedettsegek/` (protected sites, Budai Tájvédelmi Körzet), `Library://XII/KOZMU/Csatornazasi muvek` (sewer works, 2013-04 water network)

I did **not** open these. They are not part of the published map, so reading them would go past what the district chose to publish.
Recommended route: ask the Hegyvidéki Zöld Iroda for the 2026-08-03 climate-risk layers and the 2023 LIDAR tree cadastre
(or ask the user whether to read them).

## 3. Values for the Böszörményi út area (published layers only)

**The street itself.** All five "Böszörményi út" street-name labels in the 2026-07-01 base map sit in parcel **hrsz 7902/1**.
The parcel polygon (address-search layer) covers **about 19,415 m²** (my calculation from the polygon, EOV metres). It reaches from
Kiss János altábornagy utca (south-west) to Királyhágó tér (north-east), about 0.85 km as the diagonal of its bounding box (397 m × 755 m; rough length, not measured along the axis). The LIFE in RUNOFF action plan (below) also
names Böszörményi út as "HRSZ (7902/1)", which confirms the match.

**Böszörményi út 16/16a-b (game building).** The "16a-b" house-number label next to the street near the Ugocsa utca label lies in parcel **7739/1**.
(House-number labels carry no street name, so this match rests on position only.)

| Layer | Böszörményi út parcel 7902/1 | Parcel 7739/1 (at no. 16a-b) |
|---|---|---|
| Tree-protection decree 7/2026, "Megtartandó fasor, fa" points | **0** points inside (1 point within 5 m outside); 2,727 district-wide | 0 |
| Dél-Hegyvidék KÉSZ 36/2021, K-24 road category | Southern and middle label points fall in **KÖu-4 "Településszerkezeti jelentőségű gyűjtőút"** | – |
| Alkotás KÉSZ 18/2021, K-24 | North-east label point (near Királyhágó tér) falls in **KÖu-4** | – |
| Dél-Hegyvidék KÉSZ, K-17 "Szerkezeti jelentőségű megtartandó fasor" (line) | 62 line features intersect the parcel | 0 |
| Alkotás KÉSZ, K-17 "Szerkezeti jelentőségű megtartandó fasor (TSZT)" | 28 line features intersect | 0 |
| KVSZ 14/2005 (older plan, partly out of force), K-15 "Megtartandó fasor, fa" | 128 symbol features intersect | 0 |
| KVSZ 14/2005, T-209 "Fővárosi jelentőségű védett fasor" | 1 feature touches the parcel | 0 |
| Alkotás KÉSZ K-38 "Fásított köztér, 50% zöldfelületi mérték" | 1 polygon touches the parcel (Királyhágó tér end) | 0 |
| KÉSZ O-04 "Nyilvántartott régészeti lelőhely" | Dél-Hegyvidék: 37 line features; Alkotás: 9 | 27 (Dél-Hegyvidék) |
| TKR 2. melléklet character map | touches Nagyvárosias, Kisvárosias and Történeti telepszerű beépítés | **Nagyvárosias karakter** |
| TKR 3. melléklet | 38 line features "Előkerti kerítés nem létesíthető" | 2 |
| Traditional district part | Krisztinaváros and Németvölgy | **Németvölgy** |

Caveats: KÉSZ symbol layers have no attributes (only geometry), so "features intersecting" counts drawing elements (line pieces, symbols),
**not trees**. Polygons touching the parcel edge are counted too. Contour lines have no height value. There is no layer with species or tree count.

## 4. District documents (hegyvidek.hu) with the numbers that concern Böszörményi út

| # | Document | URL | Relevant content (page = PDF page / printed page) |
|---|---|---|---|
| D1 | Budapest XII. kerületének csapadékvíz-kezelési akcióterve, LIFE in RUNOFF (LIFE20 CCA/HU/001774), Budapest, 2025. december | https://hegyvidek.hu/m01-life-varosi-eso-260424 (→ download.php?docID=103113) | p.84–85: measure **A6 "Csapadékvízmegtartás a Böszörményi úton"**, HRSZ 7902/1; owner the district, maintained by the city; at the bottom of a sub-catchment that starts on Svábhegy; water reaches the Déli pu – Alkotás utca flood spots via Nagyenyed utca; status (2026 Q1) concept plan; cost estimate design c. 20–25 million HUF gross (2025), construction c. **2 billion HUF gross (2024 estimate)**; funding "Egészséges utcák program". p.59 (corrected 2026-11-18; earlier text said p.47 and "district experience"): "Böszörményi út – Nagyenyed utca kereszteződés" in the list of places where flooding is expected from the sewer simulation of the 2024-08-15/18 storms. p.60: flooding at main collectors incl. "Nagyenyed utca-Böszörményi út". p.88: measure A7 Városháza tér (Böszörményi út 23-25, part of 7902/1): exposure to heat waves and sun. Concept plan by S73 Kft. (figs. 58–60, p.86–87). |
| D2 | Hegyvidék Környezetvédelmi Programja 2025–2029 (Env-in-Cent Kft.) | https://hegyvidek.hu/7nr-kornyezetvedelmi (→ docID=97005) | PDF p.18 / printed 14: Böszörményi út among roads with **daytime noise above the limit** (based on the 2017 Budapest strategic noise map). PDF p.31 / 27: Böszörményi út among the **existing tree rows of townscape-protection importance** ("egyes szakaszai"). PDF p.16 / 12: heat-island core (summer, **3–6 °C** above the surrounding average) around Széll Kálmán tér – Alkotás utca; map source Pongrácz R. (2021). PDF p.56 / 52: heat-island core is the dense area between Városmajor u. – Magyar Jakobinusok tere – **Böszörményi út** – Jagelló út – Győri út and Alkotás u. PDF p.88 / 84: community garden on the site of the Böszörményi út building, handed over May 2023. |
| D3 | Budapest Főváros XII. kerület Hegyvidék Klímastratégiája 2030-ig, kitekintéssel 2050-re (Env-in-Cent Kft.) | https://hegyvidek.hu/1nr-klimastrategia (→ docID=87949) | Mixed page headers: "2022. DECEMBER" and "TÁRSADALMI EGYEZTETÉSI VÁLTOZAT – NEM IDÉZHETŐ, HIVATKOZHATÓ! 2022. ÁPRILIS". PDF p.28 / 24: typical street-tree species "kőrisek, japánakác, juhar, akác, ostorfa, hársak"; district tree stock on district-owned public land surveyed 2012–2016 (fakataszter, CompArt Stúdió Kft.); other public green space 7.8 ha. PDF p.92 / 88: Böszörményi út town hall has 180 solar panels. PDF p.149 / 145: action area "Böszörményi – Márvány utca és környezete" (complex public-space renewal). |
| D4 | hegyvidek.hu English news "Renewing rows of trees", 2022-02-15 | https://hegyvidek.hu/english/news/renewing-rows-of-trees | FŐKERT renews the Böszörményi Rd tree row from mid-February: crown pruning, "about thirty acacia trees" felled; each felled tree to be replaced within a year. Hungarian original not found. |
| D5 | hegyvidek.hu English news "Autumn tree planting", 2022-11-16 | https://hegyvidek.hu/english/news/autumn-tree-planting | FŐKERT: "31 and 13 silver lindens on Böszörményi road and Kútvölgyi road" (split per street not stated explicitly). |
| D6 | economx.hu, Farkas Tibor, 2026-08-26 (press, not district) | https://www.economx.hu/ingatlan/botrany-lakoparkok-12-kerulet-kovacs-gergely/ | District received c. **2.5 billion HUF** for the Böszörményi út renewal; resident forum on 25 August (2026). |

**Unverified lead (do not use):** a web-search summary said the plan would raise the number of trees on Böszörményi út "from 88 to 109",
citing economx. The economx article fetched on 2026-11-17 does not contain these numbers. Source not found.

**Not found:** a street-tree count or species list for Böszörményi út in Minerva or on hegyvidek.hu; the S73 concept plan itself;
a district heat or flood map with values for this street (the LIFE plan's model maps are figures, values not extracted).
The zold.hegyvidek.hu pages "hohullamok-hegyvideken", "heves-esozesek", "aszaly-hegyvideken-251103-1" returned HTTP 404.
