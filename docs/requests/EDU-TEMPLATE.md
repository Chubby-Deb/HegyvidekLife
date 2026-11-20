# EDU-<n> (<short mechanic name>): request to the integrator

**State:** DRAFT / PROVISIONAL / READY FOR IMPLEMENTATION
**Implementation owner:** Project Manager to assign (build session or mechanics-code)
**Rule:** `docs/edu/MECHANICS.md` §<rule id>
**Evidence cards:** <card IDs>
**Codex logic review:** <passed review path; otherwise BLOCKED>

## Purpose and supported behavior

<State only the behavior that follows from the cited rule and cards.>

## Exact implementation plan

- Module/folder: <...>
- Types/components/services to change: <...>
- Inputs and state transitions: <...>
- Parameters: <name, value/range, unit, cited basis>
- Boundaries and unsupported claims: <...

## Player-visible result

<Describe observable output and how it remains non-directive.>

If text is present:

- Stable localization key: `<key>`
- Approved Hungarian text: `<text>`

## Reproducible setup

<Scene/state, inputs, action sequence, and expected result.>

## Acceptance checks

- <Rule-backed behavior and parameter bounds>
- <Visible output / no unsupported causal claim>
- `tools/check.sh` <relevant paths>
- One Unity run and EditMode/PlayMode checks through the project workflow

## Open dependencies / blockers

- <List unresolved fields or `None`>
