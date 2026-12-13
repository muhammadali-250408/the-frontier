using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frontier.Contracts.Tests
{
    public class AudioContractTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private AudioEventDefinition Event(string id, bool loop = false, float noiseDb = 0f, NoiseKind kind = NoiseKind.Other)
        {
            var e = ScriptableObject.CreateInstance<AudioEventDefinition>();
            _created.Add(e);
            e.SetIdForAuthoring(id);
            e.SetForAuthoring(AudioBus.Sfx, loop, true, 1f, 50f, noiseLoudnessDb: noiseDb, noiseKind: kind);
            var clip = AudioClip.Create("test", 441, 1, 44100, false);
            _created.Add(clip);
            e.AddClipForAuthoring(clip);
            return e;
        }

        private AmbienceLayerDefinition Layer(string id, SoundscapeLayer kind, float start, float end, float fade = 1f)
        {
            var l = ScriptableObject.CreateInstance<AmbienceLayerDefinition>();
            _created.Add(l);
            l.SetIdForAuthoring(id);
            l.SetForAuthoring(kind, start, end, fade, silencedByThreat: kind == SoundscapeLayer.Biophony);
            l.SetSoundsForAuthoring(Event("audio.test_bed_" + _created.Count, loop: true));
            return l;
        }

        private static AmbienceContext Ctx(float hour, Season season = Season.Summer, string biome = "biome.sw_sonoran_desert")
        {
            return AmbienceContext.Create(new BiomeId(biome), hour, season, WeatherState.MildClear, Vector3.zero);
        }

        // --- AudioEventDefinition -------------------------------------------------------------

        [Test]
        public void ValidEventHasNoErrors()
        {
            Assert.That(Event("audio.rifle_shot", noiseDb: 160f, kind: NoiseKind.Gunshot).Validate(), Is.Empty);
        }

        [Test]
        public void EventValidationCatchesBadData()
        {
            var e = ScriptableObject.CreateInstance<AudioEventDefinition>();
            _created.Add(e);
            e.SetIdForAuthoring("item.wrong_prefix");
            e.SetForAuthoring(AudioBus.Sfx, loop: true, spatial: true, minDistanceMetres: 10f, maxDistanceMetres: 5f, cooldownSeconds: 1f);
            var errors = e.Validate();
            Assert.That(errors.Exists(m => m.Contains("must start with 'audio.'")), Is.True);
            Assert.That(errors.Exists(m => m.Contains("at least one clip")), Is.True);
            Assert.That(errors.Exists(m => m.Contains("maxDistanceMetres")), Is.True);
            Assert.That(errors.Exists(m => m.Contains("cooldown")), Is.True);
        }

        [Test]
        public void TryMakeNoiseUsesLoudnessKindAndOffset()
        {
            var e = Event("audio.rifle_shot", noiseDb: 160f, kind: NoiseKind.Gunshot);
            Assert.That(e.TryMakeNoise(new Vector3(1, 2, 3), 7, 12.5, -6f, out var n), Is.True);
            Assert.That(n.LoudnessDb, Is.EqualTo(154f).Within(1e-4f));
            Assert.That(n.Kind, Is.EqualTo(NoiseKind.Gunshot));
            Assert.That(n.SourceId, Is.EqualTo(7));
            Assert.That(n.TimeSeconds, Is.EqualTo(12.5));
            Assert.That(n.Position, Is.EqualTo(new Vector3(1, 2, 3)));
        }

        [Test]
        public void SilentToAiEventsMakeNoNoise()
        {
            Assert.That(Event("audio.ui_click").TryMakeNoise(Vector3.zero, 0, 0, 0f, out _), Is.False);
            Assert.That(Event("audio.footstep", noiseDb: 30f).TryMakeNoise(Vector3.zero, 0, 0, -40f, out _), Is.False);
        }

        [Test]
        public void NoiseOffsetIsCappedLikePlayback()
        {
            var e = Event("audio.shout", noiseDb: 60f, kind: NoiseKind.Voice);
            e.TryMakeNoise(Vector3.zero, 0, 0, 100f, out var n);
            Assert.That(n.LoudnessDb, Is.EqualTo(60f + SoundRequest.MaxVolumeOffsetDb).Within(1e-4f));
        }

        // --- SoundRequest and handles ---------------------------------------------------------

        [Test]
        public void SoundRequestDefaultsEmitNoiseAtUnityGain()
        {
            var r = SoundRequest.At("audio.x", Vector3.one);
            Assert.That(r.SuppressNoise, Is.False);
            Assert.That(r.LinearGain, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(r.WithOffsetDb(-20f).LinearGain, Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(r.WithoutNoise().SuppressNoise, Is.True);
            Assert.That(r.From(5).SourceId, Is.EqualTo(5));
            Assert.That(r.ResolvePosition(), Is.EqualTo(Vector3.one));
        }

        [Test]
        public void SoundHandleDefaultIsNone()
        {
            Assert.That(default(SoundHandle).IsValid, Is.False);
            Assert.That(default(SoundHandle), Is.EqualTo(SoundHandle.None));
            Assert.That(new SoundHandle(3).IsValid, Is.True);
        }

        [Test]
        public void SeasonMaskContainsEverySeasonInAll()
        {
            foreach (Season s in Enum.GetValues(typeof(Season)))
            {
                Assert.That(SeasonMask.All.Contains(s), Is.True, s.ToString());
                Assert.That(SeasonMask.None.Contains(s), Is.False, s.ToString());
            }
            Assert.That(SeasonMask.Autumn.Contains(Season.Autumn), Is.True);
            Assert.That(SeasonMask.Autumn.Contains(Season.Spring), Is.False);
        }

        // --- Ambience rules -------------------------------------------------------------------

        [TestCase(12f, 6f, 18f, 1f, 1f)]
        [TestCase(6f, 6f, 18f, 1f, 0.5f)]
        [TestCase(18f, 6f, 18f, 1f, 0.5f)]
        [TestCase(5.5f, 6f, 18f, 1f, 0f)]
        [TestCase(3f, 6f, 18f, 1f, 0f)]
        [TestCase(23f, 20f, 5f, 2f, 1f)]
        [TestCase(5f, 20f, 5f, 2f, 0.5f)]
        [TestCase(12f, 20f, 5f, 2f, 0f)]
        [TestCase(6f, 6f, 18f, 0f, 1f)]
        [TestCase(18f, 6f, 18f, 0f, 0f)]
        [TestCase(9f, 0f, 0f, 1f, 1f)]
        public void HourWindowWeight(float hour, float start, float end, float fade, float expected)
        {
            Assert.That(AmbienceRules.HourWindowWeight(hour, start, end, fade), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void InRangeTreatsMaxBelowMinAsUnbounded()
        {
            Assert.That(AmbienceRules.InRange(5f, 0f, 10f), Is.True);
            Assert.That(AmbienceRules.InRange(11f, 0f, 10f), Is.False);
            Assert.That(AmbienceRules.InRange(1000f, 0f, -1f), Is.True);
            Assert.That(AmbienceRules.InRange(-1f, 0f, -1f), Is.False);
        }

        [Test]
        public void LayerFiltersByHabitat()
        {
            var cicadas = Layer("ambience.cicadas", SoundscapeLayer.Biophony, 10f, 17f);
            cicadas.AddHabitatForAuthoring("biome.sw_sonoran_desert");
            Assert.That(cicadas.Weight01(Ctx(13f)), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(cicadas.Weight01(Ctx(13f, biome: "biome.pnw_douglas_fir")), Is.EqualTo(0f));
            Assert.That(cicadas.Weight01(AmbienceContext.Create(BiomeId.None, 13f, Season.Summer, WeatherState.MildClear, Vector3.zero)), Is.EqualTo(0f));
        }

        [Test]
        public void LayerFiltersBySeasonAndTime()
        {
            var bugle = Layer("ambience.elk_bugle", SoundscapeLayer.Biophony, 17f, 8f);
            bugle.SetForAuthoring(SoundscapeLayer.Biophony, 17f, 8f, 1f, SeasonMask.Autumn);
            Assert.That(bugle.Weight01(Ctx(22f, Season.Autumn)), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(bugle.Weight01(Ctx(22f, Season.Spring)), Is.EqualTo(0f));
            Assert.That(bugle.Weight01(Ctx(12f, Season.Autumn)), Is.EqualTo(0f));
        }

        [Test]
        public void LayerFiltersByWeather()
        {
            var rain = Layer("ambience.rain_on_canopy", SoundscapeLayer.Geophony, 0f, 0f);
            rain.SetWeatherForAuthoring(-60f, -61f, 0f, -1f, 0.1f, -1f);
            var dry = Ctx(12f);
            Assert.That(rain.Weight01(dry), Is.EqualTo(0f));
            var wet = dry;
            wet.Weather.Precipitation01 = 0.6f;
            Assert.That(rain.Weight01(wet), Is.EqualTo(1f).Within(1e-4f));

            var stormOnly = Layer("ambience.storm", SoundscapeLayer.Geophony, 0f, 0f);
            stormOnly.SetWeatherForAuthoring(-60f, -61f, 0f, -1f, 0f, -1f, WeatherKind.Thunderstorm);
            Assert.That(stormOnly.Weight01(wet), Is.EqualTo(0f));
            wet.Weather.Kind = WeatherKind.Thunderstorm;
            Assert.That(stormOnly.Weight01(wet), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void BiophonyFollowsWildlifeAndHushGeophonyDoesNot()
        {
            var birds = Layer("ambience.birds", SoundscapeLayer.Biophony, 0f, 0f);
            var wind = Layer("ambience.wind", SoundscapeLayer.Geophony, 0f, 0f);
            var ctx = Ctx(12f);
            ctx.WildlifeActivity01 = 0.5f;
            ctx.Hush01 = 0.5f;
            Assert.That(birds.Weight01(ctx), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(wind.Weight01(ctx), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void LayerValidation()
        {
            var ok = Layer("ambience.birds", SoundscapeLayer.Biophony, 5f, 9f);
            ok.AddHabitatForAuthoring("biome.pnw_douglas_fir");
            Assert.That(ok.Validate(), Is.Empty);

            var bad = ScriptableObject.CreateInstance<AmbienceLayerDefinition>();
            _created.Add(bad);
            bad.SetIdForAuthoring("ambience.bad");
            bad.SetForAuthoring(SoundscapeLayer.Biophony, 0f, 0f, 1f, SeasonMask.None);
            bad.AddHabitatForAuthoring("sonoran");
            bad.SetSoundsForAuthoring(Event("audio.not_a_loop"));
            var errors = bad.Validate();
            Assert.That(errors.Exists(m => m.Contains("must be a looping")), Is.True);
            Assert.That(errors.Exists(m => m.Contains("no season")), Is.True);
            Assert.That(errors.Exists(m => m.Contains("biome id")), Is.True);
        }

        [Test]
        public void ContextFromClockUsesDayFractionAndSeason()
        {
            var clock = new GameClock(null, new DateTime(1851, 10, 2, 18, 30, 0));
            var ctx = AmbienceContext.FromClock(new BiomeId("biome.pnw_douglas_fir"), clock, WeatherState.MildClear, Vector3.zero);
            Assert.That(ctx.Hour, Is.EqualTo(18.5f).Within(1e-3f));
            Assert.That(ctx.Season, Is.EqualTo(Season.Autumn));
            Assert.That(ctx.WildlifeActivity01, Is.EqualTo(1f));
            Assert.That(ctx.Hush01, Is.EqualTo(0f));
        }

        // --- Music ----------------------------------------------------------------------------

        [Test]
        public void MusicArbiterHighestPriorityThenLatestWins()
        {
            var m = new MusicArbiter();
            var changes = new List<MusicState>();
            m.Changed += (from, to, reason) => changes.Add(to);
            Assert.That(m.State, Is.EqualTo(MusicState.Silence));

            var storm = m.Add(MusicState.Storm, MusicPriority.Weather, "weather");
            var combat = m.Add(MusicState.Combat, MusicPriority.Combat, "fight");
            var vista = m.Add(MusicState.Vista, MusicPriority.Discovery, "vista");
            Assert.That(m.State, Is.EqualTo(MusicState.Combat));

            combat.Dispose();
            Assert.That(m.State, Is.EqualTo(MusicState.Vista));
            var tension = m.Add(MusicState.Tension, MusicPriority.Discovery, "same priority, later");
            Assert.That(m.State, Is.EqualTo(MusicState.Tension));

            tension.Dispose();
            vista.Dispose();
            storm.Dispose();
            storm.Dispose(); // double dispose is harmless
            Assert.That(m.State, Is.EqualTo(MusicState.Silence));
            Assert.That(changes, Is.EqualTo(new[] { MusicState.Storm, MusicState.Combat, MusicState.Vista, MusicState.Tension, MusicState.Vista, MusicState.Storm, MusicState.Silence }));
        }
    }
}
