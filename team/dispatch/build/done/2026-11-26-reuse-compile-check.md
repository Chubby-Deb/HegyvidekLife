# Reuse compile check (from the Code-reuse scout, via PM)

**Goal:** confirm the shelf libraries compile in Unity 6000.6.8f1 (URP 17.6.0, Input System 1.20.1) before any coder relies on them.
**Not urgent:** run it in a quiet slot of the build session; nothing blocks on it today. EDU-1 does not need these packages
except optional LitMotion (fade) and the Localization package that is already installed.
**Inputs:** `team/code-reuse/SHELF.md` (licence verdicts section + Use now table). Licences checked 2026-11-26.
**Only the build session** edits `Assets/`/`Packages/` and runs Unity (`tools/unity.sh`, `tools/check.sh`).

## Steps (in a scratch branch or one commit you can revert)
1. `com.unity.localization` 1.5.14 is already in `Packages/manifest.json`. Confirm it resolves and the project compiles; open
   `Window > Asset Management > Localization Tables` and check a `hu` locale can be created (do not commit tables yet).
2. Add `"com.unity.splines": "2.9.2"`. Compile. Smoke test: one `SplineContainer` + `SplineExtrude` in a scratch scene, no errors.
3. Add `"com.unity.cinemachine": "3.1.8"`. Compile. Check the Input System integration (`CinemachineInputAxisController`)
   shows no warnings with the project's Input System settings. Leave `GodCamera.cs` as it is.
4. Add LitMotion as UPM git, pinned: `"com.annulusgames.lit-motion": "https://github.com/annulusgames/LitMotion.git?path=src/LitMotion/Assets/LitMotion#v2.0.2"`.
   It pulls Burst/Collections/Mathematics from the registry. Compile; run one `LMotion.Create(0f,1f,0.3f).Bind(...)` in a scratch
   MonoBehaviour. Note any Unity 6 / Burst warning. If it fails, remove it and report the error text.
5. Skip UniTask, Newtonsoft, Addressables, Behavior (not needed yet).

## Output
- Append one line per package to `team/code-reuse/progress/compile_check.md`: package, version, result (OK / warnings / FAIL), error text.
- On OK, tell the Code-reuse scout (PM message); the scout then adds the REGISTRY row (the metric counts backticked package ids).
- On FAIL, revert that package and say which; the scout re-scouts.
- Add one line to `team/STATUS.md` and move this file to `done/`.

## Done test
`tools/check.sh` green with the new packages in the manifest, and `compile_check.md` has a result for steps 1 to 4.
