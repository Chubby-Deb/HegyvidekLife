# ARCH-UU-1: Unity-Utils guard tests (god, 2026-12-10)

Source: `docs/requests/ARCH-UU-1-adopt-unity-utils.md`, `team/co-builder/ROLE.md` (layering rule 3).
Tests: `Assets/Scripts/Tests/EditMode/Requests/ARCH-UU-1/UnityUtilsAdoptionTests.cs`, category `ArchUu1` (6 EditMode, text checks, no Unity-Utils code needed).
| Test | Fact |
|---|---|
| Manifest_PinsTheWholePackage... | `com.gitamend.unityutils` = `https://github.com/adammyhre/Unity-Utils.git#a6416dda307ebfcd0243c58876a101af9a6e5d14` exactly (full SHA, no tag/branch/?path=) |
| Manifest_HasNoOtherCopy | one dependency line |
| HlCore_AndContracts_NeverReference... | HL.Core and HL.Contracts asmdefs have no `UnityUtils*` reference and no GUID references |
| HlGame_EditorTools_AndBothTestAssemblies_Reference... | the four asmdefs list `UnityUtils` |
| NoSingletonOfTheLibrary_IsUsed... | no `UnityUtils.Singleton`, `PersistentSingleton`, `RegulatorSingleton` in any .cs under Assets/Scripts (this folder excluded) |
| NoClassDerives... | no `: Singleton<...>` shape either (catches a `using UnityUtils;` import) |
**Expected RED until Build lands ARCH-UU-1 step 1-2** (the manifest line and asmdef references are not in the working tree at 2026-12-10 21:50). The singleton tests pass today. Not covered: no CS0618 from our code (compile output, Build's `tools/check.sh`).
