# What the user connects (one time) — and why each one

Done by Claude on 2026-11-18: Buzz CLI paired with Buzz ("Claude Code – Hegyvidék PM"); Goose CLI 1.59.2 installed
(Homebrew); bridge `tools/ext/call_model.py` (OpenRouter roles); team files in `team/`; Project Manager agent draft opened in Buzz.

| # | Step | Unlocks | Who |
|---|---|---|---|
| 1 | In Buzz, approve the **Project Manager** create-agent form: Harness **Claude**, model **Opus 5.5**, effort **medium**. Then approve the six area-PM forms the Project Manager opens the same way. | the whole team | user |
| 2 | Buzz → Settings: turn on **Keep awake** (if offered); keep Buzz open. | unattended running | user |
| 3 | `codex login` (Terminal tab opened by Claude; browser sign-in with ChatGPT) | Codex logic reviewer | user |
| 4 | `/Applications/Gemini.app/Contents/Helpers/agy` (Terminal tab; Google sign-in), then `agy models` | Gemini asset scout + Nano Banana Pro | user |
| 5 | `goose configure` → Configure Providers → **GitHub Copilot** → device code in browser. Then in Buzz: New agent → name "Agent designer", Harness **Goose**, provider GitHub Copilot (best model offered), instructions = `team/agent-design/BUZZ-INSTRUCTIONS.md`, add to #agent-design. | Copilot agent designer | user |
| 5b | Same Copilot sign-in as step 5. In Buzz: New agent → name **Code-reuse scout**, Harness **Goose**, provider GitHub Copilot (best model offered), instructions = `team/code-reuse/BUZZ-INSTRUCTIONS.md`, add to #mechanics-code and #hq. | GitHub code reuse (owner, 2026-11-24) | user |
| 6 | openrouter.ai: create an account, add credit (e.g. $10), create a key **with a monthly spending limit**, then save it: `security add-generic-password -U -s hegyvidek-openrouter -a "$USER" -w` (prompts for the key) | DeepSeek coder, Grok tester, Perplexity grounding | user |
| 7 | Mac: plugged in, lid open. | everything | user |

Model facts checked 2026-11-18 (OpenRouter public model list):
- DeepSeek has no free API. Its free offer is the chat website, which agents cannot use. Through OpenRouter, the top
  model `deepseek/deepseek-v4-pro` costs about $0.90 per million input tokens and $1.50 per million output tokens.
- Grok 4.7 is available by API (`x-ai/grok-4.7`, $2/$6 per million) and is not limited for our use; a separate
  `x-ai/grok-build-0.1` also exists. A Grok app subscription does not include API access.
- Perplexity: `perplexity/sonar-deep-research` ($2/$8 per million plus search fees) is the deep-literature model.
  Its desktop app cannot be driven by agents. Keeping a signed-in browser open would let one agent drive the
  Perplexity website through Claude in Chrome, but that only works while Chrome is open and in use, is slow and
  breaks easily, so the API route is the reliable one.
- Microsoft Copilot (consumer) has no API for agents, so it is not used. Unity: your Unity account may later
  allow Unity's own AI texture/animation generators inside the Editor. This has not been checked yet; the
  Textures PM may investigate it.
- Nano Banana Pro makes still images (concept art, textures, sprite or frame sheets). It does not make rigged 3D
  animations; animated characters come from downloaded CC0 packs.
