using System;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeWeatherTests
    {
        [Test]
        public void SetKindPublishesFront()
        {
            var bus = new EventBus();
            WeatherFrontArrived? got = null;
            bus.Subscribe<WeatherFrontArrived>(e => got = e);
            var w = new FakeWeatherService(null, bus);
            w.Set(WeatherKind.Thunderstorm);
            Assert.That(w.Current.Kind, Is.EqualTo(WeatherKind.Thunderstorm));
            Assert.That(got.HasValue, Is.True);
            Assert.That(got.Value.From, Is.EqualTo(WeatherKind.Clear));
        }

        [Test]
        public void ExamplesAreInRange()
        {
            foreach (WeatherKind k in Enum.GetValues(typeof(WeatherKind)))
            {
                var s = FakeWeatherService.Example(k);
                var c = s.Clamped();
                Assert.That(c.Humidity01, Is.EqualTo(s.Humidity01), k.ToString());
                Assert.That(c.Visibility01, Is.EqualTo(s.Visibility01), k.ToString());
                Assert.That(c.Precipitation01, Is.EqualTo(s.Precipitation01), k.ToString());
                Assert.That(s.Kind, Is.EqualTo(k));
            }
        }

        [Test]
        public void SampleCoolsWithAltitude()
        {
            var w = new FakeWeatherService { DiurnalTemperature = false };
            float low = w.Sample(Vector3.zero).AirTemperatureC;
            float high = w.Sample(new Vector3(0f, 1000f, 0f)).AirTemperatureC;
            Assert.That(low - high, Is.EqualTo(6.5f).Within(1e-3f));
        }

        [Test]
        public void DiurnalSwingWarmestInAfternoon()
        {
            var clock = new GameClock(null, new DateTime(1851, 9, 14, 15, 0, 0));
            var w = new FakeWeatherService(clock);
            float afternoon = w.Current.AirTemperatureC;
            clock.SetTime(new DateTime(1851, 9, 15, 3, 0, 0));
            float night = w.Current.AirTemperatureC;
            Assert.That(afternoon - night, Is.EqualTo(2f * w.DiurnalSwingC).Within(1e-3f));
        }

        [Test]
        public void SkySunRisesEastAndPeaksSouth()
        {
            var clock = new GameClock(null, new DateTime(1851, 9, 14, 6, 0, 0));
            var sky = new FakeSkyService(clock);
            Assert.That(sky.SunDirection.x, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(sky.SunDirection.y, Is.EqualTo(0f).Within(1e-3f));

            clock.SetTime(new DateTime(1851, 9, 14, 12, 0, 0));
            Assert.That(sky.SunDirection.z, Is.LessThan(0f));
            Assert.That(Mathf.Asin(sky.SunDirection.y) * Mathf.Rad2Deg, Is.EqualTo(sky.NoonElevationDegrees).Within(0.1f));
            Assert.That(sky.IsNight, Is.False);
            Assert.That(sky.SunIntensity01, Is.GreaterThan(0.9f));

            clock.SetTime(new DateTime(1851, 9, 14, 23, 0, 0));
            Assert.That(sky.IsNight, Is.True);
            Assert.That(sky.SunIntensity01, Is.EqualTo(0f));
            Assert.That(sky.AmbientLight01, Is.LessThan(0.2f));
        }

        [Test]
        public void CloudsDimTheSun()
        {
            var clock = new GameClock(null, new DateTime(1851, 9, 14, 12, 0, 0));
            var w = new FakeWeatherService(clock);
            var sky = new FakeSkyService(clock, w);
            float clear = sky.SunIntensity01;
            w.Set(WeatherKind.Overcast);
            Assert.That(sky.SunIntensity01, Is.LessThan(clear * 0.5f));
        }
    }
}
