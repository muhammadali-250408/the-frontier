# ADR-0005: SI units and naming conventions in contracts

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** research plan (§5, §8)
- **Approved by:** integrator

## Context

Two agents will otherwise invent two versions of the same concept ("temperature" in °F in one module, a 0–100 "warmth" in another).

## Decision

- **Units are part of the contract.** Every public field or method that carries a quantity states its unit in its name or XML doc comment.
- Base units: metres, kilograms, seconds (real time) or game minutes (game time, named explicitly), degrees Celsius, metres per second, watts, decibels for loudness.
- Suffixes in names: `C` (°C), `Metres`, `Kg`, `Seconds`, `GameMinutes`, `MetresPerSecond`, `Watts`, `Db`, `01` for a normalized 0–1 value (for example `Wetness01`). Unitless counts need no suffix.
- Directions and positions are Unity world space (Y up, metres) unless named otherwise. Wind is a world-space velocity vector in m/s (the direction the air moves *towards*).
- In-game time is a `System.DateTime` from `IGameClock`; nothing else keeps its own calendar.
- Content ids are lowercase dotted strings: `<category>.<name>`, for example `item.canteen_tin`, `species.elk_roosevelt`, `recipe.jerky`.
- Save keys are `<module>.<thing>`, for example `survival.player`.
- Event struct names are past-tense facts: `AnimalKilled`, `ItemCrafted`, `DayStarted`.
- Service interfaces are `I<Thing>Service` or `I<Thing>` as in the contract pages.

The full glossary lives in [`../ARCHITECTURE.md`](../ARCHITECTURE.md) §5. New shared concepts are added there in the same PR that adds them to Contracts.

## Consequences

- UI converts to display units (for example °F for a player option) at the edge, never in contracts.
