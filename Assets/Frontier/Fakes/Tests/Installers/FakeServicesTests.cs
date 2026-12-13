using System;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeServicesTests
    {
        private sealed class RealWeather : IWeatherService
        {
            public WeatherState Current => FakeWeatherService.Example(WeatherKind.Snow);
            public WeatherState Sample(Vector3 worldPos) => Current;
            public WeatherState Forecast(TimeSpan ahead) => Current;
        }

        [Test]
        public void InstallsWeatherAndSkyFakes()
        {
            using (var kernel = GameKernel.Create())
            using (var ctx = FakeServices.InstallAll())
            {
                Assert.That(Services.Get<IWeatherService>(), Is.InstanceOf<FakeWeatherService>());
                Assert.That(Services.Get<ISkyService>(), Is.InstanceOf<FakeSkyService>());
                Assert.That(kernel.Commands.Execute("weather.set rain").Success, Is.True);
                Assert.That(Services.Get<IWeatherService>().Current.Kind, Is.EqualTo(WeatherKind.Rain));
            }
        }

        [Test]
        public void RealServicesWin()
        {
            using (var kernel = GameKernel.Create())
            {
                var real = new RealWeather();
                Services.Register<IWeatherService>(real);
                using (FakeServices.InstallAll())
                {
                    Assert.That(Services.Get<IWeatherService>(), Is.SameAs(real));
                    Assert.That(kernel.Commands.Execute("weather.set rain").Success, Is.False, "fake's commands must not register over a real service");
                }
            }
        }

        [Test]
        public void DisposingContextRemovesCommands()
        {
            using (var kernel = GameKernel.Create())
            {
                var ctx = FakeServices.InstallAll();
                ctx.Dispose();
                Assert.That(kernel.Commands.Execute("weather").Success, Is.False);
            }
        }

        [Test]
        public void InstallersAreOrderedAndHaveDefaultConstructors()
        {
            var list = FakeServices.FindInstallers();
            Assert.That(list.Count, Is.GreaterThan(0));
            for (int i = 1; i < list.Count; i++) Assert.That(list[i - 1].Order, Is.LessThanOrEqualTo(list[i].Order));
        }
    }
}
