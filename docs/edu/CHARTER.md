# Hegyvidék Life — educational layer: charter (binding)

Written 2026-11-17. This adds a reality-based educational layer to the **existing** Hegyvidék Life build
(`BUILD_STATE.md`, `docs/GAME_SPEC.md`). It does not start a new Unity project. The Antigravity project
`~/.gemini/antigravity/Projects/HegyvidekSims` is a **read-only source** of instructions, transcripts and
draft reviews. Its agents and models are NOT adopted (user instruction 2026-11-17).

## 1. User decisions (verbatim sources: the user's prompt of 2026-11-17 and the Antigravity conversation
"Unity Remake Of The Sims", 2026-11-15/16; see `docs/edu/USER_INSTRUCTIONS.md`)

1. Audience: high-school students aged 14–18, one 1.5-hour session, solo play.
2. Learning goals: students look at the district's ecology differently, notice species they have learned
   about, remember which ones are native and which are invasive, and take note of plant and insect
   populations and large-bodied animals.
3. **The game never tells the student what to do or not to do.** It leads them to every ecological
   consideration through the scientific logic built into the mechanics. No moralising text, no "good/bad" labels.
4. Every ecological change is based strictly on the literature: nothing exaggerated, nothing understated.
   Evidence hierarchy (use the first level that has data, and record the level used):
   1. District XII data: **CLIMAAX** catalogue (https://climaax.kajoservices.com/catalogue/#/map/2402) and the
      district's **Minerva** resource (https://minerva.bp12ker.hu/minerva/bp12ker/internet.php) first.
   2. Budapest → 3. Central Hungary → 4. Hungary → 5. Central Europe.
   Within the same level of local relevance, prefer EU LIFE, Biodiversa+, Horizon and DUT project resources
   (publications and raw data).
5. The player manages a personal household **and** is Head of the District XII Green Office (Zöld Iroda):
   institutional and individual levels. They meet short-term, performative politics in the district,
   grounded in the two assemblies (YouTube OMtquTsbzFg, wjGsVPMLGg4). The City of Budapest is a partner in
   some developments, grounded in SDxODelnBdU. Accuracy goes down to the smallest details.
6. From the Antigravity conversation (still the user's instructions, unless the user overrides them):
   - 4 played episodes: the present and choice-based futures through SSP scenarios.
   - The player designs their own or an idealised household in District XII.
   - Focus area: the eastern side of the district along Böszörményi út (highest CLIMAAX risk).
   - Private spaces are fully player-controlled. Public spaces are sometimes nudged and sometimes not,
     depending on stakeholder negotiations and work activity.
   - Places must look like their real-life equivalents.
6a. User answers, 2026-11-17 (binding):
   - **Politicians appear with real names and verbatim quotes and votes** from the two assemblies (the user
     chose this over composite roles). Consequences: every line said by a real person is a verbatim
     Hungarian transcript quote with video id and timestamp. No invented lines are put in a real person's
     mouth. The "performative vs substantive" reading comes from the mechanics (budget, deadline,
     responsible body present or absent), never from narrator commentary. Each quote is verified against
     the transcript before it ships.
   - **Hungarian only** in play: all text, species and place names. An English copy is kept for later.
     Translation reaches the build as an EDU request after `playable`.
   - **Episodes: now + 3 futures.** Episode 1 is the present. Episodes 2–4 are set in 2040, 2060 and
     2080. The player's cumulative choices shift the district's path among SSP1-2.6, SSP2-4.5 and
     SSP5-8.5, always within the published ranges for those periods.
   - **Visual critic pictures go to the Buzz project channel.** Until Buzz and its CLI are connected,
     they are kept in `docs/edu/visual/round-<n>/` and posted as a backlog once the channel works.
7. Assets: downloading freely available assets is always the preferred way. Generated props (Leonardo) are
   the secondary option. Hand-built content is last.
8. Nothing copied from The Sims (existing GAME_SPEC rule).

## 2. Working principle (the PM enforces it)

**Fewer, meaningful changes; no sustainability buzzwords.** Every change follows one chain, in this order:

    reality (evidence card) -> logical consequence -> mechanic rule -> code -> test -> visual check

- A mechanic with no evidence card is not built. A buzzword with no mechanic behind it is removed.
- The Codex agent checks the chain from the evidence card to the code by pure logic: does the rule follow
  from the evidence, are the numbers inside the cited range, and are the units consistent?
- The PM argues with the visual critic: realism wins over "fun". A fun suggestion is accepted only if it
  does not contradict an evidence card.
- Teaching through mechanics: the student sees causes and effects (for example the shade a tree casts, the
  insects that come back to a native meadow, or a budget line cut after a performative announcement), never
  instructions.

## 3. Agent roster

**Superseded on 2026-11-18 by `team/README.md`.** At the user's request, project management moved into Buzz ("Bee"):
the user now chats with a Chief PM and with area PMs (reality, mechanics research, mechanics code, QA, character
art, texture art) and a GitHub Copilot agent designer. Model substitutions, all user-authorised:
- DeepSeek, Grok and Perplexity are reached through one OpenRouter key: `deepseek/deepseek-v4-pro`, `x-ai/grok-4.7`
  and `perplexity/sonar-deep-research`.
- Leonardo is replaced by Nano Banana Pro through the user's Google AI Pro plan, staying within its monthly limit.
- Copilot runs as a Buzz Goose agent.
- Any route that is not yet connected is BLOCKED, or a labelled STAND-IN.

The table below is the 2026-11-17 history.

| Role | Model the user asked for | How it is reached | Status 2026-11-17 |
|---|---|---|---|
| Project manager (PM) | Claude Opus 5.5, medium effort, ultracode, Zapier | Claude Code session "Hegyvidék Life: educational PM" running Workflows; Zapier through the Zapier MCP | Claude ready. Zapier needs the user's Zapier MCP URL |
| Reality grounding | Perplexity | `tools/ext/call_model.py perplexity` (key in Keychain) | needs the key |
| Logic and code review | Codex | `codex exec` (CLI 0.167.0 installed) | needs `codex login` |
| Game-mechanics coder | best available DeepSeek model | `tools/ext/call_model.py deepseek` | needs the key; the PM picks the top model from the provider's model list |
| Mechanics tester | Grok 4.7 Build | `tools/ext/call_model.py xai` | needs the key; model name not yet verified |
| Visual critic | Claude Opus 5.5, medium | Claude Code workflow agent, Unity screenshots | ready |
| Asset scout (preferred route) | Gemini 4 Hydrogen Max (Google Antigravity) | `agy -p --model <id>` (Gemini.app helper CLI) | needs the CLI sign-in; model name not yet verified |
| Prop maker (secondary) | Leonardo | `tools/ext/call_model.py leonardo` | needs the key, see the limits below |

Chat hub: **Buzz** (installed at `/Applications/Buzz.app`, v1.0.5-preview.2, notarized by Block, Inc.). The
user watches and talks to the team there. The unattended work goes through the CLIs above. When the
`buzz` CLI is available, the PM mirrors decisions and pictures into the project channel.

Limits stated up front:
- Claude workflow agents cannot impersonate other models. When an external agent is not connected, its stage
  is **skipped and logged as BLOCKED**. Claude does not fill in for it without saying so.
- As far as we know, Leonardo's API generates images. It gives textures, decals, signage and species
  illustrations, not finished 3D meshes. If the user's plan offers 3D output, the PM uses it.

## 4. Relation to the running build (reduce redundancy)

- One Unity project, one spec, **one Unity instance at a time** (`tools/unity.sh` lock).
- The build session (`local_f01aba8c…`) owns `Assets/Scripts` until its `playable` stage is done.
  Before that, the educational layer writes only under `docs/edu/` and `research/`.
- After `playable`, mechanics changes go to the build as request files `docs/requests/EDU-<n>.md`
  (same format as the existing requests). The build workflow implements them, or the PM's DeepSeek coder
  writes them on the branch named in the request. Codex reviews, then the build session integrates.
- One watchdog: the existing `hegyvidek-life-watchdog` also covers the PM session (no second watchdog).
- One `caffeinate` process for both.

## 5. Phases

- **R — Reality** (starts now): the literature review with the evidence hierarchy; reading of the three
  assembly videos from the existing full transcripts; an audit of the Antigravity draft reviews (re-verify
  every claim, keep only the verified ones); and CLIMAAX and Minerva data pulls. Output: `research/`
  evidence cards (one claim, value and range, unit, source, evidence level, DOI or URL, access date).
- **D — Design**: mechanics derived from the cards: `docs/edu/MECHANICS.md`, each rule citing card IDs.
  Codex logic review. The PM keeps the list short.
- **B — Build**: EDU requests into the build. DeepSeek writes, Codex reviews, Grok tests and gives
  playability feedback.
- **V — Visual**: after every **5 significant additions** (counter in `docs/edu/CHANGES.json`), the visual critic
  takes Play Mode screenshots and sends them to the user. The PM then decides with the critic, with reality first.

## 6. Unattended running

- The workflow runtime restarts agents cut off by the 5-hour limit when the window resets. Agents resume from
  `docs/edu/progress/<stage>.md`, and finished stages are listed in `docs/edu/state/*.json` and skipped.
- The watchdog wakes the PM session when nothing has changed for 45 minutes.
- The Mac is a MacBook Air: **it must stay plugged in with the lid open**. Closing the lid sleeps it even with
  `caffeinate` (unless an external display, keyboard and power are connected).
