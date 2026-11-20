# module_M6 progress
- 2026-11-16: started; read spec, architecture, HomeBuildContracts. Next: read remaining contracts, write Game/Home code.
- Contracts read (HomeBuild, World, Simulation smart objects, events, constants). Design: corridor layout (hall strip at door, living+bedroom one side, kitchen+bath other), meshes as sub-assets of HomeLayout.asset, single M9 NavMesh + ramp + NavMeshLink + carving. Next: write Game/Home code.
- Written Game/Home: HomeLayoutData, HomeLayoutAsset, HomeLayoutGenerator (python-simulated on real footprint: 10.25x10.25 m found), HomeMeshBuilder, WallSegment, PlacedObject. Next: HomeRoot, RoomFinishApplier, RoomDecorReporter, StarterFurnishing, HomeViewSwitch, then check.sh.
- Game/Home complete (HomeRoot, WallSegment, PlacedObject, RoomFinishApplier, RoomDecorReporter, TvFacing, StarterLayout, StarterFurnisher, HomeViewSwitch); check.sh Contracts+Game/Home OK (Core is mid-write by M1, has its own errors). Next: Editor/Home/HomeBuilder.cs.
- HomeBuilder.cs reviewed, local EnsureFolder replaces ModuleBuildRunner dep; running check. Next: review vs brief, docs/modules/M6.md, state.
- 2026-11-17: check.sh OK for Contracts/Core/Game/Home/Editor/Home; wrote docs/modules/M6.md and docs/state/module_M6.json (done).
