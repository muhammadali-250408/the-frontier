# Contract: Audio

- **Last updated:** 2026-12-13
- **Status:** Phase 0 contracts in code (`Assets/Frontier/Contracts/Runtime/Audio/`). The C# is the source of truth; this page summarises it.
- **Provider workstreams:** 12.1
- **Assembly:** Frontier.Audio

## Provides

```csharp
// Sound effects by id. Loop vs one-shot, bus, distances and AI loudness come from the definition.
public interface IAudioService {
    SoundHandle Play(SoundRequest request);            // None for unknown id or cooldown
    bool Stop(SoundHandle h, float fadeSeconds = 0f);
    bool IsPlaying(SoundHandle h);
    bool SetPosition(SoundHandle h, Vector3 position);
    bool SetVolumeOffsetDb(SoundHandle h, float offsetDb);
    float GetBusVolume01(AudioBus bus); void SetBusVolume01(AudioBus bus, float v);
    AudioSnapshot Snapshot { get; } void SetSnapshot(AudioSnapshot s, float fadeSeconds = 0.5f);
    void StopAll();
}
public struct SoundRequest { string EventId; Vector3 Position; Transform Attach; float VolumeOffsetDb; int SourceId; bool SuppressNoise; }
public class AudioEventDefinition : Definition { /* "audio.*": clips, bus, loop, spatial, min/max distance,
    max instances, cooldown, NoiseLoudnessDb + NoiseKind (heard by AI), caption */ }

// Procedural ambience from data (habitat, hour, season, weather, wildlife activity, hush).
public interface IAmbienceService {
    AmbienceContext Context { get; }
    BiomeId HabitatOverride { get; set; }
    float Enclosure01 { get; set; }
    float WildlifeActivity01 { get; set; }   // set by wildlife from local population
    void Hush(float seconds);                 // animals fall silent, then recover
    void Refresh();
    int GetActiveLayers(List<ActiveAmbienceLayer> results);
}
public class AmbienceLayerDefinition : Definition { /* "ambience.*": SoundscapeLayer (biophony/geophony/anthrophony),
    biome ids, SeasonMask, hour window with fades, weather filters, bed loop + scattered one-shots;
    float Weight01(in AmbienceContext) is the shared rule */ }

// Interactive score: highest-priority request wins, latest wins ties, none = Silence (MusicArbiter).
public interface IMusicService {
    MusicState State { get; }
    float Intensity01 { get; set; }           // drives stems
    IDisposable Request(MusicState state, int priority, string reason);   // see MusicPriority
    void PlayStinger(string audioEventId);
}
```

### Noise heard by AI

Wildlife owns `INoiseService` and `NoiseEmission` ([perception](perception.md)). Loudness is authored once on the
`AudioEventDefinition` (`NoiseLoudnessDb`, `NoiseKind`). `IAudioService.Play` emits the noise for you, at the request's
position with its `SourceId`, lowered by `VolumeOffsetDb`. So emitters **just play the sound**. Call `INoiseService.Emit`
directly only for noises with no audible sound (off-screen simulation), and set `SuppressNoise` if you emit your own
noise for a sound you also play. Noise is emitted even when the sound is distance-culled, not when it is on cooldown.

## Events

Published: `MusicStateChanged`, `SoundCaptioned` (accessibility captions, only for events with a caption).
Consumed by the real module: `ShotFired`, `WeatherFrontArrived`, `LightningStruck`, `AnimalSpooked`, footsteps by `SurfaceType`.

## Units, rates and threading

- Units: dB SPL at 1 m for AI loudness, dB offsets for volume (0 = as authored, -6 = half amplitude, max +12), hours 0..24, metres, real seconds for fades and hush.
- Update rate: every frame for listeners and playing sounds; ambience re-evaluated a few times per second with cross-fades.
- Threading: main thread.

## Performance budget

< 0.5 ms/frame CPU. (Laptop tier, [ADR-0002](../adr/0002-render-pipeline-urp.md); revise with measurements.)

## Fake

`FakeAudioService` records plays, applies cooldown, instance stealing, noise forwarding and captions, plays nothing.
`FakeAmbienceService` evaluates layer weights from clock, weather and habitat. `FakeMusicService` runs `MusicArbiter`
and publishes `MusicStateChanged`. Installed by `AudioFakeInstaller` (order 200). Debug commands: `audio.played [n]`,
`ambience`, `ambience.habitat <biome id|none>`, `ambience.hush <seconds>`, `music`, `music.force <state|clear>`.

## Notes

Footsteps by surface: the player module picks the event id per `SurfaceType` (e.g. `audio.footstep.gravel`); no audio API is needed for that.

## Requested

Consumers add requests here (date, requesting workstream, what and why) and a row in [STATUS.md](../STATUS.md#requested-contract-changes). The provider moves them to the changelog when done.

| Date | From | Request | State |
|---|---|---|---|

## Changelog

| Date | Change | ADR |
|---|---|---|
| 2026-12-12 | Page created from the Phase 0 plan | — |
| 2026-12-13 | Phase 0 contracts: IAudioService with SoundRequest/SoundHandle, IAmbienceService, IMusicService, AI noise forwarding, fakes | — |
