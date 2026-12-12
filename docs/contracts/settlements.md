# Contract: NPCs, settlements, trade and reputation

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 11.1, 11.2, 11.3, 11.4
- **Assembly:** Frontier.Settlements

## Provides

```csharp
public interface INpcAgent { /* schedule from IGameClock, interact via IInteractable */ }
public class DialogueDefinition : Definition { }
public interface ITradeService { PriceQuote Quote(string itemId, int count, TradeDirection dir, string traderId); }
public struct PriceQuote { }
public interface IReputationService { float Get(string factionId); void Change(string factionId, float delta, string reason); }
```

## Events

Published: `TradeCompleted`, `ReputationChanged`. Consumed: `DayStarted`, `HourPassed`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: NPC schedules at `Sim`/`Hour`.
- Threading: Main thread.

## Performance budget

≤ 1 ms for all NPCs. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeReputationService` stores values in a dictionary.

## Notes

11.3 (Native nations content) merges only after consultant review. Read `06-indigenous-nations-and-respectful-depiction.md` first; no generic "tribe" faction.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
