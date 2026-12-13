# CI and tests

CI runs on GitHub Actions (`.github/workflows/ci.yml`) using [GameCI](https://game.ci) Docker images of the exact editor in `ProjectSettings/ProjectVersion.txt` (Unity 6000.3.28f1).

| When | What runs |
|---|---|
| Every PR to `main` | Repo checks (below), Unity **EditMode** tests |
| PR with label `run-playmode` / `run-build` | Also PlayMode tests / the Windows build |
| Push to `main`, nightly 07:00 UTC, manual run | Repo checks, EditMode + **PlayMode** tests, **Windows 64-bit build** (artifact kept 7 days) |

Until the Unity licence secrets exist, the Unity jobs are **skipped with a warning** and the workflow stays green. Repo checks always run.

## Commands

Run these before you push. None of them need Unity.

```bash
python3 tools/ci/check_asmdefs.py          # assembly boundaries
python3 tools/gen_metas.py --check         # every file under Assets/ has a .meta, GUIDs unique
python3 tools/ci/check_ownership.py --base origin/main   # which workstreams your branch touches (needs pyyaml)
python3 -m unittest discover -s tools/ci/tests            # tests for the CI scripts themselves
```

With a Unity editor installed you can run the Unity tests locally:

```bash
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml
python3 tools/ci/summarize_tests.py Logs/editmode.xml
```

## Reading results

- Each Unity job prints one totals line and the first failures in the job summary. Full NUnit XML, editor logs and coverage are in the `test-results-<Mode>` artifact.
- Test results also appear as the **EditMode test results** / **PlayMode test results** check on the PR.
- Never disable, skip or delete another workstream's test to get green. Report it to the owner (see `docs/ownership.yml`).

## Test assemblies

Each module has:

| Folder | Assembly | Kind |
|---|---|---|
| `Assets/Frontier/<Module>/Tests/` | `Frontier.<Module>.Tests` | EditMode (runs in the editor, no scene, fast). Default place for tests. |
| `Assets/Frontier/<Module>/Tests/PlayMode/` | `Frontier.<Module>.Tests.PlayMode` | PlayMode (player loop, physics, coroutines). Add only when you need it. |

Keep logic in plain C# classes so EditMode tests can cover it; use PlayMode only for things that need frames, physics or scenes. `Assets/Frontier/Game/Tests/PlayMode/` is the reference PlayMode assembly; copy its `.asmdef` and change the names and module reference. Then run `python3 tools/gen_metas.py`.

Required settings (the asmdef check enforces them):

- Both: `"defineConstraints": ["UNITY_INCLUDE_TESTS"]`, `"overrideReferences": true`, `"precompiledReferences": ["nunit.framework.dll"]`, `"autoReferenced": false`, reference `UnityEngine.TestRunner`.
- EditMode: `"includePlatforms": ["Editor"]` and reference `UnityEditor.TestRunner`.
- PlayMode: `"includePlatforms": []` and **no** `UnityEditor.TestRunner` (it would not build for players).

## Assembly boundaries

`tools/ci/check_asmdefs.py` reads every `.asmdef` (resolving `GUID:` references through `.meta` files) and fails the PR when the layering breaks:

| Assembly | May reference (besides Unity and third-party packages) |
|---|---|
| `Frontier.Core` | nothing of ours |
| `Frontier.Contracts` | `Core` |
| `Frontier.Fakes` (and any `Frontier.<Module>.Fakes`) | `Core`, `Contracts` |
| `Frontier.<Module>` (runtime) | `Core`, `Contracts` |
| `Frontier.<Module>.Editor` | its own module, `Core`, `Contracts` |
| `Frontier.<Module>.Tests[.PlayMode]` | its own module, `Core`, `Contracts`, `Fakes` |
| `Frontier.Game` (composition root) and its Editor/Tests | anything |

Also: nothing references a Tests assembly; only Editor and Tests assemblies reference an Editor assembly; no cycles; no duplicate names; every `Frontier.*` assembly follows the naming above.

If your module needs something from another module, it goes through an interface or event in `Frontier.Contracts` (see the contract change process in `docs/ARCHITECTURE.md`), never a direct reference. Typical error:

```
LAYER Frontier.Survival -> Frontier.Weather: module 'Survival' must not reference module 'Weather'; depend on Frontier.Contracts (use Frontier.Fakes in tests) instead
```

## Ownership report

On PRs, `tools/ci/check_ownership.py` reads `docs/ownership.yml` and writes to the job summary which workstreams the PR touches, which files are on **protected** paths (Contracts, ADRs, ProjectSettings, `Packages/manifest.json`: these need the integrator's review), and which files no workstream owns. It is report-only for now; `--strict` makes it fail.

## Unity licence

The Unity jobs need these repository secrets (GitHub: **Settings > Secrets and variables > Actions > New repository secret**):

**Unity Personal (free):**

| Secret | Value |
|---|---|
| `UNITY_EMAIL` | the email of your Unity account |
| `UNITY_PASSWORD` | your Unity account password |
| `UNITY_LICENSE` | the full text of your `Unity_lic.ulf` file |

To get `Unity_lic.ulf`: open Unity Hub, go to **Preferences > Licenses > Add > Get a free personal license** (click Add even if a licence is already listed, so the file is written). The file is at:

- Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
- macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
- Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`

Open it in a text editor and paste everything (it is XML) as the secret value. The file is not tied to an OS. Your Unity account must not use two-factor sign-in by authenticator app for CI activation to work; if it does, see GameCI's activation docs.

**Unity Pro / Plus:** set `UNITY_SERIAL` (from the Unity subscriptions page, format `XX-XXXX-XXXX-XXXX-XXXX-XXXX`), `UNITY_EMAIL` and `UNITY_PASSWORD` instead of `UNITY_LICENSE`. Return the seat on any machine you no longer use so CI does not run out of seats.

Then re-run the latest CI run on `main` (Actions tab > CI > Re-run all jobs) and check that the EditMode job ran rather than being skipped.

Reference: [GameCI activation](https://game.ci/docs/github/activation).

## Caching and LFS

- `Library/` is cached per job type, keyed on the editor version, `Packages/manifest.json`/`packages-lock.json` and a hash of `Assets/` and `ProjectSettings/`, falling back to the closest previous cache. A warm cache cuts import time substantially.
- Git LFS objects are cached in `.git/lfs` keyed on the list of LFS object ids (`.github/actions/lfs-pull`), so unchanged art and audio are not downloaded again. This matters because GitHub's free LFS bandwidth quota is small.

## Recommended GitHub settings (repository admin)

- Branch protection on `main`: require the **Repo checks** check, and require branches to be up to date (or enable the merge queue). Add **Unity EditMode tests** as a required check only after the licence secrets are set: while the Unity job is skipped it reports under the unexpanded name `Unity ${{ matrix.testMode }} tests`, so a required `Unity EditMode tests` check would wait forever.
- Nightly results: watch the Actions tab or enable failure notifications for scheduled workflows.
