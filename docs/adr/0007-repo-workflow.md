# ADR-0007: Trunk-based git, docs in the repo, ownership map

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** research plan (§4, §5)
- **Approved by:** integrator

## Context

Agent threads can't read each other's chat. The only thing they all share is the repository.

## Decision

- **Everything another workstream needs is a file in the repo:** contracts in C#, specs in `docs/contracts/`, decisions in `docs/adr/`, progress in `docs/STATUS.md`, merges and playtest feedback in `docs/INTEGRATION_LOG.md`.
- **Trunk-based:** `main` is always playable. Short-lived branches (hours to a couple of days) named `ws<ID>-<short-name>` (for example `ws5.2-weather-sim`) or the branch name a session is given. Merge from `main` at least daily. Small PRs, squash-merged, through the integrator.
- **Ownership:** every path belongs to one workstream ([`../ownership.yml`](../ownership.yml)). Scenes and prefabs have exactly one owner. CI flags PRs that touch paths outside their workstream.
- **Assets:** Force Text serialization, visible meta files, UnityYAMLMerge for scenes/prefabs/assets, Git LFS for binary art and audio. Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`.
- **Feature flags** keep unfinished features merged but switched off.
- **Tests:** no agent may disable, skip or delete another workstream's test to get green.

## Consequences

- Every session starts by reading `CLAUDE.md`/`AGENTS.md`, `STATUS.md` and the contract pages it consumes, and ends by updating its STATUS row.
- The integrator's review capacity is the throughput limit; keep PRs small.
