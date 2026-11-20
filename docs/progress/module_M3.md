# module_M3 progress (Residents)
- 2026-11-16: read GAME_SPEC, ARCHITECTURE, contracts, ASSETS §1. Plan: runtime in Game/Residents (ResidentsRoot, CharacterLibrary, ResidentView, ResidentAgent, ResidentAnimatorDriver, ExposureSampler, NeighbourRoutine, MoodRing, SelectionMarker, RingSpriteFactory, StreetSmartObjects fallback, ResidentServices, ResidentAnimStates); editor in Editor/Residents (ResidentsBuilder, CharacterImport, ResidentAnimatorBuilder). Next: write runtime files.
- runtime files written: ResidentAnimStates, CharacterLibrary, RingSpriteFactory, ResidentServices, ResidentAnimatorDriver, ResidentAgent, ExposureSampler, MoodRing, SelectionMarker, ResidentView. Next: NeighbourRoutine, StreetSmartObjects, ResidentsRoot, then check.
- runtime complete (NeighbourRoutine, StreetSmartObjects fallback, ResidentsRoot added); check.sh Contracts+Game/Residents OK. Next: Editor/Residents builder (CharacterImport, ResidentAnimatorBuilder, ResidentsBuilder).
- 2026-11-17 resume: CharacterImport.cs found complete (Kenney humanoid, skins, UAL clip import). Next: ResidentAnimatorBuilder.cs + ResidentsBuilder.cs, then check, docs/modules/M3.md, state file.
- ResidentAnimatorBuilder.cs + ResidentsBuilder.cs written. Next: check.sh, fix, docs.
- 2026-11-17: check.sh OK for Contracts/Core/Game/Residents/Editor/Residents; docs/modules/M3.md + docs/state/module_M3.json written. DONE.
