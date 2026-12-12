# Research index

The full research reports live in the project's shared files (folder `research/`), not in this repo. Read the ones listed for your workstream before starting. Summaries of the decisions they led to are in [`../GDD.md`](../GDD.md) and the ADRs.

| Report | Read it if you work on |
|---|---|
| `workstream-coordination-plan.md` | Everyone (architecture, repo, docs, the 40 sub-workstreams) |
| `production-benchmarks.md` | Scope, milestones, art direction (§3) |
| `historical-accuracy-frontier.md` | 7.x items and camps, 9.x weapons, 11.x settlements, any prop or dialogue; the setting year (§1) |
| `survival-gameplay-systems.md` | 6.x survival, 7.x crafting and camps, 8.3 hunting, 10.x horses |
| `terrain-landscape-generation.md` | 2.x terrain and streaming |
| `rivers-and-water.md` | 3.x water |
| `forests-vegetation-biomes.md` | 4.x biomes and foliage (period-correct plant lists, §2–3) |
| `weather-sky-daynight.md` | 5.x weather and sky, 6.2 temperature |
| `wildlife-ai-audio.md` | 8.x wildlife, 12.1 audio |
| `06-indigenous-nations-and-respectful-depiction.md` | 11.x settlements and nations (mandatory for 11.3), any content touching Native people |

Note: several reports were written assuming Unreal Engine 5 or HDRP. This project uses Unity 6.3 LTS with URP ([ADR-0001](../adr/0001-unity-version.md), [ADR-0002](../adr/0002-render-pipeline-urp.md)); take the design findings, and adapt the engine-specific techniques.

If you need a report in your session and cannot read the project files, ask the integrator to commit a copy under `docs/research/`.
