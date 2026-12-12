# ADR-0002: Use the Universal Render Pipeline (URP)

- **Status:** Accepted
- **Date:** 2026-12-12
- **Proposed by:** coordinator
- **Approved by:** product owner (2026-12-12, "no dedicated GPU")

## Context

The game aims for a realistic look. HDRP has the higher fidelity ceiling (built-in water system, volumetric clouds, physically based sky), but:

- The product owner's development and playtest machine is a laptop with 32 GB RAM and **no dedicated GPU**. HDRP targets high-end GPUs and would be hard to run or iterate on there.
- Unity's 2026 render-pipeline strategy says HDRP gets maintenance and stability fixes only, no new features, and Unity strongly encourages URP for new projects ([Unity](https://unity.com/topics/render-pipelines-strategy-for-2026)). New lighting work (for example real-time bounce lighting in 6.7 LTS) lands in URP.

## Decision

Use **URP** for the whole project. Project settings ship with at least two URP quality tiers: a "Laptop" tier that runs on integrated graphics, and a "High" tier for dedicated GPUs. Visual workstreams must look acceptable on the Laptop tier.

## Consequences

- No HDRP Water System, HDRP volumetric clouds or physically based sky out of the box. Workstreams 3.2 (water rendering), 5.1 (sky) and 5.3 (weather visuals) build URP equivalents: shader-based water with flow maps, a custom or asset-store sky and cloud solution, and URP volumetric fog alternatives. Research written for UE5 or HDRP is adapted, not copied.
- Realism leans on art direction: palette, fog, lighting, wind and ground contact (see [GDD §7](../GDD.md)).
- Performance budgets in contract pages are set for the Laptop tier first.
- Switching to HDRP later would be very expensive (every material and shader). Treat this as fixed for the project.
