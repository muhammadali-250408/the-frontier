# Rules for agent threads (and humans)

*The Frontier: first-person open-world survival on the ~1851 American frontier. Unity 6.3 LTS (6000.3.28f1), URP. Owner of this file: integrator / docs thread. Changes need integrator review.*

Many parallel threads build this game. You cannot see their chat and they cannot see yours. **The repository is the only shared memory**: if another workstream needs to know it, write it in a file here.

## Start of every session

1. Pull `main` and rebase or merge your branch onto it.
2. Read, in order: this file, your module's `Assets/Frontier/<Module>/CLAUDE.md` (create it if missing), your row in [`docs/STATUS.md`](docs/STATUS.md), your contract page and every contract page you consume in [`docs/contracts/`](docs/contracts/), and the newest entries of [`docs/INTEGRATION_LOG.md`](docs/INTEGRATION_LOG.md) (look for your workstream ID).
3. For design questions, [`docs/GDD.md`](docs/GDD.md) is the tie-breaker. For how code fits together, [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md).

## The rules

1. **Stay in your paths.** Every path belongs to one workstream in [`docs/ownership.yml`](docs/ownership.yml). Edit only yours. Scenes and prefabs have exactly one owner. Need something changed elsewhere? Add a Requested entry on that owner's contract page and a row in STATUS.md.
2. **Assembly boundaries.** A module's runtime code references only `Frontier.Core` and `Frontier.Contracts`. Never another module. Only `Frontier.Game` references everything.
3. **Talk through Contracts only.** Services for state, struct events on the event bus for things that happened, ScriptableObject definitions with stable `Id`s for content ([ADR-0004](docs/adr/0004-communication-mechanisms.md)). No `FindObjectOfType`, concrete singletons, `GetComponent<OtherModuleType>()` or `SendMessage` across modules.
4. **Never invent a shared concept locally.** Temperatures, wind, time, weight, wetness etc. already have one name and one unit in [ARCHITECTURE.md §5](docs/ARCHITECTURE.md#5-glossary-and-units). SI units with suffixes (`AirTemperatureC`, `WeightKg`, `Wetness01`) ([ADR-0005](docs/adr/0005-units-and-conventions.md)). One clock (`IGameClock`), one weather state (`WeatherState`).
5. **Contract changes are visible.** Touching `Assets/Frontier/Contracts/` needs integrator review and an update to the contract page in the same PR. Breaking changes need an ADR first ([ARCHITECTURE.md §6](docs/ARCHITECTURE.md#6-how-a-contract-changes)).
6. **Build against fakes.** Don't wait for another module: use `Frontier.Fakes` and your module's `Sandbox/` scene. Ship a fake for any new service you provide.
7. **Tests are requirements.** Add EditMode tests for your logic (keep logic in plain C# classes behind thin MonoBehaviours). **Never disable, skip or delete another workstream's test** to get green; report the failure to its owner in INTEGRATION_LOG.md.
8. **Small PRs, short branches.** Branch `ws<ID>-<short-name>` (for example `ws5.2-weather-sim`) unless your session was given a branch name. Base your PR on `main`. Merge from `main` at least daily. The integrator merges.
9. **Meta files and serialization.** Every file under `Assets/` needs a committed `.meta`: run `python3 tools/gen_metas.py` before each commit. Force Text serialization. Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`. Prefer building prefabs and scenes from code (an editor menu `Frontier/Build/...`) over hand-editing YAML.
10. **Period accuracy.** Until [ADR-0006](docs/adr/0006-setting-year.md) is decided, build against c. 1851. No lever-action rifles, cartridge revolvers, tumbleweed, barbed wire or railroads. Native nations are specific peoples, never a generic enemy faction; nation content merges only after consultant review.
11. **Unfinished features ship switched off** behind `FeatureFlags`.
12. **No secrets in the repo.** Unity licence and other credentials live only in CI secrets.

## Checks to run before pushing

| What | Command |
|---|---|
| Generate `.meta` files | `python3 tools/gen_metas.py` |
| Assembly boundary check (no Unity needed) | `python3 tools/ci/check_asmdefs.py` |
| Which workstreams your branch touches (report-only) | `python3 tools/ci/check_ownership.py --base origin/main` |
| EditMode tests (needs a Unity editor) | `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml` |

CI (GitHub Actions, workflow "CI") runs the asmdef check and EditMode tests on every PR; PlayMode tests and a Windows build run on `main` and nightly. Cloud threads usually can't run the editor, so **CI is your compile and test loop**. Details: [`docs/ci.md`](docs/ci.md).

## End of every session

1. Update **your row** in [`docs/STATUS.md`](docs/STATUS.md): state (`todo`, `in progress`, `blocked`, `review`, `done`), blocked by, PR link, one-line note, date.
2. Update your module `CLAUDE.md`: test command, gotchas, and a **failed approaches** list so the next session doesn't repeat them.
3. If you changed a contract, bump the date and changelog on its page.

## Where things are

| Need | File |
|---|---|
| What the game is | [`docs/GDD.md`](docs/GDD.md) |
| How the code fits together, glossary, units | [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) |
| Interfaces you provide or consume | [`docs/contracts/`](docs/contracts/README.md) |
| Decisions and why | [`docs/adr/`](docs/adr/README.md) |
| Who owns which path | [`docs/ownership.yml`](docs/ownership.yml) |
| What everyone is doing | [`docs/STATUS.md`](docs/STATUS.md) |
| Build order and dependencies | [`docs/DEPENDENCIES.md`](docs/DEPENDENCIES.md) |
| What merged, what broke, playtest feedback | [`docs/INTEGRATION_LOG.md`](docs/INTEGRATION_LOG.md) |
| Research reports per workstream | [`docs/research/README.md`](docs/research/README.md) |
| CI details | [`docs/ci.md`](docs/ci.md) |

## Module CLAUDE.md template

```markdown
# <Module> (workstreams X.Y, X.Z)
- Owns: <paths from ownership.yml>
- Provides: <contract page links>   Consumes: <contract page links>
- Test: <exact command or CI job>
- Sandbox scene: Assets/Frontier/<Module>/Sandbox/<Module>Sandbox.unity
- Conventions: <local rules>
- Gotchas: <...>
- Failed approaches: <date: what was tried, why it failed>
```
