# Hegyvidék Life — game specification (binding)

A life-simulation game set on the real Böszörményi út (Budapest XII) in its planned, greened state.
The player watches and directs residents who have needs and moods, talk to each other in speech bubbles,
suffer or enjoy the summer heat depending on shade, and live in one specific house whose flat the player can
furnish and decorate. Original game: same genre mechanics as classic life sims, but **no** names, icons, UI look,
currency, language or characters from *The Sims* (no "Sims", "Simoleons", plumbob diamond, Simlish).

## 1. User decisions (2026-11-16) — do not change

| Topic | Decision |
|---|---|
| Home | **Böszörményi út 16-16/a**, the salmon 1930s block at the Ugocsa utca corner (OSM id 250516315, exported as `house_selected`). One fixed home with a ground-floor flat the player furnishes. |
| Control | God view: free orbit/pan/zoom camera. Click a household resident, then click a place / object / person to queue an action. Residents act on their own when idle. |
| Moods | Six needs (hunger, energy, social, fun, hygiene, comfort) **plus heat comfort**: sun on the street raises heat stress; tree shade, shelters and home cool it. |
| Assets | **Rule: download free CC0 asset packs** (Kenney, Quaternius, KayKit, Poly Haven, ambientCG …) instead of hand-building characters, furniture, icons, sounds or textures. Only build something yourself when no suitable CC0 pack exists. Keep licence files; record every download in `docs/ASSETS.md`. No paid assets, no accounts, no attribution-required or non-commercial licences. |
| Required features | Conversation bubbles, moods, the selected house with interior design. |

## 2. Hard rules for every agent

1. **One Unity at a time.** Never start Unity directly. Always `tools/unity.sh <logname> [args]` (it locks, waits, prints errors). Never open the project in a GUI editor. Never delete `Library/`.
2. **Fast checks first.** `tools/check.sh [--editor|--tests] [dirs…]` type-checks C# in seconds with Unity's bundled Roslyn, without Unity. Use it after every edit. It needs `Library/ScriptAssemblies` (already there).
3. **No hand-written `.unity` / `.prefab` / `.asset` / `.mat` / `.controller` YAML.** Scenes, prefabs, materials, animator controllers, ScriptableObject assets and settings are created by C# editor code run through `-executeMethod` (idempotent: safe to run again).
4. **File ownership.** Only edit files inside the folders your module owns (section 7). Need a change elsewhere? Write it to `docs/requests/<your-module>.md` (what, why, exact signature) and code against it; the integrator applies it. Never edit `Assets/Scripts/Contracts/` unless you are the architect or integrator.
5. **Unity version is 6000.6.8f1** (newer than most documentation). Do not trust memory of APIs: when the compiler disagrees, the compiler is right. Look at the actual package sources under `Library/PackageCache/` and the DLL metadata rather than guessing. Avoid obsolete APIs: in this version even `FindFirstObjectByType` is deprecated (use `FindAnyObjectByType` / `FindObjectsByType`); use the Input System package and URP. Treat `warning CS0618` from `tools/check.sh` as something to fix.
6. **No silent failure.** Log with the prefix `[HL]`. A feature that cannot be finished must be listed in your state file under `notDone` with the reason; never stub it and call it done.
7. **State files.** When you finish a stage, write `docs/state/<stage-key>.json` (`{"status":"done", …summary…}`). When you start, if that file exists with status `done`, verify quickly that its claims still hold and return it instead of redoing the work.
8. No git commits. No changes outside `~/Unity Projects/HegyvidekLife` except downloads into the project.
9. Machine: Apple M1, 8 GB RAM, macOS 15. Keep memory and GPU load modest (see performance budget).

## 3. Project facts

- Project: `/Users/csabadebreceni/Unity Projects/HegyvidekLife` (Unity 6000.6.8f1, macOS standalone module only).
- Packages already in `Packages/manifest.json`: URP 17.6.0, ugui 2.6.0, TextMeshPro 5.0.0, Test Framework 1.8.0, Input System 1.20.1, AI Navigation 2.0.16, glTFast 6.21.0.
- Unity scripting root (for references): `/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting`.
- Commands:
  - `tools/check.sh` — fast compile check (no Unity).
  - `tools/unity.sh compile -quit -nographics` — real import + compile.
  - `tools/unity.sh build -quit -executeMethod HL.EditorTools.ProjectBuilder.BuildAll` — (re)generate materials, prefabs, catalog, scene, navmesh.
  - `tools/unity.sh editmode -nographics -runTests -testPlatform EditMode -testResults "$PWD/Logs/editmode.xml"` (never combine `-runTests` with `-quit`).
  - `tools/unity.sh playmode -runTests -testPlatform PlayMode -testResults "$PWD/Logs/playmode.xml"` (needs graphics: no `-nographics`).
  - Screenshots for review: PlayMode tests in category `Screenshots` write PNGs to `Logs/screens/`.
  - Playtest telemetry for review: a PlayMode test in category `Playtest` runs the game for several game hours at speed 4 with autonomy on and writes `Logs/playtest.json` (per resident: need minima/maxima, mood range, time in sun/shade, conversations, actions done, stuck or failed paths; plus average fps and any errors logged).

## 4. World data (already exported from the Blender generator into `Assets/World/`)

- `world_street.fbx` (objects `street`, `roads`, `props`), `world_ground.fbx` (`ground`), `world_buildings.fbx` (`buildings_<i>_<j>` 160 m cells), `world_house_selected.fbx` (`house_selected`), `world_trees.fbx` (`trees_<i>_<j>`), `world_backdrop.fbx` (`backdrop`, `backdroptrees_<i>_<j>`), `world_collision.fbx` (`col_buildings`: one extruded prism per building, for colliders, navmesh carving and shade casting; never rendered), `world_markers.fbx`.
- About 1.1 M faces / 2.4 M vertices in total: models need 32-bit indices; do not read/write-enable meshes that don't need it.
- **Coordinates.** `world.json` uses Blender coordinates: x east, y north, z up, metres. `world_markers.fbx` contains empties `MARK_ORIGIN` (0,0,0), `MARK_X100` (100,0,0), `MARK_Y100` (0,100,0), `MARK_Z100` (0,0,100). Derive the Blender→Unity mapping from where those land after import (do not assume it), cache it, and convert every `world.json` position and direction through it.
- `materials.json`: material name → `{color, normal, roughnessMap, roughness, metallic, alphaClip, tileMetres}`; textures are in `Assets/World/Textures/`. UVs are already in metres/tile, so tiling 1:1. Build URP Lit materials by name and remap the FBX materials to them. `alphaClip` materials (`leaves`, `flowers`, `bike_symbol`) are alpha-tested, double-sided cards. `glass`/`shopglass` are smooth and dark.
- `world.json` keys: `sunDirectionTowardsSun` (unit vector), `street` (`length`, `stations[]` with `s,x,y,z,tx,ty,westEdge,eastEdge`, `tramStops[]`, `crossings[]`), `sidewalkPoints[]` (walkable points on both sidewalks every ~6 m), `selectedHouse` and `buildings[]` (each: `id, addr, style, colour, levels, z0` ground level, `floor` ground-floor level, `ztop, zb, outer` footprint polygon, `holes`, `door` `{x,y,nx,ny,front}` with outward normal, `front`), `trees[]` (`x,y,z,h,r` crown radius, `backdrop`), `benches[]` (`x,y,z,fx,fy` facing), `bins[]`, `lamps[]`, `shelters[]` (tram-stop pergolas: `x,y,z,tx,ty,ox,oy`), `cafeTables[]`, `signs[]`, `chunks`.
- The street runs ~961 m from Apor Vilmos tér (south, high) to Nagyenyed utca (north, low), climbing ~17 m. Sidewalks are 0.15 m above the carriageway. The selected house is on the east side near station s≈558; its door faces the street (see `selectedHouse.door`), ground-floor level `floor` ≈ sidewalk + 0.15–0.8 m with entrance steps modelled in the shell.

## 5. Game design

### 5.1 Time, weather, heat
- Clock: 1 game minute = 1 real second at speed 1. Speeds: pause, 1×, 2×, 4×. Game starts 08:00 on a July day. Day/night lighting follows the clock (sun arc through `sunDirectionTowardsSun` at 13:00, warm evening light, dim blue night with street lamps lit from `lamps[]`).
- Air temperature (°C): smooth daily curve, minimum 21 at 05:00, maximum 35 at 15:00 (heatwave day). Shown in the HUD.
- **Sun exposure** per resident every 0.5 s: outdoors, between sunrise and sunset, a ray from the resident's chest towards the sun that hits nothing on the shade layer (building prisms, tree crowns as sphere colliders from `trees[]`, tram shelters) means "in sun". Indoors (inside the home) is always shaded.
- **Heat comfort** need (100 = comfortable). Per game minute: in sun `−0.09 × max(0, T − 24)`; outdoors in shade `+0.35` when T ≤ 30, else `+0.15`; indoors `+1.0`. Cold drink / ice cream interactions `+25`. Trait *Heat-sensitive* ×1.5 loss.
- Optional overlay (key H): tint ground by sun/shade to show where it is cool.

### 5.2 Residents
- Household (directable): 2 residents living in the selected flat. Neighbours (autonomous, clickable, not directable): 10–14, spawned at building doors and tram stops, walking the sidewalks, sitting on benches, waiting in shelters, visiting the café tables, going home at night.
- Each has: name (Hungarian given + family name), appearance (character model variant), 3 traits, needs, moodlets, relationships, an action queue.
- **Needs** 0–100, decay per game hour while awake: hunger 4.5, energy 3.5, social 3.0, fun 4.0, hygiene 3.0, comfort 5.0 while standing/walking (sitting or lying restores +20/h or by object); heat as in 5.1. Sleeping: energy +12/h, hunger decay ×0.5.
- **Traits** (modify decay and topic taste): Chatty, Shy, Grumpy, Cheerful, Green-thumb, Foodie, Sporty, Bookish, Heat-sensitive, Night-owl, Neat, Easy-going.
- **Mood** = weighted need average (energy 1.2, hunger 1.2, heat 1.3, hygiene 0.8, fun 1.0, social 1.0, comfort 0.7) mapped to −100…100, plus the sum of active moodlets. States: Delighted ≥ 60, Happy ≥ 25, Fine ≥ −10, Uncomfortable ≥ −40, Miserable below. The dominant feeling shown next to it comes from the strongest moodlet or the lowest need (Overheated, Starving, Exhausted, Lonely, Bored, Grubby, Cheerful, Amused, Relaxed, Annoyed, Embarrassed, Inspired).
- **Moodlets**: timed modifiers with a name, value and remaining time, e.g. "Nice chat" +10 (4 h), "Awkward chat" −8 (3 h), "Overheated" −15 (while heat < 25), "Cool in the shade" +6 (while in shade and T > 30), "Well rested" +10, "Good meal" +8, "Lovely room" +2…+10 from the room's décor score, "Filthy surroundings" −, "New friend" +12.
- Mood indicator above each resident: a small coloured ring/dot (green → amber → red) and the feeling icon; not a diamond.
- **Autonomy** (utility AI): when the queue is empty, score every available advertisement (object or social) as `needDeficit × advertised gain × trait weight − distance cost`, pick probabilistically among the top 3. Critical needs (< 15) pre-empt. Autonomy for household members can be switched off in settings.
- **Actions**: go here; use object (advertised interactions); social interactions; go home / go outside. Queue shows up to 6 items; click an item to cancel. Residents path with NavMesh, play walk/idle/sit/talk animations from the character pack, and never slide in T-pose.

### 5.3 Conversations and bubbles (required feature)
- Two residents within 2 m facing each other form a conversation; others can be invited or join when autonomous (max 4).
- Turn structure: the speaker picks a topic → a **speech bubble** above their head shows the topic icon plus one short English line (2.5 s) → the listener answers with a **reaction bubble** (laugh, heart, nod, shrug, annoyed, shocked) (1.5 s) → relationship, social need and sometimes a moodlet change → next speaker. 3–8 turns, then a goodbye.
- Topics (each with icon, 3+ lines, taste tags): the heat, shade and trees, the tram, the street renovation, food and cafés, pets, football, music, books, gardening, gossip, a joke, a compliment, a complaint, family, weekend plans. The listener's reaction depends on trait taste for the topic, both moods, and the current relationship; outcomes range −5…+8 relationship.
- Directed socials from the click menu on another resident: Chat, Tell a joke, Compliment, Complain about the heat, Ask about their day, Invite in (neighbour visits the flat), Say goodbye.
- **Thought bubbles**: when a need drops below 30 the resident periodically shows a cloud-shaped bubble with that need's icon.
- Bubbles are world-space, always face the camera, scale sensibly with zoom, never overlap the speaker's head, fade in/out, and stay readable from the default zoom. Icons come from a CC0 emote/icon pack.
- **Relationships** −100…100 per pair with levels: Disliked < −30, Stranger, Acquaintance ≥ 10, Friend ≥ 40, Close friend ≥ 75. A relationships panel lists them for the selected resident.

### 5.4 Smart objects
- Street (from `world.json`): bench (sit: comfort, small energy; heat if shaded), tram shelter (shade, wait), café table (coffee and pastry 1,200 Ft: hunger, fun, social if shared), litter bin (decor), crossing/sidewalk waypoints.
- Home furniture: bed (sleep, nap), sofa/armchair (relax; watch TV if a TV faces it), TV, fridge (snack, cold drink), cooker + counter (cook a meal), dining table + chairs (eat), toilet, shower or bath, washbasin, bookshelf (read), desk + computer (browse; "work from home" earns money), plants (water; decor), lamps (decor, light at night), wardrobe, rugs, pictures (decor).
- Each object advertises interactions with need gains, duration, required slot positions and animation.

### 5.5 Home and interior design (required feature)
- The flat is on the ground floor inside the footprint of the selected house, entered through `selectedHouse.door`. Generated in code: outer walls following a rectangle inscribed in the footprint (≈ 90–120 m²), interior walls making hall, living room, kitchen-dining, bedroom, bathroom, with door openings; floor at `selectedHouse.floor`.
- **Home view** (button / key F1, or zooming onto the house): the exported shell `house_selected` is hidden and the flat is shown with cut-away walls (modes: walls up, cut-away facing camera, walls down). Leaving home view shows the shell again. Residents walk between street and flat through the door on the NavMesh.
- **Build mode** (button / key B, only for the home, pauses the clock):
  - Catalogue by category (seating, beds, tables, kitchen, bathroom, storage, electronics, lighting, plants, décor, rugs) built from a CC0 furniture pack, with name, price in Ft, thumbnail, décor value.
  - Place with a ghost preview on a 0.25 m grid, rotate in 90° steps (R), valid/invalid tint, no overlaps, must be inside a room and not block doors; wall items snap to walls; rugs go under furniture; small items on surfaces is optional.
  - Pick up / move, sell (80 % refund), eyedropper (copy), undo/redo (Ctrl+Z / Ctrl+Shift+Z).
  - Paint walls per room (≥ 12 paints/wallpapers) and choose floors per room (≥ 8: wood, tiles, carpet…), each with a price.
  - Budget: the household starts with 25,000 Ft (USER-002, owner 2026-11-26: 1 % of the former 2,500,000 Ft; data: Assets/Resources/HL/balance.json); daily household income 18,000 Ft at 18:00; "work from home" pays 6,000 Ft per session.
  - A sensible starter furnishing is pre-placed so every need can be met on day one.
- Room **décor score** from item décor values, light and clutter feeds the "Lovely room" moodlet.
- The layout (items, paints, floors, money) saves and loads with the game.

### 5.6 Camera, input, UI
- Camera: WASD/arrows or edge-drag to pan along the street, Q/E or middle-drag to orbit, scroll to zoom (street overview ↔ close-up), right-drag pan; smooth; clamped to the modelled area; Space toggles pause; F follows the selected resident; Home/F1 jumps to the flat; Tab cycles household members.
- Selection: left-click a resident selects (household: full control; neighbour: view only). Left-click ground/object/resident with a household member selected opens a small radial/context menu of possible interactions; choosing one queues it. Hover highlights.
- HUD (uGUI + TextMeshPro, clean and legible, CC0 UI sprites): top bar (day, clock, speed buttons, temperature with sun/shade icon, money), bottom-left resident panel (name, mood face + feeling, seven need bars, moodlets with timers, action queue), bottom-right tabs (relationships, household), mode buttons (Live / Build), build catalogue panel in build mode, notifications feed, pause/settings menu (volume, autonomy, camera speed, save, load, new game, quit), a short first-run help overlay listing controls.
- Audio (CC0 packs): UI clicks, placement/sell sounds, soft ambience (birds/city) by day, optional speech "blips" during conversations.

### 5.7 Saving
- JSON save in `Application.persistentDataPath/saves/`: clock, money, residents (needs, moodlets, relationships, position, queue summary), home layout, settings. Autosave every 6 game hours and on quit; Continue / New game on start.

## 6. Performance budget
- ≥ 30 fps at 1440×900 on the M1 in street view, ≥ 45 fps in home view. Use chunk culling, fog with a 450–600 m far plane, shadow distance ≤ 80 m, no real-time shadows from backdrop, alpha-tested leaves with cast shadows off beyond the near cascade, static flags, mesh compression off for the big meshes, textures max 2048 with mipmaps. Disable or thin out far tree chunks if needed and say so.

## 7. Architecture (modules and ownership)

Assemblies (asmdef): `HL.Contracts` (interfaces, enums, DTOs, events; no MonoBehaviours), `HL.Core` (simulation logic as plain C# classes; references only HL.Contracts; may use UnityEngine value types such as `Vector3`, `Mathf`, `Color`, but no MonoBehaviour and no scene, asset, time or input access; deterministic for a given seed so it is unit-testable), `HL.Game` (MonoBehaviours; references Contracts, Core, URP, Input System, TMP, AI Navigation), `HL.EditorTools` (editor only), `HL.Tests.EditMode`, `HL.Tests.PlayMode`.

| Module | Owns (only these paths) | Responsibility |
|---|---|---|
| ARCH | `Assets/Scripts/Contracts/`, all `.asmdef`, `docs/ARCHITECTURE.md` | Contracts, service registry, event bus, exact public APIs each module must provide |
| M1 Core sim | `Assets/Scripts/Core/`, `Assets/Scripts/Tests/EditMode/Core/` | Needs, mood, moodlets, traits, relationships, conversation engine, topics data, utility AI, clock, temperature and heat maths, economy, décor score, save model; EditMode tests |
| M2 World | `Assets/Scripts/Game/World/`, `Assets/Scripts/Editor/World/` | FBX/texture import settings, materials from `materials.json`, coordinate mapping from markers, `world.json` loader and POI registry, colliders and layers, shade casters, sun/day-night lighting, street lamps, heat/shade service and overlay, NavMesh bake set-up for the street |
| M3 Residents | `Assets/Scripts/Game/Residents/`, `Assets/Scripts/Editor/Residents/` | Character prefabs and animator controller from the CC0 character pack, NavMesh locomotion, action execution, smart-object use (slots, sit, lie), neighbour spawning and daily routines, bridging Core ↔ scene, mood ring |
| M4 Social view | `Assets/Scripts/Game/Social/`, `Assets/Scripts/Editor/Social/` | Conversation choreography in the scene (approach, face, turns, join/leave), speech/reaction/thought bubbles, icon atlas from the emote pack, speech blips |
| M5 Camera & input | `Assets/Scripts/Game/CameraInput/` | God camera, Input System actions (created in code), selection, hover highlight, click → context menu requests, hotkeys |
| M6 Home | `Assets/Scripts/Game/Home/`, `Assets/Scripts/Editor/Home/` | Flat generation in the selected house, rooms, walls with cut-away modes, home view switching (hide/show shell), interior NavMesh and door link, starter furnishing, placed-object runtime |
| M7 Build mode | `Assets/Scripts/Game/Build/`, `Assets/Scripts/Editor/Build/` | Catalogue assets from the furniture pack (prices, sizes, interactions, décor), thumbnails, placement/move/rotate/sell/undo, wall and floor finishes, budget, layout save/load |
| M8 UI | `Assets/Scripts/Game/UI/`, `Assets/Scripts/Editor/UI/` | All HUD and menus built in code or by editor builders, context/radial menu, notifications, help overlay, audio feedback for UI |
| M9 Project | `Assets/Scripts/Editor/Project/`, `Assets/Scripts/Game/Boot/`, `Assets/Scripts/Tests/PlayMode/`, `Assets/Scripts/Tests/EditMode/Project/`, `Assets/Settings/`, `Assets/Scenes/` (generated) | `ProjectBuilder.BuildAll` (project settings, URP assets, calls each module's builders in order, scene `Assets/Scenes/Main.unity`, build settings), game bootstrap/composition root, save/load orchestration, PlayMode smoke tests and screenshot tests, macOS build method |
| ASSETS | `Assets/ThirdParty/`, `docs/ASSETS.md` | Downloaded CC0 packs and their manifest |

Module builders are static methods `HL.EditorTools.<Module>Builder.Build()` that the project builder calls; each must be idempotent.

## 8. Acceptance criteria (used by reviewers)

- AC1 The project compiles with zero errors; `ProjectBuilder.BuildAll` succeeds from a clean checkout of `Assets/`; EditMode and PlayMode tests pass.
- AC2 Pressing Play in `Main.unity` (or running the built app) shows the textured Böszörményi út with correct materials, trees with alpha-tested leaves, sky, sun and shadows; ≥ 30 fps on the dev Mac.
- AC3 God camera pans the whole street, orbits, zooms, and jumps to the home.
- AC4 Household residents can be selected and directed by clicking; they walk on sidewalks via NavMesh with proper animations; a visible action queue can be cancelled.
- AC5 All seven needs decay and are restored by the right objects; mood, feeling and moodlets update and are shown in the HUD and above heads.
- AC6 Heat comfort falls in direct sun on a hot afternoon and recovers in tree shade, in shelters and at home; residents seek shade on their own; the temperature follows the clock.
- AC7 Residents start conversations by themselves and on command; speech, reaction and thought bubbles appear above heads with icons and text, are legible, and conversations change relationships, social need and moodlets.
- AC8 The selected house (Böszörményi út 16) can be entered; its shell hides in home view; the flat has rooms, walls with cut-away modes, and working furniture.
- AC9 Build mode: buy, place on grid, rotate, move, sell, undo/redo; validity rules hold; wall paints and floors per room; budget updates; items become usable smart objects at once.
- AC10 Neighbours live on the street autonomously (walk, sit, wait, café, chat) and go home at night; no one gets stuck, T-poses, floats or walks through buildings.
- AC11 Save and load restore clock, money, residents and the home layout exactly.
- AC12 HUD is complete, readable, and does not overlap; controls are discoverable (help overlay).
- AC13 No assets or naming copied from The Sims; every third-party asset is CC0 and listed in `docs/ASSETS.md`.
- AC14 A macOS build is produced in `Builds/` and starts.
