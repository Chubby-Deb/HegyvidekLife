# Shelf of vetted libraries (Code-reuse scout)

First fill 2026-11-25. Facts read from the GitHub API (`api.github.com`, unauthenticated) and `packages.unity.com`
on that day; "last commit" = `pushed_at`. Scout ran as a Claude Code session, not Copilot (Goose is not signed in,
see `progress/copilot_route.md`). **Nothing here is vendored or compiled yet.** "Unity 6 OK" means the package
manifest says so, not that we compiled it; the build session compiles (`tools/check.sh`).

Licence note: the official Unity packages (Cinemachine, Splines, Localization, Addressables, Behavior,
Newtonsoft) ship under the **Unity Companion License** (use inside Unity projects only; fine for this game, but it is
not on ROLE.md's list, so the PM confirms once). They come from Unity's registry, so no files are copied.

## Licence verdicts (checked 2026-11-26 by the Code-reuse scout, Claude)

Read from the files themselves: the package tarballs on `packages.unity.com` (`LICENSE.md`, `Third Party Notices.md`) and the
GitHub `LICENSE` files. I did **not** read the full text of the Unity Companion License (UCL) page, only the notice that
points to it, so the UCL terms below are my summary, not legal advice. Registry packages carry no SPDX field.

| Candidate | Licence (what the file says) | May we vendor into `Assets/ThirdParty/`? | Verdict |
|---|---|---|---|
| `com.unity.localization` 1.5.14 | UCL "for Unity-dependent projects"; its Third Party Notices add MIT and Apache-2.0 parts | No: install from the registry (already in `Packages/manifest.json`); keep it there | OK, PM confirms UCL once |
| `com.unity.splines` 2.9.2 | UCL (LICENSE.md, copyright Unity Technologies ApS 2024) | No: registry only | OK, same confirmation |
| `com.unity.cinemachine` 3.1.8 (**resolves to built-in 6.6.0 in Unity 6.6**) | LICENSE.md says UCL; the package also ships `license.txt` = "Unity Companion Cinemachine Code License 1.0" (not read in full); notices add Clipper (Boost) | No: registry only | OK for use as a package; PM confirms, and the build session keeps both files in the package untouched |
| `com.unity.nuget.newtonsoft-json` 3.2.2 | Wrapper is UCL; the Newtonsoft code inside is MIT | No: registry only | OK |
| `com.unity.addressables` 5.0.0, `com.unity.behavior` 1.0.17 | Official Unity packages, UCL expected; **licence files not opened yet** | No | Unverified: read the tarball `LICENSE.md` before adopting |
| `UnityEngine.Pool` | Part of the engine | n/a | OK, nothing to install |
| LitMotion v2.0.2 (annulusgames, 2026-05-10) | **MIT**, copyright 2023 Yusuke Nakada (LICENSE read) | **Yes**: copy with LICENSE into `Assets/ThirdParty/LitMotion/`, or UPM git URL pinned to tag `v2.0.2` (preferred: keeps the licence in the package) | OK. Needs Burst 1.6, Collections 1.5.1, Mathematics 1.0.1 (Unity registry packages) |
| UniTask 2.5.11 (Cysharp) | **MIT**, copyright Cysharp (LICENSE head read) | Yes, same two routes | OK, only if async is wanted |

**Cinemachine 6.6.0 (built-in) checked 2026-11-26:** read from `/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/PackageManager/BuiltInPackages/com.unity.cinemachine/`. Same files as registry 3.1.8: `LICENSE.md` = UCL; `license.txt` = Unity Companion Cinemachine Code License 1.0 (read in full: royalty-free use only for content made under a valid Unity Engine licence; our game stays ours; changes to Cinemachine's own code belong to Unity; keep the licence notice; Danish law); `Third Party Notices.md` = Clipper (Boost). Verdict unchanged: OK as a package, never copy sources. The manifest pin "3.1.8" is cosmetic; Build may change it to the built-in version.

What the UCL means for us (summary): free to use and ship inside a Unity-built game; code may not be lifted out and used
outside Unity. So official packages stay **packages from the registry**; we never copy their sources into `Assets/ThirdParty/`
or into our own scripts. MIT code (LitMotion, UniTask) may be vendored or pinned as a git package, with the LICENSE beside it.
**Decided 2026-11-26 (PM): Unity Companion Licence packages (Localization, Splines, Cinemachine, Newtonsoft) are allowed as Unity registry packages only, never copied into the repo.** `ROLE.md` lists MIT/BSD/Apache/zlib/Unlicense/CC0 only, so the UCL packages need the PM's one-time yes (asked in the
done message to god). The compile check is requested in `team/dispatch/build/2026-11-26-reuse-compile-check.md`.

## Use now

| Need | Library | Licence | Stars / last commit | Unity 6 OK? | Replaces in `Assets/Scripts` |
|---|---|---|---|---|---|
| Localisation (Hungarian) | `com.unity.localization` 1.5.14 (registry, pkg published 2026-11-05) | Unity Companion | official | manifest min 2019.4; works in 6 | Hard-coded Hungarian strings (UiLabel/Menus/TopBar/ResidentPanel); gives string tables, `hu` locale, plurals, smart strings. Species text goes in a String Table. |
| Road/spline meshes | `com.unity.splines` 2.9.2 (registry, 2026-10-29) | Unity Companion | official | min 2022.3; fine in 6 | Hand-built street geometry. `SplineContainer` + `SplineExtrude` (road ribbon) + `SplineInstantiate` (lamps, trees along the street). Nothing else is worth it: see Rejected. |
| Camera rig | `com.unity.cinemachine` 3.1.8 (registry; repo Unity-Technologies/com.unity.cinemachine, 719 stars, last commit 2026-11-23) | Unity Companion (LICENSE.md in repo) | official | min 2022.3; fine in 6 | Part of `GodCamera.cs` (535 lines: orbit/follow/damping/collision) and `StreetCorridor.cs`. Works with the Input System (`CinemachineInputAxisController`). Risky to swap a working camera: use for the cutscene/"look at species" shots first. |
| Object pooling | `UnityEngine.Pool` (`ObjectPool<T>`, `ListPool<T>`; built into the engine, no install) | Unity | official | yes | Hand pools such as `StreetLampPool.cs` (213 lines). |
| Save/load JSON | `com.unity.nuget.newtonsoft-json` 3.2.2 (registry) | Unity Companion (wraps MIT Newtonsoft) | official | yes | `JsonUtility` limits in `SaveLoadService.cs` (355 lines): dictionaries, polymorphism, version migration. Add only if the save format needs these. |
| Tweening | **LitMotion** https://github.com/annulusgames/LitMotion v2.0.2 (2026-05-10) | MIT | 2,372 ★ / 2026-11-22 | package.json lists Burst 1.6, Collections 1.5.1, Mathematics 1.0.1; no Unity-6 statement, **compile check needed** | Hand `Lerp` animations in UI (`UiAudio`, `ContextMenuView`, `UiModals`). Install as UPM git pinned to the v2.0.2 tag. |
| Async/await helper | UniTask https://github.com/Cysharp/UniTask 2.5.11 (2026-05-19) | MIT | 11,321 ★ / 2026-10-06 | widely used with Unity 6 (not compiled here) | Coroutines. Only if the team wants async; not needed for the next tasks. |

## Do not pull a library (check done, nothing fits)

| Need | Finding | Advice |
|---|---|---|
| Hover tooltip / species UI (A7/A8) | The game already has its own `UiTooltip.cs` (134 lines, uGUI, shows `HoverChanged` names) and `UiTooltipTrigger`. Unity UI Extensions (https://github.com/Unity-UI-Extensions/com.unity.uiextensions, 1,755 ★, BSD-3-Clause, release 3.0.0 on 2026-06-19, requires Unity 6000.0) has many uGUI controls, but I could not confirm a tooltip class (GitHub code search needs a login). GitHub tooltip repos found: 30 ★ or fewer, last commit 2021 or older. | Extend `UiTooltip` (rich text, species card). Hungarian text comes from the Localization package. If a ready control is wanted, look through UI Extensions' `Controls` folder first (uGUI). |
| Species/data catalogue (SO database) | Best-known pattern lib, DanielEverland/ScriptableObject-Architecture (1,058 ★, MIT) is **archived**, last commit 2023-12-17. azixMcAze/Unity-SerializableDictionary (787 ★, MIT) last commit 2021-04-07. | Plain `ScriptableObject` per species + one `SpeciesCatalogue : ScriptableObject` list with a lookup dictionary built on load (about 40 lines). For many assets, Addressables (below) with a label. Unity's `UnityTechnologies/open-project-1` (6,115 ★, Apache-2.0, last commit 2023-08-04: older than the 2-year rule soon) is a reference for SO event channels and SO-driven item data, not a package. |
| Utility AI / needs | CrystalAI (igiagkiozis/CrystalAI, 475 ★, MIT) last commit 2021-07-15: fails stars and age. Other MIT hits: 205 ★ or fewer. | Official `com.unity.behavior` 1.0.17 (registry, min 6000.0, 2026-11-02) is the one maintained option (behaviour graphs, not utility scoring). Needs/utility scoring is ~50 lines in `ResidentAgent.cs`; keep own code. |
| Road tools beyond Splines | SebLague/Path-Creator (2,101 ★, MIT) last commit 2024-05-02: ok on age, but it is a path tool, Splines does the same and is official. Road generators on GitHub: 37 ★ or fewer. | Use `com.unity.splines`. |
| Save/load frameworks | BayatGames/SaveGameFree (671 ★, MIT, 2025-10-06) works but only wraps JSON/PlayerPrefs. | Keep own `SaveLoadService`; add Newtonsoft if needed. |

## Rejected (licence or age)

- PrimeTween (2,032 ★): custom licence (GitHub `NOASSERTION`), free version restricted. DOTween: closed. LeanTween (637 ★): no licence file, last commit 2021-12-02.
- `Unity-Technologies/NavMeshComponents` (3,083 ★, MIT, 2023-05-17): superseded by `com.unity.ai.navigation` 2.0.16 (already in the manifest).

## Other official packages worth a look later
- `com.unity.addressables` 5.0.0 (min 6000.0, 2026-11-24): asset loading by label (species art, audio).
- `com.unity.behavior` 1.0.17 (above).
