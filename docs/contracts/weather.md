# Contract: Time of day, sky and weather

- **Last updated:** 2026-12-12
- **Status:** Draft (Phase 0). Shapes follow the Phase 0 plan; the C# in `Assets/Frontier/Contracts/` is the source of truth. Owner: reconcile this page with the code when you start.
- **Provider workstreams:** 5.1, 5.2, 5.3 (Phase 0 contracts: integrator)
- **Assembly:** Frontier.Contracts (Runtime/Weather) / Frontier.Weather

## Provides

```csharp
public struct WeatherState {
    public WeatherKind Kind;                  // headline type (clear, rain, storm, snow, fog, ...)
    public float AirTemperatureC, Humidity01, CloudCover01, Precipitation01;
    public PrecipitationType PrecipType;      // None, Rain, Snow, Sleet
    public Vector3 WindMetresPerSecond;       // world space, direction air moves towards
    public float Visibility01, SurfaceWetness01;
    public float SnowDepthMetres;             // m
    public float LightningPerMinute;          // strikes per real minute
}
public interface IWeatherService {
    WeatherState Current { get; }                 // at the player
    WeatherState Sample(Vector3 worldPos);        // regional differences
    WeatherState Forecast(TimeSpan ahead);        // for NPCs/animals reacting ahead
}
public interface ISkyService {
    Vector3 SunDirection { get; }   Vector3 MoonDirection { get; }   // world space, unit vectors
    float SunIntensity01 { get; }   float MoonPhase01 { get; }       // 0 = new, 0.5 = full
    float AmbientLight01 { get; }   bool IsNight { get; }
}
public class WeatherPreset : Definition { /* a named WeatherState for debug and scripted moments */ }
```

## Events

Published: `WeatherFrontArrived` (5.2). Consumed: `DayStarted`, `HourPassed`, `TimeSkipped`.

## Units, rates and threading

- Units: as in the code comments above and [ARCHITECTURE.md §5](../ARCHITECTURE.md#5-glossary-and-units).
- Update rate: Simulation at `Sim` rate; sky every frame.
- Threading: Main thread.

## Performance budget

Sky + clouds + fog ≤ 2.5 ms on the Laptop tier. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeWeatherService`: one global state, mild (15 °C, light breeze), with debug `weather.set clear|rain|storm|snow|fog|heat`. `FakeSkyService` derives sun direction from the clock.

## Notes

`WeatherState` is frozen at the end of Phase 0. Every system that cares about weather reads it; nobody keeps their own temperature or wind.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
