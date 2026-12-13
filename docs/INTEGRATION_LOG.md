# Integration log

*Owner: integrator (the docs thread helps during Phase 0). Newest entries first. One entry per merge batch, breakage, playtest or decision that other threads need to know about. Address entries to a workstream ID when they need action ("→ 6.1: ...").*

Entry format:

```
## YYYY-MM-DD: short title
- Merged: PR links and one line each
- Broke / fixed: what, who owns the fix
- Playtest feedback: what the product owner said, routed to which workstream
- Decisions: ADRs accepted, scope changes
```

---

## 2026-12-13: all Phase 0 contracts on main

- **Merged:** #17 status update, #18 audio contracts (0.M done), #19 `INoiseService` doc tweak. Every Phase 0 contract domain is now on main.
- **Phase 0 gate still open:** → product owner: add Unity licence secrets so CI runs the Unity tests and build; open the project in 6000.3.28f1 and confirm `Bootstrap` runs with fakes; decide the setting year ([ADR-0006](adr/0006-setting-year.md)).

## 2026-12-13: save and combat follow-ups merged

- **Merged:** #14 status update, #15 save/load contracts (0.N done; `docs/contracts/save.md` rewritten), #16 combat installer, `WeaponDefinition`, `IHarvestable`.
- **Needs action:** → 0.M audio contracts are the last Phase 0 piece without a PR.

## 2026-12-13: Phase 0 PRs merged

- **Merged, in order:** #1, #2, #3, #5, #7 terrain/world, #8 water, #9 wildlife, #10 items/inventory/crafting, #11 combat, #6 URP quality tiers, #4 first-person controller and test scene, #12 status update, #13 wildlife population keyed by `CellCoord`. Main CI green; Unity test and build jobs skip until the Unity licence secrets are added.
- **New docs from other threads:** `docs/contracts/items.md`, `docs/rendering/quality-tiers.md`.
- **Needs action:** → 0.M audio and 0.N save contracts still have no PR; their threads need restarting. → product owner: add Unity licence secrets for CI, open the project in 6000.3.28f1, decide the setting year (ADR-0006).

## 2026-12-13: first Phase 0 merges

- **Merged:** #1 Core kernel, event bus, services, clock, ticks, saves, debug commands, weather contracts and fakes; #2 CI (GameCI tests, Windows build, asmdef check); #3 shared docs; #5 survival stats contracts, fakes and tests.
- **Open for review:** #4 first-person controller and test scene, #6 URP quality tiers, #7 terrain/world, #8 water, #9 wildlife, #10 items/inventory/crafting, #11 combat.
- **Needs action:** → 0.M audio and 0.N save contracts have no PR yet; their threads stopped and need restarting.

## 2026-12-12 (evening): Phase 0 PRs open

- **Open, not merged:** integrator PR #1 (Core kernel, event bus and service registry from 0.C, clock in `Core/Runtime/Time`, weather contracts from 0.F); docs PR #3. Merges wait on the product owner's OK.
- **Decisions:** `IGameClock`, `Season` and the clock events live in Frontier.Core, not Contracts. `GameKernel` creates clock, ticks, debug commands and save registry. Fakes register via `IFakeInstaller` / `FakeContext.Offer<T>()`. Contracts are split by domain folder; ownership globs in `ownership.yml` `phase0:`.
- **Broke:** six Phase 0 threads stopped on a usage limit at ~18:37 UTC. 0.C and 0.F were folded into 0.A; → 0.D, 0.K, 0.M, 0.N need restarting.

## 2026-12-12: Phase 0 started

- **Decisions:** Unity 6.3 LTS, editor 6000.3.28f1 ([ADR-0001](adr/0001-unity-version.md)); URP because the development laptop has no dedicated GPU ([ADR-0002](adr/0002-render-pipeline-urp.md)); layering, communication and units ADRs 0003–0005 and repo workflow ADR-0007 accepted. Setting year still open, building against c. 1851 ([ADR-0006](adr/0006-setting-year.md)).
- **Threads started:** 0.A skeleton and integrator, 0.B CI, 0.C event bus and data conventions, 0.D first-person controller and test scene, 0.E shared docs and status board.
- **Ownership during Phase 0:** see `phase0:` in [ownership.yml](ownership.yml).
- **Merged:** nothing yet.
