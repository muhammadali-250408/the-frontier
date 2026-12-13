# Quality tiers (URP)

Three tiers, defined once in code in `Assets/Frontier/Game/Runtime/Rendering/QualityTierSpec.cs`.
Change numbers there, never by hand in the generated assets, then run **Frontier > Rendering > Build Quality Tiers**.

| | Low | Medium | High |
|---|---|---|---|
| Target | Integrated graphics laptop (Intel Iris Xe / UHD, AMD Radeon 680M/780M, Vega) | GTX 1660 / RTX 3050 / RX 6600 | RTX 3060 Ti / RX 6700 and up |
| Goal | 30+ fps at 1080p | 60 fps at 1080p | 60 fps at 1440p |
| Rendering path | Forward | Forward+ | Forward+ |
| Render scale | 0.75, FSR 1 upscale | 1.0 | 1.0 |
| MSAA | off | 2x | 4x |
| HDR | on (32-bit R11G11B10) | on | on |
| Depth texture / opaque texture | on / off | on / on | on / on |
| Extra lights per object | 2, no shadows | 4, shadowed | 8, shadowed |
| Shadow distance | 60 m | 120 m | 200 m |
| Cascades | 2 (split 25%) | 3 (12%, 35%) | 4 (6.7%, 20%, 46.7%) |
| Shadow map | 1024 | 2048 | 4096 |
| Soft shadows | off | medium | high |
| LOD bias / cross-fade | 0.7 / off | 1.0 / dithered | 1.5 / dithered |
| Texture resolution | half (mip limit 1) | full | full |
| Texture streaming budget | 768 MB | 1536 MB | 3072 MB |
| Terrain pixel error | 8 | 5 | 3 |
| Terrain basemap distance | 400 m | 800 m | 1200 m |
| Grass density / distance | 40% / 50 m | 70% / 80 m | 100% / 120 m |
| Tree distance / billboard start | 800 m / 60 m | 1500 m / 100 m | 2500 m / 180 m |
| Max mesh trees | 50 | 150 | 300 |
| Camera far clip | 1000 m | 2000 m | 3000 m |
| Minimum fog density (exp²) | 0.00198 | 0.00099 | 0.00066 |
| Realtime reflection probes / soft particles | off / off | on / on | on / on |

## Why these choices

- **Low renders at 75% and upscales with FSR 1.** On integrated graphics the cost is mostly pixels and memory bandwidth, and system RAM is shared with the GPU, so fewer pixels and half-resolution textures are the biggest wins. FSR 1 keeps edges sharper than plain bilinear upscaling for almost no cost.
- **HDR stays on in every tier.** The 32-bit R11G11B10 format costs the same bandwidth as an LDR target, and the day/night sky and campfires need the range.
- **Low uses plain Forward, Medium and High use Forward+.** Forward with at most 2 extra lights per object is the cheapest path on an iGPU. Forward+ lets campfires, lanterns and windows at night stack up on better hardware.
- **Shadows are where open terrain gets expensive.** Low keeps only 60 m of shadowed ground in 2 cascades; far hills fall back to terrain lighting and fog. Higher tiers push the distance out and add cascades, with splits weighted towards the camera.
- **Fog is tied to the far clip.** The minimum exponential-squared fog density is chosen so only 2% of the scene colour survives at the far clip, so terrain never visibly ends. Weather (haze, dust, rain) can ask for more fog through `QualityTierRuntime.WeatherFogDensity`; the larger of the two wins. Fog colour belongs to the weather and sky systems.
- **Tree distance never exceeds the far clip** and grass stops long before the terrain basemap kicks in. EditMode tests in `Game/Tests/QualityTierSpecTests.cs` enforce these rules and that each tier is at least as good as the one below it.
- **GPU Resident Drawer is off for now.** It can cut CPU cost for dense forests, but it needs Forward+ and the "Keep All" BatchRendererGroup variant setting in Graphics settings. Revisit once forests exist and we can profile.

## How the tier is chosen

- In a **player build**, the first launch guesses from the GPU name and video memory (`QualityTiers.Suggest`): Intel non-Arc, AMD APUs, Apple M and GPUs under 3 GB get Low, under 7 GB get Medium, the rest High. A choice the player makes in the settings menu (`QualityTierRuntime.SetTier`) is saved and always wins.
- In the **editor**, the level picked in Project Settings > Quality is respected. The builder sets the editor to Low, because the main dev machine is an integrated-graphics laptop.
- `QualityTierRuntime.ApplyCameraAndFog()` runs on every scene load and tier change. Call it again after spawning a new main camera.

## First open, and what to commit

1. Open the project in Unity. If no URP asset is assigned yet, the builder runs by itself once (or run **Frontier > Rendering > Build Quality Tiers**).
2. It creates `Assets/Frontier/Game/Settings/Rendering/URP-{Low,Medium,High}.asset` and their `-Renderer` assets, sets the Quality levels to exactly Low, Medium and High, and makes Low the default pipeline.
3. Commit those assets with their `.meta` files, plus `ProjectSettings/QualitySettings.asset` and `ProjectSettings/GraphicsSettings.asset`.
4. If the Console shows a `no serialized field` warning, a URP upgrade renamed a setting. The rest still applies; fix the field name in `QualityTierBuilder.cs`.

## Checking performance on the laptop

Enter Play mode on Low with the Stats window open (Game view > Stats), or use Window > Analysis > Profiler. On an Iris Xe class GPU expect roughly 30 to 45 fps in an empty terrain scene at 1080p. If it is well below, lower Low's render scale to 0.67 or shadow distance to 40 m first.
