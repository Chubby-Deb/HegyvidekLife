# Reused GitHub code: registry (kept by the Code-reuse scout)

One row per reused library or file set. Code goes to `Assets/ThirdParty/<Name>/` with its LICENSE file, or to
`Packages/manifest.json` as a UPM git/registry package (list the package id in backticks in the Package column so
`tools/ext/reuse_metric.py` counts it).

| Date | Need (who asked) | Repo (URL @ commit/tag) | Licence | Package / folder | Used by (files) | Stars / last commit | Notes |
|---|---|---|---|---|---|---|---|
| 2026-11-26 | Tweening: UI fades (EDU-1 optional; scout) | https://github.com/annulusgames/LitMotion @ v2.0.2 | MIT (LICENSE read) | `com.annulusgames.lit-motion` (UPM git, pinned tag) | none yet; compile check OK (`LMotion.Create(...).Bind`) | 2,372 ★ / 2026-11-22 | Pulls Burst, Collections, Mathematics from Unity. Replaces hand `Lerp` in `UiAudio`, `ContextMenuView`, `UiModals` when someone rewrites them. |
| 2026-11-26 | Hungarian text, species String Tables (EDU-1; mechanics) | Unity registry `com.unity.localization` 1.5.14 | Unity Companion Licence, registry only (PM 2026-11-26) | `com.unity.localization` | EDU-1 importer (`Assets/Generated/Localization/hu.asset`) | official / 2026-11-05 | Compile check OK; `hu` locale found. |
| 2026-11-26 | Road ribbons, trees/lamps along streets (scout shelf) | Unity registry `com.unity.splines` 2.9.2 | Unity Companion Licence, registry only (PM 2026-11-26) | `com.unity.splines` | none yet; smoke test built a 336-vertex `SplineExtrude` mesh | official / 2026-10-29 | Counted by the metric once listed here, though game code does not use it yet. |
| 2026-11-26 | Camera rig, look-at-species shots (scout shelf) | Unity built-in core package `com.unity.cinemachine` 6.6.0 (manifest pin "3.1.8" is ignored; lock says source builtin) | Same files as 3.1.8: LICENSE.md = Unity Companion Licence; `license.txt` = Unity Companion Cinemachine Code License 1.0; Clipper (Boost) in notices | `com.unity.cinemachine` (built into Unity 6.6; the metric still counts its sources from `Library/PackageCache`) | none yet; `CinemachineCamera` + `CinemachineInputAxisController` compile with no warning | official | Licence read 2026-11-26 from the editor's `BuiltInPackages` folder. |

**Metric caveat (2026-11-26):** `reuse_metric.py` counts every listed package's whole source (153,330 lines, share 0.966), but only LitMotion-sized use is real so far: nothing in `Assets/Scripts` calls Splines, Cinemachine or LitMotion yet, and Localization only through the EDU-1 importer. Read the share as "packages adopted", not "game code written from reused code".
