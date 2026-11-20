# Road consistency review — 2026-11-18

## Scope and evidence

Reviewed `Assets/World/materials.json`, the world texture provenance register, and available local build screenshot paths for road-surface consistency. No road screenshots were present in the searched `Screenshots` paths, and there is no cited Böszörményi út photo in the current texture gate record; therefore this is a static material-assignment review, not a visual fidelity verdict.

## Findings

- The road asphalt material uses one shared color (`gen_asphalt.jpg`), normal (`Asphalt025C_NormalGL.jpg`), and roughness (`Asphalt025C_Roughness.jpg`) set with a 3.5 m tile scale. This provides a consistent base wherever the `asphalt` material is assigned.
- `bike_red` and `roof_flat` also reuse the asphalt normal and roughness textures. That is a cross-surface coupling: it may make their microrelief respond like road asphalt. It is not evidence of a mismatch on the road itself, but changing those assignments needs review against actual rendered examples.
- `curb` and `kerb` share `gen_curb.jpg` and `Concrete034_NormalGL.jpg`; their tile scales differ (1.2 m and 1.5 m). This is the only explicit road-edge duplication found in the material map; same color/normal keeps appearance related, while scale variance could make adjacent edge sections read differently if both are used together.
- Provenance for the asphalt and curb texture files is still Unknown in `WORLD_TEXTURE_PROVENANCE.md`; this means source/licence clearance is undocumented, not that the files are unlicensed.

## Recommendation / gate

Keep the road material unchanged pending a rendered comparison and cited local street reference. If the build owner provides road screenshots, check repeated sections at joins, UV scale, asphalt-to-curb boundary, and curb/kerb transition. Do not claim the road looks locally accurate from this static pass. No `Assets/` edits made; `playable` is still not recorded in `BUILD_STATE.md`.
