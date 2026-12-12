# ADR-0003: Assembly layering: Core, Contracts, modules, Game

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** research plan (`workstream-coordination-plan.md` §3.1)
- **Approved by:** integrator

## Context

About 40 sub-workstreams are built by parallel agent threads that cannot see each other's chat. Without enforced boundaries, modules reach into each other's internals and the architecture decays.

## Decision

```
Frontier.Core                 service registry, event bus, clock/tick plumbing, logging, debug console. No game knowledge.
   ▲
Frontier.Contracts            interfaces, plain structs, enums, abstract ScriptableObject definition types. No behaviour.
   ▲
Frontier.<Module>.Runtime  .Editor  .Tests     one module per sub-workstream group
   ▲
Frontier.Game                 composition root: Bootstrap scene, registers concrete services. The only assembly that references every module.
```

- A module's Runtime assembly references only `Core`, `Contracts`, Unity packages and third-party plugins it owns. **Never another module's Runtime.**
- `Contracts` references only `Core` and Unity.
- Every service in `Contracts` ships with a fake (simple stand-in) so consumers can build and test before the real one exists.
- Each module has its own test assemblies (EditMode, PlayMode).
- Most logic lives in plain C# classes owned by thin MonoBehaviours, so edit-mode tests cover it without a scene or GPU.
- CI fails a PR if a Runtime assembly references another module's Runtime or if there is a cycle.

Exact folder and assembly names are recorded in [`../ARCHITECTURE.md`](../ARCHITECTURE.md) §2 and must match the skeleton.

## Consequences

- Cross-module needs go through Contracts, which makes Contracts a bottleneck; changes follow the process in ARCHITECTURE.md §6.
- More asmdefs means slightly more setup per module; the skeleton provides a template.
