# The Frontier

First-person open-world survival game set on the 1800s American frontier (desert Southwest and Pacific Northwest). Unity 6.3 LTS (6000.3.28f1), Universal Render Pipeline.

## Open the project

1. Install **Unity 6000.3.28f1** through Unity Hub (add the Windows Build Support module if you want to make builds).
2. Install [Git LFS](https://git-lfs.com), clone this repository, then run once:
   - Windows: `powershell -ExecutionPolicy Bypass -File tools\setup\setup-git.ps1`
   - macOS / Linux: `tools/setup/setup-git.sh`
3. In Unity Hub choose **Add > Add project from disk** and pick the cloned folder.

## Layout

```
Assets/Frontier/<Module>/Runtime   code (assembly Frontier.<Module>)
Assets/Frontier/<Module>/Editor    editor tools (Frontier.<Module>.Editor)
Assets/Frontier/<Module>/Tests     EditMode tests (Frontier.<Module>.Tests)
tools/                             meta generator, git setup, CI scripts
docs/                              design doc, architecture, contracts, ADRs, status board
```

Modules: Core, Contracts, Fakes, Game, Player, Terrain, Water, Biomes, Weather, Survival, Inventory, Wildlife, Weapons, Horses, Settlements, Audio, UI, Save.

## Rules for every contributor (human or agent)

- A module's runtime code may reference only `Frontier.Core` and `Frontier.Contracts`. Modules talk through service interfaces, events and ScriptableObject data defined in Contracts.
- Every file under `Assets/` needs a committed `.meta`. Run `python3 tools/gen_metas.py` before every commit.
- Full conventions live in `docs/` and `CLAUDE.md`.
