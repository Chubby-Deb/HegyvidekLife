# Helper inventory: own helpers vs Unity-Utils @a6416dda (ARCH-UU-1)

Written by Co-builder, 2026-12-10. Read-only survey: no code was changed. Method: cloned Unity-Utils at the pinned commit,
listed every public static member (43 files), then grepped `Assets/Scripts` (258 `.cs` files) for hand-written equivalents.

## Headline
**Real duplication is small: 5 rows, 4 modules.** Our code has no generic extension layer, timers or pooling to replace, and Unity-Utils
has no timers or pooling either (only `WaitFor.Seconds`, `FrameRateLimiter`, `AllocCounter`). Most "helpers" in our code are game
rules (HeatMath, MoodModel, ...) with no Unity-Utils counterpart, so they stay.
Larger gain is **not replacing, but using it for new code** (rule 1 in ROLE.md); see "Adopt in new code" at the end.

Risk: **L** = behaviour identical, mechanical swap. **M** = near-equal, differs in a detail a test could notice. **H** = do not swap without a decision.

## Module 1: UI (`Game/UI`)
| Our file | Unity-Utils equivalent | Risk |
|---|---|---|
| `UiKit.ClearChildren(Transform)` (`Game/UI/UiKit.cs:376`): `SetActive(false)` then `Destroy` for each child, reverse loop | `Transform.DestroyChildren()` | **M**: ours deactivates first, so the old list is hidden the same frame; Unity-Utils only destroys (hidden at end of frame anyway). Also, **no caller found** in `Assets/Scripts` (grep), so it may be dead code: delete instead of swap. |

## Module 2: Editor builders (`Editor/World`, `Editor/Residents`)
| Our file | Unity-Utils equivalent | Risk |
|---|---|---|
| `WorldPrefab.SetLayerRecursive(GameObject, int)` (`Editor/World/WorldPrefab.cs:120`) | `GameObject.SetLayersRecursively(int)` | **L** |
| `ResidentsBuilder.SetLayerRecursive(Transform, int)` (`Editor/Residents/ResidentsBuilder.cs:385`) | `GameObject.SetLayersRecursively(int)` (call on `t.gameObject`) | **L** |

Note: `HL.EditorTools` may reference `UnityUtils` (ROLE.md rule 3), so both are allowed. Needs the asmdef reference added first (Build decision).

## Module 3: Game / Home + Residents (`Game/Residents/StreetSmartObjects.cs`, `Editor/World/WorldDataConverter.cs`)
| Our file | Unity-Utils equivalent | Risk |
|---|---|---|
| `StreetSmartObjects.Flat(v, fallback)` (`:83`): zero y, normalise, fallback if too short | `v.With(y: 0f)` covers only the zero-y part; normalise + fallback stay ours | **H**: partial overlap only. Skip. |
| `WorldDataConverter.Flat(v)` (`Editor/World/WorldDataConverter.cs:71`): same, returns zero | same as above | **H**: skip. |
| `new Vector3(hit.normal.x, 0f, hit.normal.z)` (`Game/Build/BuildService.cs:860`) | `hit.normal.With(y: 0f)` | **L**, one line. |
| `new Vector3(seat.x, p.y, seat.z)` (`WorldDataConverter.cs:463`) | `seat.With(y: p.y)` | **L**, one line. |

## Module 4: Core (`Core/Simulation.cs`) — **do not touch**
| Our file | Unity-Utils equivalent | Risk |
|---|---|---|
| `Simulation.ShuffledAppearances` (`Core/Simulation.cs:143`): Fisher-Yates using the seeded `SimRandom` | `IList<T>.Shuffle()` | **H**: Unity-Utils uses `UnityEngine.Random`, which breaks determinism and the save/replay tests (`SaveAndDeterminismTests`). `HL.Core` must also stay free of `UnityUtils` (ROLE.md rule 3). Keep ours. |

## Checked, no duplicate found
- Timers, cooldowns, pools: only `Game/World/StreetLampPool.cs` (a scene component for lamps, not a generic pool). No Unity-Utils equivalent.
- `Remap`, `InverseLerp`+`Lerp` chains: 34 hits of `Lerp`/`InverseLerp`/`Clamp01`, none is the `Remap` shape (no `Lerp(a,b,InverseLerp(...))` pair).
- Colour helpers: only `ColorUtility.ToHtmlStringRGB` (Unity API, fine). No hand-written hex or alpha helper.
- `WaitForSeconds`: all 25 uses are `WaitForSecondsRealtime` (smoke/screenshot tests, `PlayerSmokeCheck`). Unity-Utils `WaitFor.Seconds` caches `WaitForSeconds` (scaled time), so it does not match. Not a swap.
- Layer mask checks: 3 hand-written `(1 << layer) & mask` lines (`ClickRaycaster.cs:106`, `GodCamera.cs:353`, `SceneBuilder.cs:235`). Equivalent is `LayerMask.Contains(layer)`. **L**, optional, one task if wanted.
- `string.IsNullOrEmpty`: 132 uses of the BCL method; the Unity-Utils `IsNullOrEmpty()` extension adds nothing. Leave.
- `GetComponent ... == null` then `AddComponent`: one hit, `CameraInputRoot.cs:126` (`AudioListener`). Equivalent is `GetOrAdd<T>()`. **L**, one line.
- Child loops (`for ... GetChild`) in `CharacterImport`, `CoordinateMapping`, `StreetPlotView` are searches (find by name, collect skeleton), not `Children()` pattern matches. Leave.
- Singletons: none in our code (good, rules 2).

## Suggested tasks (one per module, smallest first)
1. **UU-UI**: delete or swap `UiKit.ClearChildren` (dead code check first). 1 file.
2. **UU-EDITOR**: two `SetLayerRecursive` -> `SetLayersRecursively`. 2 files, needs `HL.EditorTools` asmdef reference to `UnityUtils` (Build).
3. **UU-HOME**: two `Vector3.With(...)` swaps in `BuildService.cs`, `WorldDataConverter.cs`. 2 files. Plus optional `LayerMask.Contains` (3 files) and `GetOrAdd` (1 file) as a "UU-MISC" task.
4. **Core**: nothing.

Total reachable change: about 8 lines in 6 files. Everything else is new-code policy.

## Adopt in new code (not a replacement task)
Where Unity-Utils fits upcoming work, use it instead of writing helpers: `With`/`Add`/`InRangeOf` (Vector3), `RandomPointInAnnulus`
(spawn rings), `SetAlpha`/`Blend`/`ToHex` (UI colours), `Remap`/`AtLeast`/`AtMost` (float), `Shorten` and `Rich*` (string/TMP),
`Transform.Children()`/`ForEveryChild`, `GameObject.GetOrAdd<T>()`/`Path()`. Not usable in `HL.Core`.
Unity-Utils is **not safe for the simulation**: `Shuffle`, `Random`, `RandomOffset` use `UnityEngine.Random`, so never call them from
anything that must stay deterministic.

## Caveats
- I did not read every file in `Assets/Scripts` line by line; I searched by pattern. A helper with an unusual shape could be missed.
- Not compiled: `tools/check.sh` was not run (no edits yet). The package is not yet in `Packages/manifest.json` (ARCH-UU-1 pending).
