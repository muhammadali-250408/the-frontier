using System;
using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class ItemsFakeInstallerTests
    {
        private sealed class MildWeather : IWeatherService
        {
            public WeatherState Current => new WeatherState { AirTemperatureC = 20f, Humidity01 = 0.5f };
            public WeatherState Sample(Vector3 worldPos) => Current;
            public WeatherState Forecast(TimeSpan ahead) => Current;
        }

        private ItemsTestData _d;

        [SetUp] public void SetUp() => _d = new ItemsTestData();
        [TearDown] public void TearDown() => _d.Destroy();

        [Test]
        public void InstallsItemFakes()
        {
            using (var kernel = GameKernel.Create())
            {
                Services.Register<IDefinitionCatalog>(_d.Catalog);
                using (FakeServices.InstallAll())
                {
                    Assert.That(Services.Get<IInventoryService>(), Is.InstanceOf<FakeInventoryService>());
                    Assert.That(Services.Get<IEquipment>(), Is.InstanceOf<FakeEquipment>());
                    Assert.That(Services.Get<ICraftingService>(), Is.InstanceOf<FakeCraftingService>());
                    Assert.That(Services.Get<ISpoilageModel>(), Is.InstanceOf<FakeSpoilageModel>());
                }
            }
        }

        [Test]
        public void RegistersSharedEmptyCatalogWhenMissing()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                Assert.That(Services.Registry.TryGet(out IDefinitionCatalog catalog), Is.True);
                Assert.That(catalog.Count, Is.EqualTo(0));
            }
        }

        [Test]
        public void GiveCommandAndTimeSkipSpoilMeat()
        {
            using (var kernel = GameKernel.Create(new DateTime(1851, 9, 14, 6, 0, 0)))
            {
                Services.Register<IDefinitionCatalog>(_d.Catalog);
                Services.Register<IWeatherService>(new MildWeather());
                using (FakeServices.InstallAll())
                {
                    var result = kernel.Commands.Execute("items.give item.venison 2");
                    Assert.That(result.Success, Is.True, result.Output);
                    var player = Services.Get<IInventoryService>().Player;
                    Assert.That(player.Count("item.venison"), Is.EqualTo(2));

                    kernel.Clock.SkipTo(kernel.Clock.Now.AddHours(24));
                    Assert.That(player.GetSlot(0).Freshness01, Is.EqualTo(0.5f).Within(1e-4f));

                    kernel.Clock.SkipTo(kernel.Clock.Now.AddHours(24));
                    Assert.That(player.Count("item.venison"), Is.EqualTo(0));
                    Assert.That(player.Count("item.meat_rotten"), Is.EqualTo(2));
                }
            }
        }
    }
}
