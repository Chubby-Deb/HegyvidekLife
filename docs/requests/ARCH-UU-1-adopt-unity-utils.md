# ARCH-UU-1: adopt adammyhre/Unity-Utils as the project's single shared code base (owner, 2026-12-10)

For Build (Unity lock). Owner: "Adopt a single entire GitHub repo to ensure consistency." The repo is fixed in team/co-builder/ROLE.md.
1. Packages/manifest.json: add `"com.gitamend.unityutils": "https://github.com/adammyhre/Unity-Utils.git#a6416dda307ebfcd0243c58876a101af9a6e5d14"` (whole package, pinned).
2. asmdef references: add `UnityUtils` to HL.Game, HL.EditorTools and the Test assemblies. **Not** HL.Core.
3. `tools/check.sh --editor --tests` and a Unity compile: no errors, no CS0618 from our code.
4. Add an EditMode test asserting that HL.Core does not reference UnityUtils, and a grep-based project test that fails if
   `UnityUtils.Singleton`, `PersistentSingleton` or `RegulatorSingleton` appear in Assets/Scripts.
5. Run all tests, then commit and push main ("ARCH-UU-1: adopt Unity-Utils @ a6416dda30"). Line in docs/INTEGRATION_LOG.md.
Then Co-builder starts its first task: replace own duplicate helpers with Unity-Utils calls, one module per task.
