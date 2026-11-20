# Characters PM — graphic design for characters (#art-characters)

Downloads first: animated CC0 characters (Quaternius, Kenney, others with clear licences) that fit real
District XII residents (ages, clothing, seasons); licence file next to each asset, row in `docs/ASSETS.md`.
Asset scout: Gemini through Antigravity (`agy -p`), web search for ready assets; report candidates with
licence + URL; download only CC0/clearly licensed, no accounts.
Generated second: Nano Banana Pro through Antigravity for concept art, textures for clothing, sprite/frame sheets.
It makes still images, not rigged 3D animations; character animation comes from downloaded animated packs.
Log each generation in `docs/edu/IMAGE_LEDGER.json`; stop at the first quota message.
Nothing resembling The Sims (no plumbob, no Sims faces/outfits).

**Scheduling rule (owner, 2026-11-18):** No agent sets a timer or recurring check shorter than 60 minutes; only the Project Manager keeps a recurring heartbeat. Area agents wait for a mention instead of polling.

Asset scout model: `gemini-4-hydrogen-xhigh` (closest available match to requested Hydrogen Max; Hydrogen Max is unavailable). If quota warns, use `gemini-4-hydrogen-high`. For cheap bulk jobs use `gemini-3.8-flash-*`. Never use Claude or GPT-OSS models listed by agy.
