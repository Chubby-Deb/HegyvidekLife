# M8 progress
- 2026-11-17: started fresh (no prior state). Read spec + architecture. Next: read contracts, ASSETS.md UI/audio sections.
- Read all contracts, ASSETS 3-4, M5/M7 notes+requests. Decisions: UI built at runtime in UIRoot.Awake from a UiSkin asset (sprites/clips/font) made by UIBuilder; sprites+audio copied to Assets/Generated/UI/{Sprites,Audio}; font = TMP LiberationSans SDF (Kenney fonts lack ő/ű), builder imports TMP Essential Resources if missing; M7 extras (CurrentIssue, GetPaintCost, HoverRoomId) via cached reflection delegates (BuildServiceExtras). Next: write Game/UI files.
- Wrote UiSkin, UiTheme, UiLabel(+UiFonts), UiWidgets(UiBar, tooltip trigger, click catchers), UiKit, UiAudio. Next: UiTooltip, UiRefs, modal tracker, BuildServiceExtras, then panels.
- Wrote UiTooltip, UiText, UiModals(+BuildServiceExtras), UiContext, UiPanel, TopBar, ResidentPanel (check OK except UIRoot missing). Next: SideTabs (relationships/household), ModeButtons, NotificationFeed, ContextMenuView, BuildCataloguePanel, menus, help, UIRoot.
- Wrote SidePanels (SideTabs, RelationshipsPanel, HouseholdPanel), ModeButtons, NotificationFeed. Next: ContextMenuView, BuildCataloguePanel, Menus (pause/settings/start/confirm), HelpOverlay, UIRoot.
- Wrote ContextMenuView (radial, Chosen event), BuildCataloguePanel. Next: Menus.cs (Pause/Settings/Start/Confirm/Load), HelpOverlay, UIRoot, then editor UIBuilder.
- Wrote Menus.cs (UiWindow, ConfirmDialog, PauseMenu, LoadMenu, SettingsMenu, StartMenu), HelpOverlay, UIRoot. check.sh Game/UI OK. Next: Editor/UI/UIBuilder (TMP essentials import, copy sprites/audio to Generated/UI, UiSkin.asset, UIRoot.prefab) + postprocessor.
- Wrote Editor/UI/UiAssetImport.cs (+postprocessor) and UIBuilder.cs. check.sh (all 4 folders) OK; strict warnings scan clean. Next: docs/requests/M8.md, docs/modules/M8.md, state file.
- DONE: docs/requests/M8.md, docs/modules/M8.md, docs/state/module_M8.json written; final check.sh OK (M8 folders and --editor).
