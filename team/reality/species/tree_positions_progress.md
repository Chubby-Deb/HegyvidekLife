# tree_positions.json: progress (HL · Reality & species)

Task: team/dispatch/reality/2026-11-26-tree-positions.md (from the edu PM's message of 2026-11-25).

## Done
- Coordinates: world.json (Blender x east, y north) → WGS84 via a local equirectangular fit on the selected house (OSM way 250516315).
  Origin lat0=47.494400, lon0=19.018799 (tree_positions_work/origin.json). Check: OSM way 58601360 nodes fall 0.3–1.8 m from the street stations.
- Wikimedia Commons geosearch along the street: 109 files, almost all of events or buildings; tree-usable only by chance.
- KartaView (api.kartaview.org, no account; imagery CC BY-SA 4.0): 215 photos within 40 m of the trees (tree_positions_work/kv.json).
  Leafy and 2022 or later: 2022-07 (2), 2023-09 (8), 2026-05 (9), 2026-07 (2). 2020-09 (20) is leafy but taken before the 2022 felling.
- **Key finding:** the 94 street trees in world.json sit at regular 7/10/13/20 m spacings, so they are generated stand-ins, not surveyed
  trees. A photo can give the species of the real trees along a side and stretch of the street, not of game tree #N.
  Assignment is therefore by stretch: a game tree takes a species only if a photo shows that species on the same side within ±15 m.

## Next
1. Download the leafy photos (1024 px) → tree_positions_work/img/.
2. Run the critic on each photo (species from the inventory only, cues, unknown if unsure).
3. Check every high call and 1 in 5 of the others by eye.
4. Write tree_positions.json, then message Mechanics, add a STATUS line, move the dispatch file to done/.

## 2026-11-26: FINISHED
- tree_positions.json written: **3 of 94** game trees identified (all medium): T40 fehér akác (flowering, 9 May 2026), T42 hárs (young FŐKERT planting), T45 kőris. 91 unknown.
- Photo download: storage*.openstreetcam.org has a broken TLS certificate; use `imageProcUrl` (cdn.kartaview.org).
- Critic (nemotron VL free) on 44 leafy photos → critic.json; 3 checked calls all wrong or unsupported, so not used.
- The 2023-09 full-resolution crops (crops/sheet23_0.jpg) could not be identified. 2026 panoramas: crops/sheet_0/1.jpg.
- How to raise coverage (not done): a person walks the street in May–Sept 2026+ with a phone (leaf/bark close-ups per tree),
  or a public tree cadastre (FŐKERT "BP Fatár" app data) if FŐKERT releases it. Pre-2022 KartaView photos (2020-09: 20 leafy)
  could show surviving trees, but cannot tell which trees were felled in 2022.
