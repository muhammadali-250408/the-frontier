# ADR-0001: Use Unity 6 LTS, one pinned editor version

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** coordinator / research plan
- **Approved by:** product owner (chose Unity), integrator (pins the version)

## Context

The product owner chose Unity over Unreal so the project can be developed with Claude in a Unity editor on their own laptop. Many agent threads and CI must compile the same project; a mismatched editor version reimports assets, rewrites serialized files and causes noisy diffs and merge conflicts.

Unity 6.3 LTS is supported until December 2027. Unity 6.7 LTS was released in December 2026 as the final Unity 6 LTS and a bridge to Unity 7 ([Unity blog](https://unity.com/blog/unity-6.7-lts-is-now-available)). Unity 7 is announced for 2027 and is described as a direct continuation of Unity 6.

## Decision

- Use **Unity 6.3 LTS, editor 6000.3.28f1**, with URP 17.3, Input System 1.14 and Test Framework 1.6. `ProjectSettings/ProjectVersion.txt` is the single source of truth; if it and this ADR ever disagree, the file wins and this ADR gets fixed.
- 6.3 LTS is chosen over the brand-new 6.7 LTS because 6.3 is supported to December 2027, has mature GameCI images and package versions, and avoids early-release regressions. Revisit 6.7 (or Unity 7) between phases with a new ADR.
- Every agent, CI and the product owner's editor use exactly that version. Upgrading is a new ADR and a dedicated PR by the integrator, never a side effect of another change.
- Packages are pinned in `Packages/manifest.json`; changes there need integrator review.

## Consequences

- CI images and the `Library/` cache are keyed on this version.
- Moving to Unity 7 later is a planned upgrade with its own ADR, done between phases.
- Agents that cannot run the editor rely on CI for compile and test feedback.
