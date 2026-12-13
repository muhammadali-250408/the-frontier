# ADR-0006: Setting year

- **Status:** Proposed (needs the product owner's decision)
- **Date:** 2026-12-12
- **Proposed by:** research (`historical-accuracy-frontier.md` §1, `wildlife-ai-audio.md` §0, `06-indigenous-nations-and-respectful-depiction.md` TL;DR)
- **Approved by:** pending, product owner

## Context

Technology, wildlife, settlement and the situation of each Native nation changed very fast between 1840 and 1880. Weapons, props, plants, animals and dialogue all depend on one year. A Colt Single Action Army (1873) during the Oregon Trail's peak (1849–52) is the most common Western anachronism.

Options from the research:

| Option | What it gives | Trade-off |
|---|---|---|
| **c. 1851 (recommended)** | Peak trail traffic, wagon camps and trailside graves; Southwest just became US territory with almost no Anglo settlement; PNW still frontier with Fort Vancouver (HBC) at its centre; no railroad, telegraph or barbed wire; grizzlies and wolves widespread. Matches "little settlement apart from tribes and settler camps". | No lever-actions or cartridge revolvers: muzzle-loaders, percussion revolvers (Colt Dragoon, 1851 Navy), early Sharps. The research sees slow reloads and wet powder as a survival-gameplay strength. |
| 1866–1868 | Henry and Winchester 1866, Spencer, Sharps; railroad not finished. | More crowded: more forts, stage stations, mining towns. Several nations are in a very different situation (for example Diné at Bosque Redondo until 1868). |

## Decision

Pending. **Until decided, all workstreams build against c. 1851.** Nothing year-specific (weapon content, nation content, settlement content) merges in Phase 2 or later until this ADR is Accepted.

## Consequences

- Once accepted, the integrator adds the allowed-tech list to [GDD §9](../GDD.md) and every content workstream checks against it.
- The choice also fixes which nations' histories are depicted and how; the nations research must be re-read for the chosen year.
