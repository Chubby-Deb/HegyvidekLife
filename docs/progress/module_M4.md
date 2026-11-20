# module_M4 progress

- 2026-11-16: read spec, ARCHITECTURE, contracts, ASSETS icons table. Plan: Game/Social (SocialRoot, IconLibrary, BubbleView/Speech/Reaction/Thought, BubbleText, BubbleFactory, BubbleManager, ConversationChoreographer, SpeechBlips, SocialEncounters) + Editor/Social (SocialBuilder, IconProcessor, IconMap, SocialIconPostprocessor). Labels: TMP when TMP Settings + font exist, else legacy uGUI Text (TMP Essentials not imported yet). Next: write runtime files.
- runtime bubbles written (SocialStyle, IconLibrary, BubbleText/BubbleFonts, BubbleView+Speech/Reaction/Thought, BubbleFactory, BubbleManager). Next: ConversationChoreographer, SpeechBlips, SocialEncounters, SocialRoot.
- runtime complete: + ConversationChoreographer, SpeechBlips, SocialEncounters, SocialRoot; check OK. Next: Editor/Social (IconMap, IconProcessor, SocialIconPostprocessor, SocialBuilder).
- IconMap fixed (Money=emote_cash, Temperature=icon_sun, SpeechBalloon const). Decision: speech body/tail cut from Kenney Reaction/emote__.png in builder (PPU 50, border 14). Next: SocialIconImport + SocialBuilder.
- 2026-11-17: resumed; SocialIconImport (importer + postprocessor) and IconMap verified (all keys + 58 source files exist). Next: SocialBuilder.cs.
- SocialBuilder.cs written (copy icons, cut speech frames, IconLibrary verify, 3 bubble prefabs, SocialRoot prefab, blips, font lookup); check OK. Next: review choreography vs ARCHITECTURE, write docs/modules/M4.md + state.
- module doc docs/modules/M4.md and docs/state/module_M4.json written (status done); final check OK.
