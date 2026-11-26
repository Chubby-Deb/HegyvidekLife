# ECO-1 reuse candidates (Code-reuse scout, 2026-11-26)

**Answer: write own for the data and rules; reuse three things already in the project for the visuals. No new library to add.**

Source read: `team/reality/ecology_pack_v1.json` (10 species with flowering/pollinators/shade/leaf_fall/birds, `street_links` for boar,
marten, hedgehog, pollinators, birds; 4 gaps) and `Assets/Scripts` (no `ParticleSystem`, season or boar code exists yet).

## Part by part

| ECO-1 part | Advice | Why |
|---|---|---|
| Season-aware tree states, boar visit events, shade readout in the hover card | **Write own** (~100-150 lines: pack loader, month → state lookup, visit scheduler, readout text) | The schema is ours (states none/few/some/many, null = show nothing, card ids on every field, NS-1..3). No library knows it, and a generic "season/wildlife" package would add rules the evidence chain does not allow. Reuse the existing `SpeciesCatalogue` / `UiTooltip` / Localization path from EDU-1 instead of a new UI. |
| Insect visitor particles / indicators | **Candidate 1: Unity built-in `ParticleSystem`**, pooled with `UnityEngine.Pool` | Engine feature, no install, no licence file. Few small emitters per flowering tree, count driven by the state (none/few/some/many). Needs a small sprite or point material, no art pack. |
| Fades and pulses of indicators and the hover-card readout | **Candidate 2: LitMotion v2.0.2** (MIT, already in the manifest, compile check OK, 2,372 stars, last commit 2026-11-22) | First real use of the adopted package: `LMotion.Create(0f,1f,0.3f).Bind(...)`. Optional; plain coroutine fade is fine if Build prefers fewer moving parts. |
| Boar visit path (only if the boar should walk, not just appear) | **Candidate 3 (optional): `com.unity.splines` 2.9.2** (registry only, UCL; already compiled) | `SplineContainer.Evaluate` to walk a boar along a street spline. Skip for v1 if the visit is an indicator or event card only. |

## Checked and not recommended
- GitHub searches for boids/flocking, seasonal foliage shaders and butterfly particle systems **timed out from this machine** (GitHub API
  search, 4 of 4 queries), so I did not verify any third-party repo for this. Known classes of hit (asset-store style particle packs,
  foliage shaders) usually fail ROLE.md: art assets with unclear licence, or last commit older than 2 years. I will not guess names.
  If the owner wants a ready insect or foliage asset, re-run the search later and compare against ROLE.md.
- Boids/flocking is not needed: the pack gives coarse states, not agent counts, and EV-2/NS-2 forbid showing invented numbers.

## Licence status
Built-in `ParticleSystem` and `UnityEngine.Pool`: engine. LitMotion: MIT. Splines: Unity Companion Licence, registry only (PM decision 2026-11-26). Nothing is copied into the repo.
