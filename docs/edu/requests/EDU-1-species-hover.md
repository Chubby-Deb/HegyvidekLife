# EDU-1 (species hover): request to the build session

**State:** READY FOR IMPLEMENTATION (2026-11-25). A3/A4 text and the code-reuse answer are in. See §8 for what the student will and will not see with today's data.
**Backlog:** A7 (writes the request) → A8 (build implements it).
**Implementation owner:** HL · Build ("Böszörményi út 3D environment"). Only the build session touches `Assets/`.
**Input rule:** EDU-1 uses only inventory rows with confidence `medium` or `high` and only fauna entries in `links` with
confidence `medium` or `high` whose condition holds. Rows marked `low`, `unverified_links`, `removed_rows` and
`dropped_links` are never shown as fact.
**Rule:** `docs/edu/MECHANICS.md` SP-1 (hover card), SP-2 (species on a position), SP-3 (seen-species journal).
**Evidence:** street species inventory `team/reality/species/street_inventory.json` (A1, 2026-11-24); fauna links
`team/reality/species/street_fauna.json` (A2), both as corrected by Reality & species on 2026-11-25
(`team/reality/recheck/A1_A2.md`); cards MIN-012 (verified), MIN-013 and MIN-014 (cards unverified; their sources were
checked in the recheck, see §3);
species cards from A3 (`street_species_cards.json`, SPC-001…005); card text from A4 (`hover_text_hu.json`, 7 entries + `unknown_street_tree`, 2026-11-25).
**Logic review:** free reviewer (Nemotron, `call_model.py --role reviewer`), see §9. The Codex review named in the backlog is
replaced by this one until Codex returns (about 18 Dec).

Written by HL · Mechanics, 2026-11-25.

## 1. What the student sees

The pointer rests on a tree, a plant or an animal in the street. A small card opens next to the pointer with:

- the Hungarian name (large) and the scientific name (small, italic);
- the illustration from A5, if one exists; without it, no picture and no empty frame;
- the A4 sentences for that species (≤ 60 words, facts only, Hungarian);
- a "linked species" line, e.g. "Ezen a fán élhet: vadgesztenyelevél-aknázómoly", only for entries in the `links` array
  of `street_fauna.json` with confidence `medium`/`high` whose condition holds (e.g. the ash gall mite only if the street
  ash is *F. pennsylvanica* or *F. americana*) and that have a card in A3. Today this leaves one link
  (vadgesztenye → *Cameraria ohridella*), and no street tree is assigned vadgesztenye (§3.2), so for now the line appears
  on no tree;
- a small source line (card ids, e.g. "Forrás: HEAT-006, FLORA-025"), shown in a lighter colour.

The card closes when the pointer leaves the object. Nothing on the card says what to do: no "plant this", no "protect", no
"good/bad", no colours that mean good or bad (no green tick, no red warning). The status line, e.g. "Nem őshonos, az EU
inváziós listáján nem szerepel (FLORA-025)", is a fact with a card id, not a judgement.

Why this teaches without telling: the learning goal (CHARTER §1.2) is that students notice which species live on the street
and remember which are native and which are not. The card puts the name, the status and the species that live on it in
front of the student only when they choose to look. The game does not mark which look was "right".

## 2. Which objects get a card

| Object | Card |
|---|---|
| Street tree: `world.json trees[]` with `backdrop: false` and within 12 m of the street centreline. There are **94** (55 west, 39 east), listed with nearest house number in `team/mechanics-hover/street_trees.json` | species card if SP-2 assigns one, else the "not recorded" card (§3.3) |
| Other non-backdrop tree (yards, gardens, side streets: 1,744) | none in this request. No source names their species. The current world-hover name stays unchanged |
| Backdrop tree (797) | none |
| Plants named in the inventory at a spot with confidence `medium`/`high`: today only **rózsa** (*Rosa* sp., genus level) in the bed by the fountain in front of the Town Hall (No. 23–25) | card, **only if** the build already has a plant object at that spot or A6 delivers an asset for it. This request does not ask for new plantings to be modelled. Not used: kecskerágó and the yellow crucifer (Brassicaceae sp.), both `low`; szívlevelű bőrlevél was removed in the recheck |
| Animal objects | card for any animal object the build already places. This request adds **no** animals: whether and how wild boar, fox or marten appear depends on QUESTIONS Q3 and Q7, which are not answered |

## 3. Which species goes on which tree (SP-2)

### 3.1 What the evidence allows

The inventory gives **no tree-by-tree data** for Böszörményi út. Its `not_found` list says why: the Budapest tree cadastre
(BP Fatár) is only a phone app, Minerva has no public tree layer, and the 3 OSM tree nodes near the street have no species
tag. What it does give:

| Evidence (inventory row, after the 2026-11-25 recheck) | Confidence | What it supports |
|---|---|---|
| Hegyvidék újság 2022-03-10: the row was mostly fehér akác; 31 trees marked for felling, 2 kept | high | the row was mostly fehér akác before 2022 and most were to be felled. It does not say how many akác were felled |
| Same article: replacement **planned** "zömében" (mostly) as hárs, japánakác and kőris | medium | a plan, not a recorded planting. **No positions, no split by species** |
| hegyvidek.hu (EN) 2022-11-16: 31 and 13 ezüsthárs announced for Böszörményi út and Kútvölgyi út (MIN-014) | medium | an announced planting. No positions |
| Klímastratégia 2022 (MIN-012): kőris, japánakác, juhar, akác, ostorfa, hárs typical of district rows | medium, district level | **not** evidence for this street. Not used for assignment |
| Wikimedia 2014: pinnate-leaved tree in front of No. 28 (akác or japánakác) | **low** | not used |
| Wikimedia 2021: possible vadgesztenye leaflets at the Kiss János altábornagy utca stop | **low** | not used |
| Wikimedia 2024: jegenyenyár behind the Böszikert garden | medium | not a street tree; would need a non-street tree object there |

### 3.2 Rule SP-2 (proposed, grounded in the table above)

A street tree gets a species **only** when one source places that species at that spot **and** the source is not
contradicted by a later event recorded in the inventory. Every assigned tree stores `species`, `source_url`,
`confidence` (`spot` or `verified`) and the date of the source.

Rows with confidence `low` never place a species, not even with a photo match in the model: a weak identification stays
weak however well the crown position matches.

Photos taken before May 2022 never place a species, because about 30 trees were felled and replaced in 2022. A card never
names a rank finer than its source (genus stays genus).

Applied 2026-11-26, from `team/reality/species/tree_positions.json` (Reality & species; KartaView 360° photos of
2026-05-09, CC BY-SA 4.0; each identification checked by eye by Claude, none by the vision critic, which proved
unreliable). All three are `medium`:
- **Tree 40** (east, by No. 44–46): fehér akác → `robinia_pseudoacacia`. Pinnate leaves and white flower clusters on 9 May.
- **Tree 45** (east, by No. 40): kőris → `fraxinus` (genus). Ash-type leaflets; species not decidable.
- **Tree 42** (east, by No. 44–46): hárs → `tilia` (genus). A young FŐKERT planting; which lime is not decidable. There
  is no `tilia` entry in `hover_text_hu.json` yet, so by §6 it shows "not recorded" until Reality & species adds one.
  It is **not** shown as ezüsthárs: the photo does not tell silver lime from other limes.
- The other 91 street trees: "not recorded". This includes the possible vadgesztenye (`low`) and the pinnate tree at No. 28
  (`low`, 2014 photo).

The model's street trees are generated at regular 7/10/13/20 m spacing, not surveyed. An assignment means "the real tree
seen at this spot in the photo is X". The model tree is a stand-in for it.

No tree gets a species by chance, by proportion or by "most likely". Drawing hárs/japánakác/kőris at random would put a
species on a tree where nobody has seen it, which is invention. If the owner wants a filled street before the data exist,
that is an owner decision (see §8, D1). It is not part of this rule.

### 3.3 The "not recorded" card

For an unassigned street tree the card shows what *is* known about the row, as a fact with sources, and that this tree is
unknown:

> **Utcai sorfa**
> Ennek a fának a faja nincs feljegyezve. A fasor 2022 előtt többségében fehér akácból állt. 2022 tavaszán a kivágott
> fák helyére zömében hárs, japánakác és kőris ültetését tervezték, novemberben pedig ezüsthársak ültetését jelentették
> be. (Forrás: Hegyvidék újság 2022.03.10; MIN-014)

The wording keeps "tervezték" (was planned) and "jelentették be" (was announced), because no source records the planting
as done. It gives no numbers: the article gives 31 trees marked for felling, not a count of akác, and MIN-014's per-street
split is read, not stated.

The text is a draft. Reality & species (A4) writes the final Hungarian wording in the same file as the species texts
(key `unknown_street_tree`, §4) and checks it against the sources. The "not recorded" card is not a journal entry (§5).

### 3.4 How unknown positions become known (not this request; for Reality & species)

Each route below turns rows of `street_trees.json` from `unknown` to `verified` without code changes:

1. **BP Fatár app:** the owner, or anyone with a phone, looks up the 94 positions in the official cadastre app and notes
   the species per tree. This is the only tree-level official source named in the inventory.
2. **Clear street-level photos taken after 2022-11** (Mapillary, Wikimedia Commons, own photos): one species per tree, with the
   photo link. Identification from leaves/bark by Reality & species.

Then the build re-imports `street_trees.json`. No new request is needed.

## 4. Data the build reads

### 4.1 Positions: `team/mechanics-hover/street_trees.json` (exists, owned by HL · Mechanics)

```json
{ "trees": [ { "index": 53, "x": -78.679, "y": -84.783, "s": 369.0, "offset_m": -7.7, "side": "east",
               "nearest_address": "Böszörményi út 28", "address_ds_m": 5,
               "species": null, "assignment": "unknown" } ] }
```

- Match to `world.json trees[]` by `x,y` within 0.5 m. `index` is a hint only and may change when `world.json` is
  re-exported.
- `assignment`: `unknown` | `spot` | `verified`. When it is not `unknown`, `species` is the A4 id and the entry adds
  `source_url` and `source_date`.
- Offsets are signed: + is west, − is east (checked against `selectedHouse.door`, which GAME_SPEC puts on the east side).

### 4.2 Card text: `team/reality/species/hover_text_hu.json` (A4; this is the format asked of A4)

```json
{
  "lang": "hu", "updated": "YYYY-MM-DD",
  "species": [
    {
      "id": "aesculus_hippocastanum",
      "scientific": "Aesculus hippocastanum",
      "rank": "species",
      "kind": "tree",
      "name_hu": "közönséges vadgesztenye",
      "name_hu_source": "<Hungarian source URL>",
      "status": { "text": "<one sentence>", "cards": ["<card id>"] },
      "sentences": [ { "text": "<one sentence>", "cards": ["HEAT-006"] } ],
      "linked": ["cameraria_ohridella"],
      "image": "team/art-textures/species_art/Aesculus_hippocastanum.png"
    }
  ],
  "unknown_street_tree": { "title": "Utcai sorfa", "sentences": [ { "text": "...", "sources": ["..."] } ] }
}
```

- `id` = scientific name in lower case, spaces → `_`, cultivar quotes dropped (`populus_nigra_italica`), `spp.` → genus
  only (`tilia`).
- `rank`: `species` | `genus` | `cultivar`. Genus-level rows (kőris, juhar, ostorfa, hárs) show the genus name only. The
  card must not name a species the source did not name.
- `kind`: `tree` | `shrub` | `herb` | `insect` | `bird` | `mammal` | `other`.
- Every sentence has at least one card id. The total of `status.text` + all `sentences[].text` is ≤ 60 words.
- `linked`: ids of other entries in the same file, taken only from `street_fauna.json` `links` with confidence
  `medium`/`high` whose condition holds. The card lists only links whose target has an entry.
- `image` may be `null`.
- The build ignores any other top-level or entry field (A4 adds `source_cards`, `review` and a helper `_words`).
- `unknown_street_tree.sentences[]` carry `sources` (card ids or a file reference) instead of `cards`; the source line
  shows them as given.
- The English copy `hover_text_en.json` has the same shape. The game never loads it (Hungarian-only play).

## 5. Seen-species journal (SP-3, optional part)

- A species enters the journal the first time its card stays open for at least 1 s. The 1 s stops entries from the
  pointer just passing over. It is a UI threshold, not an evidence value.
- The journal is a list in the order found: name, scientific name, picture, the same sentences as the card, and where on
  the street it was first seen (nearest house number from `street_trees.json` or the spot).
- **No score, no percentage, no "x of y found", no badges, no rewards, no sounds that celebrate.** A count would turn the
  street into a checklist and tell the student that finding all is the goal. Discovery is its own reward here.
- Species-level and genus-level entries are separate rows. "Not recorded" trees do not enter.
- Saved with the household save. Opened from the existing UI (a book icon or key J; the build picks what fits the UI).
  Hungarian label: "Látott fajok".

## 6. Implementation notes

- The project already has the pieces: `HoverHighlighter` (M5) publishes `HoverChanged(kind, id, displayName)` and
  `UiTooltip` shows world names next to the pointer. The species card should extend these, not add a second hover
  system. Trees need a hover target: today only their shade colliders exist (sphere colliders from `trees[]`, GAME_SPEC
  §M2). Reuse those colliders, do not add new ones.
- Load `street_trees.json` and `hover_text_hu.json` at start. A missing or broken file logs one warning and falls back to
  the current behaviour. The game must not crash because a data file is missing.
- If a species id in `street_trees.json` has no entry in `hover_text_hu.json`, show the "not recorded" card and log it.
- Performance: one raycast per frame is already done by M5. No extra raycasts. ≥ 30 fps budget unchanged.

**Code reuse (answered by HL · Code-reuse scout, 2026-11-25; `team/code-reuse/SHELF.md`; Claude-scouted, Copilot not
signed in):**
- **Card:** extend `UiTooltip.cs` into the species card. The GitHub tooltip repos found have ≤ 30 stars and no commit
  since 2021 or earlier, so no library is pulled.
- **Hungarian text:** Unity's official `com.unity.localization` 1.5.14 (String Table, `hu` locale). `hover_text_hu.json`
  (A4) stays the single source of the text. A small editor importer writes it into the String Table, one key per
  sentence (`species.<id>.name`, `species.<id>.status`, `species.<id>.s<n>`, `species.unknown_street_tree.*`). The card
  ids stay in the catalogue entry, not in the table. Nobody edits the table by hand.
- **Catalogue:** one ScriptableObject per species plus a `SpeciesCatalogue` SO with a lookup by `id`, generated by the same
  importer. No library (the known SO-architecture repo is archived).
- **Card fade:** not needed for the mechanic. If the build wants one, LitMotion (MIT, v2.0.2) is the vetted option, after a
  compile check. Otherwise the card simply shows and hides.

## 7. Acceptance tests

EditMode:

1. **Data load:** with the real `street_trees.json`, 94 entries match a `world.json` tree within 0.5 m. Unmatched ones
   are logged by `x,y` and none throw.
2. **No invention:** every street tree whose entry is `unknown` resolves to the `unknown_street_tree` card. A test
   asserts that no species id is set on a tree whose JSON `species` is `null`.
3. **Traceability:** for every entry in `hover_text_hu.json`, every sentence has ≥ 1 card id, and status + sentences are
   ≤ 60 words. A test fails the build data check otherwise.
4. **Forbidden words:** no card text contains instruction or judgement words. Starting list (whole words, any case):
   `kell`, `ne`, `tilos`, `ültess`, `védd`, `jó`, `rossz`, `káros`, `hasznos`, `kártevő`. A hit fails the test unless the
   exact sentence is in `team/reality/species/hover_text_allow.json` with the card id that uses the word as a technical
   term (e.g. "kártevő" in a plant-protection source). Reality & species owns both lists. A missing allow-list file
   counts as empty.
5. **Linked species:** a `linked` id with no entry is not shown. A data check fails if any `linked` id comes from a
   `low` link, `unverified_links` or `dropped_links` in `street_fauna.json`.
6. **Journal:** hovering the same species twice gives one entry. Hovering < 1 s gives none. The journal UI has no number
   of found species and no total anywhere (string search on the built UI tree).

PlayMode (one Unity run through the project workflow):

7. With the real data: pointer over tree 40 → "fehér akác" card with its sentences and source line; tree 45 → "kőris"
   genus card; tree 42 → "Utcai sorfa" card while `tilia` has no entry (and the log names the missing id). Pointer
   away → card gone within one frame.
8. Pointer over a street tree near No. 28 → "Utcai sorfa" card, no species name.
9. Pointer over a yard tree or a backdrop tree → no species card.
10. Save, quit, load → journal entries kept.
11. Screenshot of one species card and the journal into `docs/edu/visual/round-<n>/` for the visual check (CHARTER §2).

`tools/check.sh` on the changed paths.

## 8. Open dependencies and owner decisions

- ~~Blocker B1: A3/A4 text.~~ Delivered 2026-11-25 (`hover_text_hu.json`). Mechanics checked it against §4.2 and
  tests 3–5: all 7 entries ≤ 53 words, every sentence has a card id that exists, no forbidden word, the one `linked` id
  resolves. Covered: fehér akác, ezüsthárs, japánakác, kőris (genus), közönséges vadgesztenye, jegenyenyár (status
  only), vadgesztenyelevél-aknázómoly. Not covered (no verified facts): juhar, ostorfa, shrubs, herbs, all other fauna.
  These get the "not recorded" card if they are street trees, otherwise no species card. Rózsa therefore has no card yet.
- **What the student sees with today's data (2026-11-26):** two street trees at the south end, by No. 40–46, show
  species cards (fehér akác, kőris), and the journal can hold those two entries. The other street trees show
  "Utcai sorfa". More species appear without code changes as `tree_positions.json` gains rows.
- **For Reality & species (not blocking):** a genus-level `tilia` entry ("hárs") in `hover_text_hu.json`, so tree 42
  can show its card. It should carry only genus-level facts (e.g. the 2022 replacement plan, SPC-001).
- **For Reality & species (wording, not blocking):** `tilia_tomentosa.name_hu` is "ezüst hárs" while the sentence and
  MIN-014 say "ezüsthárs". One spelling from a Hungarian source, please. `populus_nigra_italica.name_hu_source` still
  needs a Hungarian scientific source.
- ~~Blocker B2: Code-reuse answer (§6).~~ Answered 2026-11-25, see §6.
- **For Reality & species (not blocking):**
  - The Hegyvidék újság 2022-03-10 article is the source of the "not recorded" card and of SP-2. It should become a
    verified card (or correct MIN-013, which reads "about thirty felled", while the article gives 31 marked and 2 kept)
    so the chain runs through a card id.
  - A clearer photo of the possible vadgesztenye at the Kiss János altábornagy utca stop, and a check of the Mapillary
    kecskerágó. Until then neither is used.
  - The street ash species (*F. excelsior*, *angustifolia* or *pennsylvanica*?) decides whether the ash gall-mite link
    can ever be shown.
- **Owner decision D1 (only if wanted):** should unknown street trees stay "not recorded" until the cadastre or photo
  check (§3.4) is done (this request's rule), or does the owner accept a visibly labelled placeholder mix? This request
  builds the first. The second is not proposed, because no source gives the split by species.

## 9. Logic review

**Round 1, 2026-11-25.** Free reviewer `nvidia/nemotron-3-ultra-550b-a55b:free` via `call_model.py --role reviewer`.
It got MECHANICS.md SP-1…3, this request, `street_inventory.json` and cards MIN-012/013/014. Prompt and full answer:
`team/mechanics-hover/review/prompt-1.txt`, `review-1.md`. Verdict: **PASS WITH FIXES**. Nothing found that tells the
student what to do or labels good/bad.

| Finding | Fix |
|---|---|
| "Not recorded" card stated the ezüsthárs planting as fact from unverified MIN-014 | clause removed from the card and from SP-2 until MIN-014 is verified (§3.3) |
| Vadgesztenye "on the side the photo shows": no source gives the side | spot is tied to a tree only after a photo match by Art & QA, otherwise none (§3.2) |
| Junction "resolved from OSM" read as an evidence claim | rephrased as geometry, not evidence (§3.2) |
| "All other 93 trees" assumed exactly one spot tree | now "all other street trees" |
| Test 7 assumed one spot tree | test now covers each matched tree, if any |
| Test 4 left the decision to a person | now fails automatically unless the sentence is in an allow-list with a card id |

Not re-run after the fixes (each fix removes a claim or narrows a test; it adds none). The Codex review named in the
backlog is still owed when Codex returns.

**Inputs corrected, 2026-11-25** (Reality & species recheck, `team/reality/recheck/A1_A2.md`; done test: "EDU-1 uses no
row marked low, unsupported or unverified as fact"). Changes: input rule added at the top; vadgesztenye spot withdrawn
(now `low`), so no street tree is assigned; Art & QA photo-match step withdrawn; the 2022 replacement is a plan, not a
planting, and the "not recorded" text now says so; ezüsthárs back in that text as "announced", with no number; plants at
spots reduced to rózsa at the Town Hall fountain; linked species limited to `links` with confidence `medium`/`high`
(today only *Cameraria ohridella* on vadgesztenye); test 5 checks this and test 7 uses a fixture. Not re-sent to the
reviewer: every change removes or weakens a claim.

**Inputs added, 2026-11-26.** Per-tree photo identifications (`team/reality/species/tree_positions.json`, 3 of 94, all
`medium`) copied into `team/mechanics-hover/street_trees.json` (all 94 rows match on index and x/y within 0.5 m). SP-2
now names the post-May-2022 photo rule, the stand-in caveat and "genus stays genus". Test 7 runs on real data. Tilia
stays "not recorded" until a genus entry exists. Not re-sent to the reviewer: no new rule logic, only data under the
existing rule.
