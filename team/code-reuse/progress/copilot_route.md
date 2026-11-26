# Copilot route through Goose (checked 2026-11-25 by the Code-reuse scout)

**Result: NOT working yet.**

- `goose` 1.59.2 is installed (`/opt/homebrew/bin/goose`).
- `~/.config/goose/config.yaml` is missing. `~/.config/goose/` holds only `chatgpt_codex`, `gemini_oauth`, `xai_oauth`.
- Test: `goose run --provider github_copilot --model gpt-4.1 -t "Reply with the single word OK"` →
  `Error: Provider is not configured.`
- `gh` (GitHub CLI) is not installed either. Not needed for Goose, but the scout used unauthenticated `curl` against
  `api.github.com` (60 requests/hour) for all facts in `SHELF.md`.

## Owner step (once, about 2 minutes)
1. In a terminal run `goose configure`.
2. Choose "Configure Providers" → **GitHub Copilot**. Goose shows a device code and opens github.com/login/device;
   approve it with the GitHub account that has the Copilot subscription.
3. Pick a default model when asked (any Copilot chat model is fine; the scout will pass `--model` itself).
4. Check: `goose run --provider github_copilot --model gpt-4.1 -t "Reply with the single word OK"` should print `OK`.
   Then tell the scout; it will rerun the test and record it here.

Until then the scout works as a Claude Code session and says so in every report.
