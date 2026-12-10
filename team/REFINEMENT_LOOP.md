# Refinement loop: standing queues (Michael, 2026-11-26)

Owner, 2026-11-26: "This should be a constant refinement workflow. There's no goal or direction to the game and ecological
details are not added yet." From now on each agent works down its own queue: when an item is done (done to god + STATUS
line), it starts its next item at once, without waiting for god. God re-orders queues and answers questions. Owner-only
decisions go to god as one `propose`, and the agent goes on with the next item meanwhile.

Budget: Claude weekly limit is shared. Active by default: Build, Mechanics, Reality, Test Designer; Art QA per round; Code Reuse
per coding item. Others sleep. When the 5-hour window passes 90%, finish the current item and stop; resume after the reset.

## Goal of this loop: a game with a direction, and real ecology on the street
## Mechanics (mechanics-mwxhrhmj)
1. GAME SPINE: `docs/edu/GAME_SPINE.md`, at most 2 pages. Player role, goal, the 3 episodes (2040/2060/2080), what a session
   (90 min, ages 14-18) looks like, end state = the street's condition, how the player learns without instruction. Built from
   CHARTER.md and the owner's answers Q1-Q5; where the owner must choose, give 2 options with a recommendation (god asks).
2. Final CLIM/NS rules after the free reviewer pass (after 00:00 UTC); Q4/Q5 rules.
3. Suggested answers for Q6-Q9 sharpened from the spine, so the owner can answer fast.
## Reality (reality-mwxhrisg)
1. ECOLOGY PACK v1: `team/reality/ecology_pack_v1.json`: for each street species, its verified links (pollinators, birds, boar,
   shade, flowering months, leaf fall), with card ids, as coarse states where no local numbers exist (NS-2). What Build can show.
2. Reviewer pass on SP-TILG/ACE/CEL (after 00:00 UTC).
3. Fauna cards for the pack's gaps.
## Build (build-mwxhrczj)
1. Silent test fixture, then WIN-1 prep (no soak without god's go).
2. ECOLOGY LAYER v1 from Reality's pack: visible, season-aware states on the street (flowering, insect visitors few/some/many,
   boar visits, shade under crowns), data-driven, hover card shows them. Code Reuse proposes candidates first; Test Designer's
   tests must pass; Art QA checks screenshots.
3. GAME SPINE skeleton once the owner approves the spine (episode select, goal and street-state readout).
## Test Designer (test-designer-mwxqclq6)
Tests for every Build item above, written before or alongside it.
## Art QA (art-qa-mwxhrbu0)
After each Build item: visual + fun critique with the free critic, pictures to the owner, roads round 4 decision.
## Code Reuse (code-reuse-mwxhrfb8)
Before each Build coding item: 3 or fewer reuse candidates.

## Owner play-test, 2026-11-26 evening (owner's words, paraphrased only where garbled by dictation)
Keep: roof tiles ("beautiful"); status signals ("working well", run out "at the right speed"); NPC status effects.
Requests, in the owner's order (each also goes to Test Designer):
- USER-002 Starting money = 1% of the current value. Build, first item after the silent fixture (small, data value only).
- USER-003 NPC interactions are "very poor": deepen them (what the player can say/do with residents, and what changes).
  Mechanics designs (from GAME_SPINE + cards), Build implements.
- USER-004 "Other than NPCs there is no real interaction": things on the street the player can act on. The ecology layer
  (planting, shade, rainwater, flowering, insects) is the first source; Mechanics picks them in GAME_SPINE.
- USER-005 LATER, after 002-004: trams to travel around (Böszörményi út tram line; stops as travel points).
- USER-006 LATER, after 005: objectives in the game, and work as a puzzle so that it is not that easy.
Order for the queues: 002 -> spine (incl. 003/004 design) -> ecology layer + 003/004 build -> 005 -> 006.

## Owner play-test 2, 2026-11-26 evening
Keep: the map ("looks really great"). Main problem: mechanics are poor. FOCUS of the loop from now on: make the game more
enjoyable through its mechanics (GAME_SPINE, USER-003/004/006 come before polish of anything already good).
- USER-007 Characters (art): better designs for the characters themselves. Characters agent (characters-mwxhre5f) joins the
  default-active set: CC0-first animated character options matching real District XII residents, shortlisted with pictures
  for the owner; Art QA critiques; Build imports.
- USER-008 Gender follows the name: a resident with a female (Hungarian) name appears as a female character, a male name as
  male. Build: a name -> model mapping from the residents data; Test Designer: a test that every named NPC's model matches.
- USER-009 The two playable characters become a couple: one woman and one man. Mechanics: what that means for play
  (shared home, budget, who does what); Build implements; Characters supplies the two models.
Order: USER-002 -> GAME_SPINE (with 003/004/009) -> 008 (small) -> ecology layer + 003/004 -> 007 models -> 005 trams -> 006.
