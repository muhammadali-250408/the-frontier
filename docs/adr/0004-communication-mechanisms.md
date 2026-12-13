# ADR-0004: Services for state, typed event bus for events, ScriptableObjects for content

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** research plan (§3.2)
- **Approved by:** integrator

## Context

Modules must exchange continuous state (weather, time, terrain height), discrete happenings (animal killed, item crafted) and content definitions (items, recipes, species). Using one mechanism for all three leads to polling events or subscribing to state.

## Decision

| Need | Mechanism |
|---|---|
| Continuous state, read on demand | A **service interface** in Contracts, registered in the Core service registry. Consumers resolve it once and cache it. |
| Discrete events | A **typed C# event bus** in Core. Event types are `struct`s defined in Contracts. Publishers don't know listeners. |
| Content definitions | **ScriptableObject definitions** deriving from a Contracts base type, each with a stable string `Id` used in save files. |

ScriptableObject event channels are allowed only for designer-wired, content-level links (a trigger volume that plays a sound), never for system-to-system events.

**Not allowed between modules:** `FindObjectOfType` / `FindFirstObjectByType`, concrete-type singletons, `GetComponent<OtherModuleType>()`, `SendMessage`, reflection on another module's types. Inside a module, anything goes.

## Consequences

- Systems are greppable and testable: search for the event struct to find every publisher and subscriber.
- Subscribers must unsubscribe (dispose their subscription token) in `OnDisable`/`OnDestroy`.
- Save files reference content by `Id`, so renaming an asset never breaks saves; changing an `Id` is a breaking change.
