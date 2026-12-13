using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Fakes.Tests
{
    public class AudioFakesTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private AudioEventDefinition Event(string id, bool loop = false, float noiseDb = 0f, NoiseKind kind = NoiseKind.Other,
            int maxInstances = 8, float cooldown = 0f)
        {
            var e = ScriptableObject.CreateInstance<AudioEventDefinition>();
            _created.Add(e);
            e.SetIdForAuthoring(id);
            e.SetForAuthoring(AudioBus.Sfx, loop, true, 1f, 50f, maxInstances, cooldown, noiseDb, kind);
            return e;
        }

        // --- FakeAudioService -----------------------------------------------------------------

        [Test]
        public void UnknownIdReturnsNone()
        {
            var audio = new FakeAudioService();
            Assert.That(audio.Play(SoundRequest.TwoD("audio.missing")).IsValid, Is.False);
            Assert.That(audio.UnknownIds, Does.Contain("audio.missing"));
            Assert.That(audio.Played, Is.Empty);
        }

        [Test]
        public void LoopPlaysUntilStoppedOneShotUntilComplete()
        {
            var audio = new FakeAudioService();
            audio.Register(Event("audio.campfire", loop: true));
            audio.Register(Event("audio.twig_snap"));
            var fire = audio.Play(SoundRequest.At("audio.campfire", Vector3.zero));
            var snap = audio.Play(SoundRequest.At("audio.twig_snap", Vector3.zero));
            Assert.That(audio.IsPlaying(fire) && audio.IsPlaying(snap), Is.True);

            audio.CompleteOneShots();
            Assert.That(audio.IsPlaying(snap), Is.False);
            Assert.That(audio.IsPlaying(fire), Is.True);

            Assert.That(audio.SetPosition(fire, Vector3.one), Is.True);
            Assert.That(audio.TryGetPosition(fire, out var p) && p == Vector3.one, Is.True);
            Assert.That(audio.SetVolumeOffsetDb(fire, -12f), Is.True);
            Assert.That(audio.TryGetVolumeOffsetDb(fire, out var db) && Mathf.Approximately(db, -12f), Is.True);

            Assert.That(audio.Stop(fire, 1f), Is.True);
            Assert.That(audio.Stop(fire), Is.False);
            Assert.That(audio.SetPosition(fire, Vector3.zero), Is.False);
        }

        [Test]
        public void PlayForwardsAiNoiseWithSourceAndOffset()
        {
            var noise = new FakeNoiseService();
            var audio = new FakeAudioService(null, noise) { NowSeconds = 3.0 };
            noise.NowSeconds = 3.0;
            audio.Register(Event("audio.rifle_shot", noiseDb: 160f, kind: NoiseKind.Gunshot));

            audio.Play(SoundRequest.At("audio.rifle_shot", new Vector3(10, 0, 0)).From(42).WithOffsetDb(-6f));

            Assert.That(noise.Emitted.Count, Is.EqualTo(1));
            var n = noise.Emitted[0];
            Assert.That(n.Kind, Is.EqualTo(NoiseKind.Gunshot));
            Assert.That(n.SourceId, Is.EqualTo(42));
            Assert.That(n.LoudnessDb, Is.EqualTo(154f).Within(1e-4f));
            Assert.That(n.Position, Is.EqualTo(new Vector3(10, 0, 0)));
            Assert.That(n.TimeSeconds, Is.EqualTo(3.0));
            Assert.That(audio.Played[0].EmittedNoise, Is.True);

            var heard = new List<HeardNoise>();
            Assert.That(noise.QueryAudible(new Vector3(1000, 0, 0), 40f, 5f, heard), Is.EqualTo(1));
        }

        [Test]
        public void SuppressNoiseAndSilentEventsEmitNothing()
        {
            var noise = new FakeNoiseService();
            var audio = new FakeAudioService(null, noise);
            audio.Register(Event("audio.rifle_shot", noiseDb: 160f, kind: NoiseKind.Gunshot));
            audio.Register(Event("audio.ui_click"));

            audio.Play(SoundRequest.At("audio.rifle_shot", Vector3.zero).WithoutNoise());
            audio.Play(SoundRequest.TwoD("audio.ui_click"));
            Assert.That(noise.Emitted, Is.Empty);
            Assert.That(audio.Played.Count, Is.EqualTo(2));
        }

        [Test]
        public void CooldownDropsRapidRepeats()
        {
            var audio = new FakeAudioService();
            audio.Register(Event("audio.footstep", cooldown: 0.2f));
            Assert.That(audio.Play(SoundRequest.TwoD("audio.footstep")).IsValid, Is.True);
            audio.NowSeconds = 0.1;
            Assert.That(audio.Play(SoundRequest.TwoD("audio.footstep")).IsValid, Is.False);
            audio.NowSeconds = 0.25;
            Assert.That(audio.Play(SoundRequest.TwoD("audio.footstep")).IsValid, Is.True);
        }

        [Test]
        public void InstanceLimitStealsOldest()
        {
            var audio = new FakeAudioService();
            audio.Register(Event("audio.crow", maxInstances: 2));
            var a = audio.Play(SoundRequest.TwoD("audio.crow"));
            var b = audio.Play(SoundRequest.TwoD("audio.crow"));
            var c = audio.Play(SoundRequest.TwoD("audio.crow"));
            Assert.That(audio.IsPlaying(a), Is.False);
            Assert.That(audio.IsPlaying(b) && audio.IsPlaying(c), Is.True);
        }

        [Test]
        public void ResolvesFromCatalogAndPublishesCaptions()
        {
            var e = Event("audio.wolf_howl", noiseDb: 100f, kind: NoiseKind.AnimalCall);
            var catalog = new DefinitionCatalog(new Definition[] { e });
            var bus = new EventBus();
            SoundCaptioned? got = null;
            bus.Subscribe<SoundCaptioned>(x => got = x);
            var audio = new FakeAudioService(catalog, null, bus);

            Assert.That(audio.Play(SoundRequest.At("audio.wolf_howl", Vector3.zero)).IsValid, Is.True);
            Assert.That(got.HasValue, Is.False, "no caption authored, so no event");

            e.SetCaptionForAuthoring("[Wolf howling]");
            audio.Play(SoundRequest.At("audio.wolf_howl", new Vector3(0, 0, 200)));
            Assert.That(got.HasValue, Is.True);
            Assert.That(got.Value.Caption, Is.EqualTo("[Wolf howling]"));
            Assert.That(got.Value.Position, Is.EqualTo(new Vector3(0, 0, 200)));
            Assert.That(got.Value.Spatial, Is.True);
        }

        [Test]
        public void BusVolumesClampAndSnapshotSticks()
        {
            var audio = new FakeAudioService();
            Assert.That(audio.GetBusVolume01(AudioBus.Music), Is.EqualTo(1f));
            audio.SetBusVolume01(AudioBus.Music, 2f);
            Assert.That(audio.GetBusVolume01(AudioBus.Music), Is.EqualTo(1f));
            audio.SetBusVolume01(AudioBus.Ambience, 0.25f);
            Assert.That(audio.GetBusVolume01(AudioBus.Ambience), Is.EqualTo(0.25f));
            audio.SetSnapshot(AudioSnapshot.Stealth);
            Assert.That(audio.Snapshot, Is.EqualTo(AudioSnapshot.Stealth));
        }

        // --- FakeAmbienceService --------------------------------------------------------------

        private AmbienceLayerDefinition Layer(string id, SoundscapeLayer kind, float start, float end, string biome = null)
        {
            var l = ScriptableObject.CreateInstance<AmbienceLayerDefinition>();
            _created.Add(l);
            l.SetIdForAuthoring(id);
            l.SetForAuthoring(kind, start, end, 1f, silencedByThreat: kind == SoundscapeLayer.Biophony);
            if (biome != null) l.AddHabitatForAuthoring(biome);
            return l;
        }

        [Test]
        public void AmbienceFollowsClockWeatherAndHabitat()
        {
            var clock = new GameClock(null, new DateTime(1851, 7, 10, 13, 0, 0));
            var weather = new FakeWeatherService(clock);
            var amb = new FakeAmbienceService(clock, weather);
            amb.AddLayer(Layer("ambience.cicadas", SoundscapeLayer.Biophony, 10f, 17f, "biome.sw_sonoran_desert"));
            amb.AddLayer(Layer("ambience.coyotes", SoundscapeLayer.Biophony, 19f, 22f, "biome.sw_sonoran_desert"));
            amb.AddLayer(Layer("ambience.wind", SoundscapeLayer.Geophony, 0f, 0f));
            amb.HabitatOverride = new BiomeId("biome.sw_sonoran_desert");

            var active = new List<ActiveAmbienceLayer>();
            amb.GetActiveLayers(active);
            Assert.That(active.ConvertAll(a => a.LayerId), Is.EquivalentTo(new[] { "ambience.cicadas", "ambience.wind" }));

            clock.SetTime(new DateTime(1851, 7, 10, 20, 30, 0));
            amb.GetActiveLayers(active);
            Assert.That(active.ConvertAll(a => a.LayerId), Is.EquivalentTo(new[] { "ambience.coyotes", "ambience.wind" }));

            amb.HabitatOverride = new BiomeId("biome.pnw_douglas_fir");
            amb.GetActiveLayers(active);
            Assert.That(active.ConvertAll(a => a.LayerId), Is.EquivalentTo(new[] { "ambience.wind" }));
            Assert.That(amb.Context.Season, Is.EqualTo(Season.Summer));
        }

        [Test]
        public void HushSilencesBiophonyThenRecovers()
        {
            var amb = new FakeAmbienceService { HourFallback = 12f };
            amb.AddLayer(Layer("ambience.birds", SoundscapeLayer.Biophony, 0f, 0f));
            amb.AddLayer(Layer("ambience.wind", SoundscapeLayer.Geophony, 0f, 0f));
            var active = new List<ActiveAmbienceLayer>();

            amb.Hush(10f);
            Assert.That(amb.GetActiveLayers(active), Is.EqualTo(1));
            Assert.That(active[0].LayerId, Is.EqualTo("ambience.wind"));

            amb.NowSeconds = 15.0; // 5 s into a 10 s recovery
            amb.GetActiveLayers(active);
            var birds = active.Find(a => a.LayerId == "ambience.birds");
            Assert.That(birds.Weight01, Is.EqualTo(0.5f).Within(1e-4f));

            amb.NowSeconds = 30.0;
            Assert.That(amb.CurrentHush01(), Is.EqualTo(0f));
        }

        [Test]
        public void WildlifeActivityScalesBiophony()
        {
            var amb = new FakeAmbienceService();
            amb.AddLayer(Layer("ambience.birds", SoundscapeLayer.Biophony, 0f, 0f));
            amb.WildlifeActivity01 = 0.2f;
            var active = new List<ActiveAmbienceLayer>();
            amb.GetActiveLayers(active);
            Assert.That(active[0].Weight01, Is.EqualTo(0.2f).Within(1e-4f));
            amb.WildlifeActivity01 = 0f;
            Assert.That(amb.GetActiveLayers(active), Is.EqualTo(0));
        }

        // --- FakeMusicService -----------------------------------------------------------------

        [Test]
        public void MusicPublishesStateChangesAndResetsIntensity()
        {
            var bus = new EventBus();
            var got = new List<MusicStateChanged>();
            bus.Subscribe<MusicStateChanged>(e => got.Add(e));
            var music = new FakeMusicService(bus);
            music.Intensity01 = 0.9f;

            var threat = music.Request(MusicState.Tension, MusicPriority.Threat, "wildlife.cougar_stalking");
            Assert.That(music.State, Is.EqualTo(MusicState.Tension));
            Assert.That(music.Intensity01, Is.EqualTo(0.5f));
            Assert.That(got.Count, Is.EqualTo(1));
            Assert.That(got[0].From, Is.EqualTo(MusicState.Silence));
            Assert.That(got[0].Reason, Is.EqualTo("wildlife.cougar_stalking"));

            threat.Dispose();
            Assert.That(music.State, Is.EqualTo(MusicState.Silence));
            Assert.That(got.Count, Is.EqualTo(2));
        }

        [Test]
        public void StingersGoToAudioWithoutNoise()
        {
            var noise = new FakeNoiseService();
            var audio = new FakeAudioService(null, noise);
            audio.Register(Event("audio.sting_vista", noiseDb: 90f));
            var music = new FakeMusicService(null, audio);
            music.PlayStinger("audio.sting_vista");
            Assert.That(music.Stingers, Is.EqualTo(new[] { "audio.sting_vista" }));
            Assert.That(audio.Played.Count, Is.EqualTo(1));
            Assert.That(noise.Emitted, Is.Empty);
        }

        // --- Installer ------------------------------------------------------------------------

        [Test]
        public void InstallerRegistersAudioFakesAndCommands()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(Services.Get<IAudioService>(), Is.InstanceOf<FakeAudioService>());
                Assert.That(Services.Get<IAmbienceService>(), Is.InstanceOf<FakeAmbienceService>());
                Assert.That(Services.Get<IMusicService>(), Is.InstanceOf<FakeMusicService>());
                Assert.That(((FakeAudioService)Services.Get<IAudioService>()).Noise, Is.SameAs(Services.Get<INoiseService>()));

                Assert.That(kernel.Commands.Execute("music.force combat").Success, Is.True);
                Assert.That(Services.Get<IMusicService>().State, Is.EqualTo(MusicState.Combat));
                Assert.That(kernel.Commands.Execute("music.force clear").Success, Is.True);
                Assert.That(Services.Get<IMusicService>().State, Is.EqualTo(MusicState.Silence));

                Assert.That(kernel.Commands.Execute("ambience.habitat biome.pnw_douglas_fir").Success, Is.True);
                Assert.That(Services.Get<IAmbienceService>().Context.Habitat, Is.EqualTo(new BiomeId("biome.pnw_douglas_fir")));
                Assert.That(kernel.Commands.Execute("ambience.habitat nonsense").Success, Is.False);
                Assert.That(kernel.Commands.Execute("ambience").Success, Is.True);
                Assert.That(kernel.Commands.Execute("audio.played").Success, Is.True);
            }
        }
    }
}
