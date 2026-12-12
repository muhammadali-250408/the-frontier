# Architecture Decision Records

Short records in the Nygard format: Context, Decision, Status, Consequences. One decision per file, numbered in order, never renumbered.

**How to add one:** copy [`0000-template.md`](0000-template.md) to the next free number, fill it in, set Status to `Proposed`, and open a PR. The integrator accepts architecture ADRs. ADRs that change the game (render pipeline, setting year, scope cuts) also need the product owner. A superseded ADR stays in place with `Status: Superseded by ADR-NNNN`.

Breaking contract changes need an ADR before the PR (see [`../ARCHITECTURE.md`](../ARCHITECTURE.md) §6).

| # | Title | Status |
|---|---|---|
| [0001](0001-unity-version.md) | Use Unity 6.3 LTS (6000.3.28f1), one pinned editor version | Accepted |
| [0002](0002-render-pipeline-urp.md) | Use the Universal Render Pipeline (URP) | Accepted |
| [0003](0003-assembly-layering.md) | Assembly layering: Core, Contracts, modules, Game | Accepted |
| [0004](0004-communication-mechanisms.md) | Services for state, typed event bus for events, ScriptableObjects for content | Accepted |
| [0005](0005-units-and-conventions.md) | SI units and naming conventions in contracts | Accepted |
| [0006](0006-setting-year.md) | Setting year | Proposed (needs product owner) |
| [0007](0007-repo-workflow.md) | Trunk-based git, docs-in-repo, ownership map | Accepted |
