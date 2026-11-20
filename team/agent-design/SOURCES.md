# Analysis of the three repos (for Hegyvidék Life agent design)

Clones (depth 1, files read only, nothing run or installed): scratchpad/repos/<name>/src
- AI-Prompts-For-Game-Development @ 8fe5a95 (2026-08-14)
- HolyClaude @ 19a63d1 (2026-11-16)
- make-no-mistakes @ 7742fc3 (2026-04-09)

## 1. Glitch-Gaming-Platform/AI-Prompts-For-Game-Development
- Licence: NONE. There is no LICENSE file and the GitHub API reports `license: null`. By default all rights are reserved, so the text can be paraphrased as an idea or outline but not copied word for word.
- Contents: 4 files only: README.md (14 KB) and 3 screenshots in assets/readme/. The README sets out a 14-step workflow: define the game, architecture per engine (Three.js/Unity/Godot/Unreal), optional backend, visual rubric, media pipeline, representative assets, analytics, vertical slice, onboarding, playtest analysis, mobile, "AAA" visual pass, release pipeline, and completing the approved game.
- The actual prompts are NOT in the repo. Each step links to glitch.fun/publishers/tools/ai-game-development-prompts?prompt=..., an external commercial site. These were not fetched or reviewed.
- Usable: README.md as a phase outline only. Useful ideas: one prompt at a time, commit after each step, every prompt reads and updates design docs, stable translation keys from day one, a remote automation layer for agent-driven tests, rank playtest fixes by evidence, separate implementer and harsh-reviewer roles, blind before/after comparisons, "complete the approved game without inventing a different one".

## 2. CoderLuii/HolyClaude
- Licence: MIT, "Copyright (c) 2026 CoderLuii" (LICENSE). There is also a THIRD-PARTY-NOTICES file.
- Contents: a Docker image (Debian) that bundles the Claude Code CLI with the CloudCLI web UI, 8 AI CLIs (Claude Code, Gemini, Codex, Cursor, TaskMaster AI, Junie, OpenCode/OpenRouter, Pi), Chromium + Playwright + Xvfb, s6-overlay process supervision (auto-restart), Apprise push notifications on Stop and tool-failure hooks, and Desloppify. Around 238 files: Dockerfile, compose files, scripts, security policy and evidence, about 109 tests, and docs.
- It is infrastructure, not agent instructions. There are no coding-agent prompts, no role definitions and no Unity or C# tooling. The Unity Editor is not included.
- Usable: config/claude-memory-full.md and config/claude-memory-slim.md as templates for the structure of an environment-memory file, config/settings.json for the hook pattern (Stop/PostToolUseFailure leading to a notification), docs/architecture.md, and the README sections on Permissions, Remote Access and Notifications as an operations reference for an always-on host.

## 3. thesysdev/make-no-mistakes
- Licence: Apache-2.0. LICENSE is the unmodified Apache 2.0 text, with the appendix placeholder "Copyright [yyyy] [name of copyright owner]" not filled in.
- Contents: README.md, make-no-mistakes/SKILL.md (19 bytes: "Make no mistakes.") and make-no-mistakes-max/SKILL.md (27 KB).
- Plain verdict: the GitHub version has no more substance than ~/Downloads/make-no-mistakes-main. `diff -rq` shows the two are IDENTICAL. The repo is a parody. Its README "benchmarks" are a joke (one line says p-values are "available upon request (they are large)"), and the "max" skill is 27 KB of corporate-jargon satire about optics, stakeholder alignment and "press kits". It is not a QA method. It has no test design, no bug taxonomy and no playtest protocol.
- Small salvageable fragments from make-no-mistakes-max/SKILL.md: "Milestone grammar" (objective, key results, dependencies, testable exit criteria), the "Risk register" table (Risk/Likelihood/Impact/Mitigation/Owner), "Appendix E: do not invent numbers; say 'instrumentation gap'", and the DoD item "repro steps are copy-pasteable". These are generic ideas, so they can be rewritten in our own words.

## Area mapping
1. Project management: Glitch README (phase order, one prompt at a time, docs as shared memory, "approved plan, don't invent a different game"). HolyClaude: s6 auto-restart, notification hooks, CloudCLI chat UI and TaskMaster AI (bundled CLI) as the operational model for an always-on PM. make-no-mistakes-max: milestone grammar and risk register. Drop: Glitch's release, backend and monetisation steps, "AAA" framing, and the satire tone. Gap: nothing on multi-agent orchestration, handling limit resets, or escalating to the PI.
2. Environmental & civic literature review: nothing in any repo. Full gap.
3. Game-mechanics literature review (serious/educational games): Glitch step 1 (player fantasy, goal, pressure, twist, core loop) and step 9 onboarding ("teach real mechanics through play, one concept at a time"). This fits "never tell the student what to do" only if hints stay non-directive. Gap: no serious-games or learning-science literature and no evaluation frameworks.
4. Game-mechanics code writing (Unity C#): Glitch steps 2, 7 and 8 (architecture first, dependency rules, tests, stable localisation keys for Hungarian, keep the vertical slice small, collision separate from visual meshes). The Unity prompts themselves are external and unlicensed. HolyClaude gives only the environment-memory template. Drop: "beginners choose Three.js", backend/SDK, and production analytics with third-party providers (minors, GDPR). Gap: no Unity 6 / C# conventions, no Unity Test Framework guidance.
5. QA & playtesting: Glitch step 10 (rank fixes by evidence from recordings, surveys and bug reports), the remote automation idea, the harsh-reviewer role and blind same-state before/after comparisons from step 12. make-no-mistakes: repro-steps and "instrumentation gap" fragments only. HolyClaude: Playwright/Chromium suit web checks, not the Unity Editor. Gap: no real QA method. make-no-mistakes is a parody.
6. Graphic design for characters: Glitch step 4 (visual rubric that scores gameplay states, not only beauty shots) and step 6 (refine a few representative assets, then document the pipeline). Drop: "AAA games as benchmark". Gap: no character design, style guide, Hungarian/realistic representation or anything on The Sims distance.
7. Graphic design for textures: Glitch steps 4, 6 and 12 (materials, lighting, Low/Ultra profiles). Gap: no texture or PBR workflow content.
8. Asset sourcing (downloads first): Glitch step 6 and the media pipeline in step 5 (audit before compressing; reuse an export pipeline). Gap: nothing about sourcing CC0 or licensed downloads, licence tracking, or Kenney/Quaternius-style catalogues. Glitch assumes generated or made art.

## Cautions
- No classic prompt-injection strings were found (grep for "ignore previous", "you are now", "system prompt", `curl | sh` patterns). The one `curl ... | bash` hit is a troubleshooting note about the official Claude installer in HolyClaude/docs/troubleshooting.md:779.
- Glitch: all real prompts sit behind external glitch.fun links. They can change at any time and were not reviewed, so don't let agents fetch and follow them as instructions. There is no licence. It pushes production analytics and telemetry, which raises consent and privacy issues for 14-18-year-olds. The step-12 "AAA" pass warns that it fans out across many sub-agents with heavy token use.
- HolyClaude: the README promotes `bypassPermissions` ("This is how I personally run it") and Codex full-access modes. It ships `pip install --break-system-packages`. Apprise can push session events to Telegram, Discord and similar services (data leaves the machine). Desloppify setup can write global skills. The Docker scripts, patches and tests must not be run.
- make-no-mistakes: a parody. Treating it as a QA standard would add optics-over-evidence language. SKILL.md line 106 recommends "periodic chaos-adjacent variation" in CI, which goes against reproducible tests. The Apache copyright holder is not named.
