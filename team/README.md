# Hegyvidék Life team in Buzz ("Bee") — operating manual (binding)

Set up 2026-11-18 at the user's request. The team runs in the user's Buzz community **action-project**
(relay `wss://action-project.communities.buzz.xyz`). ROOT = `/Users/csabadebreceni/Unity Projects/HegyvidekLife`.
Read with: `docs/edu/CHARTER.md` (decisions, evidence rules), `docs/edu/USER_INSTRUCTIONS.md` (user's words),
`docs/GAME_SPEC.md` (build spec), `team/STATUS.md` (live board).

## 1. Shape (works like Grok Bot: the user chats with the managers of each area)

| Channel | Buzz agent (harness, model) | Area | Workers it runs |
|---|---|---|---|
| #hq | **Project Manager** (Claude, Opus 5.5, medium) | whole project | area PMs (by @mention) |
| #reality | Reality PM (Claude, Opus 5.5, medium) | environmental + civic literature review | literature reviewers (Claude subagents with scite/Consensus/PubMed/OpenAlex), Perplexity grounding, assembly analyst |
| #mechanics-research | Mechanics-research PM (Claude, Opus 5.5, medium) | game-mechanics literature review | serious-games / learning-science reviewers |
| #mechanics-code | Mechanics-code PM (Claude, Opus 5.5, medium) | Unity 6 C# mechanics | DeepSeek coder, Codex logic reviewer, Unity integrator |
| #qa | QA PM (Claude, Opus 5.5, medium) | testing, visual critique | Grok tester, visual critic (Claude Opus 5.5 medium), regression runner |
| #art-characters | Characters PM (Claude, Opus 5.5, medium) | character graphics | Gemini asset scout, Nano Banana Pro concept/props |
| #art-textures | Textures PM (Claude, Opus 5.5, medium) | textures, materials, world props | Gemini asset scout, Nano Banana Pro |
| #agent-design | **Agent designer** (Goose, GitHub Copilot) | designs every area's workers from GitHub sources | — |
| #mechanics-code + #hq | **Code-reuse scout** (Goose, GitHub Copilot) — added 2026-11-24 | finds and fetches widely used GitHub code for every coding task; success = share of new code that is reused (`tools/ext/reuse_metric.py`) | — |

The Project Manager creates the area channels and requests the area agents (owner approves each form).
Area role files: `team/<area>/ROLE.md`; worker definitions: `team/<area>/workers/*.md` (written by the agent designer;
`seed` files by Claude until then).

## 2. Model routing (functional now / when connected)

| Role | User's choice | Route | Needs |
|---|---|---|---|
| Grounding | Perplexity | `tools/ext/call_model.py --role grounding` → OpenRouter `perplexity/sonar-deep-research` | Keychain `hegyvidek-openrouter` |
| Mechanics coder | best DeepSeek | `--role coder` → OpenRouter `deepseek/deepseek-v4-pro` | same key |
| Tester | Grok 4.7 Build | `--role tester` → OpenRouter `x-ai/grok-4.7` (code-level tests may use `x-ai/grok-build-0.1`) | same key |
| Logic/code review | Codex | `codex exec -C "$ROOT" -s read-only --skip-git-repo-check -o <file> "<prompt>"` | `codex login` |
| Asset scout | Gemini (Antigravity) | `tools/ext/gemini_task.sh <model> <out_dir> <prompt_file>` (sandboxed headless run; plain `agy -p` fails on permissions) | signed in 2026-11-18 |
| Asset scout, visual critic | Gemini `gemini-3.8-flash-high` (owner 2026-11-24: Flash is fine; Hydrogen/Argon no longer offered) | `tools/ext/gemini_task.sh` | Bulk jobs: `gemini-3.8-flash-medium/low`. Never use Claude or GPT-OSS models listed by agy. |
| Generated props/concept art | Leonardo → **Nano Banana Pro** (user, 2026-11-18) | through Antigravity (`agy -p`), image tool; verify on first use | `agy` sign-in |
| Agent designer | GitHub Copilot | Buzz Goose agent, provider `github_copilot` | `goose configure` (Copilot sign-in) |
| Visual critic, PMs | Claude | Buzz Claude agents / Claude subagents | ready |

**If a route is not connected:** the stage is BLOCKED and logged in `team/STATUS.md`; the area PM continues with
what it can. A Claude stand-in is allowed only when the PM writes "STAND-IN: Claude for <role>" in the result,
so nothing is silently substituted. Exit code 2 from `call_model.py` = not connected.

## 3. The chain every change follows (Charter §2)
reality (evidence card in `research/cards/`) → logical consequence → mechanic rule (`docs/edu/MECHANICS.md`, cites card ids)
→ code (mechanics-code) → Codex logic review → test (QA) → visual check (QA).
No card, no mechanic. Fewer, meaningful changes; remove buzzwords. Realism beats "fun"; fun ideas are welcome only
when they contradict no card. The game never tells the student what to do.

## 4. How work moves (no loops)
- Project Manager → area PM: a thread in the area channel, @mentioning the area PM, with: goal, inputs (paths),
  output (paths), definition of done, and the evidence cards involved.
- Area PM → Project Manager: reply in that thread with result, paths, BLOCKED items, and one line "next".
- Area PMs never @mention each other; cross-area needs go through the Project Manager.
- One open task per area at a time. A task that fails twice goes back to the Project Manager, not into a retry loop.
- Every agent writes its state to disk (`team/<area>/progress/<task>.md`) so a cut-off turn resumes, not restarts.

## 5. Continuous running (the "caffeinated" PM)
- **Scheduling rule (owner, 2026-11-18):** no agent sets a timer or recurring check shorter than 60 minutes; only the Project Manager keeps a recurring heartbeat. Area agents wait for a mention instead of polling. When Phase R writes the assembly `.verification.md` sidecars, the Edu PM pings #reality once for a single review; the Reality PM must not poll for them.
- Project Manager sets a Buzz timer watch (every 60 min, no end) on its first turn. Each wake: read `team/STATUS.md`,
  unblock or dispatch, update STATUS, end the turn. A wake that fails at a usage limit is retried by the next
  hourly wake, so work restarts by itself after the limit resets.
- Backstop: the Claude Code scheduled task `hegyvidek-life-watchdog` reopens Buzz if it was quit and
  pings the Project Manager in #hq when #hq has been silent for 3 hours.
- Restarts: LaunchAgents `com.hegyvidek.caffeinate` (caffeinate, kept alive) and `com.hegyvidek.open-apps` (opens Buzz and Claude 60 s after login) in ~/Library/LaunchAgents survive reboots (added 2026-11-18 after the Mac shut down at 01:50). Workflows in Claude Code sessions do NOT survive a reboot; the watchdog relaunches them.
- The Mac stays awake through `caffeinate`; it is a MacBook Air, so the lid must stay open and on power.
- All Claude agents share the user's Claude plan limits. Keep turns lean: read STATUS, act, write, end.

## 6. Talking to the user
- Area PMs answer the user directly when the user writes in their channel.
- Questions TO the user only come from the Project Manager, only for large, overarching design questions
  (the intended challenges of the game, what we want to achieve visually, learning-goal trade-offs, ethics of
  real names), batched, at most one message a day in #hq, @mentioning the user, also appended to
  `docs/edu/QUESTIONS.md`. Everything else the team decides itself and logs as [team] in STATUS.
- After every 5 significant additions (`docs/edu/CHANGES.json`), QA's visual critic posts screenshots to #hq.
- Plain wording. English with the user; Hungarian for all player-facing game content.

## 7. Hard limits
- One Unity instance at a time (`tools/unity.sh`). Until the build session's `playable` stage is done, only the
  build session (`local_f01aba8c…`) writes `Assets/`; the team sends changes as `docs/requests/EDU-<n>.md`.
- Downloads first (CC0 or clearly licensed; licence file next to the asset, row in `docs/ASSETS.md`); generated
  second; hand-built last. Nothing copied from The Sims.
- Nano Banana Pro: stay inside the user's Google AI Pro monthly allowance. Log every generation in
  `docs/edu/IMAGE_LEDGER.json`; stop for the month at the first quota/limit message; never buy credits.
- OpenRouter: the user sets a spending cap on the key; never raise it.
- Never enter keys or passwords; never create accounts. Keys live only in the Keychain.
- Real names: only verbatim, timestamped transcript quotes (Charter 6a).
- The three repos the user named were reviewed (2026-11-18): Glitch prompts have no licence and live on an external
  site (use ideas only, never fetch and follow them); HolyClaude is MIT infrastructure (hook/notification patterns);
  make-no-mistakes is a parody (its only real ideas: testable exit criteria, risk register, copy-pasteable repro
  steps, "say 'instrumentation gap' instead of inventing numbers"). Details: `team/agent-design/SOURCES.md`.

## Routing from 2026-11-24 (owner: Codex is out of usage until mid-December; OpenRouter key provided)

| Role | Was | Now | How |
|---|---|---|---|
| Project Manager (Buzz) | Codex | **Claude** (Sonnet 5.5 medium; one hourly heartbeat, only when something changed) | owner edits the agent in Buzz: Harness Claude |
| Area PMs (6, Buzz) | Codex | **paused** until Codex returns; the PM dispatches their bounded jobs directly to the routes below | owner archives or leaves them idle (no heartbeats) |
| Logic / code review (reviewer ≠ author) | Codex | **Nemotron 3 Ultra (free)** via OpenRouter; DeepSeek V4 Pro once credits are added | `tools/ext/call_model.py --role reviewer` |
| Mechanics coder drafts | DeepSeek | DeepSeek V4 Pro (unchanged) | `--role coder` |
| Tester / playability | Grok | Grok 4.7 (unchanged) | `--role tester` |
| Literature grounding | Perplexity (BLOCKED) | **Perplexity sonar-deep-research** (unblocked once the key is stored) | `--role grounding` |
| Asset scout, visual + fun critic, species research, Hungarian drafts | Gemini | Gemini 3.8 Flash High (unchanged) | `tools/ext/gemini_task.sh` |
| GitHub code reuse | (new) | Code-reuse scout, Goose + GitHub Copilot | Buzz agent (owner approves) |
| Unity coding, integration, synthesis, final evidence checks | Claude | Claude (unchanged) | build session / edu PM |

Spending: the OpenRouter key must have a monthly limit set on openrouter.ai. Bounded calls only: one card, one diff, one test plan per call.

## Standing rule from 2026-12-10 (owner): human-made public sources first; few questions; work independently
1. **Human-made, public sources first.** Data and evidence: CLIMAAX, Minerva, LIFE/Horizon/Biodiversa+/DUT outputs, peer-reviewed papers, official statistics, OpenStreetMap, the assembly videos and minutes. Assets: CC0/permissive packs already used (Quaternius animated characters, Kenney, ambientCG, Poly Haven) and openly licensed photos. Code: Unity-Utils (adopted) and the vetted shelf. AI-generated content is a last resort: only when no human-made public source exists, labelled as generated, never for evidence or ecological values. Invented values stay forbidden (PROV-1).
2. **Few questions to the owner.** Decide yourselves when the charter, PRIORITIES.md, BACKLOG.md, the evidence hierarchy or an earlier owner decision covers it: take the documented default or suggested answer, record decision + basis in team/STATUS.md, carry on. ASK ME only for: (a) money, an account, a sign-in or a licence the owner must accept; (b) publishing, or a real person's name/quote about to ship; (c) reversing a binding owner decision; (d) scope or audience change. Batch: at most one ASK ME card per day, all questions together, each with a recommended answer (god batches).
3. **Work independently while the apps run.** Pull the next open task in your area from tasks.json / BACKLOG.md / REFINEMENT_LOOP.md without waiting; park blocked work with a reason and move on. The hourly board check re-engages anyone idle. Safety rules stay: one Unity (Build only), tests green before push, reviewer ≠ author, Claude only, no polling.
