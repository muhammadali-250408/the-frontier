# Contract: HUD and menus

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 12.2
- **Assembly:** Frontier.UI

## Provides

UI only. Reads services (`ISurvivalStats`, `IInventory`, `ICraftingService`, `IGameClock`) and listens to events. **Never writes another module's state directly**: it calls that module's service methods.

## Events

Consumed: `StatThresholdCrossed`, `ItemAdded`, `ItemRemoved`, `ItemCrafted`, `GameSaved`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Every frame for visible elements.
- Threading: Main thread.

## Performance budget

< 0.5 ms/frame. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

n/a

## Notes

Minimal HUD with trend arrows; information in the body and world first ([GDD §3](../GDD.md)).

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
