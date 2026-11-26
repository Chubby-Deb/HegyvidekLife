# Review round 1 – M2 fixes

1. [medium] Street lamps too weak – FIXED.
   - `StreetLampPool`: pooled lights are now shadowless downward spot lights (120° outer / 70° inner, rotation (90,0,0),
     0.2 m below the lamp head), intensity 3.2 -> 30, range 16 -> 22 m (ground under an 8.5 m head ≈ 30/72 ≈ 0.42,
     vs ≈ 0.045 before). Lens glow 6 -> 12, maxLightDistance 140 -> 60 m (from the rig focus). Type/angles/rotation are
     enforced in Awake and kept in AssignLights, and the pool grows at runtime to `poolSize` = 16 by cloning, so the
     existing generated prefab gets the new look without a rebuild.
   - `WorldPrefab.CreateLamps`: builds spot lights pointing down; `LampLightCount` 8 -> 16 (URP renderer is Forward+, no
     per-object limit; no shadows).
   - `Assets/Generated/World/WorldRoot.prefab`: serialized lightIntensity/lightRange/lensGlowIntensity/maxLightDistance
     updated to the new defaults (no scene overrides exist).
   - Not verified visually: Unity was not launched in this pass. Shot 10 and the open item in INTEGRATION_LOG.md
     (lines ~72/123) must be checked and closed by the next integration run.
2. [medium] Night too dark for residents – FIXED for M2's part.
   - Lamps: as item 1 (16 spots, lens glow 12).
   - `DayNightCycle` (+ prefab values): moonIntensity 0.12 -> 0.3, skyNight (0.12,0.15,0.26), equatorNight
     (0.09,0.11,0.18), groundNight (0.05,0.05,0.07).
   - Not done by M2 (other owners): resident night rim/emissive lift scaling with (1 - HeatService.Daylight01) is M3
     (Residents); the shot-10 luminance asserts (mean >= 0.12, lamp region >= 1.5x mean) belong to M9
     (Tests/PlayMode). M2 owns no test folder, so no test was added here.
3. [low, optional] Heat overlay cost – FIXED.
   - `samplesPerFrame` (400) replaced by `refreshSeconds` = 1: one full grid refresh per real second, budget carried
     over frames by unscaled delta time.
   - The overlay now uses the uncached `HeatService.IsInSun`, so it no longer evicts residents' cached exposure samples.
   - Recentre on pan shifts heights/colours by the cell offset (double buffers, no allocation) and ray-casts + sun-samples
     only the newly exposed rows/columns; the full rebuild is kept only for first show or a jump of a whole grid width.
   - Prefab field renamed accordingly (`refreshSeconds: 1`).

tools/check.sh --editor (Contracts, Core, Game/World, Editor/World): OK.
